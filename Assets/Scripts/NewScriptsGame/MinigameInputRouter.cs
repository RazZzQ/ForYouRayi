using UnityEngine;
using UnityEngine.InputSystem;

public interface IMinigameInputReceiver
{
    void OnMinigameSubmit(InputAction.CallbackContext context);
    void OnMinigameCancel(InputAction.CallbackContext context);
}

public interface IMinigamePointerReceiver
{
    void OnMinigamePoint(InputAction.CallbackContext context);
}

public interface IMinigamePromptKeyReceiver
{
    void OnMinigamePromptKey(InputAction.CallbackContext context);
}

public class MinigameInputRouter : MonoBehaviour
{
    public static IMinigameInputReceiver Current;

    [SerializeField] private PlayerInput playerInput;
    [SerializeField] private string submitActionName = "Minigame/Submit";
    [SerializeField] private string cancelActionName = "Minigame/Cancel";
    [SerializeField] private string pointActionName = "Minigame/Point";
    [SerializeField] private string promptKeyActionName = "Minigame/PromptKey";

    private InputAction submitAction;
    private InputAction cancelAction;
    private InputAction pointAction;
    private InputAction promptKeyAction;

    private void Awake()
    {
        if (playerInput == null)
            playerInput = GetComponent<PlayerInput>();
    }

    private void OnEnable()
    {
        if (playerInput == null || playerInput.actions == null)
            return;

        submitAction = playerInput.actions.FindAction(submitActionName, false);
        cancelAction = playerInput.actions.FindAction(cancelActionName, false);
        pointAction = playerInput.actions.FindAction(pointActionName, false);
        promptKeyAction = playerInput.actions.FindAction(promptKeyActionName, false);

        if (submitAction != null)
        {
            submitAction.started += Submit;
            submitAction.performed += Submit;
            submitAction.canceled += Submit;
        }
        if (cancelAction != null) cancelAction.performed += Cancel;
        if (pointAction != null)
        {
            pointAction.performed += Point;
            pointAction.canceled += Point;
        }
        if (promptKeyAction != null) promptKeyAction.performed += PromptKey;
    }

    private void OnDisable()
    {
        if (submitAction != null)
        {
            submitAction.started -= Submit;
            submitAction.performed -= Submit;
            submitAction.canceled -= Submit;
        }
        if (cancelAction != null) cancelAction.performed -= Cancel;
        if (pointAction != null)
        {
            pointAction.performed -= Point;
            pointAction.canceled -= Point;
        }
        if (promptKeyAction != null) promptKeyAction.performed -= PromptKey;
    }

    private static void Submit(InputAction.CallbackContext context)
    {
        Current?.OnMinigameSubmit(context);
    }

    private static void Cancel(InputAction.CallbackContext context)
    {
        Current?.OnMinigameCancel(context);
    }

    private static void Point(InputAction.CallbackContext context)
    {
        if (Current is IMinigamePointerReceiver receiver)
            receiver.OnMinigamePoint(context);
    }

    private static void PromptKey(InputAction.CallbackContext context)
    {
        if (Current is IMinigamePromptKeyReceiver receiver)
            receiver.OnMinigamePromptKey(context);
    }
}
