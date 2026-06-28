using UnityEngine;
using UnityEngine.UI;
using TMPro;
using System.Collections.Generic;
using System.Linq;
using DG.Tweening;

public class InventoryPanelUI : MonoBehaviour
{
    [Header("Data")]
    public ItemDatabase database;

    [Header("Panel Root (se activa / desactiva)")]
    public GameObject panelRoot;

    [Header("Roots")]
    public GameObject listRoot;
    public GameObject detailsRoot;

    [Header("Grid (Auto)")]
    public Transform itemsContainer;            // padre con GridLayoutGroup
    public InventoryItemSlot slotPrefab;

    [Header("Details UI (Grande)")]
    public Image detailIcon;
    public TMP_Text detailName;
    public TMP_Text detailDesc;
    public Button detailsBackButton;

    [Header("Hotbar Assignment (Optional)")]
    public HotbarController hotbar;
    public Button[] assignToSlotButtons = new Button[3];

    [Header("Sorting")]
    public bool keyItemsFirst = true;

    [Header("Tween")]
    public float openDuration = 0.25f;
    public float swapDuration = 0.22f;
    public Ease openEase = Ease.OutBack;
    public Ease closeEase = Ease.InBack;
    public Ease swapEase = Ease.OutCubic;

    public CanvasGroup panelCanvasGroup;

    [Header("Tween Refs")]
    public RectTransform panelRect;
    public RectTransform listRect;
    public RectTransform detailsRect;

    // Opcional: un “highlight” al seleccionar item
    public RectTransform detailsContentRect;
    public bool IsOpen { get; private set; }
    private readonly List<InventoryItemSlot> spawned = new();
    private Tween openTween;
    private Tween closeTween;
    private string selectedItemId;
    private void Start()
    {
        if (panelRoot) panelRoot.SetActive(false);

        if (detailsBackButton)
        {
            detailsBackButton.onClick.RemoveAllListeners();
            detailsBackButton.onClick.AddListener(HideDetails);
        }

        for (int i = 0; i < assignToSlotButtons.Length; i++)
        {
            int slotIndex = i;
            if (assignToSlotButtons[i] == null) continue;
            assignToSlotButtons[i].onClick.RemoveAllListeners();
            assignToSlotButtons[i].onClick.AddListener(() => AssignSelectedToHotbar(slotIndex));
        }

        if (InventorySystem.I != null)
            InventorySystem.I.OnInventoryChanged += OnInventoryChanged;
        else
            Debug.LogWarning("InventoryPanelUI: InventorySystem no está disponible.");

        // Estado inicial
        ShowList();
    }

    private void OnDestroy()
    {
        if (InventorySystem.I != null)
            InventorySystem.I.OnInventoryChanged -= OnInventoryChanged;
    }

    private void OnInventoryChanged()
    {
        // Solo refrescamos si está abierto (evita instanciar “apagado”)
        if (panelRoot != null && panelRoot.activeSelf)
            Refresh();
    }

    public void Toggle()
    {
        if (panelRoot == null) return;
        bool newState = !panelRoot.activeSelf;

        if (newState)
        {
            panelRoot.SetActive(true);
            ShowList();
            Refresh();
            PlayOpen();
        }
        else
        {
            PlayClose();
        }
    }

    private void ShowList()
    {
        if (listRoot) listRoot.SetActive(true);
        if (detailsRoot) detailsRoot.SetActive(true); // lo dejamos activo para animar

        if (listRect == null || detailsRect == null)
        {
            if (detailsRoot) detailsRoot.SetActive(false);
            return;
        }

        // posiciones: lista al centro, details a la derecha (fuera)
        listRect.anchoredPosition = Vector2.zero;
        detailsRect.anchoredPosition = new Vector2(detailsRect.rect.width, 0f);

        // al final dejamos details apagado
        detailsRect.gameObject.SetActive(false);
    }

    private void ShowDetailsRoot()
    {
        if (listRect == null || detailsRect == null)
        {
            if (listRoot) listRoot.SetActive(false);
            if (detailsRoot) detailsRoot.SetActive(true);
            return;
        }

        detailsRect.gameObject.SetActive(true);

        float w = Mathf.Max(600f, detailsRect.rect.width);

        // lista sale a la izquierda, details entra al centro
        listRect.DOKill();
        detailsRect.DOKill();

        listRect.DOAnchorPos(new Vector2(-w, 0f), swapDuration).SetEase(swapEase);
        detailsRect.anchoredPosition = new Vector2(w, 0f);
        detailsRect.DOAnchorPos(Vector2.zero, swapDuration).SetEase(swapEase)
            .OnComplete(() =>
            {
                if (listRoot) listRoot.SetActive(false);
            });

        // pequeño “pop” opcional al entrar details
        if (detailsContentRect != null)
        {
            detailsContentRect.DOKill();
            detailsContentRect.localScale = Vector3.one * 0.96f;
            detailsContentRect.DOScale(1f, 0.18f).SetEase(Ease.OutBack);
        }
    }

