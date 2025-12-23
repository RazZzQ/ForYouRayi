using System;
using System.Collections.Generic;
using UnityEngine;

public class QuestManager : MonoBehaviour
{
    public static QuestManager I { get; private set; }

    [Header("Runtime")]
    public QuestDefinition ActiveQuest { get; private set; }
    public List<QuestDefinition> QuestLog { get; private set; } = new(); // aceptadas

    // objectiveIndex -> current
    private readonly Dictionary<int, int> progress = new();
    private readonly HashSet<int> startedObjectives = new();
    private bool completed;

    public event Action OnQuestChanged;
    public event Action OnQuestProgressChanged;
    public event Action OnQuestCompleted;

    public event Action<string> OnQuestAdded;     // pasa el título o id
    public event Action<string> OnQuestUpdated;   // pasa el título o id
    private void Awake()
    {
        if (I != null) { Destroy(gameObject); return; }
        I = this;
        DontDestroyOnLoad(gameObject);
    }
    public void StartQuest(QuestDefinition quest)
    {
        ActiveQuest = quest;
        if (quest != null && !QuestLog.Contains(quest)) QuestLog.Add(quest);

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

        // ✅ popup “Nueva misión”
        if (ActiveQuest != null)
        OnQuestAdded?.Invoke(ActiveQuest.title);
    }

    public int GetObjectiveCurrent(int index) => progress.TryGetValue(index, out var v) ? v : 0;

    public bool IsObjectiveDone(int index)
    {
        if (ActiveQuest == null) return false;
        var obj = ActiveQuest.objectives[index];
        int req = Mathf.Max(1, obj.required);
        return GetObjectiveCurrent(index) >= req;
    }

    public bool IsObjectiveVisible(int index)
    {
        if (ActiveQuest == null) return false;
        var obj = ActiveQuest.objectives[index];

        if (obj.hiddenUntilCompleted) return IsObjectiveDone(index);
        if (!obj.hiddenUntilStarted) return true;

        return startedObjectives.Contains(index) || GetObjectiveCurrent(index) > 0;
    }

    // ----------------- Gameplay Notify (eventos) -----------------
    public void NotifyCollect(string itemId, int amount = 1) => Notify(ObjectiveType.Collect, itemId, amount);
    public void NotifyInteract(string targetId)              => Notify(ObjectiveType.Interact, targetId, 1);
    public void NotifyPuzzleCompleted(string puzzleId)       => Notify(ObjectiveType.CompletePuzzle, puzzleId, 1);
    public void NotifyReachZone(string zoneId)               => Notify(ObjectiveType.ReachZone, zoneId, 1);
    public void NotifyKill(string enemyId, int amount = 1)   => Notify(ObjectiveType.Kill, enemyId, amount);
    public void NotifyWait(string timerId, int seconds)      => Notify(ObjectiveType.WaitSeconds, timerId, seconds);

    private void Notify(ObjectiveType type, string key, int amount)
    {
        if (completed || ActiveQuest == null) return;

        bool changed = false;

        for (int i = 0; i < ActiveQuest.objectives.Count; i++)
        {
            var obj = ActiveQuest.objectives[i];
            if (obj.type != type) continue;
            if (!string.Equals(obj.key, key, StringComparison.Ordinal)) continue;

            startedObjectives.Add(i);

            int req = Mathf.Max(1, obj.required);
            int cur = GetObjectiveCurrent(i);
            if (cur >= req) continue;

            cur = Mathf.Min(req, cur + Mathf.Max(1, amount));
            progress[i] = cur;
            changed = true;

            // ✅ popup “Misión actualizada” (texto amigable)
            // si tu label ya tiene algo bonito, úsalo:
            string label = string.IsNullOrWhiteSpace(obj.label) ? ActiveQuest.title : obj.label;
            OnQuestUpdated?.Invoke($"{label} ({cur}/{req})");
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
        {
            var obj = ActiveQuest.objectives[i];
            if (obj.optional) continue; // opcional NO bloquea final
            if (!IsObjectiveDone(i)) return;
        }

        completed = true;
        OnQuestCompleted?.Invoke();
        // ✅ popup final
        if (ActiveQuest != null)
        OnQuestUpdated?.Invoke($"Completado: {ActiveQuest.title}");
    }

    // ----------------- Guardado rápido (opcional) -----------------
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

        foreach (var idx in startedObjectives) data.started.Add(idx);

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
        foreach (var idx in data.started) startedObjectives.Add(idx);

        OnQuestProgressChanged?.Invoke();
    }
}

