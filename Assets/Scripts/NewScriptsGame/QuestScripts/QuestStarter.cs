using UnityEngine;

public class QuestStarter : MonoBehaviour
{
    [SerializeField] private bool startQuestAutomatically;
    [SerializeField] private QuestDefinition quest;

    private void Start()
    {
        if (!startQuestAutomatically) return;

        if (QuestManager.I == null || quest == null)
        {
            Debug.LogWarning("QuestStarter: QuestManager o quest no están disponibles.");
            return;
        }

        QuestManager.I.StartQuest(quest);
    }
}
