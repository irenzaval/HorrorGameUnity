using UnityEngine;
public class DoorController : MonoBehaviour, IInteractable {
    [Header("Door Settings")]
    public float openAngle = 90f;
    public float speed = 3f;
    public bool isOpen, isLocked;
    [Header("Key Settings")]
    public ItemData requiredKey;
    public bool consumeKey;
    Quaternion closedRotation, openRotation;
    bool isAnimating;
    void Start() {
        closedRotation = transform.localRotation;
        openRotation = closedRotation * Quaternion.Euler(0f, openAngle, 0f);
        transform.localRotation = isOpen ? openRotation : closedRotation;
    }
    void Update() {
        if (!isAnimating) return;
        Quaternion target = isOpen ? openRotation : closedRotation;
        transform.localRotation = Quaternion.Slerp(transform.localRotation,target,Time.deltaTime*speed);
        if (Quaternion.Angle(transform.localRotation,target)<0.5f) { transform.localRotation=target; isAnimating=false; }
    }
    bool HasKey() => requiredKey != null && InventoryManager.Instance != null && InventoryManager.Instance.HasItem(requiredKey.itemID);
    public void Interact() {
        if (isAnimating) return;
        if (isLocked) {
            if (!HasKey()) { GameplayUI.Notify(requiredKey == null ? "Дверь заперта" : "Нужен предмет: " + requiredKey.itemName); return; }
            if (consumeKey && !InventoryManager.Instance.RemoveItem(requiredKey.itemID)) return;
            Unlock(); GameplayUI.Notify("Дверь отперта");
        }
        isOpen=!isOpen; isAnimating=true;
    }
    public string GetInteractionPrompt() => isLocked ? (HasKey() ? "Отпереть дверь" : "Дверь заперта") : (isOpen ? "Закрыть дверь" : "Открыть дверь");
    // Optional scare: never lock a door or start closing with the player nearby.
    public bool TryScareClose()
    {
        if (!isOpen || isLocked || isAnimating) return false;
        var inventory = InventoryManager.Instance;
        if (inventory == null) return false;
        var player = inventory.GetComponent<PlayerMovement>();
        if (player == null) return false;
        // Conservative bound covering the entire swing radius from the hinge.
        float swingRadius = 0f;
        foreach (var collider in GetComponentsInChildren<Collider>())
        {
            if (!collider.enabled || collider.isTrigger) continue;
            Bounds bounds = collider.bounds;
            swingRadius = Mathf.Max(swingRadius, Vector3.Distance(transform.position,bounds.center)+bounds.extents.magnitude);
        }
        if (Vector3.Distance(player.transform.position,transform.position) <= swingRadius+1.5f) return false;
        isOpen=false; isAnimating=true; return true;
    }
    public void Unlock() { isLocked=false; }
}