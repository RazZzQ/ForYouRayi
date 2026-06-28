using System.Collections;
using UnityEngine;

public class QuestAutoStarter : MonoBehaviour
{
    [SerializeField] private bool startQuestAutomatically;
    [SerializeField] private QuestDefinition quest;
    [SerializeField] private float startDelay = 0.6f;
    [SerializeField] private bool onlyIfNoActiveQuest = true;

    private IEnumerator Start()
    {
        if (!startQuestAutomatically) yield break;

        if (startDelay > 0f)
            yield return new WaitForSeconds(startDelay);

        while (QuestManager.I == null)
            yield return null;

        if (quest == null) yield break;
        if (onlyIfNoActiveQuest && QuestManager.I.ActiveQuest != null) yield break;

        QuestManager.I.StartQuest(quest);
    }
}
