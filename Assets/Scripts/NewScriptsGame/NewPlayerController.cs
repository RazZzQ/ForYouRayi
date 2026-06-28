using System;
using System.Collections.Generic;
using DG.Tweening;
using Unity.Cinemachine;
using UnityEngine;
using UnityEngine.InputSystem;

public enum PlayerControlLockReason
{
    Legacy,
    Cinematic,
    Dialogue,
    Minigame,
    Inventory,
    Interaction,
    Transition,
    Equipment
}

[RequireComponent(typeof(CharacterController))]
public class NewPlayerController : MonoBehaviour
{
    [Header("Refs")]
    [SerializeField] private Transform cameraPivot;
    [SerializeField] private CinemachineCamera playerCamera;
    [SerializeField] private InventoryPanelUI panel;
    [SerializeField] private PlayerInteractor playerInteractor;

    [Header("Movement Feel")]
    [SerializeField] private float walkSpeed = 4.5f;
    [SerializeField] private float sprintSpeed = 7f;
    [SerializeField] private float acceleration = 18f;
    [SerializeField] private float sprintAcceleration = 15f;
    [SerializeField] private float deceleration = 22f;
    [Range(0f, 1f)]
    [SerializeField] private float airControl = 0.55f;

    [Header("Jump Feel")]
    [SerializeField] private bool allowJump = true;
    [SerializeField] private float jumpHeight = 1.2f;
    [SerializeField] private float gravity = -20f;
    [SerializeField] private float riseGravityMultiplier = 1f;
    [SerializeField] private float fallGravityMultiplier = 1.65f;
    [SerializeField] private float groundedStickForce = -2f;
    [SerializeField] private float maxFallSpeed = 35f;
    [SerializeField] private float coyoteTime = 0.12f;
    [SerializeField] private float jumpBufferTime = 0.14f;

    [Header("Look")]
    [SerializeField] private float mouseSensitivity = 0.09f;
    [SerializeField] private float gamepadSensitivity = 120f;
    [SerializeField] private float minPitch = -85f;
    [SerializeField] private float maxPitch = 85f;

    [Header("Sprint Camera")]
    [SerializeField] private bool useSprintFov = true;
    [SerializeField] private float sprintFovOffset = 4f;
    [SerializeField] private float fovChangeSpeed = 10f;

    [Header("Walking Camera Feel")]
    [SerializeField] private bool useWalkingCameraFeel = true;
    [SerializeField] private float walkBobFrequency = 8.5f;
    [SerializeField] private float walkBobVertical = 0.028f;
    [SerializeField] private float walkBobHorizontal = 0.018f;
    [SerializeField] private float sprintBobMultiplier = 1.35f;
    [SerializeField] private float strafeRollAngle = 1.8f;
    [SerializeField] private float forwardPitchAngle = 0.45f;
    [SerializeField] private float cameraFeelSmooth = 12f;

    [Header("Landing Feedback")]
    [SerializeField] private AudioSource movementAudioSource;
    [SerializeField] private AudioClip jumpClip;
    [SerializeField] private AudioClip landingClip;
    [SerializeField] private AudioClip[] footstepClips;
    [SerializeField] private float walkStepInterval = 0.48f;
    [SerializeField] private float sprintStepInterval = 0.34f;
    [SerializeField] private float landingPunchDistance = 0.045f;
    [SerializeField] private float landingPunchDuration = 0.18f;

    [Header("Physical Architecture")]
    [Tooltip("Neutraliza Rigidbody y CapsuleCollider duplicados. CharacterController queda como unica autoridad.")]
    [SerializeField] private bool neutralizeConflictingPhysics = true;
    [SerializeField] private bool logPhysicsCorrections = true;

    [Header("Lock")]
    [SerializeField] private bool controlEnabled = true;
    [SerializeField] private bool inventoryOpen;

    [Header("Input")]
    [SerializeField] private PlayerInput playerInput;
    [SerializeField] private string playerMapName = "Player";
    [SerializeField] private string minigameMapName = "Minigame";

    public event Action<bool> OnControlAvailabilityChanged;
    public bool IsControlEnabled => controlLocks.Count == 0;
    public bool IsInventoryOpen => inventoryOpen;
    public IReadOnlyCollection<PlayerControlLockReason> ActiveLocks => controlLocks;
    public Transform CameraPivot => cameraPivot;

