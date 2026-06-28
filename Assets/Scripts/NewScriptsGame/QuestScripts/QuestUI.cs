using System.Collections;
using System.Text;
using TMPro;
using UnityEngine;

public class QuestUI : MonoBehaviour
{
    [Header("Refs")]
    public TMP_Text titleText;
    public TMP_Text descriptionText;
    public TMP_Text objectivesText;

    private void OnEnable()
    {
        StartCoroutine(WaitForQuestManager());
    }

    private IEnumerator WaitForQuestManager()
    {
        while (QuestManager.I == null)
            yield return null;

        QuestManager.I.OnQuestChanged += Refresh;
        QuestManager.I.OnQuestProgressChanged += Refresh;
        QuestManager.I.OnQuestCompleted += Refresh;

        Refresh();
    }

    private void OnDisable()
    {
        if (QuestManager.I == null) return;

        QuestManager.I.OnQuestChanged -= Refresh;
        QuestManager.I.OnQuestProgressChanged -= Refresh;
        QuestManager.I.OnQuestCompleted -= Refresh;
    }

    public void Refresh()
    {
        var qm = QuestManager.I;
        if (qm == null || qm.ActiveQuest == null)
        {
            if (titleText != null) titleText.text = "";
            if (descriptionText != null) descriptionText.text = "";
            if (objectivesText != null) objectivesText.text = "";
            return;
        }

        if (titleText != null)
            titleText.text = qm.ActiveQuest.title;

        if (descriptionText != null)
            descriptionText.text = qm.ActiveQuest.description;

        if (objectivesText == null) return;

        var sb = new StringBuilder();

        for (int i = 0; i < qm.ActiveQuest.objectives.Count; i++)
        {
            if (!qm.IsObjectiveVisible(i)) continue;

            var objective = qm.ActiveQuest.objectives[i];
            int current = qm.GetObjectiveCurrent(i);
            int required = Mathf.Max(1, objective.required);
            bool done = current >= required;

            sb.Append(done ? "<color=#7EDBFF>[OK] " : "<color=#CCCCCC>[ ] ");
            sb.Append(objective.label);

            if (objective.type == ObjectiveType.Collect)
                sb.Append($" ({current}/{required})");

            if (objective.optional)
                sb.Append(" (Opcional)");

            sb.AppendLine("</color>");
        }

        objectivesText.text = sb.ToString();
    }
}
