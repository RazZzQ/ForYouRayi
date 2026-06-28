using UnityEngine;
using UnityEngine.InputSystem;
public class PlayerInteractor : MonoBehaviour
{
    public Transform cam;
    public float distance;
    public LayerMask mask;

    public HoverNameHUD hoverHUD;

    private IHoverable currentHover;
    private bool interactionEnabled = true;

    public void SetInteractionEnabled(bool enabled)
    {
        interactionEnabled = enabled;
        if (!enabled)
        {
            currentHover = null;
            if (hoverHUD != null)
                hoverHUD.Clear();
        }
    }

    private void Update()
    {
        currentHover = null;

        if (interactionEnabled && cam != null &&
            Physics.Raycast(cam.position, cam.forward, out var hit, distance, mask))
        {
            currentHover = hit.collider.GetComponentInParent<IHoverable>();
        }

        if (hoverHUD == null) return;

        if (currentHover != null)
            hoverHUD.Set(currentHover.GetHoverName());
        else
            hoverHUD.Clear();
    }

    public void OnInteract(InputAction.CallbackContext ctx)
    {
        
        if (!ctx.performed || !interactionEnabled) return;

        if (currentHover is IInteractable interactable)
            interactable.Interact();
    }
}
