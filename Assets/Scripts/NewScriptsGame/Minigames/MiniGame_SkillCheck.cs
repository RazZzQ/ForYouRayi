using UnityEngine;
using UnityEngine.InputSystem;
using System;
using DG.Tweening;
using UnityEngine.UI;
using TMPro;

public class MiniGame_SkillCheck : MonoBehaviour, IMiniGame, IMinigameInputReceiver
{
    [Header("Hit Window")]
    [SerializeField] private float hitToleranceDeg = 2.0f;
    [SerializeField] private float successTolerancePixels = 5f;
    [Range(0f, 0.05f)]
    [SerializeField] private float successToleranceNormalized = 0.008f;

    [Header("Spawn Delay")]
    [SerializeField] private float spawnDelay = 0.12f; // 0.08–0.18 se siente bien

    [Header("Min Separation Between Spawns (deg)")]
    [SerializeField] private float minSepEasy = 70f;
    [SerializeField] private float minSepMedium = 90f;
    [SerializeField] private float minSepHard = 120f;

    [Header("Avoid Needle (deg)")]
    [SerializeField] private float avoidNeedleEasy = 45f;
    [SerializeField] private float avoidNeedleMedium = 55f;
    [SerializeField] private float avoidNeedleHard = 70f;

    [SerializeField] private int maxSpawnTries = 80;

    [Header("Skill Check Fairness")]
    [Range(0f, 0.5f)]
    [SerializeField] private float minZoneSpacingNormalized = 0.18f;
    [SerializeField] private float minReactionTime = 0.5f;
    [SerializeField] private float minTimeBetweenChecks = 0.28f;
    [SerializeField] private float graceWindowAfterSuccess = 0.18f;
    [SerializeField] private bool preventImpossiblePatterns = true;
    [SerializeField] private bool failDoesNotResetAllProgressIfUnfair = true;

    [Header("Refs")]
    [SerializeField] private RectTransform rootRect;
    [SerializeField] private CanvasGroup rootCanvas;

    [Tooltip("Arrastra aquí RingBackground (RectTransform) para tomar el centro real del círculo.")]
    [SerializeField] private RectTransform ringCenterRT;

    [SerializeField] private RectTransform needlePivot;

    [Header("Needle Tip (opcional, ya no se usa para lógica)")]
    [SerializeField] private RectTransform needleTip;

    [Header("Visual Zones (Radial Filled)")]
    [SerializeField] private RectTransform successZoneRT;
    [SerializeField] private Image successZoneImg;
    [SerializeField] private RectTransform perfectZoneRT;
    [SerializeField] private Image perfectZoneImg;

    [Header("Random Placement")]
    [SerializeField] private bool randomizeZoneRotation = true;
    [SerializeField] private float perfectOffsetRange = 6f;

    [Header("Needle Speed")]
    [SerializeField] private float baseSpeedDeg = 160f;
    [SerializeField] private float maxSpeedDeg = 360f;

    [Header("Progress (NUEVAS REGLAS)")]
    [Tooltip("Gana progreso SOLO si acierta en Perfect.")]
    [SerializeField] private float gainPerfect = 0.55f;

    [Tooltip("Pierde progreso si presiona en cualquier lugar incorrecto.")]
    [SerializeField] private float penaltyWrongPress = 0.20f;

    [Tooltip("Success ahora BAJA progreso si presionas dentro.")]
    [SerializeField] private float penaltyPressOnSuccess = 0.18f;
    [SerializeField] private bool successZoneCountsAsHit = true;
    [SerializeField] private float gainSuccess = 0.28f;

    [Tooltip("Si la aguja se pasa de Perfect sin presionar, pierde progreso.")]
    [SerializeField] private float penaltyPassPerfect = 0.20f;

    [Header("Hard Tuning")]
    [Tooltip("Multiplicador de penalidades en Hard (fallo/pasarse).")]
    [SerializeField] private float hardPenaltyMultiplier = 1.35f;

    [Tooltip("Radio aleatorio para mover el skillcheck en Hard.")]
    [SerializeField] private float hardRandomScreenRadius = 260f;
    
