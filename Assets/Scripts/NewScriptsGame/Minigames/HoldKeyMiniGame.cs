using System;
using UnityEngine;
using UnityEngine.InputSystem;

public class HoldKeyMiniGame : MonoBehaviour, IMiniGame, IMinigameInputReceiver
{
    [Header("Config")]
    public float holdTime = 2f;

    private float elapsed;
    private bool running;
    private bool submitHeld;
    private Action<float> onProgress;
    private Action<MiniGameResult> onFinished;

    public void Begin(
        MiniGameContext context,
        Action<float> onProgress01,
        Action<MiniGameResult> finished)
    {
        onProgress = onProgress01;
        onFinished = finished;
        elapsed = 0f;
        submitHeld = false;
        running = true;
        MinigameInputRouter.Current = this;
        onProgress?.Invoke(0f);
    }

    private void Update()
    {
        if (!running || !submitHeld)
            return;

        elapsed += Time.deltaTime;
        float progress = Mathf.Clamp01(elapsed / Mathf.Max(0.01f, holdTime));
        onProgress?.Invoke(progress);

        if (progress >= 1f)
            Finish(MiniGameResult.Success);
    }

    public void OnMinigameSubmit(InputAction.CallbackContext context)
    {
        if (running)
            submitHeld = !context.canceled;
    }

    public void OnMinigameCancel(InputAction.CallbackContext context)
    {
        if (running && context.performed)
            Finish(MiniGameResult.Cancel);
    }

    public void ForceClose()
    {
        running = false;
        submitHeld = false;
        if (ReferenceEquals(MinigameInputRouter.Current, this))
            MinigameInputRouter.Current = null;
    }

    private void Finish(MiniGameResult result)
    {
        if (!running) return;
        running = false;
        onFinished?.Invoke(result);
    }
}
