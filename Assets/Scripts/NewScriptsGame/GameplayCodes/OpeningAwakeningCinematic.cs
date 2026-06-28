using System.Collections;
using DG.Tweening;
using Unity.Cinemachine;
using UnityEngine;
using UnityEngine.VFX;

public class OpeningAwakeningCinematic : CinematicSequence
{
    protected override string DefaultCinematicId => "opening_awakening";

    [Header("Refs")]
    [SerializeField] private DialogueSystem dialogueSystem;
    [SerializeField] private NewPlayerController playerController;
    [SerializeField] private Transform playerTransform;
    [SerializeField] private CharacterController characterController;
    [SerializeField] private Transform cameraPivot;
    [SerializeField] private CinemachineCamera cinematicCamera;
    [SerializeField] private CanvasGroup eyeOverlay;
    [SerializeField] private GameObject blurVolume;
    [SerializeField] private World1FlowController world1Flow;

    [Header("Scene Points")]
    [SerializeField] private Transform lyingPose;
    [SerializeField] private Transform standingPose;
    [SerializeField] private Transform bouquetApproachTarget;
    [SerializeField] private Transform bouquetLookTarget;
    [SerializeField] private Transform fractureLookTarget;

    [Header("Bouquet")]
    [SerializeField] private HeldBouquetController bouquetController;
    [SerializeField] private GameObject worldBouquet;

    [Header("Fracture")]
    [SerializeField] private GameObject fractureVisual;
    [SerializeField] private string fractureSceneObjectName = "MagicalOrb";
    [SerializeField] private bool useSceneInstanceFallback = true;
    [SerializeField] private bool forceFractureRenderersEnabled = true;
    [SerializeField] private bool playFractureParticles = true;
    [SerializeField] private QuestDefinition investigateFractureQuest;

    [Header("Dialogues")]
    [SerializeField] private DialogueAsset wakingDialogue;
    [SerializeField] private DialogueAsset bouquetDialogue;
    [SerializeField] private DialogueAsset fractureDialogue;

    [Header("Audio")]
    [SerializeField] private AudioSource audioSource;
    [SerializeField] private AudioClip wakeClip;
    [SerializeField] private AudioClip bouquetClip;
    [SerializeField] private AudioClip fractureClip;

    [Header("Timing")]
    [SerializeField] private int blinkCount = 3;
    [SerializeField] private float blinkOpenAlpha = 0.35f;
    [SerializeField] private float blinkOpenDuration = 0.45f;
    [SerializeField] private float blinkClosedDuration = 0.22f;
    [SerializeField] private float finalEyeOpenDuration = 1.1f;
    [SerializeField] private float beforeStandHold = 0.35f;
    [SerializeField] private float standDuration = 1.8f;
    [SerializeField] private float afterStandHold = 0.35f;
    [SerializeField] private float bouquetLookDuration = 0.65f;
    [SerializeField] private float bouquetApproachDuration = 1.1f;
    [SerializeField] private float afterBouquetLookHold = 0.25f;
    [SerializeField] private float afterBouquetHold = 0.8f;
    [SerializeField] private float fractureLookDuration = 0.65f;
    [SerializeField] private float afterFractureHold = 1.1f;
    [SerializeField] private int cinematicCameraPriority = 40;

    [Header("Human Feel")]
    [SerializeField] private float humanPauseScale = 1f;
    [SerializeField] private float postBlinkConfusionHold = 0.25f;
    [SerializeField] private float postDialogueBreathHold = 0.2f;
    [SerializeField] private float balanceRecoveryHold = 0.55f;
    [SerializeField] private float microPauseBetweenLooks = 0.12f;

    [Header("Awakening Search")]
    [SerializeField] private Vector3 awakeningLeftLookEuler = new(0.45f, -2.5f, -0.4f);
    [SerializeField] private Vector3 awakeningRightLookEuler = new(-0.2f, 2.2f, 0.25f);
    [SerializeField] private float awakeningLookAroundDuration = 1.4f;
    [SerializeField] private Vector3 awakeningBreathEuler = new(0.8f, -0.35f, 0.2f);
    [SerializeField] private float awakeningBreathDuration = 1.05f;