    [Header("Needle Direction")]
    [Tooltip("En Easy también puede empezar random si lo dejas ON.")]
    [SerializeField] private bool randomStartDirection = true;

    [Header("Close")]
    [SerializeField] private float closeFade = 0.15f;

    [Header("Debug")]
    [SerializeField] private bool debugLogPress = false;
    [SerializeField] private bool debugVisualBounds = false;

    [Header("Debug Marker (UI)")]
    [SerializeField] private RectTransform debugMarker;
    [SerializeField] private float markerRadius = 120f;
    [SerializeField] private bool showDebugMarker = true;

    [Header("Feedback Visual")]
    [SerializeField] private Image feedbackFlash;     // Image alpha 0
    [SerializeField] private CanvasGroup feedbackTextGroup; // alpha 0
    [SerializeField] private TMPro.TMP_Text feedbackText;   // opcional
    [SerializeField] private float flashIn = 0.05f;
    [SerializeField] private float flashOut = 0.12f;
    [SerializeField] private float flashAlpha = 0.28f;

    [SerializeField] private RectTransform feedbackPunchTarget; // rootRect o ringCenterRT
    [SerializeField] private float punchScale = 0.08f;
    [SerializeField] private float punchTime = 0.12f;

    [SerializeField] private float shakeTime = 0.18f;
    [SerializeField] private float shakeStrength = 12f;

    [Header("Feedback Audio / Progress")]
    [SerializeField] private AudioSource feedbackAudioSource;
    [SerializeField] private AudioClip successClip;
    [SerializeField] private AudioClip failClip;
    [SerializeField] private TMP_Text progressText;
    [SerializeField] private TMP_Text stepText;

    private MiniGameContext ctx;
    private Action<float> onProgress;
    private Action<MiniGameResult> onFinished;

    private bool running;
    private float progress01;

    private float speed;
    private int direction = 1;

    private enum Band { Easy, Medium, Hard }
    private Band band;

    private enum TargetType { Perfect, Success }
    private TargetType currentTarget;

    // Target como arco centrado (UI degrees: 0 arriba, CW+)
    private float targetCenter;
    private float targetSpan;

    // Para detectar “pasarse” (entró y salió sin presionar)
    private bool wasInsideThisTarget;
    
    private bool hasLastTarget;
    private float lastTargetCenter;
    private float lastTargetSpan;
    private float spawnTimer;
    private bool spawnQueued;
    private bool submitQueued;
    private int lastEvaluatedFrame = -1;
    private bool currentPatternSafe = true;

