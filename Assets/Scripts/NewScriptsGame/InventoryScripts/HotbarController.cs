using System;
using UnityEngine;
using UnityEngine.InputSystem;

public class HotbarController : MonoBehaviour
{
    public const int SlotCount = 3;

    [Header("Refs")]
    [SerializeField] private ItemDatabase database;
    [SerializeField] private PlayerEquipmentController equipment;
    [SerializeField] private NewPlayerController playerController;
    [SerializeField] private PlayerInput playerInput;

    [Header("Slots")]
    [SerializeField] private string[] slotItemIds = new string[SlotCount];
    [Range(0, SlotCount - 1)]
    [SerializeField] private int selectedSlot;
    [SerializeField] private bool autoAssignNewEquipables = true;
    [SerializeField] private bool enableMouseWheel = true;

    [Header("Input Actions")]
    [SerializeField] private string slot1ActionName = "Player/HotbarSlot1";
    [SerializeField] private string slot2ActionName = "Player/HotbarSlot2";
    [SerializeField] private string slot3ActionName = "Player/HotbarSlot3";
    [SerializeField] private string scrollActionName = "Player/HotbarScroll";

    [Header("Audio")]
    [SerializeField] private AudioSource audioSource;
    [SerializeField] private AudioClip slotChangeClip;

    public event Action OnHotbarChanged;
    public event Action<int> OnSelectedSlotChanged;
    public int SelectedSlot => selectedSlot;

    private InputAction slot1Action;
    private InputAction slot2Action;
    private InputAction slot3Action;
    private InputAction scrollAction;

    private void Awake()
    {
        EnsureSlotArray();
        if (equipment == null)
            equipment = GetComponentInChildren<PlayerEquipmentController>(true);
        if (playerController == null)
            playerController = GetComponentInParent<NewPlayerController>();
        if (playerInput == null)
            playerInput = GetComponentInParent<PlayerInput>();
        if (database == null && GameDatabaseProvider.I != null)
            database = GameDatabaseProvider.I.itemDatabase;
    }

    private void OnEnable()
    {
        BindInputActions();
    }

    private void OnDisable()
    {
        UnbindInputActions();
    }

    private void Start()
    {
        if (InventorySystem.I == null)
        {
            Debug.LogWarning("[HotbarController] InventorySystem no esta disponible.", this);
            return;
        }

        InventorySystem.I.OnInventoryChanged += ValidateSlots;
        InventorySystem.I.OnItemAdded += HandleItemAdded;
        ValidateSlots();
        EquipSelectedSlot();
    }

    private void OnDestroy()
    {
        if (InventorySystem.I == null)
            return;

        InventorySystem.I.OnInventoryChanged -= ValidateSlots;
        InventorySystem.I.OnItemAdded -= HandleItemAdded;
    }

    public bool AssignItem(int slotIndex, string itemId)
    {
        EnsureSlotArray();
        if (!IsValidSlot(slotIndex) || InventorySystem.I == null || !InventorySystem.I.HasItem(itemId))
            return false;

        ItemDefinition definition = GetDefinition(itemId);
        if (definition == null || (!definition.canEquip && !definition.canUse && !definition.canPlace))
        {
            Debug.LogWarning($"[HotbarController] '{itemId}' no es equipable, usable ni colocable.", this);
            return false;
        }

        for (int i = 0; i < SlotCount; i++)
        {
            if (i != slotIndex && slotItemIds[i] == itemId)
                slotItemIds[i] = null;
        }

        slotItemIds[slotIndex] = itemId;
        OnHotbarChanged?.Invoke();

        if (slotIndex == selectedSlot)
            EquipSelectedSlot();

        return true;
    }

    public void ClearSlot(int slotIndex)
    {
        EnsureSlotArray();
        if (!IsValidSlot(slotIndex))
            return;

        bool selectedWasCleared = selectedSlot == slotIndex;
        slotItemIds[slotIndex] = null;
        if (selectedWasCleared && equipment != null)
            equipment.Unequip();

        OnHotbarChanged?.Invoke();
    }

    public void SelectSlot(int slotIndex)
    {
        if (!IsValidSlot(slotIndex))
            return;

        selectedSlot = slotIndex;
        PlaySlotChange();
        EquipSelectedSlot();
        OnSelectedSlotChanged?.Invoke(selectedSlot);
        OnHotbarChanged?.Invoke();
    }

    public string GetItemId(int slotIndex)
    {
        EnsureSlotArray();
        return IsValidSlot(slotIndex) ? slotItemIds[slotIndex] : null;
    }

    public ItemDefinition GetDefinitionForSlot(int slotIndex)
    {
        return GetDefinition(GetItemId(slotIndex));
    }

