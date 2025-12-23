using UnityEngine;
using UnityEngine.InputSystem;
public interface IMinigameInputReceiver
{
    void OnMinigameSubmit(InputAction.CallbackContext ctx);
    void OnMinigameCancel(InputAction.CallbackContext ctx); // opcional
}
public class MinigameInputRouter : MonoBehaviour
{
    public static IMinigameInputReceiver Current;

    // Estos métodos los conectas desde PlayerInput -> Unity Events (Action Map: Minigame)
    public void Submit(InputAction.CallbackContext ctx)
    {
        Current?.OnMinigameSubmit(ctx);
    }

    public void Cancel(InputAction.CallbackContext ctx)
    {
        Current?.OnMinigameCancel(ctx);
    }
}
