using UnityEngine;

[RequireComponent(typeof(CharacterController))]
public class PlayerMovement : MonoBehaviour
{
    [Header("Movement")]
    public float walkSpeed = 4f;
    public float sprintMultiplier = 1.8f;
    public float jumpHeight = 1.2f;
    public float gravity = -9.81f;

    CharacterController controller;
    Vector2 moveInput = Vector2.zero;
    bool jumpPressed = false;
    bool sprinting = false;

    float verticalVelocity = 0f;

    PlayerControls controls;
    PlayerResources resources;

    void Awake()
    {
        controller = GetComponent<CharacterController>();
        resources = GetComponent<PlayerResources>();
        controls = new PlayerControls();

        controls.Player.Move.performed += ctx => moveInput = ctx.ReadValue<Vector2>();
        controls.Player.Move.canceled += ctx => moveInput = Vector2.zero;

        controls.Player.Jump.performed += ctx => jumpPressed = true;
        controls.Player.Sprint.performed += ctx => sprinting = true;
        controls.Player.Sprint.canceled += ctx => sprinting = false;

        controls.Player.Pause.performed += ctx => resources.OnESCPressed();
    }

    void OnEnable()
    {
        controls.Enable();
    }

    void OnDisable()
    {
        controls.Disable();
    }

    void Update()
    {
        HandleMovement();
    }

    void HandleMovement()
    {
        // Update sprint state in PlayerResources
        resources.SetSprinting(sprinting);
        
        // Check if can sprint
        bool canSprint = resources.CanSprint();
        float speed = walkSpeed * (sprinting && canSprint ? sprintMultiplier : 1f);

        Vector3 desiredMove = transform.right * moveInput.x + transform.forward * moveInput.y;
        desiredMove = desiredMove.normalized * speed;

        if (controller.isGrounded && verticalVelocity < 0f)
        {
            verticalVelocity = -2f;
        }

        if (jumpPressed && controller.isGrounded)
        {
            verticalVelocity = Mathf.Sqrt(jumpHeight * -2f * gravity);
        }
        jumpPressed = false;

        verticalVelocity += gravity * Time.deltaTime;

        Vector3 velocity = desiredMove + Vector3.up * verticalVelocity;
        controller.Move(velocity * Time.deltaTime);
    }
}
