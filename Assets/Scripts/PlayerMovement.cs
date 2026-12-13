using UnityEngine;

[RequireComponent(typeof(CharacterController))]
public class PlayerMovement : MonoBehaviour
{
    public float speed = 4f;
    public float mouseSensitivity = 2f;
    public Transform playerCamera;
    [Header("Sprint")]
    public float sprintSpeed = 6.5f;
    public float maxStamina = 100f;
    public float staminaDrain = 24f;
    public float staminaRecovery = 18f;
    public float recoveryDelay = 1.2f;
    public float resumeThreshold = 25f;
    public float Stamina { get; private set; }
    public bool IsSprinting { get; private set; }
    public bool IsHidden => CurrentHideSpot != null;
    public HideSpot CurrentHideSpot { get; private set; }
    CharacterController controller;
    float xRotation, recoveryTimer;
    bool exhausted;
    Vector3 velocity;

    void Start()
    {
        controller = GetComponent<CharacterController>();
        Stamina = Mathf.Max(1f, maxStamina);
        if (playerCamera != null) xRotation = Mathf.DeltaAngle(0f, playerCamera.localEulerAngles.x);
        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;
    }

    void Update()
    {
        if (GameplayUI.IsModal || Time.timeScale <= 0f) { IsSprinting = false; return; }
        if (IsHidden)
        {
            IsSprinting = false;
            Recover();
            return;
        }
        float x = Input.GetAxis("Horizontal"), z = Input.GetAxis("Vertical");
        Vector3 move = Vector3.ClampMagnitude(transform.right*x + transform.forward*z, 1f);
        IsSprinting = Input.GetKey(KeyCode.LeftShift) && move.sqrMagnitude > .01f && !exhausted && Stamina > 0f && controller.isGrounded;
        if (IsSprinting)
        {
            Stamina = Mathf.Max(0f, Stamina - Mathf.Max(0f, staminaDrain)*Time.deltaTime);
            recoveryTimer = recoveryDelay;
            if (Stamina <= 0f) { exhausted = true; IsSprinting = false; }
        }
        else Recover();
        if (controller.isGrounded && velocity.y < 0f) velocity.y = -2f;
        velocity.y += -9.81f * Time.deltaTime;
        controller.Move((move*(IsSprinting ? sprintSpeed : speed) + velocity)*Time.deltaTime);
        if (playerCamera != null && Cursor.lockState == CursorLockMode.Locked)
        {
            transform.Rotate(Vector3.up * Input.GetAxis("Mouse X") * mouseSensitivity * GamePreferences.Sensitivity);
            xRotation = Mathf.Clamp(xRotation - Input.GetAxis("Mouse Y")*mouseSensitivity*GamePreferences.Sensitivity, -80f, 80f);
            playerCamera.localEulerAngles = new Vector3(xRotation,0,0);
        }
    }

    void Recover()
    {
        recoveryTimer -= Time.deltaTime;
        if (recoveryTimer > 0f) return;
        Stamina = Mathf.Min(Mathf.Max(1f,maxStamina), Stamina + Mathf.Max(0f,staminaRecovery)*Time.deltaTime);
        if (Stamina >= Mathf.Clamp(resumeThreshold,1f,Mathf.Max(1f,maxStamina))) exhausted = false;
    }

    public bool TryEnterHideSpot(HideSpot spot)
    {
        if (spot == null || IsHidden || GameplayUI.IsModal || controller == null) return false;
        if (!TryMoveTo(spot.hidePoint)) return false;
        CurrentHideSpot = spot;
        IsSprinting = false;
        return true;
    }

    public bool TryLeaveHideSpot()
    {
        if (!IsHidden || GameplayUI.IsModal) return false;
        if (!TryMoveTo(CurrentHideSpot.exitPoint)) return false;
        CurrentHideSpot = null;
        return true;
    }

    bool TryMoveTo(Transform point)
    {
        if (point == null || controller == null) return false;
        // Test the destination using the actual controller dimensions, not a fixed radius.
        Vector3 scale = transform.lossyScale;
        float radius = controller.radius * Mathf.Max(Mathf.Abs(scale.x),Mathf.Abs(scale.z));
        float halfHeight = Mathf.Max(radius,controller.height*Mathf.Abs(scale.y)*.5f);
        Vector3 center = point.position + Quaternion.Euler(0,point.eulerAngles.y,0)*Vector3.Scale(controller.center,scale);
        float inset = Mathf.Min(.06f,radius*.2f);
        float checkRadius = Mathf.Max(.01f,radius-inset);
        Vector3 offset = Vector3.up*(halfHeight-radius);
        foreach (var hit in Physics.OverlapCapsule(center-offset,center+offset,checkRadius,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore))
            if (!hit.transform.IsChildOf(transform)) return false;
        controller.enabled = false;
        transform.SetPositionAndRotation(point.position,Quaternion.Euler(0,point.eulerAngles.y,0));
        controller.enabled = true;
        velocity = Vector3.zero;
        xRotation = 0f;
        if (playerCamera != null) playerCamera.localEulerAngles = Vector3.zero;
        return true;
    }

    void OnDisable() { IsSprinting = false; }
}