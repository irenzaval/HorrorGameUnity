using UnityEngine;
public class ItemPickup : MonoBehaviour, IInteractable {
    public ItemData item;
    bool collected;
    public string GetInteractionPrompt() => item == null || collected ? "" : "Подобрать: " + item.itemName;
    public void Interact() {
        if (collected || item == null || InventoryManager.Instance == null) return;
        if (InventoryManager.Instance.AddItem(item)) { collected = true; gameObject.SetActive(false); }
    }
}