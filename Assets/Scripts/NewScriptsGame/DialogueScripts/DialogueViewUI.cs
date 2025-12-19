using UnityEngine;
using TMPro;
public class DialogueViewUI : MonoBehaviour
{
    public CanvasGroup cg;
    public TMP_Text speakerText;
    public TMP_Text bodyText;

    public bool IsVisible => cg != null && cg.alpha > 0.001f;

    public void Show()
    {
        cg.alpha = 1f;
        cg.blocksRaycasts = true;
        cg.interactable = true;
    }

    public void Hide()
    {
        cg.alpha = 0f;
        cg.blocksRaycasts = false;
        cg.interactable = false;
    }

    public void SetSpeaker(string speakerName, bool isPlayer)
    {
        speakerText.text = speakerName;
        speakerText.fontStyle = isPlayer ? FontStyles.Bold : FontStyles.Normal;
    }

    public void ClearBody()
    {
        bodyText.text = "";
    }
}