    private readonly HashSet<PlayerControlLockReason> controlLocks = new();
    private Vector2 moveInput;
    private Vector2 lookInput;
    private bool sprintHeld;
    private bool inMinigame;
    private bool lookUsesGamepad;
    private CharacterController cc;
    private Vector3 horizontalVelocity;
    private float verticalVelocity;
    private float pitch;
    private float lastGroundedTime = float.NegativeInfinity;
    private float lastJumpPressedTime = float.NegativeInfinity;
    private bool wasGrounded;
    private float footstepTimer;
    private float defaultFov;
    private Vector3 cameraPivotBaseLocalPosition;
    private float cameraBobTime;
    private float cameraRoll;
    private float cameraPitchOffset;
    private float landingKick;

    private void Awake()
    {
        cc = GetComponent<CharacterController>();

        if (!controlEnabled)
            controlLocks.Add(PlayerControlLockReason.Legacy);

        if (cameraPivot == null)
            Debug.LogError("[NewPlayerController] Camera Pivot no asignado.", this);
        else
            cameraPivotBaseLocalPosition = cameraPivot.localPosition;

        if (playerInteractor == null)
            playerInteractor = GetComponent<PlayerInteractor>();

        if (playerCamera != null)
            defaultFov = playerCamera.Lens.FieldOfView;

        ConfigurePhysicalArchitecture();
        ApplyControlState(false);
    }

    private void Update()
    {
        if (cc == null || !cc.enabled)
            return;

        if (!IsControlEnabled)
        {
            horizontalVelocity = Vector3.zero;
            verticalVelocity = groundedStickForce;
            UpdateSprintFov(false);
            return;
        }

        HandleLook();
        HandleMove();
    }

    public void OnMove(InputAction.CallbackContext ctx)
    {
        moveInput = ctx.ReadValue<Vector2>();
    }

    public void OnLook(InputAction.CallbackContext ctx)
    {
        lookInput = ctx.ReadValue<Vector2>();
        lookUsesGamepad = ctx.control != null && ctx.control.device is Gamepad;
    }

    public void OnSprint(InputAction.CallbackContext ctx)
    {
        if (ctx.performed) sprintHeld = true;
        if (ctx.canceled) sprintHeld = false;
    }

    public void OnJump(InputAction.CallbackContext ctx)
    {
        if (!allowJump || !ctx.performed || !IsControlEnabled)
            return;

        lastJumpPressedTime = Time.time;
    }

    public void OnInventory(InputAction.CallbackContext ctx)
    {
        if (!ctx.performed || panel == null || inMinigame)
            return;

        inventoryOpen = !inventoryOpen;
        panel.SetOpen(inventoryOpen);
        SetControlLocked(PlayerControlLockReason.Inventory, inventoryOpen);

        Cursor.lockState = inventoryOpen ? CursorLockMode.None : CursorLockMode.Locked;
        Cursor.visible = inventoryOpen;
    }

    private void HandleLook()
    {
        if (cameraPivot == null)
            return;

        float sensitivity = lookUsesGamepad ? gamepadSensitivity * Time.deltaTime : mouseSensitivity;
        float yaw = lookInput.x * sensitivity;
        float pitchDelta = lookInput.y * sensitivity;

        transform.Rotate(Vector3.up, yaw, Space.World);

        pitch -= pitchDelta;
        pitch = Mathf.Clamp(pitch, minPitch, maxPitch);
    }

    private void HandleMove()
    {
        bool groundedBeforeMove = cc.isGrounded;
        if (groundedBeforeMove)
            lastGroundedTime = Time.time;

        Vector3 desiredDirection = GetCameraRelativeDirection();
        bool hasMoveInput = desiredDirection.sqrMagnitude > 0.0001f;
        bool sprinting = sprintHeld && hasMoveInput;
        float targetSpeed = sprinting ? sprintSpeed : walkSpeed;
        Vector3 desiredVelocity = desiredDirection * targetSpeed;

        float changeRate;
        if (desiredVelocity.sqrMagnitude > horizontalVelocity.sqrMagnitude)
            changeRate = sprinting ? sprintAcceleration : acceleration;
        else
            changeRate = deceleration;

        if (!groundedBeforeMove)
            changeRate *= airControl;

        horizontalVelocity = Vector3.MoveTowards(
            horizontalVelocity,
            desiredVelocity,
            Mathf.Max(0f, changeRate) * Time.deltaTime
        );

        bool canUseCoyote = Time.time - lastGroundedTime <= coyoteTime;
        bool hasBufferedJump = Time.time - lastJumpPressedTime <= jumpBufferTime;
        if (allowJump && canUseCoyote && hasBufferedJump)
        {
            verticalVelocity = Mathf.Sqrt(2f * jumpHeight * Mathf.Abs(gravity));
            lastJumpPressedTime = float.NegativeInfinity;
            lastGroundedTime = float.NegativeInfinity;
            PlayMovementClip(jumpClip);
        }
        else if (groundedBeforeMove && verticalVelocity < 0f)
        {
            verticalVelocity = groundedStickForce;
        }

        float gravityMultiplier = verticalVelocity > 0f ? riseGravityMultiplier : fallGravityMultiplier;
        verticalVelocity += gravity * Mathf.Max(0f, gravityMultiplier) * Time.deltaTime;
        verticalVelocity = Mathf.Max(verticalVelocity, -Mathf.Abs(maxFallSpeed));

        Vector3 velocity = horizontalVelocity + Vector3.up * verticalVelocity;
        cc.Move(velocity * Time.deltaTime);

        bool groundedAfterMove = cc.isGrounded;
        if (!wasGrounded && groundedAfterMove && verticalVelocity <= 0f)
            PlayLandingFeedback();

        wasGrounded = groundedAfterMove;
        UpdateFootsteps(groundedAfterMove, sprinting);
        UpdateSprintFov(sprinting);
        UpdateWalkingCameraFeel(groundedAfterMove, sprinting);
    }

