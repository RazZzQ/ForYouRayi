using UnityEngine;

public class PortalBuildTrigger : MonoBehaviour
{
    public PortalPieceInventory inventory;
    public NewPlayerController playerController;
    public DialogueSystem dialogueSystem;

    [Header("Dialogue (optional)")]
    public DialogueAsset preBuildLine; // "veamos si valió la pena..."
    public Transform playerAnchorForWorldBubble; // opcional

    [Header("Portal Assembly")]
    public GameObject portalAssembledRoot; // objeto final con Animator
    public Animator portalAnimator;
    public string assembleTrigger = "Assemble"; // trigger en tu Animator

    private bool built;

    private void OnTriggerEnter(Collider other)
    {
        if (built) return;
        if (!other.CompareTag("Player")) return;

        TryBuild();
    }

    public void TryBuild()
    {
        if (built) return;
        if (inventory == null || !inventory.HasAllPieces) return;

        built = true;

        if (playerController != null)
            playerController.SetControlEnabled(false);

        // (opcional) diálogo del player antes de armar
        if (dialogueSystem != null && preBuildLine != null)
        {
            // puedes mostrar UI o world según el asset
            dialogueSystem.StartDialogue(preBuildLine, playerAnchorForWorldBubble);
        }

        // activar portal armado y lanzar animación
        if (portalAssembledRoot != null) portalAssembledRoot.SetActive(true);
        if (portalAnimator != null) portalAnimator.SetTrigger(assembleTrigger);

        // Cuando termine la animación, vuelves control o pasas a siguiente paso
        // (lo hacemos en el siguiente paso con Animation Event o StateMachineBehaviour)
    }
}
