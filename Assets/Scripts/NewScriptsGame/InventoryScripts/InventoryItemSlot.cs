using UnityEngine;
using UnityEngine.UI;
using TMPro;
using System;

public class InventoryItemSlot : MonoBehaviour
{
    public Image icon;
    public TMP_Text nameText;
    public TMP_Text amountText;
    public Button button;

    public void Bind(ItemDefinition def, int amount)
    {
        if (icon)
        {
            icon.sprite = def.icon;
            icon.enabled = def.icon != null;
            icon.preserveAspect = true;
        }

        if (nameText) nameText.text = def.displayName;
        if (amountText) amountText.text = amount > 1 ? $"x{amount}" : "";
    }
}
