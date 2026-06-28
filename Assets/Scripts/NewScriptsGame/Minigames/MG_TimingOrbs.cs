using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using DG.Tweening;
using System;

public class MG_TimingOrbs : MonoBehaviour, IMiniGame, IMinigameInputReceiver
{
    [Header("UI Refs")]
    [SerializeField] private RectTransform rootRect;
    [SerializeField] private CanvasGroup rootCanvas;

    [Header("Target Circle")]
    [SerializeField] private RectTransform targetCircleRT; // el círculo central (Ring)
    [Tooltip("Radio de acierto en UI (pixels). Si 0, se calcula del tamaño del targetCircleRT.")]
    [SerializeField] private float hitRadiusOverride = 0f;

    [Header("Orbs")]
    [SerializeField] private RectTransform orbContainerRT;
    [SerializeField] private Image orbPrefab; // debe estar desactivado en el prefab

    [Header("Spawn/Path")]
    [Tooltip("Distancia desde el centro hasta donde spawnea/termina el orbe (pixels).")]
    [SerializeField] private float pathHalfLength = 520f;

    [Tooltip("Altura random vertical (pixels) para variar un poquito la línea). 0 = recto.")]
    [SerializeField] private float verticalJitter = 0f;

    [Header("Difficulty Tuning")]
    [SerializeField] private int easyInitialOrbs = 3;
    [SerializeField] private int mediumInitialOrbs = 3;
    [SerializeField] private int hardInitialOrbs = 4;

    [SerializeField] private float easySpeed = 520f;   // pixels/seg
    [SerializeField] private float mediumSpeed = 760f;
    [SerializeField] private float hardSpeed = 980f;

    [SerializeField] private float easyCircleRadius = 110f;
    [SerializeField] private float mediumCircleRadius = 85f;
    [SerializeField] private float hardCircleRadius = 65f;

    [SerializeField] private int mediumExtraOnFail = 1;
    [SerializeField] private int hardExtraOnFail = 2;

    [Header("Fail Limits")]
    [Tooltip("Máx errores permitidos antes de perder. (Recomendado: Easy 999, Medium 4, Hard 4)")]
    [SerializeField] private int easyMaxErrors = 999;
    [SerializeField] private int mediumMaxErrors = 4;
    [SerializeField] private int hardMaxErrors = 4;

    [Header("Fairness")]
    [Tooltip("Tolerancia en pixels extra para que el hit no sea injusto.")]
    [SerializeField] private float hitTolerancePx = 6f;

    [Tooltip("Cooldown entre orbes (seg).")]
    [SerializeField] private float nextOrbDelay = 0.15f;

    [Header("Optional UI")]
    [SerializeField] private TMPro.TMP_Text progressText;
    [SerializeField] private TMPro.TMP_Text errorsText;

    [Header("Close")]
    [SerializeField] private float closeFade = 0.15f;

    // Runtime
    private MiniGameContext ctx;
    private Action<float> onProgress;
    private Action<MiniGameResult> onFinished;

    private enum Band { Easy, Medium, Hard }
    private Band band;

    private bool running;

    private int requiredHits;   // meta
    private int hitsDone;
    private int errors;

    private int extraOnFail;
    private int maxErrors;
    private float orbSpeed;
    private float hitRadius;

    private bool orbActive;
    private RectTransform currentOrbRT;
    private Image currentOrbImg;

    private Vector2 startPos;
    private Vector2 endPos;
    private Vector2 lastOrbPos; // para evaluar input con posición “visible”

    private float t01;          // 0..1
    private float travelTime;   // segundos
    private float delayTimer;

    public void Begin(MiniGameContext ctx, Action<float> onProgress01, Action<MiniGameResult> onFinished)
    {
        this.ctx = ctx;
        this.onProgress = onProgress01;
        this.onFinished = onFinished;

        band = GetBand(ctx.difficulty);
        ApplyTuning();

        running = true;
        MinigameInputRouter.Current = this;
        hitsDone = 0;
        errors = 0;

        // Círculo: ajusta tamaño visual si quieres
        if (targetCircleRT != null && hitRadiusOverride <= 0f)
        {
            // visual (no obligatorio): ajusta tamaño del ring al radio configurado
            targetCircleRT.sizeDelta = new Vector2(hitRadius * 2f, hitRadius * 2f);
        }

        // Fade in
        if (rootCanvas != null)
        {
            rootCanvas.DOKill();
            rootCanvas.alpha = 0f;
            rootCanvas.blocksRaycasts = true;
            rootCanvas.interactable = true;
            rootCanvas.DOFade(1f, 0.12f);
        }

        // Primer orbe
        delayTimer = 0f;
        SpawnOrb();

        UpdateUI();
        onProgress?.Invoke(GetProgress01());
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

        // Si estamos en delay entre orbes
        if (delayTimer > 0f)
        {
            delayTimer -= Time.deltaTime;
            if (delayTimer <= 0f)
            {
                SpawnOrb();
            }
            return;
        }

        // Input primero (evalúa con lastOrbPos = lo que el player vio)
        // Mover orbe
        UpdateOrbMovement();
    }

