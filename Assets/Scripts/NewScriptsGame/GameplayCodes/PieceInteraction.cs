using UnityEngine;
using UnityEngine.InputSystem;

public class PieceInteraction : MonoBehaviour
{
    public PortalPiece piece;
    public MiniGameSelector miniGameSelector;
    public PortalPieceInventory inventory;

    [Header("Interaction")]
    public float interactDistance = 2.2f;
    public Transform playerCamera; // cámara FPS

    private IMiniGame currentMiniGame;

    private void Awake()
    {
        if (piece == null) piece = GetComponent<PortalPiece>();
    }

    // Conecta esta función a tu InputAction “Interact”
    public void OnInteract(InputAction.CallbackContext ctx)
    {
        if (!ctx.performed) return;
        if (piece == null || inventory == null || playerCamera == null) return;

        // mira si está cerca (raycast desde cámara)
        if (!Physics.Raycast(playerCamera.position, playerCamera.forward, out var hit, interactDistance))
            return;

        if (hit.collider == null) return;
        if (hit.collider.gameObject != piece.gameObject && hit.collider.transform.root != piece.transform)
            return;

        if (piece.isCollected) return;

        if (!piece.isUnlocked)
        {
            // iniciar minijuego aleatorio
            currentMiniGame = miniGameSelector.GetRandom();
            if (currentMiniGame == null) return;

            currentMiniGame.Begin(piece, () =>
            {
                // ya quedó unlocked cuando dissolve llega a 0
                // aquí podrías mostrar un mensaje: "Pieza liberada"
            });

            return;
        }

        // recoger
        piece.isCollected = true;
        inventory.Collect(piece.pieceId);

        // Notificar misión (si quieres):
        QuestManager.I?.NotifyCollect("portal_piece", 1);

        piece.gameObject.SetActive(false);
    }
}
