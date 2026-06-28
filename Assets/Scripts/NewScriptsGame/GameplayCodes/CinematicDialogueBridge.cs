using UnityEngine;

public class CinematicDialogueBridge : MonoBehaviour
{
    [SerializeField] private DialogueSystem dialogueSystem;
    [SerializeField] private CinematicDirector cinematicDirector;
    [SerializeField] private string notifyPrefix = "play_cinematic:";
    [SerializeField] private GameObject context;

    private void Awake()
    {
        if (dialogueSystem == null)
            dialogueSystem = FindFirstObjectByType<DialogueSystem>();

        if (cinematicDirector == null)
            cinematicDirector = FindFirstObjectByType<CinematicDirector>();
    }

    private void OnEnable()
    {
        if (dialogueSystem == null)
            dialogueSystem = FindFirstObjectByType<DialogueSystem>();

        if (dialogueSystem != null)
            dialogueSystem.OnLineNotify += HandleLineNotify;
    }

    private void OnDisable()
    {
        if (dialogueSystem != null)
            dialogueSystem.OnLineNotify -= HandleLineNotify;
    }

    private void HandleLineNotify(DialogueLine line)
    {
        if (line == null) return;
        if (line.notifyType != DialogueNotifyType.CinematicEvent) return;
        if (string.IsNullOrWhiteSpace(line.notifyKey)) return;
        if (!line.notifyKey.StartsWith(notifyPrefix)) return;

        if (cinematicDirector == null)
            cinematicDirector = FindFirstObjectByType<CinematicDirector>();

        if (cinematicDirector == null) return;

        string cinematicId = line.notifyKey.Substring(notifyPrefix.Length).Trim();
        cinematicDirector.TryPlay(cinematicId, context);
    }
}
