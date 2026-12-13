using UnityEngine;
using UnityEngine.Events;

public class AssemblyStation : MonoBehaviour, IInteractable
{
    public string stationName = "Верстак";
    public ItemRecipe recipe;
    public bool oneShot = true;
    public string nextObjective;
    public UnityEvent onAssembled = new UnityEvent();
    [SerializeField] bool assembled;
    public bool IsAssembled => oneShot && assembled;
    public bool IsConfigured => recipe != null && recipe.IsConfigured;
    public bool CanAssemble => !IsAssembled && IsConfigured && InventoryManager.Instance != null &&
        InventoryManager.Instance.CanCombine(recipe);
    public string GetInteractionPrompt() => IsAssembled ? "Предмет собран" : "Осмотреть: " + stationName;
    public void Interact()
    {
        if (IsAssembled || GameplayUI.Instance == null) return;
        if (!IsConfigured) { Debug.LogWarning("Assembly station has an invalid recipe", this); return; }
        GameplayUI.Instance.OpenAssembly(this);
    }
    public bool Assemble()
    {
        if (!CanAssemble || !InventoryManager.Instance.TryCombine(recipe)) return false;
        assembled=true;
        if (!string.IsNullOrWhiteSpace(nextObjective)) ObjectiveManager.Set(nextObjective);
        onAssembled.Invoke();
        return true;
    }
}