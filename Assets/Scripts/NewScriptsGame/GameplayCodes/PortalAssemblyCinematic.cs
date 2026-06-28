using System;
using System.Collections;
using System.Collections.Generic;
using DG.Tweening;
using Unity.Cinemachine;
using UnityEngine;
using UnityEngine.Events;

public class PortalAssemblyCinematic : CinematicSequence
{
    protected override string DefaultCinematicId => "portal_assembly";

    [Header("Refs")]
    [SerializeField] private PortalRebuildSequence rebuildSequence;
    [SerializeField] private DialogueSystem dialogueSystem;
    [SerializeField] private DialogueAsset assemblyDialogue;
    [SerializeField] private Transform spiritAnchor;
    [SerializeField] private Transform portalCenter;
    [SerializeField] private ItemDatabase itemDatabase;
    [SerializeField] private World1FlowController world1Flow;

    [Header("Player")]
    [SerializeField] private NewPlayerController playerController;
    [SerializeField] private Transform playerTransform;
    [SerializeField] private CharacterController characterController;
    [SerializeField] private Transform cameraPivot;
    [SerializeField] private Transform playerRetreatTarget;
    [SerializeField] private float playerRetreatDistance = 2.2f;
    [SerializeField] private float playerRetreatDuration = 1.25f;
    [SerializeField] private Transform lookAtAfterRetreat;

    [Header("Player Ritual Reaction")]
    [SerializeField] private float retreatAnticipationHold = 0.25f;
    [SerializeField] private float playerRetreatArcHeight = 0.12f;
    [SerializeField] private float playerRetreatLookDuration = 0.45f;
    [SerializeField] private float playerRetreatSettleDuration = 0.28f;
    [SerializeField] private Vector3 playerRetreatSettlePunch = new(0.35f, -0.25f, 0f);
    [SerializeField] private float afterRetreatHold = 0.75f;

    [Header("Camera")]
    [SerializeField] private CinemachineCamera cinematicCamera;
    [SerializeField] private int cinematicCameraPriority = 30;

    [Header("Ritual Camera")]
    [SerializeField] private Transform assemblyFocusTarget;
    [SerializeField] private float assemblyFocusVerticalOffset = 0.45f;
    [SerializeField] private float portalFocusVerticalOffset = 1f;
    [SerializeField] private float assemblyRecenterDuration = 0.65f;
    [SerializeField] private float cameraBlendInHold = 0.45f;
    [SerializeField] private float cameraSettleHold = 0.35f;
    [SerializeField] private float cameraBlendOutHold = 0.35f;
    [SerializeField] private float finalPortalCameraHold = 0.75f;
    [SerializeField] private Vector3 optionalCameraPunch = new(-0.75f, 0.45f, 0.15f);
    [SerializeField] private float optionalCameraPunchDuration = 0.4f;
    [SerializeField] private Transform cameraPunchTarget;

    [Header("Inventory")]
    [SerializeField] private bool consumePortalCategoryItems = true;
    [SerializeField] private string[] itemIdsToConsume;

    [Header("Piece Targets")]
    [SerializeField] private Transform[] portalPieceTargets;
    [SerializeField] private bool autoCollectPortalPieceTargets = true;
    [SerializeField] private bool hideTargetsBeforeLaunch = true;

    [Header("Floating Pieces")]
    [SerializeField] private GameObject[] floatingPieceSources;
    [SerializeField] private float floatingPieceScale = 0.22f;
    [SerializeField] private float orbitRadius = 0.95f;
    [SerializeField] private float orbitHeight = 1.25f;
    [SerializeField] private float preLaunchHold = 1f;
    [SerializeField] private float pieceLaunchDelay = 0.5f;
    [SerializeField] private float pieceTravelDuration = 1.65f;
    [SerializeField] private Ease pieceTravelEase = Ease.InOutCubic;
    [SerializeField] private bool animateFloatingIdle = true;
    [SerializeField] private float floatingBobHeight = 0.16f;
    [SerializeField] private float floatingBobDuration = 1.6f;
    [SerializeField] private Vector3 floatingSpinEuler = new(0f, 45f, 0f);
    [SerializeField] private float pieceTravelArcHeight = 1.1f;
    [SerializeField] private Vector3 pieceTravelSpinEuler = new(0f, 220f, 80f);
    [SerializeField] private float targetArrivalPunchScale = 0.12f;

    [Header("Floating Piece Reveal")]
    [SerializeField] private bool staggerPieceReveal = true;
    [SerializeField] private float pieceRevealDelay = 0.12f;
    [SerializeField] private float pieceRevealDuration = 0.55f;
    [SerializeField] private float pieceRevealStartScale = 0.05f;
    [SerializeField] private Ease pieceRevealEase = Ease.OutBack;
    [SerializeField] private float afterAllPiecesRevealHold = 0.65f;
    [SerializeField] private bool alternateRevealDirection = true;
    [SerializeField] private bool randomizeRevealOrder;

    [Header("Organic Floating Motion")]
    [SerializeField] private float orbitRadiusVariation = 0.16f;
    [SerializeField] private float orbitHeightVariation = 0.18f;
    [SerializeField] private float bobHeightVariation = 0.06f;
    [SerializeField] private float bobDurationVariation = 0.25f;
    [SerializeField] private float spinSpeedVariation = 0.45f;
    [SerializeField] private bool randomInitialRotation = true;
    [SerializeField] private bool alternateSpinDirection = true;

    [Header("Piece Release Anticipation")]
    [SerializeField] private bool usePieceChargeMoment = true;
    [SerializeField] private float pieceChargeDuration = 0.55f;
    [SerializeField] private float pieceChargeScaleMultiplier = 1.18f;
    [SerializeField] private float pieceChargePullDistance = 0.18f;
    [SerializeField] private float pieceChargeShakeStrength = 0.035f;
    [SerializeField] private int pieceChargeShakeVibrato = 8;
    [SerializeField] private float afterPieceChargeHold = 0.12f;

