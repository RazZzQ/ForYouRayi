using UnityEngine;
using UnityEngine.InputSystem;

public class HoldToUnlockMiniGame : MonoBehaviour, IMiniGame
{
    public float secondsToUnlock = 2.0f;

    private PortalPiece piece;
    private System.Action onCompleted;
    private float t;
    private bool running;

    public void Begin(PortalPiece piece, System.Action onCompleted)
    {
        this.piece = piece;
        this.onCompleted = onCompleted;
        t = 0f;
        running = true;
    }

    public void Cancel()
    {
        running = false;
        piece = null;
        onCompleted = null;
    }

    // Conéctalo a una acción Input “Interact” o “Hold”
    public void OnHold(InputAction.CallbackContext ctx)
    {
        if (!running || piece == null) return;

        if (ctx.started) { /* empieza */ }
        if (ctx.canceled) { /* suelta */ }

        if (ctx.performed || ctx.started)
        {
            // Para botón, lo más confiable es hacer el tick en Update (ver abajo)
        }
    }

    private void Update()
    {
        if (!running || piece == null) return;

        // Para test: mantener tecla E (Keyboard.current.eKey)
        if (Keyboard.current != null && Keyboard.current.eKey.isPressed)
        {
            t += Time.deltaTime;
            float p = Mathf.Clamp01(t / secondsToUnlock);

            // baja dissolve de 1 → 0
            piece.SetDissolve(1f - p);

            if (p >= 1f)
            {
                running = false;
                onCompleted?.Invoke();
            }
        }
    }
}
