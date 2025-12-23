using UnityEngine;
using UnityEngine.InputSystem;
using DG.Tweening;
using System;

public class MG_MingleKeys : MonoBehaviour, IMiniGame
{
[Header("Root")]
    [SerializeField] private RectTransform rootRect;
    [SerializeField] private CanvasGroup rootCanvas;

    [Header("UI")]
    [SerializeField] private RectTransform targetRedRT;     // círculo rojo (fijo)
    [SerializeField] private RectTransform shrinkWhiteRT;   // círculo blanco (se reduce)
    [SerializeField] private TMPro.TMP_Text keyText;
    [SerializeField] private TMPro.TMP_Text hintText;
    [SerializeField] private TMPro.TMP_Text progressText;
    [SerializeField] private TMPro.TMP_Text errorsText;

    [Header("Keys Pool")]
    [Tooltip("Teclas posibles. Recomendado: Q,E,R,F (puedes añadir más).")]
    [SerializeField] private Key[] keyPool = new Key[] { Key.Q, Key.E, Key.R, Key.F };

    [Header("General Timing")]
    [Tooltip("Delay entre una tecla y la siguiente.")]
    [SerializeField] private float nextPromptDelay = 0.18f;

    [Tooltip("Tiempo de gracia para que no cuente input antes de que empiece el shrink.")]
    [SerializeField] private float inputLockAtStart = 0.05f;

    [Header("Easy Tuning")]
    [SerializeField] private int easyCount = 2;
    [SerializeField] private float easyShrinkDuration = 1.35f;
    [Tooltip("Ventana de acierto (seg) alrededor del final (cuando coincide).")]
    [SerializeField] private float easyHitWindowSeconds = 0.22f;
    [SerializeField] private int easyMaxErrors = 999; // casi no pierde

    [Header("Medium Tuning")]
    [SerializeField] private int mediumCount = 3;
    [SerializeField] private float mediumShrinkDuration = 1.05f;
    [SerializeField] private float mediumHitWindowSeconds = 0.14f;
    [SerializeField] private int mediumMaxErrors = 4;

    [Header("Hard Tuning")]
    [SerializeField] private Vector2Int hardCountRange = new Vector2Int(4, 5);
    [SerializeField] private float hardShrinkDuration = 0.80f;
    [SerializeField] private float hardHitWindowSeconds = 0.10f;
    [SerializeField] private int hardMaxErrors = 4;

    [Header("Hard Progress Penalty")]
    [Tooltip("En Hard, fallar baja progreso (además de contar error).")]
    [SerializeField] private bool hardPenaltyEnabled = true;
    [SerializeField] private float hardPenalty = 0.20f;

    [Header("Visual Scale")]
    [Tooltip("Escala inicial del círculo blanco respecto al tamaño del rojo.")]
    [SerializeField] private float whiteStartScaleMultiplier = 2.6f;

    [Tooltip("Pequeña tolerancia visual por si tus sprites no calzan exacto.")]
    [SerializeField] private float extraWindowSeconds = 0.00f;

    [Header("Close")]
    [SerializeField] private float closeFade = 0.15f;

    [Header("Debug")]
    [SerializeField] private bool debugLog = false;

    // runtime
    private MiniGameContext ctx;
    private Action<float> onProgress;
    private Action<MiniGameResult> onFinished;

    private enum Band { Easy, Medium, Hard }
    private Band band;

    private bool running;

    private int totalPrompts;
    private int indexPrompt;
    private int errors;
    private float progress01;

    private float shrinkDuration;
    private float hitWindow;
    private int maxErrors;

    private Key currentKey;
    private bool promptActive;

    private float t;                  // tiempo transcurrido en el prompt
    private float inputLockTimer;     // bloquea input al inicio del prompt
    private float delayTimer;         // delay entre prompts

    // Para justicia: evaluamos el input usando el tiempo del frame anterior (lo que el player vio)
    private float lastT;

