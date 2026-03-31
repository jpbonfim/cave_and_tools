using UnityEngine;

public class PlayerLook : MonoBehaviour
{
    [Header("Look")]
    public Transform cameraTransform;
    public float sensitivity = 0.1f; // ajuste fino
    public float maxPitch = 85f;
    public float minPitch = -85f;

    private float pitch = 0f;
    private bool pause = false;

    PlayerControls controls;

    void Awake()
    {
        if (cameraTransform == null && Camera.main != null) cameraTransform = Camera.main.transform;
        controls = new PlayerControls();
    }

    void OnEnable()
    {
        controls.Enable();
        // opcional: lock cursor ao começar
        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;
    }

    void OnDisable()
    {
        controls.Disable();
    }

    void Update()
    {
        Vector2 look = controls.Player.Look.ReadValue<Vector2>();
        HandleLook(look);
        HandlePauseToggle();
    }

    void HandleLook(Vector2 look)
    {
        if (pause) return;
        
        // Mouse delta tende a ser alto — não multiplique por Time.deltaTime se usar delta; dependente das configurações do InputAction
        float mouseX = look.x * sensitivity;
        float mouseY = look.y * sensitivity;

        // yaw
        transform.Rotate(Vector3.up * mouseX);

        // pitch
        pitch -= mouseY;
        pitch = Mathf.Clamp(pitch, minPitch, maxPitch);
        cameraTransform.localEulerAngles = Vector3.right * pitch;
    }

    void HandlePauseToggle()
    {
        if (controls.Player.Pause.triggered)
        {
            if (Cursor.lockState == CursorLockMode.Locked)
            {
                Cursor.lockState = CursorLockMode.None;
                Cursor.visible = true;
            }
            else
            {
                Cursor.lockState = CursorLockMode.Locked;
                Cursor.visible = false;
            }
        }
    }

    public void SetPause(bool value)
    {
        pause = value;
    } 
}
