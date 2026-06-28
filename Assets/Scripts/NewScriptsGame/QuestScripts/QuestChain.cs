using UnityEngine;
using System.Collections.Generic;

public class QuestChain : MonoBehaviour
{
    public List<QuestDefinition> chain = new();
    public int startIndex = 0;

    private int currentIndex = -1;

    private void Start()
    {
        if (QuestManager.I == null)
        {
            Debug.LogWarning("QuestChain: QuestManager no está disponible.");
            return;
        }

        StartAt(startIndex);
        QuestManager.I.OnQuestCompleted += Advance;
    }

    private void OnDestroy()
    {
        if (QuestManager.I != null)
            QuestManager.I.OnQuestCompleted -= Advance;
    }

    public void StartAt(int index)
    {
        currentIndex = Mathf.Clamp(index, 0, Mathf.Max(0, chain.Count - 1));
        if (chain.Count > 0 && QuestManager.I != null)
            QuestManager.I.StartQuest(chain[currentIndex]);
    }

    private void Advance()
    {
        currentIndex++;
        if (currentIndex >= chain.Count) return; // fin
        if (QuestManager.I == null) return;

        QuestManager.I.StartQuest(chain[currentIndex]);
    }
}
