using System;
using UnityEngine;
using UnityEngine.Events;

public abstract class MiniGameBehaviourBase : MonoBehaviour, IMiniGame
{
    [Header("Lifecycle Events")]
    public UnityEvent onStarted;
    public UnityEvent onSuccess;
    public UnityEvent onFail;
    public UnityEvent onCancelled;
    public UnityEvent onExit;

    protected MiniGameContext Context { get; private set; }
    protected Action<float> ReportProgress { get; private set; }
    private Action<MiniGameResult> finishCallback;
    private bool finished;

    public void Begin(
        MiniGameContext context,
        Action<float> onProgress01,
        Action<MiniGameResult> onFinished)
    {
        Context = context;
        ReportProgress = onProgress01;
        finishCallback = onFinished;
        finished = false;
        onStarted?.Invoke();
        StartMinigame();
    }

    protected abstract void StartMinigame();

    protected void CompleteMinigame()
    {
        Finish(MiniGameResult.Success);
    }

    protected void FailMinigame()
    {
        Finish(MiniGameResult.Fail);
    }

    protected void CancelMinigame()
    {
        Finish(MiniGameResult.Cancel);
    }

    public virtual void ForceClose()
    {
        if (gameObject != null)
            Destroy(gameObject);
    }

    private void Finish(MiniGameResult result)
    {
        if (finished) return;
        finished = true;

        if (result == MiniGameResult.Success) onSuccess?.Invoke();
        else if (result == MiniGameResult.Fail) onFail?.Invoke();
        else onCancelled?.Invoke();

        onExit?.Invoke();
        finishCallback?.Invoke(result);
    }
}
