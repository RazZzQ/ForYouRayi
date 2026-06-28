using System.Collections;
using System.Collections.Generic;
using DG.Tweening;
using TMPro;
using UnityEngine;
using UnityEngine.Events;

public enum PortalPieceState
{
    Locked,
    Unlocking,
    Unlocked,
    Collected
}

[System.Serializable]
public class PieceUnlockStep
{
    [Tooltip("Vacio usa un minijuego aleatorio compatible con Context Tag.")]
    public string miniGameId;
    public string contextTag = "portal_common";
    [Range(1, 10)] public int difficulty = 1;
    public bool randomizeDifficultyFromImportance = true;
    public bool restartSequenceOnFail;
    public string progressLabel;
}

public class PortalPieceRuntime : MonoBehaviour, IInteractable, IHoverable
{
    private static readonly HashSet<string> CollectedThisSession = new();

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetSessionState()
    {
        CollectedThisSession.Clear();
    }

    [Header("Identity")]
    public string itemId;
    public ItemDatabase database;

    [Header("Runtime Refs")]
    public PortalScatterPieceRuntime scatter;
    public PieceLocator locator;
    [SerializeField] private World1FlowController world1Flow;
    [SerializeField] private WorldRestorationController worldRestoration;

    [Header("Audio")]
    public AudioSource audioSource;
    public AudioClip pickupSound;
    [SerializeField] private AudioClip unlockStepSound;
    [SerializeField] private AudioClip unlockedSound;

    [Header("Legacy State")]
    [Tooltip("Se conserva para compatibilidad. El estado real se muestra en Piece State.")]
    public bool locked = true;

    [Header("Piece State")]
    [SerializeField] private PortalPieceState pieceState = PortalPieceState.Locked;
    [SerializeField] private bool preventDuplicateCollection = true;

    [Header("Unlock Sequence")]
    [SerializeField] private List<PieceUnlockStep> unlockSequence = new();
    [SerializeField] private float delayBetweenSteps = 0.45f;
    [SerializeField] private bool keepCompletedStepsAfterFailure = true;
    [SerializeField] private TMP_Text sequenceProgressText;

    [Header("Locator")]
    public Color locatorColor = Color.cyan;
    [Tooltip("Mantiene el locator cuando ya se desbloqueo pero aun no se recoge.")]
    public bool locatorWhenUnlocked = true;

    [Header("Feedback Events")]
    public UnityEvent onUnlockStarted;
    public UnityEvent onUnlockStepCompleted;
    public UnityEvent onUnlocked;
    public UnityEvent onCollected;

    public PortalPieceState State => pieceState;
    public int CurrentUnlockStep => currentStepIndex;
    public int UnlockStepCount => Mathf.Max(1, unlockSequence.Count);

    private int currentStepIndex;
    private bool miniGamePending;
    private Coroutine nextStepRoutine;

    private void Awake()
    {
        if (locator == null)
            locator = GetComponentInChildren<PieceLocator>(true);

        if (world1Flow == null)
            world1Flow = FindFirstObjectByType<World1FlowController>();
        if (worldRestoration == null)
            worldRestoration = FindFirstObjectByType<WorldRestorationController>();

        pieceState = locked ? PortalPieceState.Locked : PortalPieceState.Unlocked;
    }

    private void Start()
    {
        if (preventDuplicateCollection && HasAlreadyBeenCollected())
        {
            pieceState = PortalPieceState.Collected;
            gameObject.SetActive(false);
            return;
        }

        ApplyStateVisuals();
        UpdateSequenceProgressText();
    }

    public string GetHoverName()
    {
        ItemDefinition definition = database != null ? database.Get(itemId) : null;
        string displayName = definition != null ? definition.displayName : "Fragmento";

        if (pieceState == PortalPieceState.Unlocking && UnlockStepCount > 1)
            return $"{displayName} ({currentStepIndex + 1}/{UnlockStepCount})";

        return displayName;
    }

    public void Interact()
    {
        if (pieceState == PortalPieceState.Collected || miniGamePending)
            return;

        if (world1Flow != null && !world1Flow.CanInteractWithPieces)
        {
            Debug.LogWarning(
                $"[PortalPieceRuntime] '{itemId}' no se puede usar durante {world1Flow.CurrentState}.",
                this
            );
            return;
        }

        if (pieceState == PortalPieceState.Unlocked)
        {
            Collect();
            return;
        }

        BeginCurrentUnlockStep();
    }

