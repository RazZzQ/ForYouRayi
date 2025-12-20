using UnityEngine;
using UnityEngine.InputSystem;

public class PlayerInteractor : MonoBehaviour
{
    public Transform cam;
    public float distance = 2.2f;

    public void OnInteract(InputAction.CallbackContext ctx)
    {
        if (!ctx.performed) return;
        if (cam == null) return;

        if (!Physics.Raycast(cam.position, cam.forward, out var hit, distance)) return;

        // pieza
        if (hit.collider.TryGetComponent<PieceInteraction>(out var piece))
        {
            piece.OnInteract(ctx);
            return;
        }

        // espíritu
        if (hit.collider.TryGetComponent<SpiritInteract>(out var spirit))
        {
            spirit.Interact();
            return;
        }
    }
}