    public void Begin(MiniGameContext ctx, Action<float> onProgress01, Action<MiniGameResult> onFinished)
    {
        this.ctx = ctx;
        this.onProgress = onProgress01;
        this.onFinished = onFinished;

        band = GetBand(ctx.difficulty);

        progress01 = 0f;
        running = true;
        submitQueued = false;
        lastEvaluatedFrame = -1;
        MinigameInputRouter.Current = this;
        if (needlePivot != null)
            needlePivot.localEulerAngles = Vector3.zero;

        // Dirección inicial random (+Z o -Z)
        if (randomStartDirection)
            direction = (UnityEngine.Random.value < 0.5f) ? -1 : 1;
        else
            direction = 1;

        ApplyDifficultySpeed(ctx.difficulty);

        // Posición inicial del minijuego
        if (band == Band.Hard) RandomizeRootScreenPosition();
        else ResetRootPositionToCenter();

        // Spawnear primer target
        SpawnNextTarget();

        if (rootCanvas != null)
        {
            rootCanvas.DOKill();
            rootCanvas.alpha = 0f;
            rootCanvas.blocksRaycasts = true;
            rootCanvas.interactable = true;
            rootCanvas.DOFade(1f, 0.12f);
        }

        onProgress?.Invoke(progress01);
        UpdateProgressLabels();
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
    public void OnMinigameSubmit(InputAction.CallbackContext ctx)
    {
        if (!running) return;
        if (!ctx.performed) return;
        if (spawnQueued) return;
        submitQueued = true;
    }

    public void OnMinigameCancel(InputAction.CallbackContext ctx)
    {
        if (running && ctx.performed)
            Finish(MiniGameResult.Fail);
    }


    private void Update()
    {
        if (!running) return;
        if (needlePivot == null) return;

        // ✅ La aguja siempre rota (incluso durante el delay)
        RotateNeedle();

        // Si hay spawn en cola, solo contamos el tiempo y no aceptamos inputs/pasarse
        if (spawnQueued)
        {
            spawnTimer -= Time.deltaTime;
            if (spawnTimer <= 0f)
            {
                spawnQueued = false;
                SpawnNextTarget(); // aquí se vuelven a encender las zonas
            }
            return;
        }

        // Pasarse sin presionar
        if (!submitQueued)
            CheckPassWithoutPress();
    }

    private void LateUpdate()
    {
        if (!running || spawnQueued || !submitQueued)
            return;

        submitQueued = false;
        if (lastEvaluatedFrame == Time.frameCount)
            return;

        lastEvaluatedFrame = Time.frameCount;
        EvaluatePress();
    }

    private void RotateNeedle()
    {
        float delta = speed * Time.deltaTime;
        float signedDelta = delta * direction;

        float z = needlePivot.localEulerAngles.z;
        z = NormalizeAngle(z + signedDelta);
        needlePivot.localEulerAngles = new Vector3(0f, 0f, z);
    }

    // ✅ Ángulo real de la aguja (lo que el jugador ve)
    // UI: 0 arriba, CW+
    private float GetNeedleAngleUI()
    {
        if (needlePivot == null) return 0f;

        Transform visualTip = needleTip != null ? needleTip : needlePivot;
        Vector3 worldPoint = needleTip != null
            ? visualTip.position
            : needlePivot.TransformPoint(Vector3.up * Mathf.Max(1f, needlePivot.rect.height * 0.5f));
        return GetScreenAngleFromRingCenter(worldPoint);
    }

    private bool IsNeedleInCenteredArc(float centerDeg, float spanDeg)
    {
        float a = GetNeedleAngleUI();
        float half = Mathf.Clamp(spanDeg * 0.5f, 0f, 180f);
        float d = Mathf.Abs(Mathf.DeltaAngle(a, centerDeg));
        return d <= (half + GetTotalToleranceDeg());
    }

    private void CheckPassWithoutPress()
    {
        bool inside = IsNeedleInCenteredArc(targetCenter, targetSpan);

        // Si alguna vez entró…
        if (inside) wasInsideThisTarget = true;

        // y ahora salió después de haber entrado => se “pasó”
        if (!inside && wasInsideThisTarget)
        {
            wasInsideThisTarget = false;

            // Si se pasó de PERFECT => pierde progreso
            if (currentTarget == TargetType.Perfect)
            {
                Flash(new Color(0.85f, 0.35f, 1f), "TOO LATE");
                Shake();
                float p = penaltyPassPerfect;
                if (band == Band.Hard) p *= hardPenaltyMultiplier;

                progress01 = Mathf.Clamp01(progress01 - p);
                onProgress?.Invoke(progress01);
                UpdateProgressLabels();
                PlayFeedbackClip(failClip);

                if (debugLogPress)
                    Debug.Log($"PASS_PERFECT (no press) -> -{p:0.00} | progress={progress01:0.00}");
            }
            else
            {
                Flash(new Color(0.35f, 0.6f, 1f), "BRUH");
            }

            // Siempre que “pase” (perfect o success), cambia target y dirección
            FlipDirection();
            AfterAttemptRelocateIfHard();
            QueueNextTarget();
        }
    }

    private void EvaluatePress()
    {
        bool inside = IsNeedleInCenteredArc(targetCenter, targetSpan);

        float deltaProgress = 0f;

        if (inside)
        {
            if (currentTarget == TargetType.Perfect)
            {
                Flash(new Color(0.2f, 1f, 0.6f), "PERFECT!");
                Punch();
                deltaProgress = +gainPerfect;
                PlayFeedbackClip(successClip);
            }
            else
            {
                Flash(new Color(1f, 0.75f, 0.2f), successZoneCountsAsHit ? "GOOD!" : "GOOD (PENALTY)");
                Punch();
                if (successZoneCountsAsHit)
                {
                    deltaProgress = gainSuccess;
                    PlayFeedbackClip(successClip);
                }
                else
                {
                    deltaProgress = -penaltyPressOnSuccess;
                    if (band == Band.Hard) deltaProgress *= hardPenaltyMultiplier;
                }
            }
        }
        else
        {
            Flash(new Color(1f, 0.2f, 0.2f), "MISS");
            Shake();
            // Presionó mal
            deltaProgress = -penaltyWrongPress;
            if (band == Band.Hard) deltaProgress *= hardPenaltyMultiplier;
            if (!currentPatternSafe && failDoesNotResetAllProgressIfUnfair)
                deltaProgress = 0f;
            PlayFeedbackClip(failClip);
        }

        progress01 = Mathf.Clamp01(progress01 + deltaProgress);
        onProgress?.Invoke(progress01);
        UpdateProgressLabels();

        if (debugLogPress)
        {
            float needleA = GetNeedleAngleUI();
            Debug.Log(
                $"PRESS | NEEDLE={needleA:0.0} | TARGET={currentTarget} center={targetCenter:0.0} span={targetSpan:0.0} | " +
                $"inside={inside} | tolerance={GetTotalToleranceDeg():0.00} | safe={currentPatternSafe} | " +
                $"dProg={deltaProgress:0.00} | prog={progress01:0.00}"
            );
        }

        if (progress01 >= 1f)
        {
            Finish(MiniGameResult.Success);
            return;
        }

        // Después de cualquier press (acierto o fallo): invierte dirección, cambia target, hard se mueve
        FlipDirection();
        AfterAttemptRelocateIfHard();
        QueueNextTarget(inside && deltaProgress > 0f ? graceWindowAfterSuccess : 0f);
    }

    private void FlipDirection()
    {
        direction *= -1;
    }

    private void AfterAttemptRelocateIfHard()
    {
        if (band == Band.Hard)
            RandomizeRootScreenPosition();
    }

    private void SpawnNextTarget()
    {
        // Decide qué tipo aparece según dificultad
        if (band == Band.Easy)
        {
            currentTarget = TargetType.Perfect;
        }
        else
        {
            // Medium/Hard: 50/50
            currentTarget = (UnityEngine.Random.value < 0.5f) ? TargetType.Perfect : TargetType.Success;
        }

        float newSpan = GetSpanForType(currentTarget);
        float center = randomizeZoneRotation ? PickFarCenter(newSpan) : GetNeedleAngleUI() + 180f + perfectOffsetRange;
        // Ajusta visuales: solo se ve el target actual
        if (currentTarget == TargetType.Perfect)
        {
            SetZoneVisible(perfectZoneRT, perfectZoneImg, true);
            SetZoneVisible(successZoneRT, successZoneImg, false);

            SetZoneVisualCenter(perfectZoneRT, perfectZoneImg, center);

            targetCenter = GetVisualZoneCenter(perfectZoneRT, perfectZoneImg);
            targetSpan = (perfectZoneImg != null) ? Mathf.Clamp01(perfectZoneImg.fillAmount) * 360f : 0f;
        }
        else
        {
            SetZoneVisible(successZoneRT, successZoneImg, true);
            SetZoneVisible(perfectZoneRT, perfectZoneImg, false);

            SetZoneVisualCenter(successZoneRT, successZoneImg, center);

            targetCenter = GetVisualZoneCenter(successZoneRT, successZoneImg);
            targetSpan = (successZoneImg != null) ? Mathf.Clamp01(successZoneImg.fillAmount) * 360f : 0f;
        }

        // Reset detector de “pasarse”
        wasInsideThisTarget = false;

        hasLastTarget = true;
        lastTargetCenter = targetCenter;
        lastTargetSpan = targetSpan;
        // Marker debug en el centro del target
        UpdateDebugMarker();

        if (debugVisualBounds || debugLogPress)
        {
            float half = targetSpan * 0.5f + GetTotalToleranceDeg();
            Debug.Log(
                $"[SkillCheck Bounds] center={targetCenter:0.00}, min={NormalizeAngle(targetCenter - half):0.00}, " +
                $"max={NormalizeAngle(targetCenter + half):0.00}, needle={GetNeedleAngleUI():0.00}, safe={currentPatternSafe}",
                this
            );
        }
    }

    private void SetZoneVisible(RectTransform rt, Image img, bool visible)
    {
        if (rt != null) rt.gameObject.SetActive(visible);
        if (img != null) img.enabled = visible;
    }

    private void UpdateDebugMarker()
    {
        if (!showDebugMarker) return;
        if (debugMarker == null) return;
        if (ringCenterRT == null) return;

        PlaceMarkerAtUIAngle(debugMarker, targetCenter, markerRadius);
    }

    // ✅ UI-correcto: marker como hijo y anchoredPosition
    private void PlaceMarkerAtUIAngle(RectTransform marker, float uiAngleDeg, float radius)
    {
        if (marker.parent != ringCenterRT)
            marker.SetParent(ringCenterRT, worldPositionStays: false);

        float rad = uiAngleDeg * Mathf.Deg2Rad;
        Vector2 localPos = new Vector2(Mathf.Sin(rad), Mathf.Cos(rad)) * radius;

        marker.anchoredPosition = localPos;
        marker.localRotation = Quaternion.identity;
        marker.localScale = Vector3.one;
    }

    private void Finish(MiniGameResult result)
    {
        running = false;
        onFinished?.Invoke(result);
        ForceClose();
    }

    private void ResetRootPositionToCenter()
    {
        if (rootRect == null) return;
        rootRect.anchoredPosition = Vector2.zero;
    }

    private void RandomizeRootScreenPosition()
    {
        if (rootRect == null) return;
        Vector2 r = UnityEngine.Random.insideUnitCircle * hardRandomScreenRadius;
        rootRect.anchoredPosition = r;
    }

    private void ApplyDifficultySpeed(int difficulty10)
    {
        difficulty10 = Mathf.Clamp(difficulty10, 1, 10);
        float t = difficulty10 / 10f;
        speed = Mathf.Lerp(baseSpeedDeg, maxSpeedDeg, t);
    }

    private static Band GetBand(int difficulty10)
    {
        if (difficulty10 <= 3) return Band.Easy;
        if (difficulty10 <= 7) return Band.Medium;
        return Band.Hard;
    }

    private static float NormalizeAngle(float a)
    {
        a %= 360f;
        if (a < 0f) a += 360f;
        return a;
    }
    private float GetSpanForType(TargetType type)
    {
        if (type == TargetType.Perfect)
            return (perfectZoneImg != null) ? Mathf.Clamp01(perfectZoneImg.fillAmount) * 360f : 0f;

        return (successZoneImg != null) ? Mathf.Clamp01(successZoneImg.fillAmount) * 360f : 0f;
    }

    private void QueueNextTarget(float extraDelay = 0f)
    {
        // Oculta durante el delay (está bien)
        SetZoneVisible(successZoneRT, successZoneImg, false);
        SetZoneVisible(perfectZoneRT, perfectZoneImg, false);

        spawnQueued = true;
        spawnTimer = Mathf.Max(spawnDelay, minTimeBetweenChecks) + Mathf.Max(0f, extraDelay);
    }
    private float GetMinSep()
    {
        float bandSpacing = band == Band.Hard ? minSepHard : (band == Band.Medium ? minSepMedium : minSepEasy);
        return Mathf.Max(bandSpacing, minZoneSpacingNormalized * 360f);
    }

    private float GetAvoidNeedle()
    {
        return band == Band.Hard ? avoidNeedleHard : (band == Band.Medium ? avoidNeedleMedium : avoidNeedleEasy);
    }

    // Elige un center garantizando que esté lejos del anterior y lejos de la aguja.
    private float PickFarCenter(float newSpan)
    {
        float minSep = GetMinSep();
        float avoidNeedle = GetAvoidNeedle();
        if (preventImpossiblePatterns)
            avoidNeedle = Mathf.Max(avoidNeedle, speed * minReactionTime);

        float needleNow = GetNeedleAngleUI();
        currentPatternSafe = true;

        // Si no hay last target todavía, igual evitamos aguja
        if (!hasLastTarget)
        {
            for (int i = 0; i < maxSpawnTries; i++)
            {
                float c0 = UnityEngine.Random.Range(0f, 360f);
                float dNeedle0 = Mathf.Abs(Mathf.DeltaAngle(c0, needleNow));
                float travel0 = TravelDistanceInCurrentDirection(needleNow, c0);
                if (dNeedle0 >= (avoidNeedle + newSpan * 0.5f) &&
                    (!preventImpossiblePatterns || travel0 >= avoidNeedle + newSpan * 0.5f))
                    return c0;
            }
            currentPatternSafe = false;
            return NormalizeAngle(needleNow + direction * 180f);
        }

        // FORZAMOS "lejos del anterior": delta >= minSep
        for (int i = 0; i < maxSpawnTries; i++)
        {
            float delta = UnityEngine.Random.Range(minSep, 360f - minSep);
            float sign = (UnityEngine.Random.value < 0.5f) ? -1f : 1f;

            float c = NormalizeAngle(lastTargetCenter + sign * delta);

            // Evitar aguja también
            float dNeedle = Mathf.Abs(Mathf.DeltaAngle(c, needleNow));
            if (dNeedle < (avoidNeedle + newSpan * 0.5f))
                continue;
            if (preventImpossiblePatterns &&
                TravelDistanceInCurrentDirection(needleNow, c) < avoidNeedle + newSpan * 0.5f)
                continue;

            return c;
        }

        // fallback
        float fallback = NormalizeAngle(needleNow + direction * 180f);
        currentPatternSafe = TravelDistanceInCurrentDirection(needleNow, fallback) >=
                             avoidNeedle + newSpan * 0.5f;
        return fallback;
    }

    private float GetTotalToleranceDeg()
    {
        float pixelToleranceDeg = 0f;
        if (successTolerancePixels > 0f && ringCenterRT != null)
        {
            Camera canvasCamera = GetCanvasCamera();
            Vector2 center = RectTransformUtility.WorldToScreenPoint(
                canvasCamera,
                ringCenterRT.TransformPoint(ringCenterRT.rect.center)
            );

            Transform visualTip = needleTip != null ? needleTip : needlePivot;
            if (visualTip != null)
            {
                Vector3 tipWorld = needleTip != null
                    ? visualTip.position
                    : needlePivot.TransformPoint(Vector3.up * Mathf.Max(1f, needlePivot.rect.height * 0.5f));
                Vector2 tip = RectTransformUtility.WorldToScreenPoint(canvasCamera, tipWorld);
                float radiusPixels = Vector2.Distance(center, tip);
                if (radiusPixels > 0.01f)
                    pixelToleranceDeg = successTolerancePixels / (2f * Mathf.PI * radiusPixels) * 360f;
            }
        }

        return Mathf.Max(0f, hitToleranceDeg) +
               Mathf.Max(0f, successToleranceNormalized) * 360f +
               pixelToleranceDeg;
    }

    private float GetScreenAngleFromRingCenter(Vector3 worldPoint)
    {
        if (ringCenterRT == null)
            return needlePivot != null ? NormalizeAngle(needlePivot.localEulerAngles.z) : 0f;

        Camera canvasCamera = GetCanvasCamera();
        Vector2 center = RectTransformUtility.WorldToScreenPoint(
            canvasCamera,
            ringCenterRT.TransformPoint(ringCenterRT.rect.center)
        );
        Vector2 point = RectTransformUtility.WorldToScreenPoint(canvasCamera, worldPoint);
        Vector2 directionToPoint = point - center;
        if (directionToPoint.sqrMagnitude <= 0.001f)
            return 0f;

        return NormalizeAngle(Mathf.Atan2(directionToPoint.x, directionToPoint.y) * Mathf.Rad2Deg);
    }

    private Camera GetCanvasCamera()
    {
        Canvas canvas = rootRect != null ? rootRect.GetComponentInParent<Canvas>() : null;
        if (canvas == null || canvas.renderMode == RenderMode.ScreenSpaceOverlay)
            return null;

        return canvas.worldCamera;
    }

    private void SetZoneVisualCenter(RectTransform zone, Image image, float desiredCenter)
    {
        if (zone == null)
            return;

        float currentCenter = GetVisualZoneCenter(zone, image);
        float clockwiseDelta = Mathf.DeltaAngle(currentCenter, NormalizeAngle(desiredCenter));
        float currentZ = zone.localEulerAngles.z;
        zone.localEulerAngles = new Vector3(0f, 0f, currentZ - clockwiseDelta);
    }

    private float GetVisualZoneCenter(RectTransform zone, Image image)
    {
        if (zone == null)
            return 0f;

        float span = image != null ? Mathf.Clamp01(image.fillAmount) * 360f : 0f;
        float originAngle = 0f;
        if (image != null && image.fillMethod == Image.FillMethod.Radial360)
        {
            originAngle = image.fillOrigin switch
            {
                0 => 180f,
                1 => 90f,
                2 => 0f,
                3 => 270f,
                _ => 0f
            };
        }

        float localCenterAngle = originAngle +
                                 ((image == null || image.fillClockwise) ? span * 0.5f : -span * 0.5f);
        float radians = localCenterAngle * Mathf.Deg2Rad;
        float radius = Mathf.Max(1f, Mathf.Min(zone.rect.width, zone.rect.height) * 0.35f);
        Vector3 localPoint = new Vector3(Mathf.Sin(radians), Mathf.Cos(radians), 0f) * radius;
        return GetScreenAngleFromRingCenter(zone.TransformPoint(localPoint));
    }

    private float TravelDistanceInCurrentDirection(float from, float to)
    {
        int visualDirection = -direction;
        return visualDirection > 0
            ? NormalizeAngle(to - from)
            : NormalizeAngle(from - to);
    }

    private void UpdateProgressLabels()
    {
        if (progressText != null)
            progressText.text = $"{Mathf.RoundToInt(progress01 * 100f)}%";

        if (stepText != null)
        {
            int count = ctx != null ? Mathf.Max(1, ctx.stepCount) : 1;
            int index = ctx != null ? Mathf.Clamp(ctx.stepIndex + 1, 1, count) : 1;
            stepText.text = count > 1 ? $"Paso {index}/{count}" : "";
        }
    }

    private void PlayFeedbackClip(AudioClip clip)
    {
        if (feedbackAudioSource != null && clip != null)
            feedbackAudioSource.PlayOneShot(clip);
    }

    private void Flash(Color c, string msg = null)
    {
        // Flash overlay
        if (feedbackFlash != null)
        {
            feedbackFlash.DOKill();
            feedbackFlash.color = new Color(c.r, c.g, c.b, 0f);
            feedbackFlash.DOFade(flashAlpha, flashIn)
                .OnComplete(() => feedbackFlash.DOFade(0f, flashOut));
        }

        // Text
        if (feedbackText != null && feedbackTextGroup != null && !string.IsNullOrEmpty(msg))
        {
            feedbackTextGroup.DOKill();
            feedbackText.text = msg;
            feedbackTextGroup.alpha = 0f;
            feedbackTextGroup.DOFade(1f, 0.06f)
                .OnComplete(() => feedbackTextGroup.DOFade(0f, 0.18f));
        }
    }

    private void Punch()
    {
        if (feedbackPunchTarget == null) return;
        feedbackPunchTarget.DOKill();
        feedbackPunchTarget.localScale = Vector3.one;
        feedbackPunchTarget.DOPunchScale(Vector3.one * punchScale, punchTime, vibrato: 10, elasticity: 0.6f);
    }

    private void Shake()
    {
        if (feedbackPunchTarget == null) return;
        feedbackPunchTarget.DOKill();
        feedbackPunchTarget.DOShakeAnchorPos(shakeTime, shakeStrength, vibrato: 14, randomness: 90f, snapping: false, fadeOut: true);
    }
}