    private Vector3 GetCameraRelativeDirection()
    {
        if (playerCamera == null)
        {
            Debug.LogError("[NewPlayerController] Player Camera no asignada.", this);
            return Vector3.zero;
        }

        Vector3 camForward = playerCamera.transform.forward;
        Vector3 camRight = playerCamera.transform.right;
        camForward.y = 0f;
        camRight.y = 0f;
        camForward.Normalize();
        camRight.Normalize();

        Vector3 desired = camForward * moveInput.y + camRight * moveInput.x;
        if (desired.sqrMagnitude > 1f)
            desired.Normalize();

        return desired;
    }

    private void UpdateFootsteps(bool grounded, bool sprinting)
    {
        bool moving = horizontalVelocity.sqrMagnitude > 0.25f;
        if (!grounded || !moving)
        {
            footstepTimer = 0f;
            return;
        }

        footstepTimer -= Time.deltaTime;
        if (footstepTimer > 0f)
            return;

        if (footstepClips != null && footstepClips.Length > 0)
        {
            AudioClip clip = footstepClips[UnityEngine.Random.Range(0, footstepClips.Length)];
            PlayMovementClip(clip);
        }

        footstepTimer = sprinting ? sprintStepInterval : walkStepInterval;
    }

    private void PlayLandingFeedback()
    {
        PlayMovementClip(landingClip);

        landingKick = -Mathf.Max(0f, landingPunchDistance);
    }

    private void UpdateSprintFov(bool sprinting)
    {
        if (!useSprintFov || playerCamera == null)
            return;

        float target = defaultFov + (sprinting ? sprintFovOffset : 0f);
        var lens = playerCamera.Lens;
        lens.FieldOfView = Mathf.MoveTowards(
            lens.FieldOfView,
            target,
            Mathf.Max(0f, fovChangeSpeed) * Time.deltaTime
        );
        playerCamera.Lens = lens;
    }

    private void PlayMovementClip(AudioClip clip)
    {
        if (movementAudioSource != null && clip != null)
            movementAudioSource.PlayOneShot(clip);
    }

    private void UpdateWalkingCameraFeel(bool grounded, bool sprinting)
    {
        if (cameraPivot == null)
            return;

        float planarSpeed = new Vector3(horizontalVelocity.x, 0f, horizontalVelocity.z).magnitude;
        bool moving = grounded && planarSpeed > 0.15f && moveInput.sqrMagnitude > 0.01f;
        float bobMultiplier = sprinting ? sprintBobMultiplier : 1f;
        Vector3 targetOffset = Vector3.zero;
        float targetRoll = 0f;
        float targetPitchOffset = 0f;

        if (useWalkingCameraFeel && moving)
        {
            cameraBobTime += Time.deltaTime * walkBobFrequency * bobMultiplier;
            targetOffset.x = Mathf.Cos(cameraBobTime * 0.5f) * walkBobHorizontal * bobMultiplier;
            targetOffset.y = Mathf.Sin(cameraBobTime) * walkBobVertical * bobMultiplier;
            targetRoll = -moveInput.x * strafeRollAngle;
            targetPitchOffset = -Mathf.Abs(moveInput.y) * forwardPitchAngle +
                                Mathf.Cos(cameraBobTime * 2f) * forwardPitchAngle * 0.25f;
        }
        else
        {
            cameraBobTime = 0f;
        }

        float smooth = 1f - Mathf.Exp(-Mathf.Max(0.01f, cameraFeelSmooth) * Time.deltaTime);
        cameraRoll = Mathf.Lerp(cameraRoll, targetRoll, smooth);
        cameraPitchOffset = Mathf.Lerp(cameraPitchOffset, targetPitchOffset, smooth);

        float landingRecovery = landingPunchDuration > 0f
            ? 1f - Mathf.Exp(-6f / landingPunchDuration * Time.deltaTime)
            : 1f;
        landingKick = Mathf.Lerp(landingKick, 0f, landingRecovery);
        targetOffset.y += landingKick;

        cameraPivot.localPosition = Vector3.Lerp(
            cameraPivot.localPosition,
            cameraPivotBaseLocalPosition + targetOffset,
            smooth
        );
        cameraPivot.localRotation = Quaternion.Euler(
            pitch + cameraPitchOffset,
            0f,
            cameraRoll
        );
    }

