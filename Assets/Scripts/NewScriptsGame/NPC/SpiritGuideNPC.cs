using Unity.Cinemachine;
using Unity.VisualScripting;
using UnityEngine;

public class SpiritGuideNPC : MonoBehaviour, IInteractable, IHoverable
{
    [Header("Refs")]
    [SerializeField] private DialogueSystem dialogueSystem;
    [SerializeField] private Transform headAnchor; // para world bubble (puede ser la cabeza del espíritu)
    [SerializeField] private IntroController IC;

    [Header("Quest")]
    [SerializeField] private QuestDefinition questToStart;
    [SerializeField] private bool giveQuestOnlyOnce = true;

    [Header("Dialogues")]
    [SerializeField] private DialogueAsset introDialogue;          // primer diálogo (te explica + te da misión)
    [SerializeField] private DialogueAsset missingPiecesDialogue;  // si vuelves sin completar
    [SerializeField] private DialogueAsset completedDialogue;      // si vuelves con todo

    [Header("Portal Assembly (optional)")]
    [SerializeField] private GameObject portalFixedToEnable; // portal final (inactivo)
    [SerializeField] private Animator portalAnimator;        // animator del portal final
    [SerializeField] private string portalAssembleTrigger = "Assemble";

    public AudioSource music;
    public AudioClip clip;
    [Header("State")]
    [SerializeField] private bool questGiven;


    private DialogueAsset pendingEndHook; // diálogo que estamos esperando que termine

    private void Awake()
    {
        if (!dialogueSystem)
            dialogueSystem = FindFirstObjectByType<DialogueSystem>();
    }

    private void OnEnable()
    {
        if (dialogueSystem != null)
            dialogueSystem.OnDialogueEnded += HandleDialogueEnded;
    }

    private void OnDisable()
    {
        if (dialogueSystem != null)
            dialogueSystem.OnDialogueEnded -= HandleDialogueEnded;
    }

    public string GetHoverName() => "Espíritu";

    public void Interact()
    {
        if (dialogueSystem == null) return;
        if (dialogueSystem.IsRunning) return;

        // 1) Primera vez: intro -> al terminar da la quest
        if (!questGiven)
        {
            pendingEndHook = introDialogue;
            dialogueSystem.StartDialogue(introDialogue, headAnchor);
            return;
        }

        // 2) Ya dio quest: evaluar progreso
        if (QuestManager.I == null || QuestManager.I.ActiveQuest == null)
        {
            dialogueSystem.StartDialogue(missingPiecesDialogue, headAnchor);
            return;
        }

        // Si la activeQuest no es la misma, igual tratar como “missing”
        if (QuestManager.I.ActiveQuest != questToStart)
        {
            dialogueSystem.StartDialogue(missingPiecesDialogue, headAnchor);
            return;
        }

        // 3) Si completó -> diálogo final -> al terminar activa portal
        if (IsQuestCompleted(QuestManager.I.ActiveQuest))
        {
            pendingEndHook = completedDialogue;
            dialogueSystem.StartDialogue(completedDialogue, headAnchor);
        }
        else
        {
            dialogueSystem.StartDialogue(missingPiecesDialogue, headAnchor);
        }
    }

    private void HandleDialogueEnded(DialogueAsset ended)
    {
        if (ended == null) return;
        if (ended != pendingEndHook) return;

        // limpiar hook
        var hook = pendingEndHook;
        pendingEndHook = null;

        // si terminó intro -> dar misión
        if (hook == introDialogue)
        {
            if (!questGiven || !giveQuestOnlyOnce)
            {
                if (QuestManager.I != null && questToStart != null)
                    QuestManager.I.StartQuest(questToStart);

                questGiven = true;
            }
            return;
        }

        // si terminó completed -> activar portal
        if (hook == completedDialogue)
        {
            ActivatePortalAssembly();
            return;
        }
    }

    private void ActivatePortalAssembly()
    {
        if (portalFixedToEnable == null)
        {
            Debug.LogWarning("[SpiritGuideNPC] portalFixedToEnable es NULL");
            return;
        }

        // 1) Activar el portal
        IC.spawnedPortal.SetActive(true);

        // 2) Moverlo (ojo: si hay Animator, puede pisar la posición)
        Vector3 p = IC.spawnedPortal.transform.position;
        IC.spawnedPortal.transform.position = new Vector3(p.x, 3.61f, p.z);

        // 3) Activar el hijo 0 si existe
        if (IC.spawnedPortal.transform.childCount > 0)
        {
            var child0 = IC.spawnedPortal.transform.GetChild(0).gameObject;
            child0.SetActive(true);
            Debug.Log("[SpiritGuideNPC] Activé hijo 0: " + child0.name);
        }
        else
        {
            Debug.LogWarning("[SpiritGuideNPC] portalFixedToEnable no tiene hijos");
        }
        music.clip = clip;
        music.Play();

        // 4) Si quieres animación, re-actívala luego:
        // if (portalAnimator != null && !string.IsNullOrWhiteSpace(portalAssembleTrigger))
        //     portalAnimator.SetTrigger(portalAssembleTrigger);
    }

    private bool IsQuestCompleted(QuestDefinition quest)
    {
        if (QuestManager.I == null || quest == null) return false;

        for (int i = 0; i < quest.objectives.Count; i++)
        {
            var obj = quest.objectives[i];
            if (obj.optional) continue;
            if (!QuestManager.I.IsObjectiveDone(i)) return false;
        }
        return true;
    }
}
