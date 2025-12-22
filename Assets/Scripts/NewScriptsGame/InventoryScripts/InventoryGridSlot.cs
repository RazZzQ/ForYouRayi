using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class InventoryGridSlot : MonoBehaviour
{
    public Image icon;
    public TMP_Text amountText;
    public Button button;

    public string ItemId { get; private set; }

    public void SetEmpty()
    {
        ItemId = null;
        if (icon) { icon.sprite = null; icon.enabled = false; }
        if (amountText) amountText.text = "";
        if (button) button.interactable = false;
    }

    public void SetItem(ItemDefinition def, int amount)
    {
        ItemId = def.itemId;

        if (icon)
        {
            icon.sprite = def.icon;
            icon.enabled = true;
            icon.preserveAspect = true;
        }

        if (amountText)
            amountText.text = amount > 1 ? $"x{amount}" : "";

        if (button) button.interactable = true;
    }
}
