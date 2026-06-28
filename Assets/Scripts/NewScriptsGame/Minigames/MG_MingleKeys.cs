using System;
using DG.Tweening;
using UnityEngine;
using UnityEngine.InputSystem;

public class MG_MingleKeys : MonoBehaviour, IMiniGame, IMinigameInputReceiver, IMinigamePromptKeyReceiver
{
    [Header("Root")]
    [SerializeField] private RectTransform rootRect;
    [SerializeField] private CanvasGroup rootCanvas;

    [Header("UI")]
    [SerializeField] private RectTransform targetRedRT;
    [SerializeField] private RectTransform shrinkWhiteRT;
    [SerializeField] private TMPro.TMP_Text keyText;
    [SerializeField] private TMPro.TMP_Text hintText;
    [SerializeField] private TMPro.TMP_Text progressText;
    [SerializeField] private TMPro.TMP_Text errorsText;

    [Header("Keys Pool")]
    [SerializeField] private Key[] keyPool = { Key.Q, Key.E, Key.R, Key.F };

    [Header("General Timing")]
    [SerializeField] private float nextPromptDelay = 0.18f;
    [SerializeField] private float inputLockAtStart = 0.05f;

    [Header("Easy Tuning")]
    [SerializeField] private int easyCount = 2;
    [SerializeField] private float easyShrinkDuration = 1.35f;
    [SerializeField] private float easyHitWindowSeconds = 0.22f;
    [SerializeField] private int easyMaxErrors = 999;

    [Header("Medium Tuning")]
    [SerializeField] private int mediumCount = 3;
    [SerializeField] private float mediumShrinkDuration = 1.05f;
    [SerializeField] private float mediumHitWindowSeconds = 0.14f;
    [SerializeField] private int mediumMaxErrors = 4;

    [Header("Hard Tuning")]
    [SerializeField] private Vector2Int hardCountRange = new(4, 5);
    [SerializeField] private float hardShrinkDuration = 0.8f;
    [SerializeField] private float hardHitWindowSeconds = 0.1f;
    [SerializeField] private int hardMaxErrors = 4;

    [Header("Hard Progress Penalty")]
    [SerializeField] private bool hardPenaltyEnabled = true;
    [SerializeField] private float hardPenalty = 0.2f;

    [Header("Visual Scale")]
    [SerializeField] private float whiteStartScaleMultiplier = 2.6f;
    [SerializeField] private float extraWindowSeconds;

    [Header("Close")]
    [SerializeField] private float closeFade = 0.15f;

    [Header("Debug")]
    [SerializeField] private bool debugLog;

    private enum Band { Easy, Medium, Hard }

    private Action<float> onProgress;
    private Action<MiniGameResult> onFinished;
    private Band band;
    private bool running;
    private bool promptActive;
    private int totalPrompts;
    private int indexPrompt;
    private int errors;
    private int maxErrors;
    private float progress01;
    private float shrinkDuration;
    private float hitWindow;
    private float elapsed;
    private float visibleElapsed;
    private float inputLockTimer;
    private float delayTimer;
    private Key currentKey;

    public void Begin(
        MiniGameContext context,
        Action<float> onProgress01,
        Action<MiniGameResult> finished)
    {
        onProgress = onProgress01;
        onFinished = finished;
        band = GetBand(context.difficulty);
        ApplyBandTuning();

        running = true;
        promptActive = false;
        indexPrompt = 0;
        errors = 0;
        progress01 = 0f;
        totalPrompts = band == Band.Hard
            ? UnityEngine.Random.Range(hardCountRange.x, hardCountRange.y + 1)
            : band == Band.Medium ? mediumCount : easyCount;

        MinigameInputRouter.Current = this;

        if (rootCanvas != null)
        {
            rootCanvas.DOKill();
            rootCanvas.alpha = 0f;
            rootCanvas.blocksRaycasts = true;
            rootCanvas.interactable = true;
            rootCanvas.DOFade(1f, 0.12f);
        }

        if (hintText != null)
            hintText.text = "Presiona la tecla cuando coincidan";

        StartNextPrompt();
        UpdateUI();
        onProgress?.Invoke(0f);
    }

    private void Update()
    {
        if (!running)
            return;

        if (delayTimer > 0f)
        {
            delayTimer -= Time.deltaTime;
            if (delayTimer <= 0f)
                StartNextPrompt();
            return;
        }

        if (!promptActive)
            return;

        visibleElapsed = elapsed;
        elapsed += Time.deltaTime;
        inputLockTimer = Mathf.Max(0f, inputLockTimer - Time.deltaTime);
        UpdateShrinkVisual(elapsed);

        if (elapsed >= shrinkDuration + hitWindow)
            RegisterFail("timeout");
    }

