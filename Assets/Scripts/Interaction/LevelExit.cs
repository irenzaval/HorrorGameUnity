using UnityEngine;
public class LevelExit : MonoBehaviour, IInteractable
{
    public FuseBox requiredPower;
    public string completionMessage = "Электропитание восстановлено. Вы добрались до лифта.";
    bool completed;
    public bool CanExit => requiredPower != null && requiredPower.IsPowered;
    public string GetInteractionPrompt() => CanExit ? "Воспользоваться лифтом" : "Лифт обесточен";
    public void Interact()
    {
        if (completed) return;
        if (!CanExit) { GameplayUI.Notify("Сначала восстановите электропитание"); return; }
        if (GameplayUI.Instance == null) return;
        completed = true;
        ObjectiveManager.Set("Глава завершена");
        GameplayUI.Instance.CompleteLevel(completionMessage);
    }
}