    public void OnMinigameSubmit(InputAction.CallbackContext context)
    {
        if (running && context.performed && delayTimer <= 0f)
            EvaluatePress();
    }

    public void OnMinigameCancel(InputAction.CallbackContext context)
    {
        if (running && context.performed)
            Finish(MiniGameResult.Fail);
    }

    private void ApplyTuning()
    {
        if (band == Band.Easy)
        {
            requiredHits = easyInitialOrbs;
            orbSpeed = easySpeed;
            hitRadius = easyCircleRadius;
            extraOnFail = 0;                 // Easy “sin penalización grave”
            maxErrors = easyMaxErrors;
        }
        else if (band == Band.Medium)
        {
            requiredHits = mediumInitialOrbs;
            orbSpeed = mediumSpeed;
            hitRadius = mediumCircleRadius;
            extraOnFail = mediumExtraOnFail; // +1
            maxErrors = mediumMaxErrors;
        }
        else
        {
            requiredHits = hardInitialOrbs;
            orbSpeed = hardSpeed;
            hitRadius = hardCircleRadius;
            extraOnFail = hardExtraOnFail;   // +2
            maxErrors = hardMaxErrors;
        }

        if (hitRadiusOverride > 0f) hitRadius = hitRadiusOverride;

        // Prefab safety
        if (orbPrefab != null) orbPrefab.gameObject.SetActive(false);
    }

    private void SpawnOrb()
    {
        if (orbPrefab == null || orbContainerRT == null || targetCircleRT == null)
        {
            Debug.LogError("MiniGame_TimingOrbs: faltan refs (orbPrefab/orbContainerRT/targetCircleRT).");
            Finish(MiniGameResult.Fail);
            return;
        }

        // Destroy anterior si existe
        if (currentOrbRT != null) Destroy(currentOrbRT.gameObject);

        // Dirección
        bool leftToRight;
        if (band == Band.Hard)
            leftToRight = UnityEngine.Random.value < 0.5f; // aleatorio
        else
            leftToRight = true; // fijo (puedes cambiar si quieres)

        float yJ = (verticalJitter > 0f) ? UnityEngine.Random.Range(-verticalJitter, verticalJitter) : 0f;

        Vector2 center = targetCircleRT.anchoredPosition;

        startPos = center + new Vector2(leftToRight ? -pathHalfLength : pathHalfLength, yJ);
        endPos   = center + new Vector2(leftToRight ?  pathHalfLength : -pathHalfLength, yJ);

        // Instancia
        currentOrbImg = Instantiate(orbPrefab, orbContainerRT);
        currentOrbImg.gameObject.SetActive(true);
        currentOrbRT = currentOrbImg.rectTransform;

        currentOrbRT.anchoredPosition = startPos;
        lastOrbPos = startPos;

        // Tiempo de viaje según velocidad
        float dist = Vector2.Distance(startPos, endPos);
        travelTime = Mathf.Max(0.05f, dist / Mathf.Max(1f, orbSpeed));
        t01 = 0f;

        orbActive = true;
    }

    private void UpdateOrbMovement()
    {
        if (!orbActive || currentOrbRT == null) return;

        // Guardar la pos visible ANTES de mover (justicia)
        lastOrbPos = currentOrbRT.anchoredPosition;

        t01 += Time.deltaTime / travelTime;
        float t = Mathf.Clamp01(t01);

        Vector2 p = Vector2.Lerp(startPos, endPos, t);
        currentOrbRT.anchoredPosition = p;

        // Si terminó y no se presionó -> cuenta como fallo
        if (t >= 1f)
        {
            RegisterFail(passive: true);
        }
    }

    private void EvaluatePress()
    {
        if (!orbActive) return;

        Vector2 center = targetCircleRT.anchoredPosition;

        // Evalúa con lastOrbPos (lo visto) para evitar fallos por 1 frame
        float dist = Vector2.Distance(lastOrbPos, center);
        bool inside = dist <= (hitRadius + hitTolerancePx);

        if (inside)
        {
            hitsDone++;
            orbActive = false;

            // progreso
            onProgress?.Invoke(GetProgress01());
            UpdateUI();

            if (hitsDone >= requiredHits)
            {
                Finish(MiniGameResult.Success);
                return;
            }

            // Próximo orbe
            delayTimer = nextOrbDelay;
        }
        else
        {
            RegisterFail(passive: false);
        }
    }

    private void RegisterFail(bool passive)
    {
        errors++;

        // añade orbes extra (penalización)
        if (extraOnFail > 0)
            requiredHits += extraOnFail;

        orbActive = false;

        onProgress?.Invoke(GetProgress01());
        UpdateUI();

        if (errors >= maxErrors)
        {
            Finish(MiniGameResult.Fail);
            return;
        }

        delayTimer = nextOrbDelay;
    }

    private float GetProgress01()
    {
        if (requiredHits <= 0) return 0f;
        return Mathf.Clamp01(hitsDone / (float)requiredHits);
    }

    private void UpdateUI()
    {
        if (progressText != null)
            progressText.text = $"Orbes: {hitsDone}/{requiredHits}";

        if (errorsText != null)
            errorsText.text = $"Errores: {errors}/{maxErrors}";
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
