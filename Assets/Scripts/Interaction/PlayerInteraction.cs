using UnityEngine;
public class PlayerInteraction : MonoBehaviour {
    public Camera playerCamera;
    public float interactDistance=2.5f;
    public KeyCode interactKey=KeyCode.F;
    public IInteractable CurrentTarget { get; private set; }
    void Update() {
        CurrentTarget=null;
        if (playerCamera==null || GameplayUI.IsModal || Cursor.lockState!=CursorLockMode.Locked) return;
        var movement = GetComponent<PlayerMovement>();
        if (movement != null && movement.IsHidden)
        {
            if (Input.GetKeyDown(interactKey) && !movement.TryLeaveHideSpot())
                GameplayUI.Notify("Выход заблокирован");
            return;
        }
        var hits=Physics.RaycastAll(new Ray(playerCamera.transform.position,playerCamera.transform.forward),interactDistance,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore);
        System.Array.Sort(hits,(a,b)=>a.distance.CompareTo(b.distance));
        foreach(var hit in hits) {
            if(hit.collider.transform.IsChildOf(transform)) continue;
            CurrentTarget=hit.collider.GetComponentInParent<IInteractable>(); break;
        }
        if(CurrentTarget is Behaviour b && !b.isActiveAndEnabled) CurrentTarget=null;
        if(CurrentTarget!=null && Input.GetKeyDown(interactKey)) CurrentTarget.Interact();
    }
    public string GetCurrentPrompt() {
        if(CurrentTarget==null || (CurrentTarget is Object o && o==null)) return "";
        if(CurrentTarget is Behaviour b && !b.isActiveAndEnabled) return "";
        string p=CurrentTarget.GetInteractionPrompt();
        return string.IsNullOrEmpty(p) ? "" : "["+interactKey+"] "+p;
    }
}