    [Header("Piece Travel")]
    [SerializeField] private float pieceTravelArcVariation = 0.18f;
    [SerializeField] private bool slowDownNearTarget = true;
    [SerializeField] private float targetApproachDistance = 0.28f;
    [SerializeField] private float targetApproachDuration = 0.22f;

    [Header("Piece Arrival")]
    [SerializeField] private float targetArrivalPunchDuration = 0.42f;
    [SerializeField] private float targetArrivalSettleDuration = 0.18f;
    [SerializeField] private float afterPieceArrivesHold = 0.35f;
    [SerializeField] private bool arrivalCameraPulse = true;
    [SerializeField] private Vector3 arrivalCameraPulseStrength = new(-0.3f, 0.22f, 0f);
    [SerializeField] private AudioClip arrivalAudioClip;

    [Header("Final Piece Emphasis")]
    [SerializeField] private bool emphasizeFinalPiece = true;
    [SerializeField] private float finalPiecePreHold = 0.45f;
    [SerializeField] private float finalPieceChargeMultiplier = 1.35f;
    [SerializeField] private float finalPieceTravelDurationMultiplier = 1.25f;
    [SerializeField] private float finalPieceArcMultiplier = 1.25f;
    [SerializeField] private float finalPieceArrivalPunchMultiplier = 1.45f;
    [SerializeField] private float finalPieceArrivalHold = 0.75f;

    [Header("Portal Final Activation")]
    [SerializeField] private float beforePortalActivationHold = 0.85f;
    [SerializeField] private float portalEnergyBuildUpDuration = 0.75f;
    [SerializeField] private Vector3 portalActivationCameraPunch = new(-1.15f, 0.8f, 0.2f);
    [SerializeField] private float portalActivationCameraPunchDuration = 0.65f;
    [SerializeField] private float afterPortalActivationHold = 0.9f;
    [SerializeField] private float finalObservationHold = 0.85f;
    [SerializeField] private AudioClip portalActivationAudioClip;

    [Header("Final Player Reaction")]
    [SerializeField] private bool useFinalPlayerReaction = true;
    [SerializeField] private Transform finalLookTarget;
    [SerializeField] private float finalLookDuration = 0.55f;
    [SerializeField] private Vector3 finalReactionCameraOffset = new(-0.35f, 0.45f, 0f);
    [SerializeField] private float finalReactionDuration = 0.55f;

    [Header("Pacing")]
    [SerializeField] private bool useGentleTimingMinimums = true;
    [SerializeField] private float initialHold = 0.35f;

    [Header("Dialogue Release")]
    [SerializeField] private bool releasePiecesFromDialogueNotify = true;
    [SerializeField] private string pieceReleaseNotifyKey = "portal_piece_release";
    [SerializeField] private bool releaseRemainingPiecesWhenDialogueEnds = true;
    [SerializeField] private float missingNotifyFallbackDelay = 2f;

    [Header("Orb")]
    [SerializeField] private bool createTransparentOrb = true;
    [SerializeField] private Material orbMaterial;
    [SerializeField] private Color orbColor = new(0.55f, 0.9f, 1f, 0.22f);
    [SerializeField] private float orbScale = 0.42f;

    [Header("Audio")]
    [SerializeField] private AudioSource audioSource;
    [SerializeField] private AudioClip pieceRevealAudioClip;
    [SerializeField] private AudioClip pieceChargeAudioClip;
    [SerializeField] private AudioClip finalPieceAudioClip;

    [Header("Flow")]
    [SerializeField] private bool restorePlayerControl = true;

    [Header("Safety and Cleanup")]
    [SerializeField] private bool restoreCameraOnCleanup = true;
    [SerializeField] private bool cleanupFloatingPiecesOnDisable = true;

    [Header("Debug")]
    [SerializeField] private bool debugWarnings = true;

    [Header("Events")]
    public UnityEvent onCinematicStarted;
    public UnityEvent onPiecesReleased;
    public UnityEvent onCinematicCompleted;
    public UnityEvent onFinalPiecePlaced;
    public UnityEvent onPortalActivated;

    private readonly List<FloatingPieceState> floatingPieces = new();
    private readonly List<GameObject> spawnedFloatingPieces = new();
    private readonly HashSet<string> consumedItemIds = new();
    private readonly List<Tween> cinematicTweens = new();

    private bool running;
    private bool piecesDone;
    private bool dialogueDone;
    private bool subscribedDialogueEvents;
    private bool cameraActive;
    private bool playerControlWasLockedByThis;
    private bool characterControllerWasEnabled;
    private bool runtimeOrbMaterialCreated;
    private int queuedPieceReleases;
    private int nextPieceIndex;
    private int previousCameraPriority;
    private Material runtimeOrbMaterial;

    protected override IEnumerator Run(GameObject runtimePortalRoot)
    {
        if (running)
            yield break;

        if (world1Flow == null)
            world1Flow = FindFirstObjectByType<World1FlowController>();
        world1Flow?.NotifyPortalAssemblyStarted();

        running = true;
        piecesDone = false;
        queuedPieceReleases = 0;
        nextPieceIndex = 0;
        dialogueDone = assemblyDialogue == null || dialogueSystem == null;

        ResolveRefs(runtimePortalRoot);
        ValidateAssemblyConfiguration();
        onCinematicStarted?.Invoke();

        SetPlayerControl(false);

        if (rebuildSequence != null)
            rebuildSequence.PrepareForExternalAssembly(runtimePortalRoot);

        HidePortalTargets();
        ConsumeInventoryPieces();
        SetupCamera(true);

        yield return Hold(initialHold);
        yield return Hold(cameraBlendInHold);
        yield return MovePlayerBackNaturally();
        yield return FrameAssemblyFocus(assemblyRecenterDuration);
        yield return Hold(cameraSettleHold);

        yield return SpawnFloatingPiecesStaggered();
        yield return Hold(preLaunchHold);

        StartAssemblyDialogue();

        if (releasePiecesFromDialogueNotify && assemblyDialogue != null && dialogueSystem != null)
            yield return SendPiecesFromDialogueNotify();
        else
            yield return SendAllPiecesToPortal();

        piecesDone = true;
        onPiecesReleased?.Invoke();

        yield return ActivatePortalFinale(runtimePortalRoot);
        yield return WaitForAssemblyDialogue();
        yield return FinalPlayerReaction();
        yield return Hold(finalPortalCameraHold);

        SetupCamera(false);
        yield return Hold(cameraBlendOutHold);
        CleanupCinematicState(false);

        onCinematicCompleted?.Invoke();
        world1Flow?.NotifyPortalReady();
        running = false;
    }

