using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using DG.Tweening;
using System;

public class MG_CleanImage : MonoBehaviour, IMiniGame, IMinigameInputReceiver, IMinigamePointerReceiver
{
    [Header("UI Refs")]
    [SerializeField] private RectTransform rootRect;
    [SerializeField] private CanvasGroup rootCanvas;

    [Header("Reveal & Mask")]
    [SerializeField] private RectTransform paintAreaRT;   // normalmente el RectTransform del DirtMask
    [SerializeField] private RawImage dirtMaskRaw;        // donde se muestra la máscara

    [Header("Optional UI")]
    [SerializeField] private TMPro.TMP_Text progressText;
    [SerializeField] private TMPro.TMP_Text timerText;
    [SerializeField] private RectTransform cursorBrushRT; // opcional (circulito que sigue al mouse)

    [Header("Mask Texture Settings")]
    [Tooltip("Resolución interna de la máscara. 512 recomendado. 1024 si quieres más fino.")]
    [SerializeField] private int maskSize = 512;

    [Tooltip("Color inicial de suciedad (alpha alto).")]
    [SerializeField] private Color32 dirtColor = new Color32(0, 0, 0, 220);

    [Tooltip("Umbral: cuando alpha <= esto, se considera 'limpio'.")]
    [Range(0, 255)]
    [SerializeField] private byte cleanAlphaThreshold = 20;

    [Header("Cleaning Tuning (base)")]
    [SerializeField] private float brushRadiusPixelsEasy = 48f;
    [SerializeField] private float brushRadiusPixelsMedium = 34f;
    [SerializeField] private float brushRadiusPixelsHard = 22f;

    [Tooltip("Cuánto reduce alpha por 'pasada' (por frame cuando estás encima).")]
    [SerializeField] private byte cleanStrengthEasy = 40;
    [SerializeField] private byte cleanStrengthMedium = 28;
    [SerializeField] private byte cleanStrengthHard = 18;

    [Header("Goals")]
    [SerializeField, Range(0f, 1f)] private float requiredEasy = 0.60f;
    [SerializeField, Range(0f, 1f)] private float requiredMedium = 0.75f;
    [SerializeField, Range(0f, 1f)] private float requiredHard = 0.90f;

    [Header("Hard Time Limit (0 = none)")]
    [SerializeField] private float hardTimeLimitSeconds = 0f;

    [Header("Close")]
    [SerializeField] private float closeFade = 0.15f;

    // Runtime
    private MiniGameContext ctx;
    private Action<float> onProgress;
    private Action<MiniGameResult> onFinished;

    private bool running;
    private float progress01;

    // máscara
    private Texture2D maskTex;
    private Color32[] pixels;
    private int totalPixels;
    private int cleanedPixels;

    // tuning actual
    private float brushRadius;
    private byte cleanStrength;
    private float requiredPercent;
    private float timeLeft;
    private Vector2 pointerScreenPosition;
    private bool hasPointerPosition;
    private bool pointerHeld;

    private enum Band { Easy, Medium, Hard }
    private Band band;

    public void Begin(MiniGameContext ctx, Action<float> onProgress01, Action<MiniGameResult> onFinished)
    {
        this.ctx = ctx;
        this.onProgress = onProgress01;
        this.onFinished = onFinished;

        band = GetBand(ctx.difficulty);

        ApplyDifficultyTuning();

        BuildMaskTexture();

        progress01 = 0f;
        running = true;
        pointerHeld = false;
        hasPointerPosition = false;
        MinigameInputRouter.Current = this;

        if (rootCanvas != null)
        {
            rootCanvas.DOKill();
            rootCanvas.alpha = 0f;
            rootCanvas.blocksRaycasts = true;
            rootCanvas.interactable = true;
            rootCanvas.DOFade(1f, 0.12f);
        }

        UpdateUI();
        onProgress?.Invoke(progress01);
    }

