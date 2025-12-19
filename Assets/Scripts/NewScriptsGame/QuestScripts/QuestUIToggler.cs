using DG.Tweening;
using UnityEngine;
using UnityEngine.InputSystem;

public class QuestUIToggler : MonoBehaviour
{
    [Header("UI Refs")]
    public RectTransform panel;

    [Header("Tween")]
    public float tweenTime = 0.25f;
    public float hiddenScale = 0.98f;

    [Tooltip("Cuánto afuera se va el panel (en px).")]
    public float offscreenPadding = 40f;

    private CanvasGroup cg;
    private Vector2 shownPos;
    private Vector2 hiddenPos;
    private bool isOpen;

    private Tween tFade, tMove, tScale;

    private void Awake()
    {
        cg = GetComponent<CanvasGroup>();
        if (panel == null) panel = GetComponent<RectTransform>();

        shownPos = panel.anchoredPosition;

        // Calcula posición escondida: a la izquierda fuera de pantalla
        // Asume anchors a la izquierda (lo típico para un panel lateral).
        float width = panel.rect.width;
        hiddenPos = shownPos + Vector2.left * (width + offscreenPadding);

        ForceClosed();
    }

    public void OnToggleQuest(InputAction.CallbackContext ctx)
    {
        if (!ctx.performed) return;
        Toggle();
    }

    public void Toggle()
    {
        if (isOpen) Close();
        else Open();
    }

    public void Open()
    {
        isOpen = true;
        KillTweens();

        cg.blocksRaycasts = true;
        cg.interactable = true;

        tFade  = cg.DOFade(1f, tweenTime).SetUpdate(true);
        tMove  = panel.DOAnchorPos(shownPos, tweenTime).SetEase(Ease.OutCubic).SetUpdate(true);
        tScale = panel.DOScale(1f, tweenTime).SetEase(Ease.OutBack).SetUpdate(true);
    }

    public void Close()
    {
        isOpen = false;
        KillTweens();

        cg.blocksRaycasts = false;
        cg.interactable = false;

        tFade  = cg.DOFade(0f, tweenTime).SetUpdate(true);
        tMove  = panel.DOAnchorPos(hiddenPos, tweenTime).SetEase(Ease.InCubic).SetUpdate(true);
        tScale = panel.DOScale(hiddenScale, tweenTime).SetEase(Ease.InCubic).SetUpdate(true);
    }

    private void ForceClosed()
    {
        isOpen = false;
        cg.alpha = 0f;
        cg.blocksRaycasts = false;
        cg.interactable = false;

        panel.anchoredPosition = hiddenPos;
        panel.localScale = Vector3.one * hiddenScale;
    }

    private void KillTweens()
    {
        tFade?.Kill();
        tMove?.Kill();
        tScale?.Kill();
    }
}
