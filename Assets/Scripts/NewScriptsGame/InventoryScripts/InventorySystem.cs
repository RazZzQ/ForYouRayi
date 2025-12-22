using UnityEngine;
using System;
using System.Collections.Generic;

public class InventorySystem : MonoBehaviour
{
    public static InventorySystem I { get; private set; }

    public event Action<string, int> OnItemAdded;
    public event Action OnInventoryChanged;

    private Dictionary<string, int> items = new();

    private void Awake()
    {
        if (I != null)
        {
            Destroy(gameObject);
            return;
        }

        I = this;
        DontDestroyOnLoad(gameObject);
    }

    public void AddItem(string id, int amount = 1)
    {
        if (!items.ContainsKey(id))
            items[id] = 0;

        items[id] += amount;

        OnItemAdded?.Invoke(id, items[id]);
        OnInventoryChanged?.Invoke();
    }

    public bool HasItem(string id)
    {
        return items.ContainsKey(id) && items[id] > 0;
    }

    public int GetAmount(string id)
    {
        return items.TryGetValue(id, out int v) ? v : 0;
    }

    public Dictionary<string, int> GetAll() => items;
}
