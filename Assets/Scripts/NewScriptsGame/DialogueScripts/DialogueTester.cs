using UnityEngine;

public class DialogueTester : MonoBehaviour
{
    public DialogueSystem dialogueSystem;
    public DialogueAsset testDialogue;

    [Header("World Anchor for 3D lines (optional)")]
    public Transform worldAnchor;

    public bool playOnStart = true;

    private void OnEnable()
    {
        if (playOnStart && dialogueSystem != null && testDialogue != null)
            dialogueSystem.StartDialogue(testDialogue, worldAnchor);
    }
}
