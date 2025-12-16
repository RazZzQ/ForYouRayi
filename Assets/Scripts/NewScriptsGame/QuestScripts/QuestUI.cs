using UnityEngine;
using TMPro;
using System.Text;
public class QuestUI : MonoBehaviour
{
    [Header("Refs")]
    public TMP_Text titleText;
    public TMP_Text descriptionText;
    public TMP_Text objectivesText;

    private void OnEnable()
    {
        if (QuestManager.I == null) return;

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
            titleText.text = "";
            descriptionText.text = "";
            objectivesText.text = "";
            return;
        }

        var q = qm.ActiveQuest;
        titleText.text = q.title;
        descriptionText.text = q.description;

        var sb = new StringBuilder(256);
        for (int i = 0; i < q.objectives.Count; i++)
        {
            var obj = q.objectives[i];
            int cur = qm.GetObjectiveCurrent(i);
            int req = Mathf.Max(1, obj.required);

            bool done = cur >= req;
            // ✔ / ○ (puedes cambiar símbolos)
            sb.Append(done ? "✔ " : "○ ");
            sb.Append(obj.label);

            if (obj.type == ObjectiveType.Collect)
                sb.Append($" ({cur}/{req})");

            sb.AppendLine();
        }

        objectivesText.text = sb.ToString();
    }
}
