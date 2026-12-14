using UnityEngine;
using UnityEngine.AI;
public class DoorController : MonoBehaviour, IInteractable {
    [Header("Door Settings")]
    public float openAngle = 90f;
    public float speed = 3f;
    public bool isOpen, isLocked;
    [Header("Key Settings")]
    public ItemData requiredKey;
    public bool consumeKey;
    [Header("Enemy Navigation")]
    public bool blockEnemyWhenClosed = true;
    [Tooltip("Optional: assign the moving door leaf collider if automatic detection is inaccurate.")]
    public Collider navigationCollider;
    NavMeshObstacle runtimeObstacle;
    Quaternion closedRotation, openRotation;
    bool isAnimating;
    void Start() {
        closedRotation = transform.localRotation;
        openRotation = closedRotation * Quaternion.Euler(0f, openAngle, 0f);
        BuildNavigationObstacle();
        transform.localRotation = isOpen ? openRotation : closedRotation;
        UpdateNavigationObstacle();
    }
    void Update() {
        UpdateNavigationObstacle();
        if (!isAnimating) return;
        Quaternion target = isOpen ? openRotation : closedRotation;
        transform.localRotation = Quaternion.Slerp(transform.localRotation,target,Time.deltaTime*speed);
        if (Quaternion.Angle(transform.localRotation,target)<0.5f) { transform.localRotation=target; isAnimating=false; }
    }
    void BuildNavigationObstacle()
    {
        if (!blockEnemyWhenClosed) return;
        // An existing obstacle can be reused instead of creating a duplicate.
        var existing = GetComponent<NavMeshObstacle>();
        if (existing != null)
        {
            runtimeObstacle = existing;
            runtimeObstacle.carving = true;
            runtimeObstacle.carveOnlyStationary = false;
            return;
        }
        Collider leaf = navigationCollider;
        if (leaf == null)
        {
            foreach (var candidate in GetComponents<Collider>())
                if (candidate.enabled && !candidate.isTrigger)
                {
                    leaf = candidate;
                    if (candidate is BoxCollider) break;
                }
        }
        if (leaf == null || !leaf.enabled || leaf.isTrigger)
        {
            Debug.LogWarning("Door needs a leaf collider for enemy navigation blocking.",this);
            return;
        }
        Physics.SyncTransforms();
        Bounds bounds = leaf.bounds; // Closed-pose bounds; no change to physical colliders.
        if (bounds.size.sqrMagnitude < .0001f) return;
        // Independent, world-space box avoids inheriting a scaled or rotating hinge.
        var go = new GameObject(name + "_RuntimeDoorObstacle");
        go.SetActive(false);
        UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(go,gameObject.scene);
        go.transform.position = bounds.center;
        runtimeObstacle = go.AddComponent<NavMeshObstacle>();
        runtimeObstacle.shape = NavMeshObstacleShape.Box;
        runtimeObstacle.size = Vector3.Max(bounds.size,new Vector3(.05f,.05f,.05f));
        runtimeObstacle.carving = true;
        runtimeObstacle.carveOnlyStationary = false;
        runtimeObstacle.enabled = !isOpen;
        go.SetActive(true);
    }
    void UpdateNavigationObstacle()
    {
        if (runtimeObstacle != null)
        {
            // Keep the doorway blocked until opening animation finishes.
            bool shouldBlock = blockEnemyWhenClosed && (!isOpen || isAnimating);
            if(runtimeObstacle.enabled != shouldBlock) runtimeObstacle.enabled = shouldBlock;
        }
    }
    void OnDisable()
    {
        if(runtimeObstacle != null) runtimeObstacle.enabled = false;
    }
    void OnDestroy()
    {
        if(runtimeObstacle != null && runtimeObstacle.gameObject != gameObject)
            Destroy(runtimeObstacle.gameObject);
    }
    bool HasKey() => requiredKey != null && InventoryManager.Instance != null && InventoryManager.Instance.HasItem(requiredKey.itemID);
    public void Interact() {
        if (isAnimating) return;
        if (isLocked) {
            if (!HasKey()) { GameplayUI.Notify(requiredKey == null ? "Дверь заперта" : "Нужен предмет: " + requiredKey.itemName); return; }
            if (consumeKey && !InventoryManager.Instance.RemoveItem(requiredKey.itemID)) return;
            Unlock(); GameplayUI.Notify("Дверь отперта");
        }
        isOpen=!isOpen; isAnimating=true; UpdateNavigationObstacle();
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
        isOpen=false; isAnimating=true; UpdateNavigationObstacle(); return true;
    }
    public void Unlock() { isLocked=false; }
}