    public void ForceClose()
    {
        if (!gameObject) return;
        running = false;
        if (ReferenceEquals(MinigameInputRouter.Current, this))
            MinigameInputRouter.Current = null;

        if (rootCanvas != null)
        {
            rootCanvas.DOKill();
            rootCanvas.blocksRaycasts = false;
            rootCanvas.interactable = false;
            rootCanvas.DOFade(0f, closeFade).OnComplete(() => Destroy(gameObject));
        }
        else
        {
            Destroy(gameObject);
        }
    }

    private void Update()
    {
        if (!running) return;

        // Timer Hard (si aplica)
        if (band == Band.Hard && hardTimeLimitSeconds > 0f)
        {
            timeLeft -= Time.deltaTime;
            if (timeLeft <= 0f)
            {
                timeLeft = 0f;
                UpdateUI();
                Finish(MiniGameResult.Fail);
                return;
            }
        }

        if (!hasPointerPosition)
            return;

        Vector2 screenPos = pointerScreenPosition;

        // Cursor visual opcional
        if (cursorBrushRT != null)
        {
            cursorBrushRT.position = screenPos;
            float s = Mathf.Max(10f, brushRadius * (paintAreaRT.rect.width / maskSize) * 2f);
            cursorBrushRT.sizeDelta = new Vector2(s, s);
        }

        // Convert screen -> UV dentro del paintArea
        if (pointerHeld && TryGetUVOnPaintArea(screenPos, out Vector2 uv))
        {
            // Aplica limpieza
            PaintCleanAtUV(uv);

            // Actualiza progreso (no cada pixel, sino por frame)
            float cleanedPercent = (totalPixels <= 0) ? 0f : (cleanedPixels / (float)totalPixels);
            progress01 = Mathf.Clamp01(cleanedPercent / requiredPercent);

            onProgress?.Invoke(progress01);
            UpdateUI();

            if (cleanedPercent >= requiredPercent)
                Finish(MiniGameResult.Success);
        }
        else
        {
            UpdateUI();
        }
    }

    public void OnMinigameSubmit(InputAction.CallbackContext context)
    {
        if (running)
            pointerHeld = !context.canceled;
    }

    public void OnMinigameCancel(InputAction.CallbackContext context)
    {
        if (running && context.performed)
            Finish(MiniGameResult.Fail);
    }

    public void OnMinigamePoint(InputAction.CallbackContext context)
    {
        pointerScreenPosition = context.ReadValue<Vector2>();
        hasPointerPosition = true;
    }

    private void ApplyDifficultyTuning()
    {
        int d = Mathf.Clamp(ctx.difficulty, 1, 10);
        band = GetBand(d);

        if (band == Band.Easy)
        {
            brushRadius = brushRadiusPixelsEasy;
            cleanStrength = cleanStrengthEasy;
            requiredPercent = requiredEasy;
            timeLeft = 0f;
        }
        else if (band == Band.Medium)
        {
            brushRadius = brushRadiusPixelsMedium;
            cleanStrength = cleanStrengthMedium;
            requiredPercent = requiredMedium;
            timeLeft = 0f;
        }
        else
        {
            brushRadius = brushRadiusPixelsHard;
            cleanStrength = cleanStrengthHard;
            requiredPercent = requiredHard;
            timeLeft = hardTimeLimitSeconds > 0f ? hardTimeLimitSeconds : 0f;
        }
    }

    private void BuildMaskTexture()
    {
        if (dirtMaskRaw == null)
        {
            Debug.LogError("MiniGame_CleanImage: dirtMaskRaw no asignado.");
            return;
        }

        // Crear textura
        maskTex = new Texture2D(maskSize, maskSize, TextureFormat.RGBA32, false, true);
        maskTex.wrapMode = TextureWrapMode.Clamp;
        maskTex.filterMode = FilterMode.Bilinear;

        pixels = new Color32[maskSize * maskSize];
        for (int i = 0; i < pixels.Length; i++)
            pixels[i] = dirtColor;

        maskTex.SetPixels32(pixels);
        maskTex.Apply(false, false);

        dirtMaskRaw.texture = maskTex;

        totalPixels = pixels.Length;
        cleanedPixels = 0;
    }