    public void Begin(MiniGameContext ctx, Action<float> onProgress01, Action<MiniGameResult> onFinished)
    {
        this.ctx = ctx;
        this.onProgress = onProgress01;
        this.onFinished = onFinished;

        band = GetBand(ctx.difficulty);
        ApplyBandTuning();

        running = true;
        errors = 0;
        progress01 = 0f;

        indexPrompt = 0;

        // define cantidad
        if (band == Band.Hard)
            totalPrompts = UnityEngine.Random.Range(hardCountRange.x, hardCountRange.y + 1);
        else if (band == Band.Medium)
            totalPrompts = mediumCount;
        else
            totalPrompts = easyCount;

        // Fade in
        if (rootCanvas != null)
        {
            rootCanvas.DOKill();
            rootCanvas.alpha = 0f;
            rootCanvas.blocksRaycasts = true;
            rootCanvas.interactable = true;
            rootCanvas.DOFade(1f, 0.12f);
        }

        // Texto hint opcional
        if (hintText != null)
            hintText.text = "Presiona la tecla cuando coincidan";

        // Primer prompt
        delayTimer = 0f;
        StartNextPrompt();

        UpdateUI();
        onProgress?.Invoke(progress01);
    }

    public void ForceClose()
    {
        if (!gameObject) return;

        running = false;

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

        // Cancel
        if (Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame)
        {
            Finish(MiniGameResult.Fail);
            return;
        }

        // Delay entre prompts
        if (delayTimer > 0f)
        {
            delayTimer -= Time.deltaTime;
            if (delayTimer <= 0f)
            {
                StartNextPrompt();
            }
            return;
        }

        if (!promptActive) return;

        // Guardar tiempo visible (frame anterior) para justicia
        lastT = t;

        // Avanza el tiempo
        t += Time.deltaTime;

        // Bloqueo inicial de input
        if (inputLockTimer > 0f)
            inputLockTimer -= Time.deltaTime;

        // Actualiza escala del círculo blanco
        UpdateShrinkVisual(t);

        // Input: solo cuando ya pasó el lock inicial
        if (inputLockTimer <= 0f)
        {
            // Si presionó cualquier tecla (comprobamos la correcta + mispress)
            if (Keyboard.current != null)
            {
                // Tecla correcta
                if (Keyboard.current[currentKey].wasPressedThisFrame)
                {
                    EvaluateHit(isCorrectKey: true);
                    return;
                }

                // Si presionó otra tecla cualquiera (mispress)
                if (AnyOtherKeyPressedThisFrame(currentKey))
                {
                    EvaluateHit(isCorrectKey: false);
                    return;
                }
            }

            // Click (opcional) no aplica aquí, solo teclas
        }

        // Si se pasó el tiempo (no presionó), es fallo
        if (t >= shrinkDuration + hitWindow) // damos un pequeño margen para que no sea brutal
        {
            RegisterFail(reason: "timeout");
        }
    }

    private void ApplyBandTuning()
    {
        if (band == Band.Easy)
        {
            shrinkDuration = easyShrinkDuration;
            hitWindow = easyHitWindowSeconds + extraWindowSeconds;
            maxErrors = easyMaxErrors;
        }
        else if (band == Band.Medium)
        {
            shrinkDuration = mediumShrinkDuration;
            hitWindow = mediumHitWindowSeconds + extraWindowSeconds;
            maxErrors = mediumMaxErrors;
        }
        else
        {
            shrinkDuration = hardShrinkDuration;
            hitWindow = hardHitWindowSeconds + extraWindowSeconds;
            maxErrors = hardMaxErrors;
        }
    }

    private void StartNextPrompt()
    {
        if (indexPrompt >= totalPrompts)
        {
            Finish(MiniGameResult.Success);
            return;
        }

        // escoge tecla
        currentKey = PickRandomKey();

        // UI
        if (keyText != null)
            keyText.text = KeyToPretty(currentKey);

        // reset tiempos
        t = 0f;
        lastT = 0f;
        inputLockTimer = inputLockAtStart;

        // reset visual
        ResetShrinkVisual();

        promptActive = true;

        if (debugLog)
            Debug.Log($"PROMPT {indexPrompt + 1}/{totalPrompts}: {currentKey}");
    }

