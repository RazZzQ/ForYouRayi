using System.Collections;
using DG.Tweening;
using UnityEngine;

public class PortalFirstContactCinematic : CinematicSequence
{
    protected override string DefaultCinematicId => "portal_first_contact";

    [Header("Refs")]
    [SerializeField] private IntroController introController;
    [SerializeField] private DialogueSystem dialogueSystem;
    [SerializeField] private SpiritGuideNPC spiritGuide;
    [SerializeField] private Transform spiritAnchor;
    [SerializeField] private GameObject spiritRoot;
    [SerializeField] private NewPlayerController playerController;
    [SerializeField] private Transform playerTransform;
    [SerializeField] private CharacterController characterController;
    [SerializeField] private Transform cameraPivot;
    [SerializeField] private World1FlowController world1Flow;

    [Header("Look Targets")]
    [SerializeField] private Transform portalLookTarget;
    [SerializeField] private Transform spiritLookTarget;

    [Header("Dialogue")]
    [SerializeField] private DialogueAsset spiritDialogue;

    [Header("Audio")]
    [SerializeField] private AudioSource audioSource;
    [SerializeField] private AudioClip portalArrivalClip;
    [SerializeField] private AudioClip spiritAppearClip;

    [Header("Timing")]
    [SerializeField] private float beforePortalHold = 0.25f;
    [SerializeField] private float portalFallHold = 2.7f;
    [SerializeField] private float beforeSpiritVoiceHold = 0.6f;
    [SerializeField] private float turnToSpiritDuration = 0.45f;
    [SerializeField] private float afterDialogueHold = 0.35f;

    [Header("Portal Anticipation")]
    [SerializeField] private float portalAnticipationHold = 0.35f;
    [SerializeField] private float portalWarningLookDuration = 0.65f;
    [SerializeField] private Vector3 portalWarningCameraOffset = new(-0.65f, 0.45f, 0.15f);
    [SerializeField] private float portalWarningCameraDuration = 0.65f;
    [SerializeField] private bool lookAtPortalBeforeIntro = true;
    [SerializeField] private AudioClip warningAudioClip;

    [Header("Portal Look")]
    [SerializeField] private float initialRecenterDuration = 0.5f;
    [SerializeField] private float portalLookVerticalOffset = 1f;
    [SerializeField] private float spiritLookVerticalOffset = 0f;
    [SerializeField] private float portalTrackingSharpness = 7f;
    [SerializeField] private float portalPartialLookAmount = 0.42f;
    [SerializeField] private float portalPartialLookDuration = 0.35f;
    [SerializeField] private float portalLookPause = 0.12f;
    [SerializeField] private float portalFullLookDuration = 0.55f;
    [SerializeField] private float portalFollowLookDuration = 0.35f;

    [Header("Portal Impact Reaction")]
    [SerializeField] private float impactStepBackDistance = 0.22f;
    [SerializeField] private float impactStepBackDuration = 0.32f;
    [SerializeField] private Vector3 impactLeanEuler = new(-2.5f, 0f, 0.7f);
    [SerializeField] private float impactLeanDuration = 0.45f;
    [SerializeField] private float impactSettleDuration = 0.35f;
    [SerializeField] private float afterImpactHold = 0.35f;
    [SerializeField] private Vector3 portalArrivalPunch = new(-2f, 1.6f, 0f);
    [SerializeField] private float portalArrivalPunchDuration = 0.55f;

    [Header("Portal Observation")]
    [SerializeField] private float portalImpactHold = 0.65f;
    [SerializeField] private float portalObservationHold = 1.2f;
    [SerializeField] private Vector3 portalSettleCameraOffset = new(0.35f, -0.25f, 0f);
    [SerializeField] private float portalSettleCameraDuration = 0.75f;

    [Header("Spirit Reveal")]
    [SerializeField] private ParticleSystem spiritParticleEmitter;
    [SerializeField] private bool restartSpiritParticlesOnReveal = true;
    [SerializeField] private bool showSpiritParticlesDuringLightLeadIn = true;
    [SerializeField] private float spiritLightLeadIn = 0.35f;
    [SerializeField] private float spiritRevealDuration = 1f;
    [SerializeField] private float spiritRevealStartScale = 0.88f;
    [SerializeField] private Vector3 spiritRevealRise = new(0f, 0.22f, 0f);
    [SerializeField] private float beforePlayerTurnsToSpirit = 0.25f;
    [SerializeField] private float spiritRecognitionHold = 0.35f;
    [SerializeField] private float postSpiritRevealHold = 0.25f;
    [SerializeField] private bool hideSpiritRenderersDuringLightLeadIn = true;

