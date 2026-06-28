using UnityEngine;
using System;
using System.Collections.Generic;

public class InventorySystem : MonoBehaviour
{
    public static InventorySystem I { get; private set; }

    public event Action<string, int> OnItemAdded;
    public event Action<string, int> OnItemAmountChanged;
    public event Action OnInventoryChanged;

    [SerializeField] private ItemDatabase database;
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
        if (string.IsNullOrWhiteSpace(id) || amount <= 0)
        {
            Debug.LogWarning("[InventorySystem] Se intento agregar un item invalido.", this);
            return;
        }

        if (!items.ContainsKey(id))
            items[id] = 0;

        int maxStack = GetMaxStack(id);
        items[id] = Mathf.Min(maxStack, items[id] + amount);

        OnItemAdded?.Invoke(id, items[id]);
        OnItemAmountChanged?.Invoke(id, items[id]);
        OnInventoryChanged?.Invoke();
    }

    public bool RemoveItem(string id, int amount = 1)
    {
        if (string.IsNullOrEmpty(id)) return false;
        if (!items.TryGetValue(id, out int current) || current <= 0) return false;

        int removeAmount = Mathf.Max(1, amount);
        int next = current - removeAmount;

        if (next > 0)
            items[id] = next;
        else
            items.Remove(id);

        OnItemAmountChanged?.Invoke(id, Mathf.Max(0, next));
        OnInventoryChanged?.Invoke();
        return true;
    }

    public int RemoveAll(string id)
    {
        if (string.IsNullOrEmpty(id)) return 0;
        if (!items.TryGetValue(id, out int current)) return 0;

        items.Remove(id);
        OnItemAmountChanged?.Invoke(id, 0);
        OnInventoryChanged?.Invoke();
        return current;
    }

    public bool HasItem(string id)
    {
        return items.ContainsKey(id) && items[id] > 0;
    }

    public int GetAmount(string id)
    {
        return items.TryGetValue(id, out int v) ? v : 0;
    }

    public IReadOnlyDictionary<string, int> GetAll() => items;

    private int GetMaxStack(string id)
    {
        if (database == null && GameDatabaseProvider.I != null)
            database = GameDatabaseProvider.I.itemDatabase;

        var definition = database != null ? database.Get(id) : null;
        return definition != null ? Mathf.Max(1, definition.maxStack) : int.MaxValue;
    }
}