    private bool TryGetUVOnPaintArea(Vector2 screenPos, out Vector2 uv)
    {
        uv = default;
        if (paintAreaRT == null) return false;

        Camera cam = null;
        // Para Screen Space Overlay, cam = null. Para Camera/World, asigna la cámara del canvas si la tienes.
        // (Si tu canvas es Screen Space - Camera, puedes arrastrar esa cámara y usarla aquí.)
        // Si no, RectTransformUtility igual funciona con null en overlay.
        // cam = Camera.main; // solo si lo necesitas

        if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(paintAreaRT, screenPos, cam, out Vector2 local))
            return false;

        Rect r = paintAreaRT.rect;
        float u = Mathf.InverseLerp(r.xMin, r.xMax, local.x);
        float v = Mathf.InverseLerp(r.yMin, r.yMax, local.y);

        if (u < 0f || u > 1f || v < 0f || v > 1f) return false;

        uv = new Vector2(u, v);
        return true;
    }

    private void PaintCleanAtUV(Vector2 uv)
    {
        if (maskTex == null || pixels == null) return;

        int cx = Mathf.RoundToInt(uv.x * (maskSize - 1));
        int cy = Mathf.RoundToInt(uv.y * (maskSize - 1));

        int r = Mathf.CeilToInt(brushRadius);
        int x0 = Mathf.Clamp(cx - r, 0, maskSize - 1);
        int x1 = Mathf.Clamp(cx + r, 0, maskSize - 1);
        int y0 = Mathf.Clamp(cy - r, 0, maskSize - 1);
        int y1 = Mathf.Clamp(cy + r, 0, maskSize - 1);

        int r2 = r * r;

        bool anyChanged = false;

        for (int y = y0; y <= y1; y++)
        {
            int dy = y - cy;
            int dy2 = dy * dy;
            for (int x = x0; x <= x1; x++)
            {
                int dx = x - cx;
                int d2 = dx * dx + dy2;

                if (d2 > r2) continue;

                int idx = y * maskSize + x;

                byte aBefore = pixels[idx].a;
                if (aBefore <= 0) continue;

                // Limpieza con un pequeño falloff (más suave y natural)
                float t = 1f - Mathf.Clamp01(d2 / (float)r2); // centro = 1
                int reduce = Mathf.RoundToInt(cleanStrength * t);

                byte aAfter = (byte)Mathf.Clamp(aBefore - reduce, 0, 255);

                if (aAfter == aBefore) continue;

                pixels[idx].a = aAfter;
                anyChanged = true;

                // Conteo incremental: si cruza el threshold por primera vez, cuenta como “limpio”
                if (aBefore > cleanAlphaThreshold && aAfter <= cleanAlphaThreshold)
                    cleanedPixels++;
            }
        }

        if (anyChanged)
        {
            // Subimos solo el bloque cambiado: por simpleza usamos SetPixels32 total (512 suele ir bien).
            // Si quieres ultra optimización, lo hacemos por rectángulo.
            maskTex.SetPixels32(pixels);
            maskTex.Apply(false, false);
        }
    }

    private void UpdateUI()
    {
        float cleanedPercent = (totalPixels <= 0) ? 0f : (cleanedPixels / (float)totalPixels);

        if (progressText != null)
        {
            int pct = Mathf.RoundToInt(cleanedPercent * 100f);
            int req = Mathf.RoundToInt(requiredPercent * 100f);
            progressText.text = $"{pct}% / {req}%";
        }

        if (timerText != null)
        {
            if (band == Band.Hard && hardTimeLimitSeconds > 0f)
                timerText.text = $"{timeLeft:0.0}s";
            else
                timerText.text = "";
        }
    }

    private void Finish(MiniGameResult result)
    {
        if (!running) return;
        running = false;

        onFinished?.Invoke(result);
        ForceClose();
    }

    private static Band GetBand(int difficulty10)
    {
        if (difficulty10 <= 3) return Band.Easy;
        if (difficulty10 <= 7) return Band.Medium;
        return Band.Hard;
    }
}
