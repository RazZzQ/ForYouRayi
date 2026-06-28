using UnityEngine;
using UnityEngine.Serialization;

public class SpiritGuideNPC : MonoBehaviour, IInteractable, IHoverable
{
    [Header("Refs")]
    [SerializeField] private DialogueSystem dialogueSystem;
    [SerializeField] private Transform headAnchor;
    [FormerlySerializedAs("IC")]
    [SerializeField] private IntroController introController;
    [SerializeField] private World1FlowController world1Flow;

    [Header("Collect Quest")]
    [SerializeField] private QuestDefinition questToStart;
    [SerializeField] private bool giveQuestOnlyOnce = true;

    [Header("Portal Intro Gate")]
    [SerializeField] private bool requirePortalIntroStarted = true;
    [SerializeField] private DialogueAsset beforePortalIntroDialogue;

    [Header("Return Quest")]
    [SerializeField] private QuestDefinition returnToSpiritQuest;
    [SerializeField] private string returnInteractKey = "npc_guide_return";

    [Header("Dialogues")]
    [SerializeField] private DialogueAsset introDialogue;
    [SerializeField] private DialogueAsset missingPiecesDialogue;
    [SerializeField] private DialogueAsset completedDialogue;

    [Header("Portal Assembly Cinematic")]
    [SerializeField] private CinematicDirector cinematicDirector;
    [SerializeField] private string portalAssemblyCinematicId = "portal_assembly";

    [Header("Audio")]
    [SerializeField] private AudioSource music;
    [SerializeField] private AudioClip clip;

    [Header("State")]
    [SerializeField] private bool questGiven;
    [SerializeField] private bool portalAssemblyStarted;

    private DialogueAsset pendingEndHook;
    private bool subscribedToQuestManager;

    private void Awake()
    {
        if (dialogueSystem == null)
            dialogueSystem = FindFirstObjectByType<DialogueSystem>();
    }

    private void OnEnable()
    {
        if (dialogueSystem != null)
            dialogueSystem.OnDialogueEnded += HandleDialogueEnded;

        TrySubscribeQuestManager();
    }

    private void OnDisable()
    {
        if (dialogueSystem != null)
            dialogueSystem.OnDialogueEnded -= HandleDialogueEnded;

        if (QuestManager.I != null && subscribedToQuestManager)
            QuestManager.I.OnQuestCompleted -= HandleQuestCompleted;

        subscribedToQuestManager = false;
    }

    private void Update()
    {
        TrySubscribeQuestManager();
    }

    public string GetHoverName() => "Espiritu";

    public void GiveCollectQuestFromCinematic()
    {
        StartCollectQuestIfNeeded();
        questGiven = true;
    }

    public void Interact()
    {
        if (dialogueSystem == null) return;
        if (dialogueSystem.IsRunning) return;
        if (portalAssemblyStarted) return;

        if (world1Flow == null)
            world1Flow = FindFirstObjectByType<World1FlowController>();
        if (world1Flow != null && !world1Flow.CanInteractWithSpirit())
            return;

        if (requirePortalIntroStarted && !HasPortalIntroStarted())
        {
            if (beforePortalIntroDialogue != null)
                dialogueSystem.StartDialogue(beforePortalIntroDialogue, headAnchor);

            return;
        }

        if (!questGiven)
        {
            pendingEndHook = introDialogue;
            dialogueSystem.StartDialogue(introDialogue, headAnchor);
            return;
        }

        if (QuestManager.I == null || QuestManager.I.ActiveQuest == null)
        {
            dialogueSystem.StartDialogue(missingPiecesDialogue, headAnchor);
            return;
        }

        if (returnToSpiritQuest != null && QuestManager.I.ActiveQuest == returnToSpiritQuest)
        {
            CompleteReturnQuestObjective();
            pendingEndHook = completedDialogue;
            dialogueSystem.StartDialogue(completedDialogue, headAnchor);
            return;
        }

        if (QuestManager.I.ActiveQuest == questToStart)
        {
            if (IsQuestCompleted(questToStart) && returnToSpiritQuest == null)
            {
                pendingEndHook = completedDialogue;
                dialogueSystem.StartDialogue(completedDialogue, headAnchor);
            }
            else
            {
                dialogueSystem.StartDialogue(missingPiecesDialogue, headAnchor);
            }

            return;
        }

        dialogueSystem.StartDialogue(missingPiecesDialogue, headAnchor);
    }

