using UnityEngine;

public class QuestStarter : MonoBehaviour
{
    [SerializeField] private QuestDefinition quest;

    private void Start()
    {
        QuestManager.I.StartQuest(quest);
    }
}