    [Header("Bouquet Moment")]
    [SerializeField] private float bouquetSearchAngle = 13f;
    [SerializeField] private float bouquetSearchDuration = 1.05f;
    [SerializeField] private float bouquetRecognitionHold = 0.55f;
    [SerializeField] private float bouquetLookDownDuration = 0.45f;
    [SerializeField] private Vector3 bouquetLookDownCameraEuler = new(2.2f, 0f, 0f);
    [SerializeField] private bool splitBouquetApproach = true;
    [SerializeField] private float firstBouquetStepRatio = 0.38f;
    [SerializeField] private float firstBouquetStepDuration = 0.55f;
    [SerializeField] private float bouquetStepPause = 0.22f;
    [SerializeField] private float bouquetApproachArcHeight = 0.12f;
    [SerializeField] private float bouquetStopSettleDuration = 0.28f;
    [SerializeField] private Vector3 bouquetStopSettlePunch = new(0.25f, -0.35f, 0f);
    [SerializeField] private float preBouquetPickupHold = 0.45f;
    [SerializeField] private float afterBouquetPickupLookHold = 0.7f;

    [Header("Fracture Anticipation")]
    [SerializeField] private float preFractureSilenceHold = 0.45f;
    [SerializeField] private float preFractureLookDuration = 0.55f;
    [SerializeField] private Vector3 preFractureCameraTension = new(-0.4f, 0.55f, 0.15f);
    [SerializeField] private float preFractureCameraTensionDuration = 0.65f;
    [SerializeField] private float fractureProcessingHold = 0.55f;
    [SerializeField] private float fractureReactionStepBackDistance = 0.12f;
    [SerializeField] private float fractureReactionStepBackDuration = 0.28f;

    [Header("Soft Camera Motion")]
    [SerializeField] private int softPunchVibrato = 5;
    [SerializeField] private float softPunchElasticity = 0.25f;

    [Header("Camera Poses")]
    [SerializeField] private Vector3 lyingCameraEuler = new(18f, 0f, 72f);
    [SerializeField] private Vector3 standingCameraEuler = Vector3.zero;

    [Header("Human Motion")]
    [SerializeField] private float wakingCameraSway = 1.2f;
    [SerializeField] private float wakingCameraSwayDuration = 1.1f;
    [SerializeField] private float standArcHeight = 0.35f;
    [SerializeField] private Vector3 standSettlePunch = new(1.4f, 0f, 0.4f);
    [SerializeField] private float standSettleDuration = 0.45f;
    [SerializeField] private Vector3 bouquetReactionPunch = new(0.6f, -1.2f, 0f);
    [SerializeField] private float bouquetReactionDuration = 0.55f;
    [SerializeField] private Vector3 fractureCameraPunch = new(-3f, 2.2f, 0.4f);
    [SerializeField] private float fractureCameraPunchDuration = 0.7f;
    [SerializeField] private float fractureScalePunch = 0.12f;
    [SerializeField] private float fractureScalePunchDuration = 0.7f;

    [Header("Flow")]
    [SerializeField] private bool playOnStart;
    [SerializeField] private bool startInvestigateQuestOnComplete = true;
    [SerializeField] private bool restorePlayerControl = true;
    [SerializeField] private bool debugLogs = true;

    private bool dialogueDone;
    private int previousCameraPriority;

    private void Start()
    {
        if (playOnStart)
            Play();
    }

