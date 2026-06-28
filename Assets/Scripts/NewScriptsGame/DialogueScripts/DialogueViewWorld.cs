using DG.Tweening;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class DialogueViewWorld : MonoBehaviour
{
    private enum BubbleResizeMode
    {
        WorldSprite,
        RectTransform
    }

    public GameObject root;
    public TMP_Text text3D;

    [Header("Follow")]
    public Transform followTarget;            // cabeza del NPC
    public Vector3 offset = new Vector3(0, 2.2f, 0);

    [Header("Billboard")]
    public Transform lookAt;                  // camara

    [Header("Dynamic World Dialogue Bubble")]
    [SerializeField] private bool resizeBubbleWithTypewriter = true;
    [SerializeField] private BubbleResizeMode bubbleResizeMode = BubbleResizeMode.WorldSprite;
    [SerializeField] private SpriteRenderer bubbleSprite;
    [SerializeField] private Transform bubbleVisual;
    [SerializeField] private RectTransform bubbleRect;
    [SerializeField] private Vector2 bubbleMinSize = new(1.55f, 0.58f);
    [SerializeField] private Vector2 bubbleMaxSize = new(3.75f, 1.65f);
    [SerializeField] private Vector2 bubblePadding = new(0.3f, 0.24f);
    [SerializeField] private float bubbleWorldScaleMultiplier = 0.82f;
    [SerializeField] private float bubbleResizeDuration = 0.12f;
    [SerializeField] private Ease bubbleResizeEase = Ease.OutSine;
    [SerializeField] private float widthGrowthThreshold = 0.08f;
    [SerializeField] private bool recalculateEveryCharacter = false;
    [SerializeField] private int characterResizeInterval = 3;
    [SerializeField] private bool updateTextWrappingSize = true;

    [Header("World TMP Text Box")]
    [SerializeField] private Vector2 textBoxMinSize = new(10f, 2.5f);
    [SerializeField] private Vector2 textBoxMaxSize = new(20f, 6.5f);
    [SerializeField] private Vector2 textBoxPadding = new(1.2f, 0.8f);
    [SerializeField] private float textBoxHeightThreshold = 0.08f;

    public bool IsVisible => root != null && root.activeSelf;

    private ContentSizeFitter contentSizeFitter;
    private bool contentSizeFitterWasEnabled;
    private Vector2 currentTargetSize;
    private Vector2 currentTextBoxSize;
    private Vector3 initialBubbleVisualScale = Vector3.one;
    private bool capturedInitialVisualState;
    private string speakerPrefix = "";
    private int visibleCharacterCount;
    private Tweener resizeTween;

    private void Awake()
    {
        NormalizeWorldBubbleUnitsIfNeeded();
        ResolveBubbleRefs();
        currentTargetSize = bubbleMinSize;
        currentTextBoxSize = textBoxMinSize;
    }

    private void OnValidate()
    {
        NormalizeWorldBubbleUnitsIfNeeded();
    }

    private void LateUpdate()
    {
        if (root == null || !root.activeSelf) return;

        if (followTarget != null)
            transform.position = followTarget.position + offset;

        if (lookAt == null && Camera.main != null)
            lookAt = Camera.main.transform;

        if (lookAt != null)
        {
            Vector3 dir = transform.position - lookAt.position;
            transform.rotation = Quaternion.LookRotation(dir);
        }
    }

    public void Show()
    {
        if (root != null)
            root.SetActive(true);

        ResetBubbleSize();
    }

    public void Hide()
    {
        CancelBubbleResizeTween();

        if (contentSizeFitter != null)
            contentSizeFitter.enabled = contentSizeFitterWasEnabled;

        if (root != null)
            root.SetActive(false);

        followTarget = null;

        if (text3D != null)
            text3D.text = "";
    }

    public void SetSpeakerAndClear(string speakerName, bool isPlayer)
    {
        speakerPrefix = $"<b>{speakerName}</b>\n";
        visibleCharacterCount = 0;

        if (text3D != null)
            text3D.text = speakerPrefix;

        ResetBubbleSize();
        RequestBubbleResize(false);
    }

    public void AppendChar(char c)
    {
        if (text3D == null) return;

        text3D.text += c;
        visibleCharacterCount++;

        if (!resizeBubbleWithTypewriter)
            return;

        bool shouldRecalculate = recalculateEveryCharacter
            || c == ' '
            || c == '\n'
            || visibleCharacterCount % Mathf.Max(1, characterResizeInterval) == 0;

        if (shouldRecalculate)
            RequestBubbleResize(true);
    }

    public void SetFullText(string speakerName, string body)
    {
        speakerPrefix = $"<b>{speakerName}</b>\n";

        if (text3D != null)
            text3D.text = speakerPrefix + body;

        visibleCharacterCount = body != null ? body.Length : 0;
        ApplyFinalBubbleSize();
    }

    private void ResolveBubbleRefs()
    {
        if (bubbleSprite == null && root != null)
            bubbleSprite = root.GetComponentInChildren<SpriteRenderer>(true);

        if (bubbleSprite == null)
            bubbleSprite = GetComponentInChildren<SpriteRenderer>(true);

        if (bubbleVisual == null && bubbleSprite != null)
            bubbleVisual = bubbleSprite.transform;

        if (bubbleRect == null && root != null)
            bubbleRect = root.GetComponent<RectTransform>();

        if (bubbleRect == null)
            bubbleRect = GetComponent<RectTransform>();

        if (bubbleRect != null)
        {
            contentSizeFitter = bubbleRect.GetComponent<ContentSizeFitter>();
            if (contentSizeFitter != null)
                contentSizeFitterWasEnabled = contentSizeFitter.enabled;
        }

        if (!capturedInitialVisualState && bubbleVisual != null)
        {
            initialBubbleVisualScale = bubbleVisual.localScale;
            capturedInitialVisualState = true;
        }
    }

    private void ResetBubbleSize()
    {
        ResolveBubbleRefs();
        CancelBubbleResizeTween();

        currentTargetSize = bubbleMinSize;
        currentTextBoxSize = textBoxMinSize;

        if (contentSizeFitter != null && resizeBubbleWithTypewriter && bubbleResizeMode == BubbleResizeMode.RectTransform)
        {
            contentSizeFitterWasEnabled = contentSizeFitter.enabled;
            contentSizeFitter.enabled = false;
        }

        if (resizeBubbleWithTypewriter)
        {
            SetTextBoxSize(textBoxMinSize);
            SetBubbleSize(bubbleMinSize);
        }
    }

    private Vector2 CalculateBubbleTargetSize()
    {
        Vector2 textSize = CalculateTextBoxTargetSize();
        currentTextBoxSize = textSize;

        float widthT = Mathf.InverseLerp(textBoxMinSize.x, textBoxMaxSize.x, textSize.x);
        float heightT = Mathf.InverseLerp(textBoxMinSize.y, textBoxMaxSize.y, textSize.y);

        float width = Mathf.Lerp(bubbleMinSize.x, bubbleMaxSize.x, widthT);
        float height = Mathf.Lerp(bubbleMinSize.y, bubbleMaxSize.y, heightT);

        Vector2 target = new(
            Mathf.Clamp(width, bubbleMinSize.x, bubbleMaxSize.x),
            Mathf.Clamp(height, bubbleMinSize.y, bubbleMaxSize.y)
        );

        return bubbleResizeMode == BubbleResizeMode.WorldSprite
            ? target * Mathf.Max(0.1f, bubbleWorldScaleMultiplier)
            : target;
    }

    private Vector2 CalculateTextBoxTargetSize()
    {
        if (text3D == null)
            return textBoxMinSize;

        float maxTextWidth = Mathf.Max(1f, textBoxMaxSize.x - textBoxPadding.x);
        Vector2 preferred = text3D.GetPreferredValues(text3D.text, maxTextWidth, 0f);

        float width = Mathf.Clamp(preferred.x + textBoxPadding.x, textBoxMinSize.x, textBoxMaxSize.x);
        float height = Mathf.Clamp(preferred.y + textBoxPadding.y, textBoxMinSize.y, textBoxMaxSize.y);

        return new Vector2(width, height);
    }

    private void RequestBubbleResize(bool animated)
    {
        if (!resizeBubbleWithTypewriter || text3D == null)
            return;

        Vector2 targetSize = CalculateBubbleTargetSize();
        bool widthChanged = Mathf.Abs(targetSize.x - currentTargetSize.x) >= widthGrowthThreshold;
        bool heightChanged = Mathf.Abs(currentTextBoxSize.y - text3D.rectTransform.sizeDelta.y) >= textBoxHeightThreshold
            || Mathf.Abs(targetSize.y - currentTargetSize.y) >= 0.02f;

        if (!widthChanged && !heightChanged)
            return;

        currentTargetSize = targetSize;
        SetTextBoxSize(currentTextBoxSize);

        CancelBubbleResizeTween();

        if (!animated || bubbleResizeDuration <= 0f)
        {
            SetBubbleSize(targetSize);
            return;
        }

        if (bubbleResizeMode == BubbleResizeMode.RectTransform && bubbleRect != null)
        {
            resizeTween = bubbleRect.DOSizeDelta(targetSize, bubbleResizeDuration)
                .SetEase(bubbleResizeEase)
                .SetUpdate(false);
            return;
        }

        if (bubbleResizeMode == BubbleResizeMode.WorldSprite)
        {
            resizeTween = DOVirtual.Vector2(GetCurrentWorldBubbleSize(), targetSize, bubbleResizeDuration, SetBubbleSize)
                .SetEase(bubbleResizeEase)
                .SetUpdate(false);
        }
    }

    private void ApplyFinalBubbleSize()
    {
        if (!resizeBubbleWithTypewriter || text3D == null)
            return;

        currentTargetSize = CalculateBubbleTargetSize();
        SetTextBoxSize(currentTextBoxSize);
        CancelBubbleResizeTween();
        SetBubbleSize(currentTargetSize);
    }

    private void CancelBubbleResizeTween()
    {
        if (resizeTween == null)
            return;

        resizeTween.Kill();
        resizeTween = null;
    }

    private void SetBubbleSize(Vector2 size)
    {
        if (bubbleResizeMode == BubbleResizeMode.WorldSprite)
        {
            if (bubbleSprite != null && bubbleSprite.drawMode != SpriteDrawMode.Simple)
            {
                bubbleSprite.size = size;
                return;
            }

            if (bubbleVisual != null)
            {
                float baseX = Mathf.Max(0.001f, bubbleMinSize.x);
                float baseY = Mathf.Max(0.001f, bubbleMinSize.y);
                bubbleVisual.localScale = new Vector3(
                    initialBubbleVisualScale.x * (size.x / baseX),
                    initialBubbleVisualScale.y * (size.y / baseY),
                    initialBubbleVisualScale.z
                );
            }

            return;
        }

        if (bubbleRect != null)
        {
            bubbleRect.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal, size.x);
            bubbleRect.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical, size.y);
        }
    }

    private void SetTextBoxSize(Vector2 size)
    {
        if (!updateTextWrappingSize || text3D == null)
            return;

        text3D.textWrappingMode = TextWrappingModes.Normal;
        text3D.overflowMode = TextOverflowModes.Overflow;
        text3D.rectTransform.sizeDelta = new Vector2(
            Mathf.Max(1f, size.x),
            Mathf.Max(1f, size.y)
        );
    }

    private Vector2 GetCurrentWorldBubbleSize()
    {
        if (bubbleResizeMode == BubbleResizeMode.RectTransform && bubbleRect != null)
            return bubbleRect.sizeDelta;

        if (bubbleSprite != null && bubbleSprite.drawMode != SpriteDrawMode.Simple)
            return bubbleSprite.size;

        if (bubbleVisual != null)
        {
            float baseX = Mathf.Max(0.001f, initialBubbleVisualScale.x);
            float baseY = Mathf.Max(0.001f, initialBubbleVisualScale.y);
            return new Vector2(
                bubbleMinSize.x * (bubbleVisual.localScale.x / baseX),
                bubbleMinSize.y * (bubbleVisual.localScale.y / baseY)
            );
        }

        return currentTargetSize;
    }

    private void NormalizeWorldBubbleUnitsIfNeeded()
    {
        if (bubbleResizeMode != BubbleResizeMode.WorldSprite)
            return;

        if (bubbleMinSize.x < 20f && bubbleMaxSize.x < 20f)
            return;

        const float uiToWorld = 0.01f;
        bubbleMinSize *= uiToWorld;
        bubbleMaxSize *= uiToWorld;
        bubblePadding *= uiToWorld;
        widthGrowthThreshold *= uiToWorld;
    }
}
