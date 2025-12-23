using UnityEngine;
using UnityEngine.InputSystem;
public class PlayerInteractor : MonoBehaviour
{
    public Transform cam;
    public float distance;
    public LayerMask mask;

    public HoverNameHUD hoverHUD;

    private IHoverable currentHover;

    private bool activeInteract;
    private void Update()
    {
        currentHover = null;

        if (Physics.Raycast(cam.position, cam.forward, out var hit, distance, mask))
        {
            currentHover = hit.collider.GetComponentInParent<IHoverable>();
        }

        if (currentHover != null)
            hoverHUD.Set(currentHover.GetHoverName());
        else
            hoverHUD.Clear();
    }

    public void OnInteract(InputAction.CallbackContext ctx)
    {
        
        if (!ctx.performed) return;

        if (currentHover is IInteractable interactable)
            interactable.Interact();
    }
}
