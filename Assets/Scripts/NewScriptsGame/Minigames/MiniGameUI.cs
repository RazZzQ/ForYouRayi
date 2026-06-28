using UnityEngine;
using TMPro;
using UnityEngine.UI;
using System;
using UnityEngine.InputSystem;
using DG.Tweening;

public class MiniGameUI : MonoBehaviour
{
    public GameObject root;
    public TMP_Text titleText;
    public TMP_Text howToText;
    public TMP_Text difficultyText;
    public Button startButton;
    public Button cancelButton;
    [SerializeField] private CanvasGroup canvasGroup;
    [SerializeField] private float fadeDuration = 0.2f;

    private Action onStart;
    private Action onCancel;

    [Header("Cancel Settings")]
    public int maxCancelUses = 3;
    public int cancelUses;

    private void Awake()
    {
        if (root == null)
            return;

        if (canvasGroup == null)
            canvasGroup = root.GetComponent<CanvasGroup>();
        if (canvasGroup == null)
            canvasGroup = root.AddComponent<CanvasGroup>();

        canvasGroup.alpha = 0f;
        canvasGroup.interactable = false;
        canvasGroup.blocksRaycasts = false;
        root.SetActive(false);
    }

    public void ShowIntro(string title, string howTo, Action start, Action cancel, bool allowCancel = true)
    {
        onStart = start;
        onCancel = cancel;

        if (titleText) titleText.text = title;
        if (howToText) howToText.text = howTo;

        if (root) root.SetActive(true);
        if (canvasGroup != null)
        {
            canvasGroup.DOKill();
            canvasGroup.alpha = 0f;
            canvasGroup.interactable = true;
            canvasGroup.blocksRaycasts = true;
            canvasGroup.DOFade(1f, Mathf.Max(0.01f, fadeDuration)).SetUpdate(true);
        }

        if (startButton)
            startButton.onClick.RemoveAllListeners();
        if (cancelButton)
            cancelButton.onClick.RemoveAllListeners();

        if (startButton)
            startButton.onClick.AddListener(() => onStart?.Invoke());
        if (cancelButton)
        {
            cancelButton.gameObject.SetActive(allowCancel);

            if (allowCancel)
                cancelButton.onClick.AddListener(() => onCancel?.Invoke());
        }
    }
    public void OnCancelPressed()
    {
        cancelUses++;

        onCancel?.Invoke();

        if (cancelUses >= maxCancelUses)
        {
            if (cancelButton)
                cancelButton.interactable = false;
            Debug.Log("Cancel deshabilitado: se alcanzó el límite de intentos.");
        }
    }

    public void SetDifficultyLabel(string label)
    {
        if (difficultyText) difficultyText.text = label;
    }
    
    public void Hide()
    {
        onStart = null;
        onCancel = null;

        if (root == null)
            return;

        if (canvasGroup == null)
        {
            root.SetActive(false);
            return;
        }

        canvasGroup.DOKill();
        canvasGroup.interactable = false;
        canvasGroup.blocksRaycasts = false;
        canvasGroup.DOFade(0f, Mathf.Max(0.01f, fadeDuration))
            .SetUpdate(true)
            .OnComplete(() =>
            {
                if (root != null)
                    root.SetActive(false);
            });
    }
}
