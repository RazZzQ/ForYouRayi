using System.Collections;
using UnityEngine;
using UnityEngine.Events;

public abstract class CinematicSequence : MonoBehaviour
{
    [SerializeField] private string cinematicId;

    [Header("Events")]
    public UnityEvent onStarted;
    public UnityEvent onCompleted;

    private Coroutine routine;

    public string CinematicId => string.IsNullOrWhiteSpace(cinematicId) ? DefaultCinematicId : cinematicId;
    public bool IsRunning => routine != null;

    protected virtual string DefaultCinematicId => "";

    public void Play(GameObject context = null)
    {
        if (routine != null) return;
        routine = StartCoroutine(RunWrapper(context));
    }

    private IEnumerator RunWrapper(GameObject context)
    {
        onStarted?.Invoke();
        yield return Run(context);
        routine = null;
        onCompleted?.Invoke();
    }

    protected abstract IEnumerator Run(GameObject context);
}
