using UnityEngine;

[RequireComponent(typeof(CharacterController))]
public class PlayerMovement : MonoBehaviour
{
    public float speed = 4f;
    public float mouseSensitivity = 2f;
    public Transform playerCamera; // Сюда перетащим камеру

    private CharacterController controller;
    private float xRotation = 0f;
    private Vector3 velocity;

    void Start()
    {
        controller = GetComponent<CharacterController>();
        // Прячем курсор мыши, чтобы он не мешал
        Cursor.lockState = CursorLockMode.Locked;
    }

    void Update()
    {
        // 1. Движение (WASD)
        float x = Input.GetAxis("Horizontal");
        float z = Input.GetAxis("Vertical");
        Vector3 move = transform.right * x + transform.forward * z;
        controller.Move(move * speed * Time.deltaTime);

        // 2. Гравитация (чтобы не летать)
        if (controller.isGrounded && velocity.y < 0)
            velocity.y = -2f;

        velocity.y += -9.81f * Time.deltaTime;
        controller.Move(velocity * Time.deltaTime);

        // 3. Вращение камеры (мышь)
        float mouseX = Input.GetAxis("Mouse X") * mouseSensitivity;
        float mouseY = Input.GetAxis("Mouse Y") * mouseSensitivity;

        // Вращаем тело влево-вправо
        transform.Rotate(Vector3.up * mouseX);

        // Вращаем камеру вверх-вниз
        xRotation -= mouseY;
        xRotation = Mathf.Clamp(xRotation, -80f, 80f); // Ограничение, чтобы не сломать шею
        playerCamera.localEulerAngles = new Vector3(xRotation, 0f, 0f);
    }
}