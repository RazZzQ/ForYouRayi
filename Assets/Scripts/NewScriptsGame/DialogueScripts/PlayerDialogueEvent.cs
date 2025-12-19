using UnityEngine;

public class PlayerDialogueEvent : MonoBehaviour
{
    public DialogueSystem dialogueSystem;
    public DialogueAsset dialogue;

    public void Play()
    {
        dialogueSystem.StartDialogue(dialogue);
    }
}
