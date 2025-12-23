using UnityEngine;
using TMPro;
using UnityEngine.UI;
using System;
using UnityEngine.InputSystem;

public class MiniGameUI : MonoBehaviour
{
    public GameObject root;
    public TMP_Text titleText;
    public TMP_Text howToText;
    public TMP_Text difficultyText;
    public Button startButton;
    public Button cancelButton;

    private Action onStart;
    private Action onCancel;

    [Header("Cancel Settings")]
    public int maxCancelUses = 3;
    public int cancelUses;

    private void Awake()
    {
        if (root != null) root.SetActive(false);

    }

    public void ShowIntro(string title, string howTo, Action start, Action cancel, bool allowCancel = true)
    {
        onStart = start;
        onCancel = cancel;

        if (titleText) titleText.text = title;
        if (howToText) howToText.text = howTo;

        if (root) root.SetActive(true);

        startButton.onClick.RemoveAllListeners();
        cancelButton.onClick.RemoveAllListeners();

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
        if (root) root.SetActive(false);
        onStart = null;
        onCancel = null;
    }
}
