using UnityEngine;

public class QuestNotifyOnTrigger : MonoBehaviour
{
    [SerializeField] private ObjectiveType objectiveType = ObjectiveType.ReachZone;
    [SerializeField] private string key;
    [SerializeField] private int amount = 1;
    [SerializeField] private string requiredTag = "Player";
    [SerializeField] private bool notifyOnlyOnce = true;

    private bool notified;

    private void OnTriggerEnter(Collider other)
    {
        if (notifyOnlyOnce && notified) return;
        if (!string.IsNullOrWhiteSpace(requiredTag) && !other.CompareTag(requiredTag)) return;
        if (QuestManager.I == null || string.IsNullOrWhiteSpace(key)) return;

        switch (objectiveType)
        {
            case ObjectiveType.Collect:
                QuestManager.I.NotifyCollect(key, amount);
                break;
            case ObjectiveType.Interact:
                QuestManager.I.NotifyInteract(key);
                break;
            case ObjectiveType.CompletePuzzle:
                QuestManager.I.NotifyPuzzleCompleted(key);
                break;
            case ObjectiveType.ReachZone:
                QuestManager.I.NotifyReachZone(key);
                break;
            case ObjectiveType.Kill:
                QuestManager.I.NotifyKill(key, amount);
                break;
            case ObjectiveType.WaitSeconds:
                QuestManager.I.NotifyWait(key, amount);
                break;
        }

        notified = true;
    }
}
