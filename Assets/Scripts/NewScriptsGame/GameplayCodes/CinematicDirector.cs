using System.Collections.Generic;
using UnityEngine;

public class CinematicDirector : MonoBehaviour
{
    [SerializeField] private List<CinematicSequence> sequences = new();
    [SerializeField] private bool autoCollectChildren = true;

    private readonly Dictionary<string, CinematicSequence> lookup = new();

    private void Awake()
    {
        BuildLookup();
    }

    public bool TryPlay(string cinematicId, GameObject context = null)
    {
        if (string.IsNullOrWhiteSpace(cinematicId)) return false;

        if (lookup.Count == 0)
            BuildLookup();

        if (!lookup.TryGetValue(cinematicId, out var sequence) || sequence == null)
            return false;

        sequence.Play(context);
        return true;
    }

    public T GetSequence<T>(string cinematicId) where T : CinematicSequence
    {
        if (string.IsNullOrWhiteSpace(cinematicId)) return null;

        if (lookup.Count == 0)
            BuildLookup();

        return lookup.TryGetValue(cinematicId, out var sequence) ? sequence as T : null;
    }

    private void BuildLookup()
    {
        lookup.Clear();

        if (autoCollectChildren)
        {
            foreach (var sequence in GetComponentsInChildren<CinematicSequence>(true))
                Register(sequence);
        }

        foreach (var sequence in sequences)
            Register(sequence);
    }

    private void Register(CinematicSequence sequence)
    {
        if (sequence == null || string.IsNullOrWhiteSpace(sequence.CinematicId)) return;
        lookup[sequence.CinematicId] = sequence;
    }
}