    public void HideDetails()
    {
        if (listRect == null || detailsRect == null)
        {
            ShowList();
            return;
        }

        if (listRoot) listRoot.SetActive(true);
        float w = Mathf.Max(600f, detailsRect.rect.width);

        listRect.DOKill();
        detailsRect.DOKill();

        listRect.anchoredPosition = new Vector2(-w, 0f);
        listRect.DOAnchorPos(Vector2.zero, swapDuration).SetEase(swapEase);

        detailsRect.DOAnchorPos(new Vector2(w, 0f), swapDuration).SetEase(swapEase)
            .OnComplete(() =>
            {
                if (detailsRoot) detailsRoot.SetActive(false);
            });
    }

    private void ClearSlots()
    {
        for (int i = 0; i < spawned.Count; i++)
            if (spawned[i] != null) Destroy(spawned[i].gameObject);
        spawned.Clear();
    }

    private void Refresh()
    {
        if (database == null || itemsContainer == null || slotPrefab == null || InventorySystem.I == null) return;

        ClearSlots();

        // Construimos lista de items actuales
        var all = InventorySystem.I.GetAll();

        var defs = new List<(ItemDefinition def, int amount)>();
        foreach (var kv in all)
        {
            if (kv.Value <= 0) continue;
            var def = database.Get(kv.Key);
            if (def == null) continue;
            defs.Add((def, kv.Value));
        }

        // Orden bonito (sin mapeos)
        IEnumerable<(ItemDefinition def, int amount)> ordered = defs;

        if (keyItemsFirst)
            ordered = ordered.OrderByDescending(x => x.def != null && x.def.itemId.StartsWith("portal_piece")); // ejemplo simple

        ordered = defs
        .OrderByDescending(x => keyItemsFirst && IsPriorityCategory(x.def.category))
        .ThenBy(x => x.def.displayName ?? "");
        // Crear slots
        foreach (var entry in ordered)
        {
            var slot = Instantiate(slotPrefab, itemsContainer);
            slot.gameObject.SetActive(true);

            slot.Bind(entry.def, entry.amount);

            slot.button.onClick.RemoveAllListeners();
            string id = entry.def.itemId;
            slot.button.onClick.AddListener(() =>
            {
                slot.transform.DOKill();
                slot.transform.DOScale(1.06f, 0.08f).SetLoops(2, LoopType.Yoyo);
                ShowDetails(id);
            });

            spawned.Add(slot);
        }

        // Auto mostrar details del primero (opcional)
        if (defs.Count > 0)
            ShowDetails(defs[0].def.itemId);
        else
            ShowList(); // si no hay items, quedate en lista
    }

    private bool IsPriorityCategory(ItemCategory category)
    {
        return category == ItemCategory.Portal
            || category == ItemCategory.KeyItem
            || category == ItemCategory.Memory;
    }

    private void ShowDetails(string itemId)
    {
        var def = database.Get(itemId);
        if (def == null) return;
        selectedItemId = itemId;

        if (detailIcon)
        {
            detailIcon.sprite = def.icon;
            detailIcon.preserveAspect = true;
        }

        if (detailName) detailName.text = def.displayName;
        if (detailDesc) detailDesc.text = def.description;

        ShowDetailsRoot();
    }

    public void AssignSelectedToHotbar(int slotIndex)
    {
        if (hotbar == null)
            hotbar = FindFirstObjectByType<HotbarController>();

        if (hotbar == null || string.IsNullOrWhiteSpace(selectedItemId))
            return;

        hotbar.AssignItem(slotIndex, selectedItemId);
    }

    private void PlayOpen()
    {
        if (panelRect == null || panelCanvasGroup == null) return;

        openTween?.Kill();
        closeTween?.Kill();

        panelCanvasGroup.alpha = 0f;
        panelCanvasGroup.blocksRaycasts = true;
        panelCanvasGroup.interactable = true;

        panelRect.localScale = Vector3.one * 0.85f;

        openTween = DOTween.Sequence()
            .Append(panelCanvasGroup.DOFade(1f, openDuration))
            .Join(panelRect.DOScale(1f, openDuration).SetEase(openEase));
    }

    private void PlayClose()
    {
        if (panelRect == null || panelCanvasGroup == null) return;

        openTween?.Kill();
        closeTween?.Kill();

        panelCanvasGroup.blocksRaycasts = false;
        panelCanvasGroup.interactable = false;

        closeTween = DOTween.Sequence()
            .Append(panelCanvasGroup.DOFade(0f, openDuration * 0.9f))
            .Join(panelRect.DOScale(0.85f, openDuration).SetEase(closeEase))
            .OnComplete(() =>
            {
                if (panelRoot) panelRoot.SetActive(false);
            });
    }

    public void SetOpen(bool open)
    {
        IsOpen = open;

        if (panelRoot == null) return;

        if (open)
        {
            if (!panelRoot.activeSelf) panelRoot.SetActive(true);
            ShowList();
            Refresh();
            PlayOpen();
        }
        else
        {
            PlayClose();
        }
    }
}
