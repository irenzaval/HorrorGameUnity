using UnityEngine;

public class DoorController : MonoBehaviour
{
    [Header("Настройки двери")]
    public float openAngle = 90f;      // Угол открытия (например, 90 или 115)
    public float speed = 3f;           // Скорость открытия/закрытия
    public bool isOpen = false;        // Текущее состояние

    [Header("Ссылки на игрока")]
    public Transform player;           // Перетащите сюда Transform игрока
    public Camera playerCamera;        // Перетащите сюда камеру игрока
    public float interactDistance = 2.5f; // Максимальное расстояние взаимодействия

    private Quaternion closedRotation;
    private Quaternion openRotation;
    private bool isAnimating = false;

    void Start()
    {
        // Запоминаем начальный поворот как закрытое состояние
        closedRotation = transform.rotation;
        // Вычисляем поворот для открытого состояния (открытие вокруг оси Y)
        openRotation = Quaternion.Euler(transform.eulerAngles.x, transform.eulerAngles.y + openAngle, transform.eulerAngles.z);
    }

    void Update()
    {
        // 1. Проверяем расстояние до игрока
        float distance = Vector3.Distance(player.position, transform.position);

        // 2. Если игрок близко, нажимает F и в данный момент не идёт анимация
        if (distance <= interactDistance && Input.GetKeyDown(KeyCode.F) && !isAnimating)
        {
            // 3. Проверяем, смотрит ли игрок на дверь (Raycast)
            if (IsLookingAtDoor())
            {
                ToggleDoor();
            }
        }

        // Плавное вращение
        if (isAnimating)
        {
            Quaternion targetRot = isOpen ? openRotation : closedRotation;
            transform.rotation = Quaternion.Slerp(transform.rotation, targetRot, Time.deltaTime * speed);

            // Останавливаем анимацию, когда угол достаточно близок
            if (Quaternion.Angle(transform.rotation, targetRot) < 0.5f)
            {
                transform.rotation = targetRot;
                isAnimating = false;
            }
        }
    }

    // Проверка, находится ли дверь в центре взгляда игрока
    bool IsLookingAtDoor()
    {
        Ray ray = new Ray(playerCamera.transform.position, playerCamera.transform.forward);
        if (Physics.Raycast(ray, out RaycastHit hit, interactDistance))
        {
            // Если луч попал в этот объект (или его дочерний Collider), возвращаем true
            return hit.collider.gameObject == gameObject || hit.collider.transform.IsChildOf(transform);
        }
        return false;
    }

    void ToggleDoor()
    {
        isOpen = !isOpen;
        isAnimating = true;
        // Здесь можно добавить звук скрипа двери
        // AudioSource.PlayClipAtPoint(creakSound, transform.position);
    }
}