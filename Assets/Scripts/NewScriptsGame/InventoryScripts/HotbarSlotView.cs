using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class HotbarSlotView : MonoBehaviour
{
    [SerializeField] private Image icon;
    [SerializeField] private TMP_Text slotNumberText;
    [SerializeField] private TMP_Text itemNameText;
    [SerializeField] private TMP_Text amountText;
    [SerializeField] private GameObject emptyState;
    [SerializeField] private GameObject selectedState;
    [SerializeField] private Button selectButton;

    private int slotIndex;
    private HotbarController controller;

    public void Bind(HotbarController owner, int index)
    {
        controller = owner;
        slotIndex = index;

        if (slotNumberText != null)
            slotNumberText.text = (index + 1).ToString();

        if (selectButton != null)
        {
            selectButton.onClick.RemoveAllListeners();
            selectButton.onClick.AddListener(() => controller?.SelectSlot(slotIndex));
        }
    }

    public void Refresh(ItemDefinition definition, int amount, bool selected)
    {
        bool hasItem = definition != null && amount > 0;

        if (icon != null)
        {
            icon.sprite = hasItem ? definition.icon : null;
            icon.enabled = hasItem && definition.icon != null;
            icon.preserveAspect = true;
        }

        if (itemNameText != null)
            itemNameText.text = hasItem ? definition.displayName : "";
        if (amountText != null)
            amountText.text = hasItem && amount > 1 ? $"x{amount}" : "";
        if (emptyState != null)
            emptyState.SetActive(!hasItem);
        if (selectedState != null)
            selectedState.SetActive(selected);
    }
}
