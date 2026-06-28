using System;
using System.Collections.Generic;
using UnityEngine;

public class QuestManager : MonoBehaviour
{
    public static QuestManager I { get; private set; }

    [Header("Runtime")]
    public QuestDefinition ActiveQuest { get; private set; }
    public List<QuestDefinition> QuestLog { get; private set; } = new();

    private readonly Dictionary<int, int> progress = new();
    private readonly HashSet<int> startedObjectives = new();
    private bool completed;

    public event Action OnQuestChanged;
    public event Action OnQuestProgressChanged;
    public event Action OnQuestCompleted;

    public event Action<string> OnQuestAdded;
    public event Action<string> OnQuestUpdated;

    private void Awake()
    {
        if (I != null)
        {
            Destroy(gameObject);
            return;
        }

        I = this;
        DontDestroyOnLoad(gameObject);
    }

    public void StartQuest(QuestDefinition quest)
    {
        ActiveQuest = quest;
        if (quest != null && !QuestLog.Contains(quest))
            QuestLog.Add(quest);

        progress.Clear();
        startedObjectives.Clear();
        completed = false;

        if (ActiveQuest != null)
        {
            for (int i = 0; i < ActiveQuest.objectives.Count; i++)
                progress[i] = 0;
        }

        OnQuestChanged?.Invoke();
        OnQuestProgressChanged?.Invoke();

        if (ActiveQuest != null)
            OnQuestAdded?.Invoke(ActiveQuest.title);
    }

    public int GetObjectiveCurrent(int index) => progress.TryGetValue(index, out var value) ? value : 0;

    public bool IsObjectiveDone(int index)
    {
        if (ActiveQuest == null) return false;
        if (index < 0 || index >= ActiveQuest.objectives.Count) return false;

        var objective = ActiveQuest.objectives[index];
        int required = Mathf.Max(1, objective.required);
        return GetObjectiveCurrent(index) >= required;
    }

    public bool IsObjectiveVisible(int index)
    {
        if (ActiveQuest == null) return false;
        if (index < 0 || index >= ActiveQuest.objectives.Count) return false;

        var objective = ActiveQuest.objectives[index];

        if (objective.hiddenUntilCompleted) return IsObjectiveDone(index);
        if (!objective.hiddenUntilStarted) return true;

        return startedObjectives.Contains(index) || GetObjectiveCurrent(index) > 0;
    }

    public void NotifyCollect(string itemId, int amount = 1) => Notify(ObjectiveType.Collect, itemId, amount);
    public void NotifyInteract(string targetId) => Notify(ObjectiveType.Interact, targetId, 1);
    public void NotifyPuzzleCompleted(string puzzleId) => Notify(ObjectiveType.CompletePuzzle, puzzleId, 1);
    public void NotifyReachZone(string zoneId) => Notify(ObjectiveType.ReachZone, zoneId, 1);
    public void NotifyKill(string enemyId, int amount = 1) => Notify(ObjectiveType.Kill, enemyId, amount);
    public void NotifyWait(string timerId, int seconds) => Notify(ObjectiveType.WaitSeconds, timerId, seconds);

    private void Notify(ObjectiveType type, string key, int amount)
    {
        if (completed || ActiveQuest == null) return;

        bool changed = false;

        for (int i = 0; i < ActiveQuest.objectives.Count; i++)
        {
            var objective = ActiveQuest.objectives[i];
            if (objective.type != type) continue;
            if (!string.Equals(objective.key, key, StringComparison.Ordinal)) continue;

            startedObjectives.Add(i);

            int required = Mathf.Max(1, objective.required);
            int current = GetObjectiveCurrent(i);
            if (current >= required) continue;

            current = Mathf.Min(required, current + Mathf.Max(1, amount));
            progress[i] = current;
            changed = true;

            string label = string.IsNullOrWhiteSpace(objective.label) ? ActiveQuest.title : objective.label;
            OnQuestUpdated?.Invoke($"{label} ({current}/{required})");
        }

        if (!changed) return;

        OnQuestProgressChanged?.Invoke();
        CheckCompletion();
    }

    private void CheckCompletion()
    {
        if (ActiveQuest == null) return;

        for (int i = 0; i < ActiveQuest.objectives.Count; i++)
        {
            var objective = ActiveQuest.objectives[i];
            if (objective.optional) continue;
            if (!IsObjectiveDone(i)) return;
        }

        completed = true;

        string completedTitle = ActiveQuest.title;
        if (!string.IsNullOrWhiteSpace(completedTitle))
            OnQuestUpdated?.Invoke($"Completado: {completedTitle}");

        OnQuestCompleted?.Invoke();
    }

    [Serializable]
    private class SaveData
    {
        public string activeQuestId;
        public List<int> currents = new();
        public List<int> started = new();
    }

    public void SaveToPlayerPrefs()
    {
        if (ActiveQuest == null) return;

        var data = new SaveData { activeQuestId = ActiveQuest.questId };

        for (int i = 0; i < ActiveQuest.objectives.Count; i++)
            data.currents.Add(GetObjectiveCurrent(i));

        foreach (var index in startedObjectives)
            data.started.Add(index);

        PlayerPrefs.SetString("QUEST_SAVE", JsonUtility.ToJson(data));
        PlayerPrefs.Save();
    }

    public void LoadFromPlayerPrefs(List<QuestDefinition> allQuests)
    {
        if (!PlayerPrefs.HasKey("QUEST_SAVE")) return;

        var json = PlayerPrefs.GetString("QUEST_SAVE");
        var data = JsonUtility.FromJson<SaveData>(json);
        var quest = allQuests.Find(q => q.questId == data.activeQuestId);
        if (quest == null) return;

        StartQuest(quest);

        for (int i = 0; i < quest.objectives.Count && i < data.currents.Count; i++)
            progress[i] = data.currents[i];

        startedObjectives.Clear();
        foreach (var index in data.started)
            startedObjectives.Add(index);

        OnQuestProgressChanged?.Invoke();
    }
}