    [Header("Spirit Recognition")]
    [SerializeField] private Vector3 spiritVoiceCameraOffset = new(0.25f, 0.35f, 0f);
    [SerializeField] private float spiritVoiceCameraDuration = 0.45f;
    [SerializeField] private float spiritPartialLookAmount = 0.38f;
    [SerializeField] private float spiritPartialLookDuration = 0.35f;
    [SerializeField] private float spiritLookPause = 0.12f;
    [SerializeField] private float beforeSpiritDialogueHold = 0.22f;

    [Header("Soft Motion")]
    [SerializeField] private int softPunchVibrato = 5;
    [SerializeField] private float softPunchElasticity = 0.25f;

    [Header("Flow")]
    [SerializeField] private bool startPortalIntro = true;
    [SerializeField] private bool hideSpiritUntilReveal = true;
    [SerializeField] private bool restorePlayerControl = true;

    private bool dialogueDone;
    private bool subscribedToDialogueEnd;

    private void Awake()
    {
        HideSpiritIfNeeded();
    }

    private void Start()
    {
        HideSpiritIfNeeded();
    }

    private void OnDisable()
    {
        UnsubscribeDialogueEnd();
    }

    protected override IEnumerator Run(GameObject context)
    {
        ResolveRefs(context);

        SetPlayerControl(false);

        if (hideSpiritUntilReveal && spiritRoot != null)
            spiritRoot.SetActive(false);

        yield return FrameTarget(GetPortalLookTarget(), initialRecenterDuration, portalLookVerticalOffset);
        yield return Hold(beforePortalHold);
        yield return PortalAnticipationMoment();

        if (startPortalIntro && introController != null)
            introController.StartIntro();

        PlayOneShot(portalArrivalClip);
        yield return LookAtWithAnticipation(GetPortalLookTarget(), portalPartialLookAmount, portalPartialLookDuration, portalLookPause, portalFullLookDuration);
        yield return PortalImpactReaction();
        yield return SoftLookAt(GetPortalLookTarget(), portalFollowLookDuration);
        yield return PortalObservationMoment();
        yield return Hold(beforeSpiritVoiceHold);

        PlayOneShot(spiritAppearClip);
        yield return RevealSpirit();
        if (world1Flow == null)
            world1Flow = FindFirstObjectByType<World1FlowController>();
        world1Flow?.NotifySpiritAvailable();
        yield return SpiritRecognitionMoment();
        yield return Hold(beforeSpiritDialogueHold);
        yield return PlayDialogue(spiritDialogue, spiritAnchor);

        if (spiritGuide != null)
            spiritGuide.GiveCollectQuestFromCinematic();
        world1Flow?.NotifyCollectQuestStarted();

        yield return Hold(afterDialogueHold);

        if (restorePlayerControl)
            SetPlayerControl(true);
    }

    private void ResolveRefs(GameObject context)
    {
        if (introController == null)
            introController = context != null ? context.GetComponent<IntroController>() : FindFirstObjectByType<IntroController>();

        if (dialogueSystem == null)
            dialogueSystem = FindFirstObjectByType<DialogueSystem>();

        if (playerTransform == null)
        {
            var player = GameObject.FindWithTag("Player");
            if (player != null)
                playerTransform = player.transform;
        }

        if (playerTransform != null)
        {
            if (playerController == null)
                playerController = playerTransform.GetComponent<NewPlayerController>();

            if (characterController == null)
                characterController = playerTransform.GetComponent<CharacterController>();
        }

        if (spiritGuide == null && spiritRoot != null)
            spiritGuide = spiritRoot.GetComponentInChildren<SpiritGuideNPC>(true);

        if (spiritParticleEmitter == null && spiritRoot != null)
            spiritParticleEmitter = spiritRoot.GetComponentInChildren<ParticleSystem>(true);
    }

    private Transform GetPortalLookTarget()
    {
        return introController != null && introController.spawnedPortal != null
            ? introController.spawnedPortal.transform
            : portalLookTarget;
    }

    private Transform GetSpiritLookTarget()
    {
        if (spiritLookTarget != null)
            return spiritLookTarget;

        if (spiritAnchor != null)
            return spiritAnchor;

        return spiritRoot != null ? spiritRoot.transform : null;
    }

