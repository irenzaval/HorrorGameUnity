using UnityEngine;

public class Flashlight : MonoBehaviour
{
    private Light flashlight;

    void Start()
    {
        // Получаем компонент Light при старте
        flashlight = GetComponent<Light>();
    }

    void Update()
    {
        // Проверяем нажатие клавиши F
        if (Input.GetKeyDown(KeyCode.F))
        {
            // Переключаем свет (если был включен - выключится, и наоборот)
            flashlight.enabled = !flashlight.enabled;

            // (Опционально) Если хочешь, чтобы при включении был щелчок, 
            // добавь сюда AudioSource и воспроизведи звук
        }
    }
}