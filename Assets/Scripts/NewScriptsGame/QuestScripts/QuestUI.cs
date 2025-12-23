using UnityEngine;
using TMPro;
using System.Text;
using System.Collections;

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
        // Espera hasta que QuestManager exista
        while (QuestManager.I == null)
            yield return null;

        Debug.Log("[QuestUI] QuestManager encontrado");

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
        Debug.Log("[QuestUI] Refresh()");

        var qm = QuestManager.I;
        if (qm == null || qm.ActiveQuest == null)
        {
            titleText.text = "";
            descriptionText.text = "";
            objectivesText.text = "";
            return;
        }

        titleText.text = qm.ActiveQuest.title;
        descriptionText.text = qm.ActiveQuest.description;

        var sb = new StringBuilder();

        for (int i = 0; i < qm.ActiveQuest.objectives.Count; i++)
        {
            if (!qm.IsObjectiveVisible(i))
            continue;
            var obj = qm.ActiveQuest.objectives[i];
            int cur = qm.GetObjectiveCurrent(i);
            int req = Mathf.Max(1, obj.required);
            bool done = cur >= req;

            sb.Append(done ? "<color=#7EDBFF>✔ " : "<color=#CCCCCC>○ ");
            sb.Append(obj.label);

            if (obj.type == ObjectiveType.Collect)
                sb.Append($" ({cur}/{req})");
            if (obj.optional)
            sb.Append(" (Opcional)");

            sb.AppendLine("</color>");
        }

        objectivesText.text = sb.ToString();
    }
}
