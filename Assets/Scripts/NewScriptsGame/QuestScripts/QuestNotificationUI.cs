using DG.Tweening;
using TMPro;
using UnityEngine;

public class QuestNotificationUI : MonoBehaviour
{
    [Header("Refs")]
    [SerializeField] private RectTransform panel;
    [SerializeField] private CanvasGroup canvasGroup;
    [SerializeField] private TMP_Text titleText;
    [SerializeField] private TMP_Text bodyText;
    [SerializeField] private TMP_Text hintText;

    [Header("Config")]
    [SerializeField] private string questKeyHint = "C";
    [SerializeField] private float showTime = 2.8f;
    [SerializeField] private float inDuration = 0.3f;
    [SerializeField] private float outDuration = 0.22f;
    [SerializeField] private Vector2 hiddenOffset = new Vector2(-420f, 0f);

    private Tween seq;

    private void Awake()
    {
        if (panel == null)
            panel = (RectTransform)transform;

        if (canvasGroup == null)
            canvasGroup = GetComponent<CanvasGroup>();

        if (canvasGroup == null && panel != null)
            canvasGroup = panel.GetComponent<CanvasGroup>();

        if (canvasGroup == null && panel != null)
            canvasGroup = panel.gameObject.AddComponent<CanvasGroup>();

        if (canvasGroup != null)
        {
            canvasGroup.alpha = 0f;
            canvasGroup.interactable = false;
            canvasGroup.blocksRaycasts = false;
        }

        if (titleText != null) titleText.text = "";
        if (bodyText != null) bodyText.text = "";
        if (hintText != null) hintText.text = "";

        if (panel != null)
        {
            panel.anchoredPosition += hiddenOffset;
            panel.gameObject.SetActive(false);
        }
    }

    public void ShowNewQuest(string questTitle, string extra = "")
    {
        ShowInternal("Nueva mision", questTitle, extra);
    }

    public void ShowUpdatedQuest(string questTitle, string extra = "")
    {
        ShowInternal("Mision actualizada", questTitle, extra);
    }

    private void ShowInternal(string title, string main, string extra)
    {
        if (panel == null || canvasGroup == null) return;

        panel.gameObject.SetActive(true);

        if (titleText != null)
            titleText.text = title;

        if (bodyText != null)
            bodyText.text = string.IsNullOrWhiteSpace(extra) ? main : $"{main}\n{extra}";

        if (hintText != null)
            hintText.text = $"Presiona [{questKeyHint}] para ver Misiones";

        seq?.Kill();

        Vector2 basePos = panel.anchoredPosition - hiddenOffset;
        panel.anchoredPosition = basePos + hiddenOffset;
        canvasGroup.alpha = 0f;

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
                if (panel != null)
                    panel.gameObject.SetActive(false);
            });

        canvasGroup.interactable = false;
        canvasGroup.blocksRaycasts = false;
    }
}
