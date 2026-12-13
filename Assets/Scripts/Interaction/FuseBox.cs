using System;
using UnityEngine;
using UnityEngine.Events;

public class FuseBox : MonoBehaviour, IInteractable
{
    [Serializable]
    public class FuseSlot
    {
        public string label = "Предохранитель";
        public ItemData requiredItem;
        public GameObject installedVisual;
        [HideInInspector] public bool installed;
    }

    public FuseSlot[] slots = new FuseSlot[3];
    public DoorController[] doorsToUnlock;
    public Light[] poweredLights;
    public string nextObjective = "Добраться до лифта";
    public UnityEvent onPowered = new UnityEvent();
    [SerializeField] private bool powered;
    public bool IsPowered => powered;

    void Start()
    {
        if (poweredLights != null)
            foreach (var light in poweredLights)
                if (light != null) light.enabled = powered;
        if (slots != null)
            foreach (var slot in slots)
                if (slot != null && slot.installedVisual != null)
                    slot.installedVisual.SetActive(slot.installed);
    }

    public int InstalledCount
    {
        get
        {
            int count = 0;
            if (slots != null)
                foreach (var slot in slots)
                    if (slot != null && slot.installed) count++;
            return count;
        }
    }

    public bool IsConfigured
    {
        get
        {
            if (slots == null || slots.Length == 0) return false;
            foreach (var slot in slots)
                if (slot == null || slot.requiredItem == null ||
                    string.IsNullOrWhiteSpace(slot.requiredItem.itemID))
                    return false;
            return true;
        }
    }

    public string GetInteractionPrompt()
    {
        if (powered) return "Питание восстановлено";
        return "Осмотреть щиток (" + InstalledCount + "/" + (slots == null ? 0 : slots.Length) + ")";
    }

    public void Interact()
    {
        if (powered) { GameplayUI.Notify("Питание уже восстановлено"); return; }
        if (!IsConfigured) { Debug.LogWarning("FuseBox is not configured.", this); return; }
        if (GameplayUI.Instance != null) GameplayUI.Instance.OpenFuseBox(this);
    }

    public bool TryInstall(int index)
    {
        if (powered || !IsConfigured || index < 0 || index >= slots.Length) return false;
        var slot = slots[index];
        if (slot.installed) return false;
        var inventory = InventoryManager.Instance;
        if (inventory == null || !inventory.RemoveItem(slot.requiredItem.itemID)) return false;
        slot.installed = true;
        if (slot.installedVisual != null) slot.installedVisual.SetActive(true);
        return true;
    }

    public bool CanPower => IsConfigured && !powered && InstalledCount == slots.Length;

    public bool TryPower()
    {
        if (!CanPower) return false;
        powered = true;
        if (poweredLights != null)
            foreach (var light in poweredLights)
                if (light != null) light.enabled = true;
        if (doorsToUnlock != null)
            foreach (var door in doorsToUnlock)
                if (door != null) door.Unlock();
        if (!string.IsNullOrWhiteSpace(nextObjective)) ObjectiveManager.Set(nextObjective);
        onPowered.Invoke();
        return true;
    }
}