    public void OnMinigameSubmit(InputAction.CallbackContext context)
    {
    }

    public void OnMinigameCancel(InputAction.CallbackContext context)
    {
        if (running && context.performed)
            Finish(MiniGameResult.Fail);
    }

    public void OnMinigamePromptKey(InputAction.CallbackContext context)
    {
        if (!running || !promptActive || inputLockTimer > 0f || !context.performed)
            return;

        string pressedControl = context.control != null ? context.control.name : "";
        bool correct = string.Equals(
            pressedControl,
            currentKey.ToString(),
            StringComparison.OrdinalIgnoreCase
        );
        EvaluateHit(correct);
    }

    public void ForceClose()
    {
        running = false;
        promptActive = false;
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

        currentKey = PickRandomKey();
        if (keyText != null)
            keyText.text = KeyToPretty(currentKey);

        elapsed = 0f;
        visibleElapsed = 0f;
        inputLockTimer = inputLockAtStart;
        promptActive = true;
        ResetShrinkVisual();

        if (debugLog)
            Debug.Log($"[MG_MingleKeys] Prompt {indexPrompt + 1}/{totalPrompts}: {currentKey}", this);
    }

    private void EvaluateHit(bool correctKey)
    {
        float timeToTarget = Mathf.Abs(shrinkDuration - visibleElapsed);
        bool insideWindow = timeToTarget <= hitWindow;

        if (correctKey && insideWindow)
            RegisterSuccess();
        else
            RegisterFail(correctKey ? "bad_timing" : "wrong_key");
    }

    private void RegisterSuccess()
    {
        promptActive = false;
        indexPrompt++;
        progress01 = Mathf.Clamp01(indexPrompt / (float)Mathf.Max(1, totalPrompts));
        onProgress?.Invoke(progress01);
        UpdateUI();

        if (targetRedRT != null)
            targetRedRT.DOPunchScale(Vector3.one * 0.06f, 0.12f, 8, 0.8f);

        if (indexPrompt >= totalPrompts)
            Finish(MiniGameResult.Success);
        else
            delayTimer = nextPromptDelay;
    }

    private void RegisterFail(string reason)
    {
        promptActive = false;
        errors++;

        if (band == Band.Hard && hardPenaltyEnabled)
            progress01 = Mathf.Clamp01(progress01 - hardPenalty);
        else
            progress01 = Mathf.Clamp01(indexPrompt / (float)Mathf.Max(1, totalPrompts));

        onProgress?.Invoke(progress01);
        UpdateUI();

        if (shrinkWhiteRT != null)
            shrinkWhiteRT.DOPunchScale(Vector3.one * 0.1f, 0.12f, 8, 0.8f);

        if (debugLog)
            Debug.Log($"[MG_MingleKeys] Fallo {reason}: {errors}/{maxErrors}", this);

        if (errors >= maxErrors)
            Finish(MiniGameResult.Fail);
        else
            delayTimer = nextPromptDelay;
    }

    private void ResetShrinkVisual()
    {
        if (shrinkWhiteRT != null)
            shrinkWhiteRT.localScale = Vector3.one * whiteStartScaleMultiplier;
        if (targetRedRT != null)
            targetRedRT.localScale = Vector3.one;
    }

    private void UpdateShrinkVisual(float time)
    {
        if (shrinkWhiteRT == null)
            return;

        float normalized = Mathf.Clamp01(time / Mathf.Max(0.01f, shrinkDuration));
        float scale = Mathf.Lerp(whiteStartScaleMultiplier, 1f, normalized);
        shrinkWhiteRT.localScale = Vector3.one * scale;
    }

    private Key PickRandomKey()
    {
        if (keyPool == null || keyPool.Length == 0)
            return Key.E;
        return keyPool[UnityEngine.Random.Range(0, keyPool.Length)];
    }

    private static string KeyToPretty(Key key)
    {
        return key == Key.Space ? "SPACE" : key.ToString().ToUpperInvariant();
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
        if (!running)
            return;

        running = false;
        onFinished?.Invoke(result);
        ForceClose();
    }

    private static Band GetBand(int difficulty)
    {
        if (difficulty <= 3) return Band.Easy;
        if (difficulty <= 7) return Band.Medium;
        return Band.Hard;
    }
}
