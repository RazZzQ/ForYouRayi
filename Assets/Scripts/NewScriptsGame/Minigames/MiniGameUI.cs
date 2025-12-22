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
    public Button startButton;
    public Button cancelButton;

    private Action onStart;
    private Action onCancel;

    private void Awake()
    {
        if (root != null) root.SetActive(false);

    }

    public void ShowIntro(string title, string howTo, Action start, Action cancel)
    {
        onStart = start;
        onCancel = cancel;

        if (titleText) titleText.text = title;
        if (howToText) howToText.text = howTo;

        if (root) root.SetActive(true);
        
        startButton.onClick.RemoveAllListeners();
        cancelButton.onClick.RemoveAllListeners();

        startButton.onClick.AddListener(() => onStart?.Invoke());
        cancelButton.onClick.AddListener(() => onCancel?.Invoke());
    }

    public void Hide()
    {
        if (root) root.SetActive(false);
        onStart = null;
        onCancel = null;
    }
}
