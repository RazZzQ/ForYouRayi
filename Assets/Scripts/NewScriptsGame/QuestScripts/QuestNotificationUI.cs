using UnityEngine;
using TMPro;
using DG.Tweening;

public class QuestNotificationUI : MonoBehaviour
{
    [Header("Refs")]
    [SerializeField] private RectTransform panel;
    [SerializeField] private CanvasGroup canvasGroup;
    [SerializeField] private TMP_Text titleText;
    [SerializeField] private TMP_Text bodyText;
    [SerializeField] private TMP_Text hintText;

    [Header("Config")]
    [SerializeField] private string questKeyHint = "C";      // la tecla real de Misiones
    [SerializeField] private float showTime = 2.4f;
    [SerializeField] private float inDuration = 0.25f;
    [SerializeField] private float outDuration = 0.20f;
    [SerializeField] private Vector2 hiddenOffset = new Vector2(-420f, 0f); // entra desde izquierda

    private Tween seq;

    private void Awake()
    {
        if (!panel) panel = (RectTransform)transform;
        if (!canvasGroup) canvasGroup = GetComponent<CanvasGroup>();

        // estado inicial
        canvasGroup.alpha = 0f;
        canvasGroup.interactable = false;
        canvasGroup.blocksRaycasts = false;

        panel.anchoredPosition += hiddenOffset;
    }

    public void ShowNewQuest(string questTitle, string extra = "")
    {
        ShowInternal("Nueva misión", questTitle, extra);
    }

    public void ShowUpdatedQuest(string questTitle, string extra = "")
    {
        ShowInternal("Misión actualizada", questTitle, extra);
    }

    private void ShowInternal(string title, string main, string extra)
    {
        if (titleText) titleText.text = title;
        if (bodyText) bodyText.text = string.IsNullOrWhiteSpace(extra) ? main : $"{main}\n{extra}";
        if (hintText) hintText.text = $"Presiona [{questKeyHint}] para ver Misiones";

        seq?.Kill();

        // reset posición (offscreen)
        Vector2 basePos = panel.anchoredPosition - hiddenOffset;
        panel.anchoredPosition = basePos + hiddenOffset;

        canvasGroup.alpha = 0f;

        // animación: slide + fade in, hold, fade out + slide back
        seq = DOTween.Sequence()
            .Append(panel.DOAnchorPos(basePos, inDuration).SetEase(Ease.OutBack))
            .Join(canvasGroup.DOFade(1f, inDuration))
            .AppendInterval(showTime)
            .Append(panel.DOAnchorPos(basePos + hiddenOffset, outDuration).SetEase(Ease.InBack))
            .Join(canvasGroup.DOFade(0f, outDuration))
            .OnComplete(() =>
            {
                canvasGroup.interactable = false;
                canvasGroup.blocksRaycasts = false;
            });

        canvasGroup.interactable = false;
        canvasGroup.blocksRaycasts = false;
    }
}
