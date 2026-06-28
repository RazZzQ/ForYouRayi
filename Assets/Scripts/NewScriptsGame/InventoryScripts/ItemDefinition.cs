using UnityEngine;

public enum ItemCategory
{
    Portal,
    KeyItem,
    Memory,
    World1,
    World2,
    Misc
}

[CreateAssetMenu(fileName = "ItemDefinition", menuName = "Inventory/ItemDefinition")]
public class ItemDefinition : ScriptableObject
{
    [Header("ID (único)")]
    public string itemId;

    [Header("Visual")]
    public string displayName;
    [TextArea(2, 4)] public string description;
    public Sprite icon;
    public Color auraColor = new Color(0.65f, 0.78f, 0.92f); // azul bebé

    [Header("Category")]
    public ItemCategory category;
    
    [Header("Difficulty Tuning (World 1)")]
    [Range(1, 5)] public int importance = 1; // 1 = común, 5 = muy importante

    [Header("Gameplay")]
    public bool isKeyItem = true;

    [Header("Equipment")]
    public bool canEquip;
    public bool canUse;
    public bool canPlace;
    [Min(1)] public int maxStack = 1;
    public GameObject prefabInHand;
    public GameObject placeablePrefab;
    public Vector3 heldLocalPosition;
    public Vector3 heldLocalEuler;
    public Vector3 heldLocalScale = Vector3.one;
}
