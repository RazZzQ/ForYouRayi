using UnityEngine;
using System.Collections.Generic;

[CreateAssetMenu(fileName = "ItemDatabase", menuName = "Inventory/ItemDatabase")]
public class ItemDatabase : ScriptableObject
{
    public List<ItemDefinition> items;

    private Dictionary<string, ItemDefinition> lookup;

    public ItemDefinition Get(string id)
    {
        if (lookup == null)
        {
            lookup = new Dictionary<string, ItemDefinition>();
            foreach (var item in items)
                lookup[item.itemId] = item;
        }

        return lookup.TryGetValue(id, out var def) ? def : null;
    }
}
