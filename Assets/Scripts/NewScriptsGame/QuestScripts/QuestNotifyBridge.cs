using UnityEngine;

public class QuestNotifyBridge : MonoBehaviour
{
    [SerializeField] private QuestNotificationUI notifyUI;
    [SerializeField] private QuestManager questManager;

    private void Awake()
    {
        if (!notifyUI) notifyUI = FindFirstObjectByType<QuestNotificationUI>(FindObjectsInactive.Include);
        if (!questManager) questManager = FindFirstObjectByType<QuestManager>();
    }

    private void OnEnable()
    {
        if (!questManager) return;

        questManager.OnQuestAdded += HandleAdded;
        questManager.OnQuestUpdated += HandleUpdated;
    }

    private void OnDisable()
    {
        if (!questManager) return;

        questManager.OnQuestAdded -= HandleAdded;
        questManager.OnQuestUpdated -= HandleUpdated;
    }

    private void HandleAdded(string titleOrId)
    {
        notifyUI?.ShowNewQuest(titleOrId);
    }

    private void HandleUpdated(string titleOrId)
    {
        notifyUI?.ShowUpdatedQuest(titleOrId);
    }
}
