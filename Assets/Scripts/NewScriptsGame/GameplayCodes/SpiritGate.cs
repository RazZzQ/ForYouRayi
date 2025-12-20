using UnityEngine;

public class SpiritGate : MonoBehaviour
{
    public PortalPieceInventory inventory;
    public DialogueSystem dialogueSystem;

    public DialogueAsset dialogueBeforeAllPieces;
    public DialogueAsset dialogueAfterAllPieces; // cuando ya tiene todas

    [Header("NPC Anchor (3D bubble)")]
    public Transform headAnchor;

    public void Talk()
    {
        if (inventory == null || dialogueSystem == null) return;

        if (!inventory.HasAllPieces)
            dialogueSystem.StartDialogue(dialogueBeforeAllPieces, headAnchor);
        else
            dialogueSystem.StartDialogue(dialogueAfterAllPieces, headAnchor);
    }
}
