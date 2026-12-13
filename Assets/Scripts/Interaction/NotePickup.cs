using UnityEngine;
public class NotePickup : MonoBehaviour,IInteractable {
    public string title="Записка";
    [TextArea(4,12)] public string body;
    public string nextObjective;
    public string GetInteractionPrompt() => "Прочитать: "+title;
    public void Interact() {
        if(GameplayUI.Instance==null) return;
        GameplayUI.Instance.ReadNote(this);
        if(!string.IsNullOrWhiteSpace(nextObjective)) ObjectiveManager.Set(nextObjective);
    }
}