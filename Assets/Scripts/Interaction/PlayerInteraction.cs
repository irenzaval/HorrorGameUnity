
using UnityEngine;

public class PlayerInteraction : MonoBehaviour
{
    [Header("References")]
    public Camera playerCamera;

    [Header("Settings")]
    public float interactDistance = 2.5f;
    public KeyCode interactKey = KeyCode.F;

    public IInteractable CurrentTarget { get; private set; }

    void Update()
    {
        CurrentTarget = null;

        if (playerCamera == null)
            return;

        Ray ray = new Ray(
            playerCamera.transform.position,
            playerCamera.transform.forward
        );

        if (Physics.Raycast(
            ray,
            out RaycastHit hit,
            interactDistance,
            Physics.DefaultRaycastLayers,
            QueryTriggerInteraction.Ignore))
        {
            CurrentTarget =
                hit.collider.GetComponentInParent<IInteractable>();
        }

        if (CurrentTarget != null &&
            Input.GetKeyDown(interactKey))
        {
            CurrentTarget.Interact();
        }
    }

    public string GetCurrentPrompt()
    {
        return CurrentTarget != null
            ? CurrentTarget.GetInteractionPrompt()
            : "";
    }
}
