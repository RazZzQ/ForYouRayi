using UnityEngine;

public class CinematicPlayTrigger : MonoBehaviour
{
    [SerializeField] private CinematicDirector cinematicDirector;
    [SerializeField] private string cinematicId;
    [SerializeField] private GameObject context;
    [SerializeField] private bool playOnStart;
    [SerializeField] private bool playOnTriggerEnter;
    [SerializeField] private string requiredTag = "Player";
    [SerializeField] private bool playOnlyOnce = true;

    private bool played;

    private void Start()
    {
        if (playOnStart)
            Play();
    }

    private void OnTriggerEnter(Collider other)
    {
        if (!playOnTriggerEnter) return;
        if (!string.IsNullOrWhiteSpace(requiredTag) && !other.CompareTag(requiredTag)) return;

        Play();
    }

    public void Play()
    {
        if (playOnlyOnce && played) return;

        if (cinematicDirector == null)
            cinematicDirector = FindFirstObjectByType<CinematicDirector>();

        if (cinematicDirector == null || string.IsNullOrWhiteSpace(cinematicId)) return;

        if (cinematicDirector.TryPlay(cinematicId, context))
            played = true;
    }
}