    private IEnumerator PortalAnticipationMoment()
    {
        yield return Hold(portalAnticipationHold);
        PlayOneShot(warningAudioClip);
        yield return CameraSwayOnce(portalWarningCameraOffset, portalWarningCameraDuration);

        if (lookAtPortalBeforeIntro)
            yield return PartialLookAt(
                GetPortalLookTarget(),
                portalPartialLookAmount,
                portalWarningLookDuration,
                portalLookVerticalOffset
            );
    }

    private IEnumerator PortalImpactReaction()
    {
        var punch = GentlePunch(portalArrivalPunch, portalArrivalPunchDuration);
        var step = StepBackSoft(impactStepBackDistance, impactStepBackDuration);

        yield return RunTogether(punch, step);
        yield return LeanAndSettle();
        yield return Hold(afterImpactHold);
    }

    private IEnumerator PortalObservationMoment()
    {
        yield return Hold(portalImpactHold);
        yield return CameraSwayOnce(portalSettleCameraOffset, portalSettleCameraDuration);

        float remainingFallHold = Mathf.Max(0f, portalFallHold - portalImpactHold);
        float observation = Mathf.Max(portalObservationHold, remainingFallHold);
        yield return TrackTarget(
            GetPortalLookTarget(),
            observation,
            portalTrackingSharpness,
            portalLookVerticalOffset
        );
    }

    private IEnumerator RevealSpirit()
    {
        if (spiritRoot == null)
            yield break;

        Transform root = spiritRoot.transform;
        Vector3 finalScale = root.localScale;
        Vector3 finalPos = root.position;
        Vector3 startPos = finalPos - spiritRevealRise;

        root.DOKill();
        spiritRoot.SetActive(true);
        RestartSpiritParticles();
        root.localScale = finalScale * spiritRevealStartScale;
        root.position = startPos;

        var renderers = spiritRoot.GetComponentsInChildren<Renderer>(true);
        var lights = spiritRoot.GetComponentsInChildren<Light>(true);
        ParticleSystemRenderer particleRenderer = spiritParticleEmitter != null
            ? spiritParticleEmitter.GetComponent<ParticleSystemRenderer>()
            : null;

        foreach (var renderer in renderers)
            if (renderer != null)
            {
                bool keepParticleVisible = showSpiritParticlesDuringLightLeadIn &&
                                           renderer == particleRenderer;
                renderer.enabled = !hideSpiritRenderersDuringLightLeadIn || keepParticleVisible;
            }

        foreach (var light in lights)
        {
            if (light == null) continue;
            float targetIntensity = light.intensity;
            light.intensity = 0f;
            light.DOIntensity(targetIntensity, Mathf.Max(0.05f, spiritLightLeadIn + spiritRevealDuration)).SetEase(Ease.OutSine);
        }

        if (spiritLightLeadIn > 0f)
            yield return Hold(spiritLightLeadIn);

        foreach (var renderer in renderers)
            if (renderer != null)
                renderer.enabled = true;

        var sequence = DOTween.Sequence();
        sequence.Join(root.DOMove(finalPos, spiritRevealDuration).SetEase(Ease.OutSine));
        sequence.Join(root.DOScale(finalScale, spiritRevealDuration).SetEase(Ease.OutBack));

        yield return sequence.WaitForCompletion();
        yield return Hold(postSpiritRevealHold);
    }

    private void RestartSpiritParticles()
    {
        if (spiritParticleEmitter == null)
            return;

        spiritParticleEmitter.gameObject.SetActive(true);

        if (restartSpiritParticlesOnReveal)
        {
            spiritParticleEmitter.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            spiritParticleEmitter.Clear(true);
        }

        spiritParticleEmitter.Play(true);
    }

    private IEnumerator SpiritRecognitionMoment()
    {
        yield return Hold(beforePlayerTurnsToSpirit);
        yield return CameraSwayOnce(spiritVoiceCameraOffset, spiritVoiceCameraDuration);
        yield return PartialLookAt(
            GetSpiritLookTarget(),
            spiritPartialLookAmount,
            spiritPartialLookDuration,
            spiritLookVerticalOffset
        );
        yield return Hold(spiritLookPause);
        yield return FrameTarget(GetSpiritLookTarget(), turnToSpiritDuration, spiritLookVerticalOffset);
        yield return Hold(spiritRecognitionHold);
    }

    private IEnumerator LookAtWithAnticipation(Transform target, float partialAmount, float partialDuration, float pause, float fullDuration)
    {
        yield return PartialLookAt(target, partialAmount, partialDuration, portalLookVerticalOffset);
        yield return Hold(pause);
        yield return FrameTarget(target, fullDuration, portalLookVerticalOffset);
    }

