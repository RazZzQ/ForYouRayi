using UnityEngine;
using TMPro;
using System.Collections.Generic;

public class DialogueViewUI : MonoBehaviour
{
    public CanvasGroup cg;
    public TMP_Text speakerText;
    public TMP_Text bodyText;
    [SerializeField] private bool forceParentCanvasGroupsVisible = true;
    [SerializeField] private bool hideForcedParentCanvasGroups = true;

    private readonly List<CanvasGroup> forcedGroups = new();

    public bool IsVisible => cg != null && cg.alpha > 0.001f;

    private void Awake()
    {
        if (cg == null)
            cg = GetComponent<CanvasGroup>();

        if (cg == null)
            cg = gameObject.AddComponent<CanvasGroup>();
    }

    public void Show()
    {
        gameObject.SetActive(true);
        forcedGroups.Clear();

        if (forceParentCanvasGroupsVisible)
        {
            foreach (var group in GetComponentsInParent<CanvasGroup>(true))
            {
                if (group == null) continue;

                group.alpha = 1f;
                group.blocksRaycasts = true;
                group.interactable = true;
                forcedGroups.Add(group);
            }
        }

        cg.alpha = 1f;
        cg.blocksRaycasts = true;
        cg.interactable = true;
    }

    public void Hide()
    {
        if (hideForcedParentCanvasGroups)
        {
            foreach (var group in forcedGroups)
            {
                if (group == null) continue;
                group.alpha = 0f;
                group.blocksRaycasts = false;
                group.interactable = false;
            }
        }

        forcedGroups.Clear();

        cg.alpha = 0f;
        cg.blocksRaycasts = false;
        cg.interactable = false;

        if (bodyText != null)
            bodyText.text = "";
    }

    public void SetSpeaker(string speakerName, bool isPlayer)
    {
        if (speakerText == null) return;

        speakerText.text = speakerName;
        speakerText.fontStyle = isPlayer ? FontStyles.Bold : FontStyles.Normal;
    }

    public void ClearBody()
    {
        if (bodyText == null) return;

        bodyText.text = "";
    }
}