    public void SetControlEnabled(bool enabled)
    {
        SetControlLocked(PlayerControlLockReason.Legacy, !enabled);
    }

    public void SetControlLocked(PlayerControlLockReason reason, bool locked)
    {
        bool wasAvailable = IsControlEnabled;

        if (locked)
            controlLocks.Add(reason);
        else
            controlLocks.Remove(reason);

        ApplyControlState(wasAvailable != IsControlEnabled);
    }

    public bool HasControlLock(PlayerControlLockReason reason)
    {
        return controlLocks.Contains(reason);
    }

    public void ResetMotionState()
    {
        moveInput = Vector2.zero;
        lookInput = Vector2.zero;
        sprintHeld = false;
        horizontalVelocity = Vector3.zero;
        verticalVelocity = groundedStickForce;
        lastJumpPressedTime = float.NegativeInfinity;
    }

    private void ApplyControlState(bool notify)
    {
        controlEnabled = IsControlEnabled;

        if (!controlEnabled)
        {
            ResetMotionState();
            ResetWalkingCameraFeel();
        }
        else if (notify && cameraPivot != null)
        {
            pitch = NormalizeSignedAngle(cameraPivot.localEulerAngles.x);
        }

        if (playerInteractor != null)
            playerInteractor.SetInteractionEnabled(controlEnabled);

        RefreshCursorState();

        if (notify)
            OnControlAvailabilityChanged?.Invoke(controlEnabled);
    }

    private void ResetWalkingCameraFeel()
    {
        cameraBobTime = 0f;
        cameraRoll = 0f;
        cameraPitchOffset = 0f;
        landingKick = 0f;

        if (cameraPivot != null)
        {
            cameraPivot.DOKill();
            cameraPivot.localPosition = cameraPivotBaseLocalPosition;
        }
    }

    private void RefreshCursorState()
    {
        bool needsPointer = controlLocks.Contains(PlayerControlLockReason.Inventory) ||
                            controlLocks.Contains(PlayerControlLockReason.Minigame);
        Cursor.lockState = needsPointer ? CursorLockMode.None : CursorLockMode.Locked;
        Cursor.visible = needsPointer;
    }

    private static float NormalizeSignedAngle(float angle)
    {
        angle %= 360f;
        if (angle > 180f) angle -= 360f;
        return angle;
    }

    public void EnterMinigame()
    {
        inMinigame = true;
        SetControlLocked(PlayerControlLockReason.Minigame, true);

        if (playerInput != null)
            playerInput.SwitchCurrentActionMap(minigameMapName);

        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
    }

    public void ExitMinigame()
    {
        inMinigame = false;

        if (playerInput != null)
            playerInput.SwitchCurrentActionMap(playerMapName);

        SetControlLocked(PlayerControlLockReason.Minigame, false);
        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;
    }

    private void ConfigurePhysicalArchitecture()
    {
        if (!neutralizeConflictingPhysics)
            return;

        var rigidbody = GetComponent<Rigidbody>();
        if (rigidbody != null)
        {
            rigidbody.useGravity = false;
            rigidbody.isKinematic = true;
            rigidbody.detectCollisions = false;
            rigidbody.linearVelocity = Vector3.zero;
            rigidbody.angularVelocity = Vector3.zero;

            if (logPhysicsCorrections)
            {
                Debug.Log(
                    "[NewPlayerController] Se neutralizo el Rigidbody del Player. " +
                    "CharacterController es la unica autoridad de movimiento.",
                    this
                );
            }
        }

        foreach (var capsule in GetComponents<CapsuleCollider>())
        {
            if (capsule == null || !capsule.enabled)
                continue;

            capsule.enabled = false;
            if (logPhysicsCorrections)
                Debug.LogWarning("[NewPlayerController] CapsuleCollider duplicado desactivado.", capsule);
        }
    }
}
