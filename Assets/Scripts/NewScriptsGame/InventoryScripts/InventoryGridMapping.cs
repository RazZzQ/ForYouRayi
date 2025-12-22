using UnityEngine;

[System.Serializable]
public class InventoryGridMapping
{
    public string itemId;
    [Min(0)] public int slotIndex; // qué celda usa este item
}
