
using UnityEngine;

public class DoorController : MonoBehaviour, IInteractable
{
    [Header("Door Settings")]
    public float openAngle = 90f;
    public float speed = 3f;
    public bool isOpen = false;
    public bool isLocked = false;

    private Quaternion closedRotation;
    private Quaternion openRotation;
    private bool isAnimating;

    void Start()
    {
        closedRotation = transform.localRotation;

        openRotation = closedRotation *
            Quaternion.Euler(0f, openAngle, 0f);

        transform.localRotation = isOpen
            ? openRotation
            : closedRotation;
    }

    void Update()
    {
        if (!isAnimating)
            return;

        Quaternion targetRotation = isOpen
            ? openRotation
            : closedRotation;

        transform.localRotation = Quaternion.Slerp(
            transform.localRotation,
            targetRotation,
            Time.deltaTime * speed
        );

        if (Quaternion.Angle(
            transform.localRotation,
            targetRotation) < 0.5f)
        {
            transform.localRotation = targetRotation;
            isAnimating = false;
        }
    }

    public void Interact()
    {
        if (isLocked)
        {
            Debug.Log("Дверь заперта");
            return;
        }

        if (isAnimating)
            return;

        isOpen = !isOpen;
        isAnimating = true;
    }

    public string GetInteractionPrompt()
    {
        if (isLocked)
            return "Дверь заперта";

        return isOpen
            ? "[F] Закрыть дверь"
            : "[F] Открыть дверь";
    }

    public void Unlock()
    {
        isLocked = false;
    }
}
