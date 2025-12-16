using UnityEngine;
using System;
using System.Collections.Generic;
public class QuestManager : MonoBehaviour
{
     public static QuestManager I { get; private set; }

    public QuestDefinition ActiveQuest { get; private set; }

    // Progreso: objectiveIndex -> current
    private readonly Dictionary<int, int> progress = new();

    public event Action OnQuestChanged;
    public event Action OnQuestProgressChanged;
    public event Action OnQuestCompleted;

    private bool completed;

    private void Awake()
    {
        if (I != null) { Destroy(gameObject); return; }
        I = this;
        // DontDestroyOnLoad(gameObject); // si quieres que persista
    }

    public void StartQuest(QuestDefinition quest)
    {
        ActiveQuest = quest;
        progress.Clear();
        completed = false;

        // init progress
        for (int i = 0; i < quest.objectives.Count; i++)
            progress[i] = 0;

        OnQuestChanged?.Invoke();
        OnQuestProgressChanged?.Invoke();
    }

    public int GetObjectiveCurrent(int index) => progress.TryGetValue(index, out var v) ? v : 0;

    public bool IsObjectiveDone(int index)
    {
        if (ActiveQuest == null) return false;
        var obj = ActiveQuest.objectives[index];
        return GetObjectiveCurrent(index) >= Mathf.Max(1, obj.required);
    }

    // ---------- Gameplay Events ----------
    public void NotifyCollect(string itemId, int amount = 1) =>
        Notify(ObjectiveType.Collect, itemId, amount);

    public void NotifyInteract(string targetId) =>
        Notify(ObjectiveType.Interact, targetId, 1);

    public void NotifyPuzzleCompleted(string puzzleId) =>
        Notify(ObjectiveType.CompletePuzzle, puzzleId, 1);

    private void Notify(ObjectiveType type, string key, int amount)
    {
        if (completed || ActiveQuest == null) return;

        bool changed = false;

        for (int i = 0; i < ActiveQuest.objectives.Count; i++)
        {
            var obj = ActiveQuest.objectives[i];
            if (obj.type != type) continue;
            if (!string.Equals(obj.key, key, StringComparison.Ordinal)) continue;

            int req = Mathf.Max(1, obj.required);
            int cur = GetObjectiveCurrent(i);

            if (cur >= req) continue;

            cur = Mathf.Min(req, cur + Mathf.Max(1, amount));
            progress[i] = cur;
            changed = true;
        }

        if (changed)
        {
            OnQuestProgressChanged?.Invoke();
            CheckCompletion();
        }
    }

    private void CheckCompletion()
    {
        for (int i = 0; i < ActiveQuest.objectives.Count; i++)
            if (!IsObjectiveDone(i))
                return;

        completed = true;
        OnQuestCompleted?.Invoke();
    }
}