    private void ResetShrinkVisual()
    {
        if (targetRedRT == null || shrinkWhiteRT == null) return;

        // el blanco arranca grande respecto al rojo, y se reduce hasta 1
        shrinkWhiteRT.localScale = Vector3.one * whiteStartScaleMultiplier;
        // rojo fijo (si quieres asegurar)
        targetRedRT.localScale = Vector3.one;
    }

    private void UpdateShrinkVisual(float time)
    {
        if (shrinkWhiteRT == null) return;

        float u = Mathf.Clamp01(time / Mathf.Max(0.01f, shrinkDuration));
        // escala desde start -> 1
        float s = Mathf.Lerp(whiteStartScaleMultiplier, 1f, u);
        shrinkWhiteRT.localScale = Vector3.one * s;
    }

    private void EvaluateHit(bool isCorrectKey)
    {
        // Evaluamos con lastT (lo que el jugador vio antes del avance del frame)
        float timeToTarget = Mathf.Abs(shrinkDuration - lastT);
        bool insideWindow = timeToTarget <= hitWindow;

        if (debugLog)
            Debug.Log($"PRESS keyCorrect={isCorrectKey} | lastT={lastT:0.000} | dt={timeToTarget:0.000} | inside={insideWindow}");

        if (!isCorrectKey)
        {
            RegisterFail(reason: "wrong_key");
            return;
        }

        if (insideWindow)
        {
            RegisterSuccess();
        }
        else
        {
            RegisterFail(reason: "bad_timing");
        }
    }

    private void RegisterSuccess()
    {
        promptActive = false;

        indexPrompt++;
        progress01 = Mathf.Clamp01(indexPrompt / (float)totalPrompts);
        onProgress?.Invoke(progress01);
        UpdateUI();

        // Feedback visual rápido
        if (targetRedRT != null)
            targetRedRT.DOPunchScale(Vector3.one * 0.06f, 0.12f, 8, 0.8f);

        delayTimer = nextPromptDelay;

        if (indexPrompt >= totalPrompts)
        {
            Finish(MiniGameResult.Success);
        }
    }

    private void RegisterFail(string reason)
    {
        promptActive = false;
        errors++;

        if (band == Band.Hard && hardPenaltyEnabled)
        {
            progress01 = Mathf.Clamp01(progress01 - hardPenalty);
            onProgress?.Invoke(progress01);
        }
        else
        {
            // En Easy/Medium puedes mantener progreso por hits logrados
            progress01 = Mathf.Clamp01(indexPrompt / (float)totalPrompts);
            onProgress?.Invoke(progress01);
        }

        UpdateUI();

        // Feedback visual
        if (shrinkWhiteRT != null)
            shrinkWhiteRT.DOPunchScale(Vector3.one * 0.10f, 0.12f, 8, 0.8f);

        if (debugLog)
            Debug.Log($"FAIL ({reason}) | errors={errors}/{maxErrors} | progress={progress01:0.00}");

        if (errors >= maxErrors)
        {
            Finish(MiniGameResult.Fail);
            return;
        }

        // Reintenta el mismo índice (no avanza la secuencia)
        delayTimer = nextPromptDelay;
        // Se lanzará StartNextPrompt() cuando termine el delay
    }

    private bool AnyOtherKeyPressedThisFrame(Key correct)
    {
        // Detecta mispress: si se presionó alguna tecla del pool que NO sea la correcta
        // (así evitas que presione cualquier tecla random y no pase nada)
        if (Keyboard.current == null) return false;

        for (int i = 0; i < keyPool.Length; i++)
        {
            var k = keyPool[i];
            if (k == correct) continue;
            if (Keyboard.current[k].wasPressedThisFrame) return true;
        }

        return false;
    }

    private Key PickRandomKey()
    {
        if (keyPool == null || keyPool.Length == 0) return Key.E;

        int idx = UnityEngine.Random.Range(0, keyPool.Length);
        return keyPool[idx];
    }

    private string KeyToPretty(Key k)
    {
        // Muestra bonito
        return k switch
        {
            Key.Space => "SPACE",
            _ => k.ToString().ToUpper()
        };
    }

    private void UpdateUI()
    {
        if (progressText != null)
            progressText.text = $"Secuencia: {indexPrompt}/{totalPrompts}";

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