    private void HandleDialogueEnded(DialogueAsset ended)
    {
        if (ended == null) return;
        if (ended != pendingEndHook) return;

        var hook = pendingEndHook;
        pendingEndHook = null;

        if (hook == introDialogue)
        {
            StartCollectQuestIfNeeded();
            questGiven = true;
            return;
        }

        if (hook == completedDialogue)
            ActivatePortalAssembly();
    }

    private void HandleQuestCompleted()
    {
        if (portalAssemblyStarted) return;
        if (QuestManager.I == null) return;
        if (returnToSpiritQuest == null) return;
        if (QuestManager.I.ActiveQuest != questToStart) return;

        QuestManager.I.StartQuest(returnToSpiritQuest);
    }

    private void StartCollectQuestIfNeeded()
    {
        if (QuestManager.I == null || questToStart == null) return;
        if (requirePortalIntroStarted && !HasPortalIntroStarted()) return;
        if (giveQuestOnlyOnce && questGiven) return;
        if (QuestManager.I.ActiveQuest == questToStart) return;

        QuestManager.I.StartQuest(questToStart);
        world1Flow?.NotifyCollectQuestStarted();
    }

    private bool HasPortalIntroStarted()
    {
        return introController != null && introController.HasStarted && introController.spawnedPortal != null;
    }

    private void CompleteReturnQuestObjective()
    {
        if (QuestManager.I == null) return;
        if (string.IsNullOrWhiteSpace(returnInteractKey)) return;

        QuestManager.I.NotifyInteract(returnInteractKey);
    }

    private void TrySubscribeQuestManager()
    {
        if (subscribedToQuestManager) return;
        if (QuestManager.I == null) return;

        QuestManager.I.OnQuestCompleted += HandleQuestCompleted;
        subscribedToQuestManager = true;
    }

    private void ActivatePortalAssembly()
    {
        if (portalAssemblyStarted) return;

        if (world1Flow != null && !world1Flow.CanStartPortalAssembly)
        {
            Debug.LogWarning("[SpiritGuideNPC] El flujo del Mundo 1 aun no permite reconstruir el portal.", this);
            return;
        }

        if (introController == null || introController.spawnedPortal == null)
        {
            Debug.LogWarning("[SpiritGuideNPC] IntroController o spawnedPortal no estan disponibles");
            return;
        }

        if (cinematicDirector == null)
            cinematicDirector = FindFirstObjectByType<CinematicDirector>();

        if (cinematicDirector != null && cinematicDirector.TryPlay(portalAssemblyCinematicId, introController.spawnedPortal))
        {
            portalAssemblyStarted = true;
            world1Flow?.NotifyPortalAssemblyStarted();
            PlayPortalMusic();
            return;
        }

        var rebuildSequence = introController.spawnedPortal.GetComponentInChildren<PortalRebuildSequence>(true);
        if (rebuildSequence != null)
        {
            portalAssemblyStarted = true;
            world1Flow?.NotifyPortalAssemblyStarted();
            rebuildSequence.Play(introController.spawnedPortal);
            PlayPortalMusic();
            return;
        }

        Debug.LogWarning("[SpiritGuideNPC] No se encontro CinematicDirector ni PortalRebuildSequence para reconstruir el portal");
    }

    private void PlayPortalMusic()
    {
        if (music == null || clip == null) return;

        music.clip = clip;
        music.Play();
    }

    private bool IsQuestCompleted(QuestDefinition quest)
    {
        if (QuestManager.I == null || quest == null) return false;
        if (QuestManager.I.ActiveQuest != quest) return false;

        for (int i = 0; i < quest.objectives.Count; i++)
        {
            var objective = quest.objectives[i];
            if (objective.optional) continue;
            if (!QuestManager.I.IsObjectiveDone(i)) return false;
        }

        return true;
    }
}