    private IEnumerator PartialLookAt(
        Transform target,
        float amount,
        float duration,
        float verticalOffset = 0f)
    {
        if (playerTransform == null || target == null)
            yield break;

        Vector3 point = target.position + Vector3.up * verticalOffset;
        if (!TryGetFramingRotations(point, out Quaternion bodyRotation, out Quaternion pivotRotation))
            yield break;

        var sequence = DOTween.Sequence();
        sequence.Join(playerTransform.DORotateQuaternion(
            Quaternion.Slerp(playerTransform.rotation, bodyRotation, Mathf.Clamp01(amount)),
            Mathf.Max(0.05f, duration)
        ).SetEase(Ease.InOutSine));

        if (cameraPivot != null)
        {
            sequence.Join(cameraPivot.DOLocalRotateQuaternion(
                Quaternion.Slerp(cameraPivot.localRotation, pivotRotation, Mathf.Clamp01(amount)),
                Mathf.Max(0.05f, duration)
            ).SetEase(Ease.InOutSine));
        }

        yield return sequence.WaitForCompletion();
    }

    private IEnumerator SoftLookAt(Transform target, float duration)
    {
        yield return FrameTarget(target, duration, portalLookVerticalOffset);
    }

    private IEnumerator FrameTarget(Transform target, float duration, float verticalOffset)
    {
        if (playerTransform == null || target == null)
            yield break;

        Vector3 point = target.position + Vector3.up * verticalOffset;
        if (!TryGetFramingRotations(point, out Quaternion bodyRotation, out Quaternion pivotRotation))
            yield break;

        playerTransform.DOKill();
        cameraPivot?.DOKill();
        var sequence = DOTween.Sequence();
        sequence.Join(playerTransform.DORotateQuaternion(bodyRotation, Mathf.Max(0.05f, duration))
            .SetEase(Ease.InOutSine));

        if (cameraPivot != null)
        {
            sequence.Join(cameraPivot.DOLocalRotateQuaternion(pivotRotation, Mathf.Max(0.05f, duration))
                .SetEase(Ease.InOutSine));
        }

        yield return sequence.WaitForCompletion();
    }

    private IEnumerator TrackTarget(
        Transform target,
        float duration,
        float sharpness,
        float verticalOffset)
    {
        if (target == null || playerTransform == null)
        {
            yield return Hold(duration);
            yield break;
        }

        float elapsed = 0f;
        while (elapsed < duration && target != null)
        {
            elapsed += Time.deltaTime;
            Vector3 point = target.position + Vector3.up * verticalOffset;
            if (TryGetFramingRotations(point, out Quaternion bodyRotation, out Quaternion pivotRotation))
            {
                float blend = 1f - Mathf.Exp(-Mathf.Max(0.01f, sharpness) * Time.deltaTime);
                playerTransform.rotation = Quaternion.Slerp(playerTransform.rotation, bodyRotation, blend);
                if (cameraPivot != null)
                    cameraPivot.localRotation = Quaternion.Slerp(cameraPivot.localRotation, pivotRotation, blend);
            }
            yield return null;
        }
    }

    private bool TryGetFramingRotations(
        Vector3 worldPoint,
        out Quaternion bodyRotation,
        out Quaternion pivotRotation)
    {
        bodyRotation = playerTransform != null ? playerTransform.rotation : Quaternion.identity;
        pivotRotation = cameraPivot != null ? cameraPivot.localRotation : Quaternion.identity;
        if (playerTransform == null)
            return false;

        Vector3 bodyDirection = worldPoint - playerTransform.position;
        Vector3 flatDirection = new(bodyDirection.x, 0f, bodyDirection.z);
        if (flatDirection.sqrMagnitude <= 0.001f)
            return false;

        bodyRotation = Quaternion.LookRotation(flatDirection.normalized, Vector3.up);

        Vector3 cameraOrigin = cameraPivot != null ? cameraPivot.position : playerTransform.position;
        Vector3 cameraDirection = worldPoint - cameraOrigin;
        float horizontalDistance = new Vector2(cameraDirection.x, cameraDirection.z).magnitude;
        float pitchAngle = -Mathf.Atan2(cameraDirection.y, Mathf.Max(0.001f, horizontalDistance)) * Mathf.Rad2Deg;
        pivotRotation = Quaternion.Euler(pitchAngle, 0f, 0f);
        return true;
    }

