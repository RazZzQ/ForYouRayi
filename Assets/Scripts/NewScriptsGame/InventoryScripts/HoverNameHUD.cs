using UnityEngine;
using TMPro;

public class HoverNameHUD : MonoBehaviour
{
    public TMP_Text hoverText;

    public void Set(string text)
    {
        hoverText.text = text;
        hoverText.alpha = 1f;
    }

    public void Clear()
    {
        hoverText.text = "";
        hoverText.alpha = 0f;
    }
}
