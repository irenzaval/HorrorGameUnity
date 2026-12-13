using UnityEngine;
public class HideSpot : MonoBehaviour, IInteractable
{
    public Transform hidePoint;
    public Transform exitPoint;
    public string spotName = "Укрытие";
    public string GetInteractionPrompt() => "Спрятаться: " + spotName;
    public void Interact()
    {
        var player = InventoryManager.Instance != null ? InventoryManager.Instance.GetComponent<PlayerMovement>() : null;
        if (player == null) return;
        if (!player.TryEnterHideSpot(this)) GameplayUI.Notify("Нельзя войти в укрытие: проверьте свободное место");
        else GameplayUI.Notify("Вы спрятались. F — выйти");
    }
}