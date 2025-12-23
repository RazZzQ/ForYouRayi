using Unity.Cinemachine;
using UnityEngine;
using UnityEngine.InputSystem;
public class NewPlayerController : MonoBehaviour
{
    [Header("Refs")]
    [SerializeField] private  Transform cameraPivot; // Empty que rota en pitch (arriba/abajo)
    [SerializeField] private  CinemachineCamera playerCamera;
    [SerializeField] private  InventoryPanelUI panel;
    [SerializeField] private PlayerInteractor PlayerInteractor;

    [Header("Move")]
    [SerializeField] private  float walkSpeed = 4.5f;
    [SerializeField] private  float sprintSpeed = 7.0f;
    [SerializeField] private  float acceleration = 18f;

    [Header("Jump & Gravity")]
    [SerializeField] private  bool allowJump = true;
    [SerializeField] private  float jumpHeight = 1.2f;
    [SerializeField] private  float gravity = -20f;
    [SerializeField] private  float groundedStickForce = -2f;

    [Header("Look")]
    [SerializeField] private  float mouseSensitivity = 0.09f;
    [SerializeField] private  float gamepadSensitivity = 120f; // grados/seg aprox
    [SerializeField] private  float minPitch = -85f;
    [SerializeField] private  float maxPitch = 85f;

    [SerializeField] private float yawDelta;
    [SerializeField] private float pitchDelta;
    [Header("Lock")]
    [SerializeField] private bool controlEnabled = true;
    [SerializeField] private bool inventoryOpen;

    [Header("Input")]
    [SerializeField] private PlayerInput playerInput;
    [SerializeField] private string playerMapName = "Player";
    [SerializeField] private string minigameMapName = "Minigame";

    private bool inMinigame;

    // Input state
    private Vector2 moveInput;
    private Vector2 lookInput;
    private bool sprintHeld;
    private bool jumpQueued;
    private bool activeInventory;
    // Internals
    private CharacterController cc;
    private Vector3 horizontalVelocity;
    private float verticalVelocity;
    private float pitch;

    private void Awake()
    {
        cc = GetComponent<CharacterController>();

        if (cameraPivot == null)
        {
            Debug.LogError("FPSControllerNewInput: cameraPivot no asignado.");
        }

        // Cursor FPS
        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;
    }

    private void Update()
    {
        if (!controlEnabled)
        {
            // mantener gravedad para que no “flote” raro si lo congelas en el aire
            ApplyGravity();
            cc.Move(new Vector3(0f, verticalVelocity, 0f) * Time.deltaTime);
            return;
        }

        HandleLook();
        HandleMove();
    }

    // ---------- INPUT CALLBACKS (PlayerInput -> Unity Events) ----------S
    public void OnMove(InputAction.CallbackContext ctx)
    {
        moveInput = ctx.ReadValue<Vector2>();
    }

    public void OnLook(InputAction.CallbackContext ctx)
    {
        lookInput = ctx.ReadValue<Vector2>();
    }

    public void OnSprint(InputAction.CallbackContext ctx)
    {
        // Button: performed = pressed, canceled = released
        if (ctx.performed) sprintHeld = true;
        if (ctx.canceled) sprintHeld = false;
    }

    public void OnJump(InputAction.CallbackContext ctx)
    {
        if (!allowJump) return;

        if (ctx.performed)
            jumpQueued = true;
    }
    public void OnInventory(InputAction.CallbackContext ctx)
    {
        if (!ctx.performed) return;
        if (panel == null) return;

        inventoryOpen = !inventoryOpen;
        panel.SetOpen(inventoryOpen);

        // Bloquea movimiento/look cuando está abierto, pero deja que este callback siga funcionando.
        SetControlEnabled(!inventoryOpen);
        Cursor.lockState = inventoryOpen ? CursorLockMode.None : CursorLockMode.Locked;
        Cursor.visible = inventoryOpen;
    }

    // ---------- CORE ----------
    private void HandleLook()
    {
        if (cameraPivot == null) return;

        float yawDelta = lookInput.x * mouseSensitivity;
        float pitchDelta = lookInput.y * mouseSensitivity;

        // Rotación horizontal del cuerpo (yaw)
        transform.Rotate(Vector3.up, yawDelta, Space.World);

        // Rotación vertical del pivot (pitch)
        pitch -= pitchDelta;
        pitch = Mathf.Clamp(pitch, minPitch, maxPitch);
        cameraPivot.localRotation = Quaternion.Euler(pitch, 0f, 0f);
    }

    private void HandleMove()
    {
        float targetSpeed = sprintHeld ? sprintSpeed : walkSpeed;

        // Dirección basada en cámara (plano XZ)
        Vector3 camForward = playerCamera.transform.forward;
        Vector3 camRight = playerCamera.transform.right;
        camForward.y = 0f;
        camRight.y = 0f;
        camForward.Normalize();
        camRight.Normalize();

        Vector3 desiredDir = (camForward * moveInput.y + camRight * moveInput.x);
        if (desiredDir.sqrMagnitude > 1f) desiredDir.Normalize();

        Vector3 desiredVelocity = desiredDir * targetSpeed;

        // Acelerar suave
        horizontalVelocity = Vector3.MoveTowards(
            horizontalVelocity,
            desiredVelocity,
            acceleration * Time.deltaTime
        );

        // Jump
        if (cc.isGrounded)
        {
            if (verticalVelocity < 0f) verticalVelocity = groundedStickForce;

            if (jumpQueued)
            {
                // v = sqrt(2 * h * -g)
                verticalVelocity = Mathf.Sqrt(2f * jumpHeight * -gravity);
                jumpQueued = false;
            }
        }
        else
        {
            jumpQueued = false; // evitar “buffer” infinito
        }

        ApplyGravity();

        Vector3 velocity = horizontalVelocity + Vector3.up * verticalVelocity;
        cc.Move(velocity * Time.deltaTime);
    }

    private void ApplyGravity()
    {
        verticalVelocity += gravity * Time.deltaTime;
    }

    // ---------- CONTROL LOCK (para portal/cutscenes) ----------
    public void SetControlEnabled(bool enabled)
    {
        controlEnabled = enabled;

        if (!enabled)
        {
            // opcional: limpiar inputs
            moveInput = Vector2.zero;
            lookInput = Vector2.zero;
            sprintHeld = false;
            jumpQueued = false;
            activeInventory = false;
            horizontalVelocity = Vector3.zero;

            Cursor.lockState = CursorLockMode.Locked;
            Cursor.visible = false;
        }
    }

    public void EnterMinigame()
    {
        inMinigame = true;

        // Bloquear movimiento/look si quieres (opcional)
        SetControlEnabled(false);

        // Cambiar inputs al map del minijuego
        if (playerInput != null)
            playerInput.SwitchCurrentActionMap(minigameMapName);

        // Cursor (depende si tu minijuego usa mouse o no)
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
    }

    public void ExitMinigame()
    {
        inMinigame = false;

        // Volver al map normal
        if (playerInput != null)
            playerInput.SwitchCurrentActionMap(playerMapName);

        // Recuperar control
        SetControlEnabled(true);

        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;
    }
}