    protected override IEnumerator Run(GameObject context)
    {
        ResolveRefs();
        ReportMissingOptionalRefs();

        SetPlayerControl(false);
        SetupCamera(true);

        if (lyingPose != null)
            PlacePlayerAt(lyingPose);

        if (cameraPivot != null)
            cameraPivot.localRotation = Quaternion.Euler(lyingCameraEuler);

        if (blurVolume != null)
            blurVolume.SetActive(true);

        SetFractureVisible(false);

        PlayOneShot(wakeClip);
        yield return BlinkEyes();
        yield return HumanHold(postBlinkConfusionHold);
        yield return AwakeningConfusionMoment();
        yield return PlayDialogue(wakingDialogue);
        yield return HumanHold(postDialogueBreathHold);

        yield return Hold(beforeStandHold);
        yield return StandUp();
        yield return HumanHold(afterStandHold);
        yield return HumanHold(balanceRecoveryHold);

        yield return BouquetSearchMoment();
        yield return MovePlayerToBouquet();
        yield return BouquetRecognitionMoment();
        yield return PlayDialogue(bouquetDialogue);
        yield return HumanHold(preBouquetPickupHold);
        PlayOneShot(bouquetClip);
        if (bouquetController != null)
            bouquetController.PickUpWorldBouquet(worldBouquet);

        yield return AfterBouquetPickupMoment();
        yield return HumanHold(afterBouquetHold);

        yield return FractureAnticipationMoment();
        SetFractureVisible(true);
        yield return PlayFractureRevealMoment();
        yield return HumanHold(fractureProcessingHold);

        PlayOneShot(fractureClip);
        yield return LookAt(fractureLookTarget, fractureLookDuration);
        yield return PlayDialogue(fractureDialogue);
        yield return Hold(afterFractureHold);

        if (startInvestigateQuestOnComplete && QuestManager.I != null && investigateFractureQuest != null)
            QuestManager.I.StartQuest(investigateFractureQuest);

        if (world1Flow == null)
            world1Flow = FindFirstObjectByType<World1FlowController>();
        world1Flow?.NotifyAwakeningComplete();

        if (blurVolume != null)
            blurVolume.SetActive(false);

        SetupCamera(false);

        if (restorePlayerControl)
            SetPlayerControl(true);
    }