    private void ResolveRefs(GameObject runtimePortalRoot)
    {
        if (runtimePortalRoot != null && rebuildSequence == null)
            rebuildSequence = runtimePortalRoot.GetComponentInChildren<PortalRebuildSequence>(true);

        if (runtimePortalRoot != null && autoCollectPortalPieceTargets)
            portalPieceTargets = CollectPortalPieceTargets(runtimePortalRoot);

        if (dialogueSystem == null)
            dialogueSystem = FindFirstObjectByType<DialogueSystem>();

        if (itemDatabase == null && GameDatabaseProvider.I != null)
            itemDatabase = GameDatabaseProvider.I.itemDatabase;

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

            if (cameraPivot == null && playerController != null)
                cameraPivot = playerController.CameraPivot;
        }

        if (portalCenter == null && runtimePortalRoot != null)
            portalCenter = runtimePortalRoot.transform;

        if (spiritAnchor == null)
            spiritAnchor = transform;
    }

    private Transform[] CollectPortalPieceTargets(GameObject runtimePortalRoot)
    {
        var ids = runtimePortalRoot.GetComponentsInChildren<PortalPieceId>(true);
        var sorted = new List<PortalPieceId>(ids);
        sorted.Sort((a, b) => string.CompareOrdinal(a != null ? a.itemId : "", b != null ? b.itemId : ""));

        var result = new List<Transform>();
        foreach (var id in sorted)
        {
            if (id != null && id.transform != null)
                result.Add(id.transform);
        }

        return result.ToArray();
    }

    private void ValidateAssemblyConfiguration()
    {
        int targetCount = portalPieceTargets != null ? portalPieceTargets.Length : 0;
        int sourceCount = floatingPieceSources != null ? floatingPieceSources.Length : 0;

        if (!debugWarnings) return;

        if (targetCount == 0)
            Debug.LogWarning("[PortalAssemblyCinematic] No hay Portal Piece Targets validos. La reconstruccion no tendra piezas reales que activar.", this);

        if (sourceCount == 0)
            Debug.LogWarning("[PortalAssemblyCinematic] No hay Floating Piece Sources; se usaran los targets reales como visual si existen.", this);

        if (targetCount != sourceCount && sourceCount > 0)
            Debug.LogWarning($"[PortalAssemblyCinematic] Cantidades diferentes: targets={targetCount}, sources={sourceCount}. Se intentara asociar por itemId y luego por indice.", this);

        ValidateIds("target", portalPieceTargets);
        ValidateSourceIds();

        if (InventorySystem.I == null)
            Debug.LogWarning("[PortalAssemblyCinematic] InventorySystem.I es null; no se consumiran piezas.", this);

        if (consumePortalCategoryItems && itemDatabase == null)
            Debug.LogWarning("[PortalAssemblyCinematic] ItemDatabase es null; no se podran consumir piezas por categoria Portal.", this);
    }

    private void ValidateIds(string label, Transform[] targets)
    {
        if (targets == null) return;

        var seen = new HashSet<string>();
        for (int i = 0; i < targets.Length; i++)
        {
            Transform target = targets[i];
            if (target == null)
            {
                Debug.LogWarning($"[PortalAssemblyCinematic] {label}[{i}] es null.", this);
                continue;
            }

            string itemId = GetItemId(target.gameObject);
            if (string.IsNullOrWhiteSpace(itemId))
                Debug.LogWarning($"[PortalAssemblyCinematic] {label}[{i}] no tiene PortalPieceId/itemId.", target);
            else if (!seen.Add(itemId))
                Debug.LogWarning($"[PortalAssemblyCinematic] itemId duplicado en {label}: {itemId}", target);
        }
    }

    private void ValidateSourceIds()
    {
        if (floatingPieceSources == null) return;

        var seen = new HashSet<string>();
        for (int i = 0; i < floatingPieceSources.Length; i++)
        {
            GameObject source = floatingPieceSources[i];
            if (source == null) continue;

            string itemId = GetItemId(source);
            if (!string.IsNullOrWhiteSpace(itemId) && !seen.Add(itemId))
                Debug.LogWarning($"[PortalAssemblyCinematic] itemId duplicado en floatingPieceSources: {itemId}", source);
        }
    }

    private void HidePortalTargets()
    {
        if (!hideTargetsBeforeLaunch || portalPieceTargets == null) return;

        foreach (var target in portalPieceTargets)
        {
            if (target != null)
                target.gameObject.SetActive(false);
        }
    }

    private void ConsumeInventoryPieces()
    {
        consumedItemIds.Clear();

        if (InventorySystem.I == null)
            return;

        if (itemIdsToConsume != null)
        {
            foreach (var id in itemIdsToConsume)
                TryConsumeItemId(id);
        }

        if (!consumePortalCategoryItems || itemDatabase == null || itemDatabase.items == null)
        {
            WarnIfNoConsumedItems();
            return;
        }

        foreach (var item in itemDatabase.items)
        {
            if (item == null || item.category != ItemCategory.Portal) continue;
            TryConsumeItemId(item.itemId);
        }

        WarnIfNoConsumedItems();
    }

    private void TryConsumeItemId(string itemId)
    {
        if (string.IsNullOrWhiteSpace(itemId)) return;
        if (!consumedItemIds.Add(itemId)) return;

        int removed = InventorySystem.I.RemoveAll(itemId);
        if (debugWarnings && removed <= 0)
            Debug.LogWarning($"[PortalAssemblyCinematic] Se intento consumir '{itemId}', pero no estaba en inventario.", this);
    }

    private void WarnIfNoConsumedItems()
    {
        if (!debugWarnings) return;
        if (consumedItemIds.Count == 0)
            Debug.LogWarning("[PortalAssemblyCinematic] No se encontro ningun item configurado para consumir.", this);
    }

    private IEnumerator MovePlayerBackNaturally()
    {
        if (playerTransform == null)
            yield break;

        yield return Hold(retreatAnticipationHold);

        bool restoreController = characterController != null && characterController.enabled;
        characterControllerWasEnabled = restoreController;
        if (characterController != null)
            characterController.enabled = false;

        Vector3 start = playerTransform.position;
        Vector3 targetPos = playerRetreatTarget != null
            ? playerRetreatTarget.position
            : playerTransform.position - playerTransform.forward * playerRetreatDistance;

        Transform lookTarget = lookAtAfterRetreat != null ? lookAtAfterRetreat : portalCenter;
        Quaternion? endRotation = GetFlatLookRotation(lookTarget);

        playerTransform.DOKill();
        Vector3 mid = Vector3.Lerp(start, targetPos, 0.5f) + Vector3.up * Mathf.Max(0f, playerRetreatArcHeight);
        var sequence = DOTween.Sequence();
        sequence.Join(playerTransform.DOPath(new[] { mid, targetPos }, Mathf.Max(0.05f, playerRetreatDuration), PathType.CatmullRom).SetEase(Ease.InOutSine));
        if (endRotation.HasValue)
            sequence.Join(playerTransform.DORotateQuaternion(endRotation.Value, Mathf.Max(playerRetreatLookDuration, playerRetreatDuration * 0.75f)).SetEase(Ease.InOutSine));

        yield return sequence.WaitForCompletion();

        if (playerRetreatSettleDuration > 0f)
            yield return playerTransform.DOPunchRotation(playerRetreatSettlePunch, playerRetreatSettleDuration, 5, 0.25f).WaitForCompletion();

        if (characterController != null && restoreController)
            characterController.enabled = true;

        yield return Hold(afterRetreatHold);
    }

    private IEnumerator SpawnFloatingPiecesStaggered()
    {
        CleanupFloatingPiecesOnly();
        BuildFloatingPieceStates();

        if (floatingPieces.Count <= 0)
            yield break;

        Vector3 center = GetSpiritOrbitCenter();
        var revealOrder = BuildRevealOrder(floatingPieces.Count);

        for (int orderIndex = 0; orderIndex < revealOrder.Count; orderIndex++)
        {
            int i = revealOrder[orderIndex];
            FloatingPieceState state = floatingPieces[i];
            CreateFloatingPiece(state, i, center);

            if (state.Root == null) continue;

            PlayOneShot(pieceRevealAudioClip);
            state.Root.transform.localScale = Vector3.one * Mathf.Max(0.001f, pieceRevealStartScale);
            Tween revealTween = state.Root.transform
                .DOScale(Vector3.one * floatingPieceScale, Mathf.Max(0.05f, pieceRevealDuration))
                .SetEase(pieceRevealEase);

            state.TweenHandles.Add(revealTween);

            if (animateFloatingIdle)
                ConfigureFloatingPieceMotion(state);

            if (staggerPieceReveal && pieceRevealDelay > 0f)
                yield return new WaitForSeconds(pieceRevealDelay);
        }

        yield return Hold(afterAllPiecesRevealHold);
    }

    private void BuildFloatingPieceStates()
    {
        floatingPieces.Clear();

        var targetById = BuildTargetMap();
        var sourceById = BuildSourceMap();
        var usedTargets = new HashSet<Transform>();
        int count = Mathf.Max(portalPieceTargets != null ? portalPieceTargets.Length : 0, floatingPieceSources != null ? floatingPieceSources.Length : 0);

        for (int i = 0; i < count; i++)
        {
            Transform target = GetTargetByIndex(i);
            GameObject source = GetSourceByIndex(i);
            string itemId = GetFirstValidItemId(target, source);

            if (!string.IsNullOrWhiteSpace(itemId))
            {
                if (targetById.TryGetValue(itemId, out Transform mappedTarget))
                    target = mappedTarget;

                if (sourceById.TryGetValue(itemId, out GameObject mappedSource))
                    source = mappedSource;
            }

            if (target == null && source != null)
            {
                string sourceId = GetItemId(source);
                if (!string.IsNullOrWhiteSpace(sourceId) && targetById.TryGetValue(sourceId, out Transform mappedTarget))
                    target = mappedTarget;
            }

            if (target == null)
            {
                if (debugWarnings)
                    Debug.LogWarning($"[PortalAssemblyCinematic] Pieza {i} sin target valido; se omitira.", this);
                continue;
            }

            if (!usedTargets.Add(target))
            {
                if (debugWarnings)
                    Debug.LogWarning($"[PortalAssemblyCinematic] Target duplicado para {target.name}; se omitira duplicado.", target);
                continue;
            }

            if (source == null)
                source = target.gameObject;

            floatingPieces.Add(new FloatingPieceState(itemId, source, target));
        }
    }

    private Dictionary<string, Transform> BuildTargetMap()
    {
        var map = new Dictionary<string, Transform>();
        if (portalPieceTargets == null) return map;

        foreach (var target in portalPieceTargets)
        {
            if (target == null) continue;
            string itemId = GetItemId(target.gameObject);
            if (string.IsNullOrWhiteSpace(itemId) || map.ContainsKey(itemId)) continue;
            map.Add(itemId, target);
        }

        return map;
    }

    private Dictionary<string, GameObject> BuildSourceMap()
    {
        var map = new Dictionary<string, GameObject>();
        if (floatingPieceSources == null) return map;

        foreach (var source in floatingPieceSources)
        {
            if (source == null) continue;
            string itemId = GetItemId(source);
            if (string.IsNullOrWhiteSpace(itemId) || map.ContainsKey(itemId)) continue;
            map.Add(itemId, source);
        }

        return map;
    }

    private List<int> BuildRevealOrder(int count)
    {
        var order = new List<int>();
        for (int i = 0; i < count; i++)
            order.Add(i);

        if (!randomizeRevealOrder)
            return order;

        for (int i = 0; i < order.Count; i++)
        {
            int swap = UnityEngine.Random.Range(i, order.Count);
            (order[i], order[swap]) = (order[swap], order[i]);
        }

        return order;
    }

    private void CreateFloatingPiece(FloatingPieceState state, int index, Vector3 center)
    {
        if (state == null || state.Source == null) return;

        GameObject root = new($"PortalPiece_Offering_{index + 1:00}");
        state.Root = root;
        spawnedFloatingPieces.Add(root);

        if (createTransparentOrb)
            CreateOrb(root.transform);

        var model = Instantiate(state.Source, root.transform);
        model.name = state.Source.name + "_Visual";
        model.SetActive(true);
        model.transform.localPosition = Vector3.zero;
        model.transform.localRotation = Quaternion.identity;
        model.transform.localScale = Vector3.one;
        StripRuntimePhysics(model);

        int count = Mathf.Max(1, floatingPieces.Count);
        float angle = (360f / count) * index;
        if (alternateRevealDirection && index % 2 == 1)
            angle *= -1f;

        float radius = orbitRadius + UnityEngine.Random.Range(-orbitRadiusVariation, orbitRadiusVariation);
        float height = orbitHeight + UnityEngine.Random.Range(-orbitHeightVariation, orbitHeightVariation);
        Vector3 offset = new(Mathf.Cos(angle * Mathf.Deg2Rad) * radius, height - orbitHeight, Mathf.Sin(angle * Mathf.Deg2Rad) * radius);

        root.transform.position = center + offset;
        if (randomInitialRotation)
            root.transform.rotation = UnityEngine.Random.rotation;
    }

    private void ConfigureFloatingPieceMotion(FloatingPieceState state)
    {
        if (state == null || state.Root == null) return;

        Transform piece = state.Root.transform;
        float bobHeight = Mathf.Max(0.01f, floatingBobHeight + UnityEngine.Random.Range(-bobHeightVariation, bobHeightVariation));
        float bobDuration = Mathf.Max(0.2f, floatingBobDuration + UnityEngine.Random.Range(-bobDurationVariation, bobDurationVariation));
        float spinDuration = Mathf.Max(0.3f, 2.8f + UnityEngine.Random.Range(-spinSpeedVariation, spinSpeedVariation));
        Vector3 spin = floatingSpinEuler * (alternateSpinDirection && state.IndexIsOdd(floatingPieces) ? -1f : 1f);

        Tween bob = piece.DOMoveY(piece.position.y + bobHeight, bobDuration)
            .SetEase(Ease.InOutSine)
            .SetLoops(-1, LoopType.Yoyo)
            .SetDelay(UnityEngine.Random.Range(0f, 0.18f));

        Tween rotate = piece.DORotate(spin, spinDuration, RotateMode.LocalAxisAdd)
            .SetEase(Ease.Linear)
            .SetLoops(-1);

        state.TweenHandles.Add(bob);
        state.TweenHandles.Add(rotate);
    }

    private IEnumerator SendPiecesFromDialogueNotify()
    {
        float noNotifyTimer = 0f;

        while (nextPieceIndex < floatingPieces.Count)
        {
            if (queuedPieceReleases <= 0)
            {
                if (dialogueDone)
                {
                    if (!releaseRemainingPiecesWhenDialogueEnds)
                    {
                        if (debugWarnings)
                            Debug.LogWarning("[PortalAssemblyCinematic] Assembly Dialogue termino sin suficientes notifies; se usara fallback para evitar bloqueo.", this);

                        if (missingNotifyFallbackDelay > 0f)
                            yield return new WaitForSeconds(missingNotifyFallbackDelay);
                    }

                    queuedPieceReleases = floatingPieces.Count - nextPieceIndex;
                }
                else
                {
                    noNotifyTimer += Time.deltaTime;
                    yield return null;
                    continue;
                }
            }

            noNotifyTimer = 0f;
            queuedPieceReleases--;
            yield return SendPieceToPortal(nextPieceIndex);
            nextPieceIndex++;
            yield return Hold(pieceLaunchDelay);
        }
    }

    private IEnumerator SendAllPiecesToPortal()
    {
        for (int i = 0; i < floatingPieces.Count; i++)
        {
            yield return SendPieceToPortal(i);
            yield return Hold(pieceLaunchDelay);
        }
    }

    private IEnumerator SendPieceToPortal(int index)
    {
        if (index < 0 || index >= floatingPieces.Count)
            yield break;

        FloatingPieceState state = floatingPieces[index];
        if (state == null || state.Root == null || state.Target == null)
            yield break;

        bool finalPiece = IsFinalPiece(index);
        if (finalPiece && emphasizeFinalPiece)
        {
            PlayOneShot(finalPieceAudioClip);
            yield return Hold(finalPiecePreHold);
        }

        yield return PreparePieceForRelease(state, finalPiece);
        yield return LaunchPieceToPortal(state, finalPiece);
        yield return CompletePieceArrival(state, finalPiece);
    }

    private IEnumerator PreparePieceForRelease(FloatingPieceState state, bool finalPiece)
    {
        if (!usePieceChargeMoment || state == null || state.Root == null)
            yield break;

        StopFloatingIdleSafely(state);
        PlayOneShot(pieceChargeAudioClip);

        float chargeMultiplier = finalPiece && emphasizeFinalPiece ? finalPieceChargeMultiplier : 1f;
        float duration = pieceChargeDuration * chargeMultiplier;
        Transform piece = state.Root.transform;
        Vector3 startPos = piece.position;
        Vector3 pullDir = GetSpiritOrbitCenter() - startPos;
        if (pullDir.sqrMagnitude <= 0.001f)
            pullDir = Vector3.up;

        Vector3 pulledPos = startPos + pullDir.normalized * pieceChargePullDistance;
        Vector3 chargeScale = Vector3.one * floatingPieceScale * pieceChargeScaleMultiplier * chargeMultiplier;

        var sequence = DOTween.Sequence();
        sequence.Join(piece.DOMove(pulledPos, duration).SetEase(Ease.InOutSine));
        sequence.Join(piece.DOScale(chargeScale, duration).SetEase(Ease.OutSine));
        if (pieceChargeShakeStrength > 0f)
            sequence.Join(piece.DOShakePosition(duration, pieceChargeShakeStrength, Mathf.Max(1, pieceChargeShakeVibrato), 35f, false, false));

        yield return sequence.WaitForCompletion();
        yield return Hold(afterPieceChargeHold);
    }

    private void StopFloatingIdleSafely(FloatingPieceState state)
    {
        if (state == null) return;

        foreach (var tween in state.TweenHandles)
        {
            if (tween != null && tween.IsActive())
                tween.Kill();
        }

        state.TweenHandles.Clear();
    }

    private IEnumerator LaunchPieceToPortal(FloatingPieceState state, bool finalPiece)
    {
        if (state.Root == null || state.Target == null)
            yield break;

        Transform piece = state.Root.transform;
        Transform target = state.Target;
        target.gameObject.SetActive(false);

        float duration = pieceTravelDuration * (finalPiece && emphasizeFinalPiece ? finalPieceTravelDurationMultiplier : 1f);
        float arc = pieceTravelArcHeight * (finalPiece && emphasizeFinalPiece ? finalPieceArcMultiplier : 1f);
        arc += UnityEngine.Random.Range(-pieceTravelArcVariation, pieceTravelArcVariation);

        Vector3 start = piece.position;
        Vector3 end = target.position;
        Vector3 approachDir = (end - start).sqrMagnitude > 0.001f ? (end - start).normalized : Vector3.forward;
        Vector3 approach = slowDownNearTarget ? end - approachDir * Mathf.Max(0.02f, targetApproachDistance) : end;
        Vector3 middle = Vector3.Lerp(start, approach, 0.52f) + Vector3.up * Mathf.Max(0f, arc);

        var sequence = DOTween.Sequence();
        sequence.Join(piece.DOPath(new[] { middle, approach }, Mathf.Max(0.05f, duration), PathType.CatmullRom).SetEase(pieceTravelEase));
        sequence.Join(piece.DORotate(pieceTravelSpinEuler, Mathf.Max(0.05f, duration), RotateMode.LocalAxisAdd).SetEase(Ease.InOutSine));
        yield return sequence.WaitForCompletion();

        if (slowDownNearTarget)
        {
            var approachSequence = DOTween.Sequence();
            approachSequence.Join(piece.DOMove(end, Mathf.Max(0.05f, targetApproachDuration)).SetEase(Ease.OutSine));
            approachSequence.Join(piece.DORotateQuaternion(target.rotation, Mathf.Max(0.05f, targetApproachDuration)).SetEase(Ease.OutSine));
            yield return approachSequence.WaitForCompletion();
        }
    }

    private IEnumerator CompletePieceArrival(FloatingPieceState state, bool finalPiece)
    {
        if (state.Target == null)
            yield break;

        Transform target = state.Target;
        target.gameObject.SetActive(true);
        target.SetPositionAndRotation(target.position, target.rotation);

        float punchMultiplier = finalPiece && emphasizeFinalPiece ? finalPieceArrivalPunchMultiplier : 1f;
        PunchTarget(target, targetArrivalPunchScale * punchMultiplier, targetArrivalPunchDuration);
        PlayOneShot(arrivalAudioClip);

        if (arrivalCameraPulse)
            yield return CameraPunch(arrivalCameraPulseStrength * punchMultiplier, targetArrivalPunchDuration);

        if (state.Root != null)
            state.Root.SetActive(false);

        yield return Hold(targetArrivalSettleDuration);

        if (finalPiece)
        {
            onFinalPiecePlaced?.Invoke();
            yield return Hold(finalPieceArrivalHold);
        }
        else
        {
            yield return Hold(afterPieceArrivesHold);
        }
    }

    private void PunchTarget(Transform target, float scale, float duration)
    {
        if (target == null || scale <= 0f || duration <= 0f) return;

        Tween tween = target.DOPunchScale(Vector3.one * scale, duration, 8, 0.35f);
        cinematicTweens.Add(tween);
    }

    private IEnumerator ActivatePortalFinale(GameObject runtimePortalRoot)
    {
        yield return FrameTarget(portalCenter, assemblyRecenterDuration, portalFocusVerticalOffset);
        yield return Hold(beforePortalActivationHold);
        yield return CameraPunch(optionalCameraPunch, optionalCameraPunchDuration);
        yield return Hold(portalEnergyBuildUpDuration);

        PlayOneShot(portalActivationAudioClip);

        if (rebuildSequence != null)
            rebuildSequence.ActivateAfterExternalAssembly(runtimePortalRoot);

        onPortalActivated?.Invoke();

        yield return CameraPunch(portalActivationCameraPunch, portalActivationCameraPunchDuration);
        yield return Hold(afterPortalActivationHold);
        yield return Hold(finalObservationHold);
    }

    private IEnumerator FinalPlayerReaction()
    {
        if (!useFinalPlayerReaction)
            yield break;

        Transform target = finalLookTarget != null ? finalLookTarget : portalCenter;
        yield return SoftLookAt(target, finalLookDuration);
        yield return CameraSwayOnce(finalReactionCameraOffset, finalReactionDuration);
    }

    private void StartAssemblyDialogue()
    {
        if (dialogueSystem == null || assemblyDialogue == null) return;

        SubscribeDialogueEvents();
        dialogueSystem.StartDialogue(assemblyDialogue, spiritAnchor);
        SetPlayerControl(false);
    }

    private void SubscribeDialogueEvents()
    {
        if (dialogueSystem == null || subscribedDialogueEvents) return;

        dialogueSystem.OnDialogueEnded += HandleDialogueEnded;
        dialogueSystem.OnLineNotify += HandleLineNotify;
        subscribedDialogueEvents = true;
    }

    private void UnsubscribeDialogueEvents()
    {
        if (dialogueSystem == null || !subscribedDialogueEvents) return;

        dialogueSystem.OnDialogueEnded -= HandleDialogueEnded;
        dialogueSystem.OnLineNotify -= HandleLineNotify;
        subscribedDialogueEvents = false;
    }

    private void HandleDialogueEnded(DialogueAsset ended)
    {
        if (ended != assemblyDialogue) return;

        dialogueDone = true;
        UnsubscribeDialogueEvents();

        if (running && !piecesDone)
            SetPlayerControl(false);
    }

    private void HandleLineNotify(DialogueLine line)
    {
        if (!running || piecesDone || line == null) return;
        if (line.notifyType != DialogueNotifyType.CinematicEvent) return;
        if (!string.Equals(line.notifyKey, pieceReleaseNotifyKey, StringComparison.Ordinal)) return;

        queuedPieceReleases += Mathf.Max(1, line.notifyAmount);
    }

    private IEnumerator WaitForAssemblyDialogue()
    {
        while (!dialogueDone)
            yield return null;
    }

    private IEnumerator SoftLookAt(Transform target, float duration)
    {
        yield return FrameTarget(target, duration, portalFocusVerticalOffset);
    }

    private IEnumerator FrameAssemblyFocus(float duration)
    {
        Vector3 point;
        if (assemblyFocusTarget != null)
        {
            point = assemblyFocusTarget.position;
        }
        else if (spiritAnchor != null && portalCenter != null)
        {
            point = Vector3.Lerp(spiritAnchor.position, portalCenter.position, 0.5f);
        }
        else if (portalCenter != null)
        {
            point = portalCenter.position;
        }
        else if (spiritAnchor != null)
        {
            point = spiritAnchor.position;
        }
        else
        {
            yield break;
        }

        point += Vector3.up * assemblyFocusVerticalOffset;
        yield return FrameWorldPoint(point, duration);
    }

    private IEnumerator FrameTarget(Transform target, float duration, float verticalOffset)
    {
        if (target == null)
            yield break;

        yield return FrameWorldPoint(target.position + Vector3.up * verticalOffset, duration);
    }

    private IEnumerator FrameWorldPoint(Vector3 point, float duration)
    {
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

    private bool TryGetFramingRotations(
        Vector3 point,
        out Quaternion bodyRotation,
        out Quaternion pivotRotation)
    {
        bodyRotation = playerTransform != null ? playerTransform.rotation : Quaternion.identity;
        pivotRotation = cameraPivot != null ? cameraPivot.localRotation : Quaternion.identity;
        if (playerTransform == null)
            return false;

        Vector3 bodyDirection = point - playerTransform.position;
        Vector3 flatDirection = new(bodyDirection.x, 0f, bodyDirection.z);
        if (flatDirection.sqrMagnitude <= 0.001f)
            return false;

        bodyRotation = Quaternion.LookRotation(flatDirection.normalized, Vector3.up);

        Vector3 cameraOrigin = cameraPivot != null ? cameraPivot.position : playerTransform.position;
        Vector3 cameraDirection = point - cameraOrigin;
        float horizontalDistance = new Vector2(cameraDirection.x, cameraDirection.z).magnitude;
        float pitch = -Mathf.Atan2(cameraDirection.y, Mathf.Max(0.001f, horizontalDistance)) * Mathf.Rad2Deg;
        pivotRotation = Quaternion.Euler(pitch, 0f, 0f);
        return true;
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

    private IEnumerator CameraSwayOnce(Vector3 offsetEuler, float duration)
    {
        Transform target = GetCameraMotionTarget();
        if (target == null || duration <= 0f)
            yield break;

        Vector3 start = target.localEulerAngles;
        float half = Mathf.Max(0.05f, duration * 0.5f);
        yield return target.DOLocalRotate(start + offsetEuler, half).SetEase(Ease.InOutSine).WaitForCompletion();
        yield return target.DOLocalRotate(start, half).SetEase(Ease.InOutSine).WaitForCompletion();
    }

    private IEnumerator CameraPunch(Vector3 punch, float duration)
    {
        Transform target = GetCameraMotionTarget();
        if (target == null || duration <= 0f)
            yield break;

        yield return target.DOPunchRotation(punch, duration, 5, 0.28f).WaitForCompletion();
    }

    private Transform GetCameraMotionTarget()
    {
        if (cameraPunchTarget != null)
            return cameraPunchTarget;

        if (cinematicCamera != null)
            return cinematicCamera.transform;

        return cameraPivot;
    }

    private GameObject GetSourceByIndex(int index)
    {
        if (floatingPieceSources != null && index >= 0 && index < floatingPieceSources.Length)
            return floatingPieceSources[index];

        return null;
    }

    private Transform GetTargetByIndex(int index)
    {
        if (portalPieceTargets != null && index >= 0 && index < portalPieceTargets.Length)
            return portalPieceTargets[index];

        return null;
    }

    private string GetFirstValidItemId(Transform target, GameObject source)
    {
        string targetId = target != null ? GetItemId(target.gameObject) : "";
        if (!string.IsNullOrWhiteSpace(targetId))
            return targetId;

        return source != null ? GetItemId(source) : "";
    }

    private string GetItemId(GameObject go)
    {
        if (go == null) return "";

        var id = go.GetComponent<PortalPieceId>();
        if (id == null)
            id = go.GetComponentInChildren<PortalPieceId>(true);

        return id != null ? id.itemId : "";
    }

    private Vector3 GetSpiritOrbitCenter()
    {
        Transform anchor = spiritAnchor != null ? spiritAnchor : transform;
        return anchor.position + Vector3.up * orbitHeight;
    }

    private bool IsFinalPiece(int index)
    {
        return index >= floatingPieces.Count - 1;
    }

    private void CreateOrb(Transform parent)
    {
        var orb = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        orb.name = "TransparentOrb";
        orb.transform.SetParent(parent, false);
        orb.transform.localScale = Vector3.one * orbScale;

        var collider = orb.GetComponent<Collider>();
        if (collider != null)
            Destroy(collider);

        var renderer = orb.GetComponent<Renderer>();
        if (renderer != null)
            renderer.sharedMaterial = ResolveOrbMaterial();
    }

    private Material ResolveOrbMaterial()
    {
        if (orbMaterial != null)
            return orbMaterial;

        if (runtimeOrbMaterial != null)
            return runtimeOrbMaterial;

        var shader = Shader.Find("Universal Render Pipeline/Unlit");
        if (shader == null)
            shader = Shader.Find("Standard");

        runtimeOrbMaterial = new Material(shader)
        {
            color = orbColor
        };

        if (runtimeOrbMaterial.HasProperty("_Surface"))
            runtimeOrbMaterial.SetFloat("_Surface", 1f);

        if (runtimeOrbMaterial.HasProperty("_Blend"))
            runtimeOrbMaterial.SetFloat("_Blend", 0f);

        runtimeOrbMaterial.renderQueue = 3000;
        runtimeOrbMaterialCreated = true;
        return runtimeOrbMaterial;
    }

    private void StripRuntimePhysics(GameObject model)
    {
        foreach (var col in model.GetComponentsInChildren<Collider>(true))
            col.enabled = false;

        foreach (var rb in model.GetComponentsInChildren<Rigidbody>(true))
        {
            rb.isKinematic = true;
            rb.useGravity = false;
        }

        foreach (var ps in model.GetComponentsInChildren<ParticleSystem>(true))
        {
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            ps.gameObject.SetActive(false);
        }

        foreach (var locator in model.GetComponentsInChildren<PieceLocator>(true))
            if (locator != null)
                locator.Deactivate();
    }

    private IEnumerator Hold(float seconds)
    {
        if (seconds > 0f)
            yield return new WaitForSeconds(seconds);
    }

    private void SetupCamera(bool active)
    {
        if (cinematicCamera == null) return;

        if (active)
        {
            if (!cameraActive)
            {
                previousCameraPriority = cinematicCamera.Priority;
                cameraActive = true;
            }

            cinematicCamera.Priority = cinematicCameraPriority;
        }
        else if (cameraActive)
        {
            cinematicCamera.Priority = previousCameraPriority;
            cameraActive = false;
        }
    }

    private void SetPlayerControl(bool enabled)
    {
        if (playerController == null)
            return;

        if (!enabled)
            playerControlWasLockedByThis = true;

        playerController.SetControlLocked(PlayerControlLockReason.Cinematic, !enabled);
    }

    private void RestorePlayerState()
    {
        if (characterController != null && characterControllerWasEnabled)
            characterController.enabled = true;

        if (restorePlayerControl && playerControlWasLockedByThis && playerController != null)
            playerController.SetControlLocked(PlayerControlLockReason.Cinematic, false);

        playerControlWasLockedByThis = false;
    }

    private void PlayOneShot(AudioClip clip)
    {
        if (audioSource != null && clip != null)
            audioSource.PlayOneShot(clip);
    }

    private void CleanupCinematicState(bool interrupted)
    {
        UnsubscribeDialogueEvents();
        KillCinematicTweens();
        CleanupFloatingPiecesOnly();

        if (restoreCameraOnCleanup)
            SetupCamera(false);

        RestorePlayerState();

        if (interrupted && debugWarnings)
            Debug.LogWarning("[PortalAssemblyCinematic] Limpieza ejecutada por interrupcion/desactivacion.", this);
    }

    private void KillCinematicTweens()
    {
        for (int i = cinematicTweens.Count - 1; i >= 0; i--)
        {
            Tween tween = cinematicTweens[i];
            if (tween != null && tween.IsActive())
                tween.Kill();
        }

        cinematicTweens.Clear();
    }

    private void CleanupFloatingPiecesOnly()
    {
        foreach (var state in floatingPieces)
            StopFloatingIdleSafely(state);

        foreach (var go in spawnedFloatingPieces)
        {
            if (go == null) continue;
            go.transform.DOKill();
            Destroy(go);
        }

        spawnedFloatingPieces.Clear();
        floatingPieces.Clear();
    }

    private void OnDisable()
    {
        if (!running && !subscribedDialogueEvents)
            return;

        if (cleanupFloatingPiecesOnDisable)
            CleanupCinematicState(true);

        running = false;
    }

    private void OnDestroy()
    {
        CleanupCinematicState(true);

        if (runtimeOrbMaterialCreated && runtimeOrbMaterial != null)
        {
            Destroy(runtimeOrbMaterial);
            runtimeOrbMaterial = null;
            runtimeOrbMaterialCreated = false;
        }
    }

    private void OnValidate()
    {
        if (!useGentleTimingMinimums) return;

        playerRetreatDuration = Mathf.Max(playerRetreatDuration, 1.15f);
        preLaunchHold = Mathf.Max(preLaunchHold, 1f);
        pieceLaunchDelay = Mathf.Max(pieceLaunchDelay, 0.35f);
        pieceTravelDuration = Mathf.Max(pieceTravelDuration, 1.45f);
        initialHold = Mathf.Max(initialHold, 0.35f);
        afterRetreatHold = Mathf.Max(afterRetreatHold, 0.65f);
        afterPieceArrivesHold = Mathf.Max(afterPieceArrivesHold, 0.3f);
        beforePortalActivationHold = Mathf.Max(beforePortalActivationHold, 0.85f);
        afterPortalActivationHold = Mathf.Max(afterPortalActivationHold, 0.9f);
        pieceRevealDuration = Mathf.Max(pieceRevealDuration, 0.35f);
        pieceChargeDuration = Mathf.Max(pieceChargeDuration, 0.35f);
    }

    private sealed class FloatingPieceState
    {
        public readonly string ItemId;
        public readonly GameObject Source;
        public readonly Transform Target;
        public readonly List<Tween> TweenHandles = new();
        public GameObject Root;

        public FloatingPieceState(string itemId, GameObject source, Transform target)
        {
            ItemId = itemId;
            Source = source;
            Target = target;
        }

        public bool IndexIsOdd(List<FloatingPieceState> list)
        {
            return list != null && list.IndexOf(this) % 2 == 1;
        }
    }
}