    public void Unlock()
    {
        if (pieceState == PortalPieceState.Collected)
            return;

        SetState(PortalPieceState.Unlocked);
        currentStepIndex = UnlockStepCount;

        if (scatter != null)
            scatter.HideLockCompletely();
        if (locator != null)
            locator.Deactivate();

        PlayClip(unlockedSound);
        onUnlocked?.Invoke();
        UpdateSequenceProgressText();
    }

    public void ConfigureUnlockSequence(
        IReadOnlyList<PieceUnlockStep> steps,
        float stepDelay,
        bool keepCompletedSteps)
    {
        unlockSequence.Clear();
        if (steps != null)
        {
            for (int i = 0; i < steps.Count; i++)
                if (steps[i] != null)
                    unlockSequence.Add(steps[i]);
        }

        delayBetweenSteps = Mathf.Max(0f, stepDelay);
        keepCompletedStepsAfterFailure = keepCompletedSteps;
        currentStepIndex = 0;
        UpdateSequenceProgressText();
    }

    private void BeginCurrentUnlockStep()
    {
        if (MiniGameManager.I == null)
        {
            Debug.LogWarning("[PortalPieceRuntime] MiniGameManager no esta disponible.", this);
            SetLocatorIdleState();
            return;
        }

        if (MiniGameManager.I.IsRunning)
            return;

        if (pieceState == PortalPieceState.Locked)
        {
            SetState(PortalPieceState.Unlocking);
            onUnlockStarted?.Invoke();
        }

        miniGamePending = true;
        if (locator != null)
            locator.Deactivate();

        PieceUnlockStep step = GetCurrentStep();
        MiniGameContext context = BuildContextForPiece(step);

        System.Action<float> reportProgress = progress01 =>
        {
            float totalProgress = (currentStepIndex + Mathf.Clamp01(progress01)) / UnlockStepCount;
            if (scatter != null)
                scatter.SetLocked(1f - totalProgress);
        };

        System.Action<MiniGameResult> complete = HandleMiniGameFinished;
        if (step != null && !string.IsNullOrWhiteSpace(step.miniGameId))
            MiniGameManager.I.Play(step.miniGameId, context, reportProgress, complete);
        else
            MiniGameManager.I.PlayRandom(context, reportProgress, complete);

        if (!MiniGameManager.I.IsRunning)
        {
            miniGamePending = false;
            SetState(PortalPieceState.Locked);
            SetLocatorIdleState();
        }
    }

    private void HandleMiniGameFinished(MiniGameResult result)
    {
        miniGamePending = false;

        if (result == MiniGameResult.Success)
        {
            currentStepIndex++;
            PlayClip(unlockStepSound);
            onUnlockStepCompleted?.Invoke();
            UpdateSequenceProgressText();

            if (currentStepIndex >= UnlockStepCount)
            {
                Unlock();
                SetLocatorIdleState();
                return;
            }

            if (scatter != null)
                scatter.SetLocked(1f - (float)currentStepIndex / UnlockStepCount);

            nextStepRoutine = StartCoroutine(BeginNextStepAfterDelay());
            return;
        }

        PieceUnlockStep failedStep = GetCurrentStep();
        bool restartAll = !keepCompletedStepsAfterFailure ||
                          (failedStep != null && failedStep.restartSequenceOnFail);
        if (restartAll)
            currentStepIndex = 0;

        SetState(PortalPieceState.Locked);
        if (scatter != null)
            scatter.SetLocked(1f - (float)currentStepIndex / UnlockStepCount);

        UpdateSequenceProgressText();
        SetLocatorIdleState();
    }

    private IEnumerator BeginNextStepAfterDelay()
    {
        if (delayBetweenSteps > 0f)
            yield return new WaitForSeconds(delayBetweenSteps);

        nextStepRoutine = null;
        BeginCurrentUnlockStep();
    }

