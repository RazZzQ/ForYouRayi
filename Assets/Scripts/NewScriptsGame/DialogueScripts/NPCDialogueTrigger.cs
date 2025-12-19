using UnityEngine;

public class NPCDialogueTrigger : MonoBehaviour
{
    public DialogueSystem dialogueSystem;
    public DialogueAsset dialogue;

    [Header("World 3D anchor (head)")]
    public Transform headAnchor;

    public bool startOnce = true;
    private bool started;

    private void OnTriggerEnter(Collider other)
    {
        if (!other.CompareTag("Player")) return;
        if (startOnce && started) return;

        started = true;

        // Si el diálogo usa showInWorld en alguna línea, usamos el headAnchor
        dialogueSystem.StartDialogue(dialogue, headAnchor);
    }
}
