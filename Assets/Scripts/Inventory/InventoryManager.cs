using System.Collections.Generic;
using UnityEngine;
public class InventoryManager : MonoBehaviour {
    public static InventoryManager Instance { get; private set; }
    [SerializeField] List<ItemData> items = new List<ItemData>();
    public IReadOnlyList<ItemData> GetItems() => items;
    void Awake() { if (Instance != null && Instance != this) { Destroy(this); return; } Instance = this; }
    void OnDestroy() { if (Instance == this) Instance = null; }
    public bool AddItem(ItemData item) {
        if (item == null || string.IsNullOrWhiteSpace(item.itemID)) return false;
        items.Add(item); GameplayUI.Notify("Получен предмет: " + item.itemName); return true;
    }
    public bool HasItem(string id) => !string.IsNullOrWhiteSpace(id) && items.Exists(x => x != null && x.itemID == id);
    public bool RemoveItem(string id) {
        if (string.IsNullOrWhiteSpace(id)) return false;
        int i = items.FindIndex(x => x != null && x.itemID == id);
        if (i < 0) return false; items.RemoveAt(i); return true;
    }
}