    private void Collect()
    {
        if (InventorySystem.I == null)
        {
            Debug.LogWarning("[PortalPieceRuntime] InventorySystem no esta disponible.", this);
            SetLocatorIdleState();
            return;
        }

        if (preventDuplicateCollection && HasAlreadyBeenCollected())
        {
            SetState(PortalPieceState.Collected);
            gameObject.SetActive(false);
            return;
        }

        SetState(PortalPieceState.Collected);
        CollectedThisSession.Add(itemId);

        locator?.Deactivate();
        scatter?.HideLockCompletely();
        PlayClip(pickupSound);

        InventorySystem.I.AddItem(itemId, 1);
        QuestManager.I?.NotifyCollect("portal_piece", 1);
        worldRestoration?.NotifyPieceCollected(itemId);
        onCollected?.Invoke();

        transform.DOKill();
        transform.DOScale(0f, 0.35f).SetEase(Ease.InBack);
        Destroy(gameObject, 0.4f);
    }

    private PieceUnlockStep GetCurrentStep()
    {
        if (unlockSequence == null || unlockSequence.Count == 0)
            return null;

        int index = Mathf.Clamp(currentStepIndex, 0, unlockSequence.Count - 1);
        return unlockSequence[index];
    }

    private MiniGameContext BuildContextForPiece(PieceUnlockStep step)
    {
        ItemDefinition definition = database != null ? database.Get(itemId) : null;
        int importance = definition != null ? definition.importance : 1;

        int difficulty;
        string tag;
        if (step != null)
        {
            tag = string.IsNullOrWhiteSpace(step.contextTag)
                ? (importance >= 4 ? "portal_key" : "portal_common")
                : step.contextTag;

            if (step.randomizeDifficultyFromImportance)
            {
                var band = DifficultySelector.PickBand(importance);
                difficulty = DifficultySelector.PickDifficulty10(band);
            }
            else
            {
                difficulty = Mathf.Clamp(step.difficulty, 1, 10);
            }
        }
        else
        {
            var band = DifficultySelector.PickBand(importance);
            difficulty = DifficultySelector.PickDifficulty10(band);
            tag = importance >= 4 ? "portal_key" : "portal_common";
        }

        return new MiniGameContext
        {
            contextTag = tag,
            difficulty = difficulty,
            player = null,
            targetId = itemId,
            stepIndex = currentStepIndex,
            stepCount = UnlockStepCount
        };
    }

    private bool HasAlreadyBeenCollected()
    {
        if (string.IsNullOrWhiteSpace(itemId))
            return false;

        return CollectedThisSession.Contains(itemId) ||
               (InventorySystem.I != null && InventorySystem.I.HasItem(itemId));
    }

    private void SetState(PortalPieceState state)
    {
        pieceState = state;
        locked = state == PortalPieceState.Locked || state == PortalPieceState.Unlocking;
        ApplyStateVisuals();
    }

    private void ApplyStateVisuals()
    {
        if (pieceState == PortalPieceState.Unlocked || pieceState == PortalPieceState.Collected)
            scatter?.HideLockCompletely();

        SetLocatorIdleState();
    }

    private void SetLocatorIdleState()
    {
        if (locator == null)
            return;

        if (pieceState == PortalPieceState.Unlocking || pieceState == PortalPieceState.Collected)
        {
            locator.Deactivate();
            return;
        }

        if (pieceState == PortalPieceState.Unlocked && !locatorWhenUnlocked)
        {
            locator.Deactivate();
            return;
        }

        locator.Activate(locatorColor);
    }

    private void UpdateSequenceProgressText()
    {
        if (sequenceProgressText == null)
            return;

        if (pieceState == PortalPieceState.Unlocked)
        {
            sequenceProgressText.text = "Sello liberado";
            return;
        }

        PieceUnlockStep step = GetCurrentStep();
        string label = step != null && !string.IsNullOrWhiteSpace(step.progressLabel)
            ? step.progressLabel
            : "Sello";
        sequenceProgressText.text = $"{label} {Mathf.Min(currentStepIndex + 1, UnlockStepCount)}/{UnlockStepCount}";
    }

    private void PlayClip(AudioClip clip)
    {
        if (audioSource != null && clip != null)
            audioSource.PlayOneShot(clip);
    }
}