    private void ResolveRefs()
    {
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

            if (bouquetController == null)
                bouquetController = playerTransform.GetComponentInChildren<HeldBouquetController>(true);
        }
    }

    private void ReportMissingOptionalRefs()
    {
        if (wakingDialogue == null)
            Debug.LogWarning("[OpeningAwakeningCinematic] Waking Dialogue no esta asignado; se saltara el dialogo de despertar.", this);

        if (bouquetDialogue == null)
            Debug.LogWarning("[OpeningAwakeningCinematic] Bouquet Dialogue no esta asignado; se saltara el dialogo del ramo.", this);

        if (fractureDialogue == null)
            Debug.LogWarning("[OpeningAwakeningCinematic] Fracture Dialogue no esta asignado; se saltara el dialogo del rayo.", this);

        if (bouquetController == null)
            Debug.LogWarning("[OpeningAwakeningCinematic] Bouquet Controller no esta asignado ni se encontro en el Player; no se podra equipar el ramo.", this);

        if (worldBouquet == null)
            Debug.LogWarning("[OpeningAwakeningCinematic] World Bouquet no esta asignado; no se ocultara ningun ramo del suelo.", this);

        if (fractureVisual == null)
            Debug.LogWarning("[OpeningAwakeningCinematic] Fracture Visual no esta asignado; no aparecera el rayo/fractura.", this);

        if (investigateFractureQuest == null && startInvestigateQuestOnComplete)
            Debug.LogWarning("[OpeningAwakeningCinematic] Investigate Fracture Quest no esta asignada; no se dara la mision al terminar el opening.", this);
    }

    private IEnumerator BlinkEyes()
    {
        if (eyeOverlay == null)
        {
            yield return Hold(finalEyeOpenDuration);
            yield break;
        }

        eyeOverlay.alpha = 1f;
        eyeOverlay.gameObject.SetActive(true);

        int count = Mathf.Max(1, blinkCount);
        for (int i = 0; i < count; i++)
        {
            yield return eyeOverlay.DOFade(blinkOpenAlpha, blinkOpenDuration).WaitForCompletion();
            yield return Hold(blinkClosedDuration);
            yield return eyeOverlay.DOFade(1f, blinkClosedDuration).WaitForCompletion();
        }

        yield return eyeOverlay.DOFade(0f, finalEyeOpenDuration).WaitForCompletion();
        eyeOverlay.gameObject.SetActive(false);
    }

    private IEnumerator StandUp()
    {
        if (playerTransform == null)
            yield break;

        Transform target = standingPose != null ? standingPose : playerTransform;

        if (characterController != null)
            characterController.enabled = false;

        playerTransform.DOKill();
        cameraPivot?.DOKill();

        var sequence = DOTween.Sequence();
        Vector3 mid = Vector3.Lerp(playerTransform.position, target.position, 0.55f) + Vector3.up * standArcHeight;
        sequence.Join(playerTransform.DOPath(new[] { mid, target.position }, standDuration, PathType.CatmullRom).SetEase(Ease.InOutCubic));
        sequence.Join(playerTransform.DORotateQuaternion(target.rotation, standDuration).SetEase(Ease.InOutCubic));

        if (cameraPivot != null)
            sequence.Join(cameraPivot.DOLocalRotate(standingCameraEuler, standDuration).SetEase(Ease.InOutCubic));

        yield return sequence.WaitForCompletion();
        yield return GentleCameraPunch(standSettlePunch, standSettleDuration);

        if (characterController != null)
            characterController.enabled = true;
    }

    private IEnumerator LookAt(Transform target, float duration)
    {
        if (playerTransform == null || target == null)
            yield break;

        Vector3 dir = target.position - playerTransform.position;
        dir.y = 0f;
        if (dir.sqrMagnitude <= 0.001f)
            yield break;

        Quaternion lookRot = Quaternion.LookRotation(dir.normalized, Vector3.up);
        yield return playerTransform.DORotateQuaternion(lookRot, duration).SetEase(Ease.OutCubic).WaitForCompletion();
    }

    private IEnumerator MovePlayerToBouquet()
    {
        if (playerTransform == null || bouquetApproachTarget == null)
            yield break;

        if (characterController != null)
            characterController.enabled = false;

        Transform lookTarget = GetBouquetLookTarget();
        Quaternion? lookRotation = GetFlatLookRotation(lookTarget);

        if (splitBouquetApproach)
        {
            Vector3 start = playerTransform.position;
            Vector3 end = bouquetApproachTarget.position;
            Vector3 firstStep = Vector3.Lerp(start, end, Mathf.Clamp01(firstBouquetStepRatio));

            yield return MovePlayerAlongArc(firstStep, lookRotation, firstBouquetStepDuration, bouquetApproachArcHeight * 0.55f);
            yield return HumanHold(bouquetStepPause);

            float remainingDuration = Mathf.Max(0.1f, bouquetApproachDuration - firstBouquetStepDuration);
            yield return MovePlayerAlongArc(end, bouquetApproachTarget.rotation, remainingDuration, bouquetApproachArcHeight);
        }
        else
        {
            yield return MovePlayerAlongArc(bouquetApproachTarget.position, lookRotation, bouquetApproachDuration, bouquetApproachArcHeight);
        }

        yield return SoftLookAt(lookTarget, 0.25f);
        yield return GentleCameraPunch(bouquetStopSettlePunch, bouquetStopSettleDuration);

        if (characterController != null)
            characterController.enabled = true;
    }

    private Transform GetBouquetLookTarget()
    {
        if (bouquetLookTarget != null)
            return bouquetLookTarget;

        return worldBouquet != null ? worldBouquet.transform : null;
    }

    private void SetFractureVisible(bool visible)
    {
        GameObject target = ResolveFractureTarget();

        if (target == null)
        {
            if (debugLogs)
                Debug.LogWarning("[OpeningAwakeningCinematic] SetFractureVisible llamado, pero no hay Fracture Visual valido.", this);
            return;
        }

        target.SetActive(visible);

        int rendererCount = 0;
        int particleCount = 0;
        int vfxCount = 0;

        if (visible && forceFractureRenderersEnabled)
        {
            foreach (var renderer in target.GetComponentsInChildren<Renderer>(true))
            {
                renderer.enabled = true;
                rendererCount++;
            }

            foreach (var light in target.GetComponentsInChildren<Light>(true))
                light.enabled = true;
        }

        if (visible && playFractureParticles)
        {
            foreach (var particle in target.GetComponentsInChildren<ParticleSystem>(true))
            {
                particle.gameObject.SetActive(true);
                particle.Clear(true);
                particle.Play(true);
                particleCount++;
            }

            foreach (var vfx in target.GetComponentsInChildren<VisualEffect>(true))
            {
                vfx.gameObject.SetActive(true);
                vfx.Reinit();
                vfx.Play();
                vfxCount++;
            }
        }

        if (debugLogs)
        {
            Debug.Log(
                $"[OpeningAwakeningCinematic] Fracture visible={visible}, name={target.name}, " +
                $"sceneValid={target.scene.IsValid()}, scene={target.scene.name}, " +
                $"activeSelf={target.activeSelf}, activeInHierarchy={target.activeInHierarchy}, " +
                $"path={BuildHierarchyPath(target.transform)}, pos={target.transform.position}, " +
                $"renderers={rendererCount}, particles={particleCount}, vfx={vfxCount}.",
                target
            );
        }
    }

    private GameObject ResolveFractureTarget()
    {
        if (!useSceneInstanceFallback)
            return fractureVisual;

        if (fractureVisual != null && fractureVisual.scene.IsValid() && fractureVisual.scene.isLoaded)
            return fractureVisual;

        string targetName = !string.IsNullOrWhiteSpace(fractureSceneObjectName)
            ? fractureSceneObjectName
            : fractureVisual != null ? fractureVisual.name : "";

        if (string.IsNullOrWhiteSpace(targetName))
            return fractureVisual;

        foreach (var transformInScene in Resources.FindObjectsOfTypeAll<Transform>())
        {
            if (transformInScene == null) continue;
            if (transformInScene.name != targetName) continue;
            if (!transformInScene.gameObject.scene.IsValid()) continue;
            if (!transformInScene.gameObject.scene.isLoaded) continue;

            if (debugLogs && fractureVisual != transformInScene.gameObject)
            {
                Debug.LogWarning(
                    $"[OpeningAwakeningCinematic] Fracture Visual no parecia ser instancia de escena. " +
                    $"Usando instancia encontrada: {BuildHierarchyPath(transformInScene)}.",
                    transformInScene.gameObject
                );
            }

            fractureVisual = transformInScene.gameObject;
            return fractureVisual;
        }

        return fractureVisual;
    }

    private string BuildHierarchyPath(Transform target)
    {
        if (target == null) return "NULL";

        string path = target.name;
        Transform current = target.parent;
        while (current != null)
        {
            path = current.name + "/" + path;
            current = current.parent;
        }

        return path;
    }

    private Quaternion? GetFlatLookRotation(Transform target)
    {
        if (playerTransform == null || target == null)
            return null;

        Vector3 dir = target.position - playerTransform.position;
        dir.y = 0f;
        if (dir.sqrMagnitude <= 0.001f)
            return null;

        return Quaternion.LookRotation(dir.normalized, Vector3.up);
    }

    private IEnumerator PlayDialogue(DialogueAsset asset)
    {
        if (dialogueSystem == null || asset == null)
            yield break;

        dialogueDone = false;
        dialogueSystem.OnDialogueEnded += HandleDialogueEnded;
        dialogueSystem.StartDialogue(asset);
        SetPlayerControl(false);

        while (!dialogueDone)
            yield return null;

        dialogueSystem.OnDialogueEnded -= HandleDialogueEnded;
        SetPlayerControl(false);
    }

    private IEnumerator CameraBreath()
    {
        if (cameraPivot == null || wakingCameraSwayDuration <= 0f)
            yield break;

        Vector3 start = cameraPivot.localEulerAngles;
        Vector3 sway = start + new Vector3(wakingCameraSway, -wakingCameraSway * 0.45f, wakingCameraSway * 0.25f);

        yield return cameraPivot.DOLocalRotate(sway, wakingCameraSwayDuration * 0.5f)
            .SetEase(Ease.InOutSine)
            .WaitForCompletion();

        yield return cameraPivot.DOLocalRotate(start, wakingCameraSwayDuration * 0.5f)
            .SetEase(Ease.InOutSine)
            .WaitForCompletion();
    }

    private IEnumerator CameraPunch(Vector3 punch, float duration)
    {
        if (cameraPivot == null || duration <= 0f)
            yield break;

        yield return cameraPivot.DOPunchRotation(punch, duration, 8, 0.45f)
            .WaitForCompletion();
    }

    private IEnumerator HumanHold(float seconds)
    {
        float scaledSeconds = seconds * Mathf.Max(0f, humanPauseScale);
        if (scaledSeconds > 0f)
            yield return new WaitForSeconds(scaledSeconds);
    }

    private IEnumerator AwakeningConfusionMoment()
    {
        yield return CameraSwayOnce(awakeningBreathEuler, awakeningBreathDuration);

        if (cameraPivot == null)
            yield break;

        Vector3 baseEuler = cameraPivot.localEulerAngles;
        float halfDuration = Mathf.Max(0.05f, awakeningLookAroundDuration * 0.5f);

        yield return cameraPivot.DOLocalRotate(baseEuler + awakeningLeftLookEuler, halfDuration)
            .SetEase(Ease.InOutSine)
            .WaitForCompletion();

        yield return HumanHold(microPauseBetweenLooks);

        yield return cameraPivot.DOLocalRotate(baseEuler + awakeningRightLookEuler, halfDuration)
            .SetEase(Ease.InOutSine)
            .WaitForCompletion();

        yield return HumanHold(microPauseBetweenLooks);

        yield return cameraPivot.DOLocalRotate(baseEuler, halfDuration * 0.75f)
            .SetEase(Ease.InOutSine)
            .WaitForCompletion();
    }

    private IEnumerator BouquetSearchMoment()
    {
        yield return LookAroundSoft(bouquetSearchAngle, -bouquetSearchAngle * 0.65f, bouquetSearchDuration);
        yield return HumanHold(microPauseBetweenLooks);
        yield return SoftLookAt(GetBouquetLookTarget(), bouquetLookDuration);
        yield return HumanHold(bouquetRecognitionHold);
        yield return GentleCameraPunch(bouquetReactionPunch, bouquetReactionDuration);
        yield return HumanHold(afterBouquetLookHold);
    }

    private IEnumerator BouquetRecognitionMoment()
    {
        Transform lookTarget = GetBouquetLookTarget();
        yield return SoftLookAt(lookTarget, bouquetLookDownDuration);
        yield return CameraSwayOnce(bouquetLookDownCameraEuler, bouquetLookDownDuration);
        yield return HumanHold(bouquetRecognitionHold);
    }

    private IEnumerator AfterBouquetPickupMoment()
    {
        Transform lookTarget = GetBouquetLookTarget();
        yield return SoftLookAt(lookTarget, Mathf.Max(0.1f, bouquetLookDownDuration * 0.75f));
        yield return HumanHold(afterBouquetPickupLookHold);
    }

    private IEnumerator FractureAnticipationMoment()
    {
        yield return HumanHold(preFractureSilenceHold);
        yield return CameraSwayOnce(preFractureCameraTension, preFractureCameraTensionDuration);
        yield return SoftLookAt(fractureLookTarget, preFractureLookDuration);
        yield return HumanHold(microPauseBetweenLooks);
    }

    private IEnumerator SoftLookAt(Transform target, float duration)
    {
        yield return LookAt(target, duration);
    }

    private IEnumerator LookAroundSoft(float leftAngle, float rightAngle, float duration)
    {
        if (playerTransform == null)
            yield break;

        Quaternion baseRotation = playerTransform.rotation;
        float halfDuration = Mathf.Max(0.05f, duration * 0.5f);
        Quaternion leftRotation = baseRotation * Quaternion.Euler(0f, leftAngle, 0f);
        Quaternion rightRotation = baseRotation * Quaternion.Euler(0f, rightAngle, 0f);

        yield return playerTransform.DORotateQuaternion(leftRotation, halfDuration)
            .SetEase(Ease.InOutSine)
            .WaitForCompletion();

        yield return HumanHold(microPauseBetweenLooks);

        yield return playerTransform.DORotateQuaternion(rightRotation, halfDuration)
            .SetEase(Ease.InOutSine)
            .WaitForCompletion();

        yield return HumanHold(microPauseBetweenLooks);

        yield return playerTransform.DORotateQuaternion(baseRotation, halfDuration * 0.75f)
            .SetEase(Ease.InOutSine)
            .WaitForCompletion();
    }

    private IEnumerator CameraSwayOnce(Vector3 offsetEuler, float duration)
    {
        if (cameraPivot == null || duration <= 0f)
            yield break;

        Vector3 start = cameraPivot.localEulerAngles;
        float halfDuration = Mathf.Max(0.05f, duration * 0.5f);

        yield return cameraPivot.DOLocalRotate(start + offsetEuler, halfDuration)
            .SetEase(Ease.InOutSine)
            .WaitForCompletion();

        yield return cameraPivot.DOLocalRotate(start, halfDuration)
            .SetEase(Ease.InOutSine)
            .WaitForCompletion();
    }

    private IEnumerator GentleCameraPunch(Vector3 punch, float duration)
    {
        if (cameraPivot == null || duration <= 0f)
            yield break;

        yield return cameraPivot.DOPunchRotation(
                punch,
                duration,
                Mathf.Max(1, softPunchVibrato),
                Mathf.Clamp01(softPunchElasticity)
            )
            .WaitForCompletion();
    }

    private IEnumerator MovePlayerAlongArc(Vector3 endPosition, Quaternion? endRotation, float duration, float arcHeight)
    {
        if (playerTransform == null)
            yield break;

        playerTransform.DOKill();
        var sequence = DOTween.Sequence();

        Vector3 start = playerTransform.position;
        Vector3 mid = Vector3.Lerp(start, endPosition, 0.5f) + Vector3.up * Mathf.Max(0f, arcHeight);
        sequence.Join(playerTransform.DOPath(new[] { mid, endPosition }, Mathf.Max(0.05f, duration), PathType.CatmullRom).SetEase(Ease.InOutSine));

        if (endRotation.HasValue)
            sequence.Join(playerTransform.DORotateQuaternion(endRotation.Value, Mathf.Max(0.05f, duration)).SetEase(Ease.InOutSine));

        yield return sequence.WaitForCompletion();
    }

    private IEnumerator StepOrLeanBackSoft(float distance, float duration)
    {
        if (playerTransform == null || distance <= 0f || duration <= 0f)
            yield break;

        Vector3 end = playerTransform.position - playerTransform.forward * distance;
        yield return MovePlayerAlongArc(end, null, duration, 0.02f);
    }

    private IEnumerator PlayFractureRevealMoment()
    {
        var target = ResolveFractureTarget();
        if (target == null)
            yield break;

        target.transform.DOKill();

        Vector3 originalScale = target.transform.localScale;
        if (fractureScalePunch > 0f)
        {
            target.transform.localScale = originalScale * 0.92f;
            target.transform.DOScale(originalScale, fractureScalePunchDuration).SetEase(Ease.OutBack);
        }

        yield return GentleCameraPunch(fractureCameraPunch, fractureCameraPunchDuration);
        yield return StepOrLeanBackSoft(fractureReactionStepBackDistance, fractureReactionStepBackDuration);
    }

    private void HandleDialogueEnded(DialogueAsset ended)
    {
        dialogueDone = true;
    }

    private void PlacePlayerAt(Transform pose)
    {
        if (playerTransform == null || pose == null) return;

        if (characterController != null)
            characterController.enabled = false;

        playerTransform.SetPositionAndRotation(pose.position, pose.rotation);

        if (characterController != null)
            characterController.enabled = true;
    }

    private void SetPlayerControl(bool enabled)
    {
        if (playerController != null)
            playerController.SetControlLocked(PlayerControlLockReason.Cinematic, !enabled);
    }

    private void SetupCamera(bool active)
    {
        if (cinematicCamera == null) return;

        if (active)
        {
            previousCameraPriority = cinematicCamera.Priority;
            cinematicCamera.Priority = cinematicCameraPriority;
        }
        else
        {
            cinematicCamera.Priority = previousCameraPriority;
        }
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
}
