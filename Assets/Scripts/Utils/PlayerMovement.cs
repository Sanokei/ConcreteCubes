using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

[RequireComponent(typeof(CharacterController))]
public class PlayerMovement : MonoBehaviour
{
    [SerializeField] private float walkingSpeed = 4.5f;
    [SerializeField] private float runningSpeed = 11.5f;
    [SerializeField] private float jumpSpeed = 3f;
    [SerializeField] private float gravity = 9.8f;
    [SerializeField] private float lookSpeed = 2f;
    [SerializeField] private float lookXLimit = 85f;
    [SerializeField] private float mouseSensitivityMultiplier = 0.05f;
    [SerializeField] private CharacterController characterController;
    [SerializeField] private InputActionAsset inputActions;
    public Camera playerCamera;
    public static PlayerMovement Instance;

    // Input System actions
    private InputAction moveAction;
    private InputAction lookAction;
    private InputAction jumpAction;
    private InputAction sprintAction;
    
    // private
    Vector3 moveDirection = Vector3.zero;
    float rotationX = 0;
    [HideInInspector] public bool canMove = true;
    public bool getCanMove()
    {
        return canMove;
    }
    public void setCanMove(bool value)
    {
        canMove = value;
    }
    void Awake()
    {
        if(Instance)
            Destroy(this);
        else
            Instance = this;

        characterController = characterController ?? GetComponent<CharacterController>();

        // Needs to be unlocked to work with World Space UI
        Cursor.lockState = CursorLockMode.Locked;
        // Kinda screws with the World Space UI
        // heavily recommend enabling visiblity when in UI mode
        // Cursor.visible = false;

        // Initialize Input System actions
        if (inputActions != null)
        {
            var playerActionMap = inputActions.FindActionMap("Player");
            moveAction = playerActionMap.FindAction("Move");
            lookAction = playerActionMap.FindAction("Look");
            jumpAction = playerActionMap.FindAction("Jump");
            sprintAction = playerActionMap.FindAction("Sprint");
        }
    }

    void OnEnable()
    {
        moveAction?.Enable();
        lookAction?.Enable();
        jumpAction?.Enable();
        sprintAction?.Enable();
    }

    void OnDisable()
    {
        moveAction?.Disable();
        lookAction?.Disable();
        jumpAction?.Disable();
        sprintAction?.Disable();
    }

    void Update()
    {
        // We are grounded, so recalculate move direction based on axes
        // dont know if this is efficient
        Vector3 forward = transform.TransformDirection(Vector3.forward);
        Vector3 right = transform.TransformDirection(Vector3.right);
        
        // Press Left Shift to run
        bool isRunning = false;
        /*
        After some play testing I realized running was not
        just useless, people would hold it down instead of 
        using both walking and running since there was no
        game mechanical difference.
        so until i make some sort of foot step sound mechanic
        i will be keeping this commented out.
        */
        // isRunning = Input.GetKey(KeyCode.LeftShift);

        // Calculate how fast we should be moving
        Vector2 moveInput = moveAction != null ? moveAction.ReadValue<Vector2>() : Vector2.zero;
        float curSpeedX = canMove ? (isRunning ? runningSpeed : walkingSpeed) * moveInput.y : 0;
        float curSpeedY = canMove ? (isRunning ? runningSpeed : walkingSpeed) * moveInput.x : 0;
        float movementDirectionY = moveDirection.y;
        moveDirection = (forward * curSpeedX) + (right * curSpeedY);

        // Jump
        if (jumpAction != null && jumpAction.WasPressedThisFrame() && canMove && characterController.isGrounded)
        {
            moveDirection.y = jumpSpeed;
        }
        else
        {
            moveDirection.y = movementDirectionY;
        }

        // Apply gravity. Gravity is multiplied by deltaTime twice (once here, and once below
        // when the moveDirection is multiplied by deltaTime). This is because gravity should be applied
        // as an acceleration (ms^-2)
        if (!characterController.isGrounded)
        {
            moveDirection.y -= canMove ? gravity * Time.deltaTime : 0f;
        }

        // Already checks if canMove
        // Move the controller
        characterController.Move(moveDirection * Time.deltaTime);

        // Player and Camera rotation
        if (canMove)
        {
            Vector2 lookInput = lookAction != null ? lookAction.ReadValue<Vector2>() * mouseSensitivityMultiplier : Vector2.zero;
            rotationX += -lookInput.y * lookSpeed;
            rotationX = Mathf.Clamp(rotationX, -lookXLimit, lookXLimit);
            playerCamera.transform.localRotation = Quaternion.Euler(rotationX, 0, 0);
            transform.rotation *= Quaternion.Euler(0, lookInput.x * lookSpeed, 0);
        }
    }
}