    public int GetAmountForSlot(int slotIndex)
    {
        string itemId = GetItemId(slotIndex);
        return InventorySystem.I != null && !string.IsNullOrWhiteSpace(itemId)
            ? InventorySystem.I.GetAmount(itemId)
            : 0;
    }

    private void EquipSelectedSlot()
    {
        if (equipment == null)
            return;

        string itemId = GetItemId(selectedSlot);
        ItemDefinition definition = GetDefinition(itemId);
        if (definition != null && definition.canEquip)
            equipment.Equip(itemId);
        else
            equipment.Unequip();
    }

    private void ValidateSlots()
    {
        EnsureSlotArray();
        bool changed = false;

        for (int i = 0; i < SlotCount; i++)
        {
            string itemId = slotItemIds[i];
            if (string.IsNullOrWhiteSpace(itemId))
                continue;

            if (InventorySystem.I == null || !InventorySystem.I.HasItem(itemId))
            {
                slotItemIds[i] = null;
                changed = true;
            }
        }

        if (changed)
            EquipSelectedSlot();

        OnHotbarChanged?.Invoke();
    }

    private void HandleItemAdded(string itemId, int amount)
    {
        if (!autoAssignNewEquipables || amount <= 0)
            return;

        ItemDefinition definition = GetDefinition(itemId);
        if (definition == null || (!definition.canEquip && !definition.canUse && !definition.canPlace))
            return;

        for (int i = 0; i < SlotCount; i++)
        {
            if (slotItemIds[i] == itemId)
                return;
        }

        for (int i = 0; i < SlotCount; i++)
        {
            if (string.IsNullOrWhiteSpace(slotItemIds[i]))
            {
                AssignItem(i, itemId);
                return;
            }
        }
    }

    private ItemDefinition GetDefinition(string itemId)
    {
        if (string.IsNullOrWhiteSpace(itemId))
            return null;

        if (database == null && GameDatabaseProvider.I != null)
            database = GameDatabaseProvider.I.itemDatabase;

        return database != null ? database.Get(itemId) : null;
    }

    private void EnsureSlotArray()
    {
        if (slotItemIds != null && slotItemIds.Length == SlotCount)
            return;

        string[] resized = new string[SlotCount];
        if (slotItemIds != null)
            Array.Copy(slotItemIds, resized, Mathf.Min(slotItemIds.Length, SlotCount));
        slotItemIds = resized;
    }

    private static bool IsValidSlot(int index)
    {
        return index >= 0 && index < SlotCount;
    }

    private void PlaySlotChange()
    {
        if (audioSource != null && slotChangeClip != null)
            audioSource.PlayOneShot(slotChangeClip);
    }

    private void BindInputActions()
    {
        if (playerInput == null || playerInput.actions == null)
            return;

        slot1Action = playerInput.actions.FindAction(slot1ActionName, false);
        slot2Action = playerInput.actions.FindAction(slot2ActionName, false);
        slot3Action = playerInput.actions.FindAction(slot3ActionName, false);
        scrollAction = playerInput.actions.FindAction(scrollActionName, false);

        if (slot1Action != null) slot1Action.performed += HandleSlot1;
        if (slot2Action != null) slot2Action.performed += HandleSlot2;
        if (slot3Action != null) slot3Action.performed += HandleSlot3;
        if (scrollAction != null) scrollAction.performed += HandleScroll;
    }

    private void UnbindInputActions()
    {
        if (slot1Action != null) slot1Action.performed -= HandleSlot1;
        if (slot2Action != null) slot2Action.performed -= HandleSlot2;
        if (slot3Action != null) slot3Action.performed -= HandleSlot3;
        if (scrollAction != null) scrollAction.performed -= HandleScroll;
    }

    private bool CanChangeSlot()
    {
        return playerController == null || playerController.IsControlEnabled;
    }

    private void HandleSlot1(InputAction.CallbackContext context)
    {
        if (CanChangeSlot()) SelectSlot(0);
    }

    private void HandleSlot2(InputAction.CallbackContext context)
    {
        if (CanChangeSlot()) SelectSlot(1);
    }

    private void HandleSlot3(InputAction.CallbackContext context)
    {
        if (CanChangeSlot()) SelectSlot(2);
    }

    private void HandleScroll(InputAction.CallbackContext context)
    {
        if (!enableMouseWheel || !CanChangeSlot())
            return;

        float wheel = context.ReadValue<Vector2>().y;
        if (wheel > 0.01f) SelectSlot((selectedSlot - 1 + SlotCount) % SlotCount);
        if (wheel < -0.01f) SelectSlot((selectedSlot + 1) % SlotCount);
    }
}