    private IEnumerator StepBackSoft(float distance, float duration)
    {
        if (playerTransform == null || distance <= 0f || duration <= 0f)
            yield break;

        Vector3 direction = -playerTransform.forward;
        direction.y = 0f;
        if (direction.sqrMagnitude <= 0.001f)
            yield break;

        direction.Normalize();

        if (characterController != null && characterController.enabled && characterController.gameObject.activeInHierarchy)
        {
            float elapsed = 0f;
            while (elapsed < duration)
            {
                float step = distance * (Time.deltaTime / duration);
                characterController.Move(direction * step);
                elapsed += Time.deltaTime;
                yield return null;
            }

            yield break;
        }

        Vector3 end = playerTransform.position + direction * distance;
        yield return playerTransform.DOMove(end, duration).SetEase(Ease.OutSine).WaitForCompletion();
    }

    private IEnumerator LeanAndSettle()
    {
        if (playerTransform == null || impactLeanDuration <= 0f)
            yield break;

        yield return playerTransform.DOPunchRotation(
                impactLeanEuler,
                impactLeanDuration,
                Mathf.Max(1, softPunchVibrato),
                Mathf.Clamp01(softPunchElasticity)
            )
            .WaitForCompletion();

        if (impactSettleDuration > 0f)
            yield return Hold(impactSettleDuration);
    }

    private IEnumerator CameraSwayOnce(Vector3 offsetEuler, float duration)
    {
        if (cameraPivot == null || duration <= 0f)
            yield break;

        cameraPivot.DOKill();
        Vector3 start = cameraPivot.localEulerAngles;
        float halfDuration = Mathf.Max(0.05f, duration * 0.5f);

        yield return cameraPivot.DOLocalRotate(start + offsetEuler, halfDuration)
            .SetEase(Ease.InOutSine)
            .WaitForCompletion();

        yield return cameraPivot.DOLocalRotate(start, halfDuration)
            .SetEase(Ease.InOutSine)
            .WaitForCompletion();
    }

    private IEnumerator GentlePunch(Vector3 punch, float duration)
    {
        if (duration <= 0f)
            yield break;

        Transform punchTarget = cameraPivot != null ? cameraPivot : playerTransform;
        if (punchTarget == null)
            yield break;

        yield return punchTarget.DOPunchRotation(
                punch,
                duration,
                Mathf.Max(1, softPunchVibrato),
                Mathf.Clamp01(softPunchElasticity)
            )
            .WaitForCompletion();
    }

    private IEnumerator RunTogether(IEnumerator first, IEnumerator second)
    {
        bool firstDone = false;
        bool secondDone = false;

        StartCoroutine(RunAndMark(first, () => firstDone = true));
        StartCoroutine(RunAndMark(second, () => secondDone = true));

        while (!firstDone || !secondDone)
            yield return null;
    }

    private IEnumerator RunAndMark(IEnumerator routine, System.Action onDone)
    {
        if (routine != null)
            yield return routine;

        onDone?.Invoke();
    }

    private IEnumerator PlayDialogue(DialogueAsset asset, Transform anchor)
    {
        if (dialogueSystem == null || asset == null)
            yield break;

        dialogueDone = false;
        dialogueSystem.OnDialogueEnded += HandleDialogueEnded;
        subscribedToDialogueEnd = true;

        dialogueSystem.StartDialogue(asset, anchor);
        SetPlayerControl(false);

        while (!dialogueDone)
            yield return null;

        UnsubscribeDialogueEnd();
        SetPlayerControl(false);
    }

    private void HandleDialogueEnded(DialogueAsset ended)
    {
        dialogueDone = true;
    }

    private void UnsubscribeDialogueEnd()
    {
        if (!subscribedToDialogueEnd || dialogueSystem == null)
            return;

        dialogueSystem.OnDialogueEnded -= HandleDialogueEnded;
        subscribedToDialogueEnd = false;
    }

    private void SetPlayerControl(bool enabled)
    {
        if (playerController != null)
            playerController.SetControlLocked(PlayerControlLockReason.Cinematic, !enabled);
    }

    private void PlayOneShot(AudioClip clip)
    {
        if (audioSource != null && clip != null)
            audioSource.PlayOneShot(clip);
    }

    private IEnumerator Hold(float seconds)
    {
        if (seconds > 0f)
            yield return new WaitForSeconds(seconds);
    }

    private void HideSpiritIfNeeded()
    {
        if (hideSpiritUntilReveal && spiritRoot != null)
            spiritRoot.SetActive(false);
    }
}
