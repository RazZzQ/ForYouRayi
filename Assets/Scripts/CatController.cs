using UnityEngine;
using UnityEngine.InputSystem;

public class CatController : MonoBehaviour
{
    [Header("Movement Settings")]
    [SerializeField] private float moveSpeed = 5f;
    [SerializeField] private float rotationSpeed = 10f;

    [Header("Idle Sit Settings")]
    [SerializeField] private float sitDelay = 5f;           // Tiempo sin moverse para sentarse
    [SerializeField] private float movementThreshold = 0.1f;

    [Header("References")]
    [SerializeField] private Transform cameraTransform;

    private Rigidbody rb;
    private Animator anim;
    private Vector2 moveInput;
    private Vector3 moveDirection;
    private float idleTimer;
    private bool isSitting;
    public bool canMove;
    private float SaveSpeed;

    private void Awake()
    {
        SaveSpeed = moveSpeed;
        Cursor.lockState = CursorLockMode.Locked;
        rb = GetComponent<Rigidbody>();
        anim = GetComponent<Animator>();
        rb.freezeRotation = true; // Evita que el gato se caiga al rotar
    }

    // --- INPUT CALLBACK ---
    public void OnMove(InputAction.CallbackContext context)
    {
        moveInput = context.ReadValue<Vector2>();
    }

    private void FixedUpdate()
    {
        if (canMove)
            Move();
    }
    private void Update()
    {
        HandleIdleSitLogic();
        UpdateAnimatorParameters();
        CheckAnimationState();
    }
    private void Move()
    {
        // Direcci�n relativa a la c�mara
        Vector3 camForward = cameraTransform.forward;
        camForward.y = 0;
        Vector3 camRight = cameraTransform.right;
        camRight.y = 0;

        moveDirection = (camForward * moveInput.y + camRight * moveInput.x).normalized;

        // Movimiento
        Vector3 targetVelocity = moveDirection * moveSpeed;
        Vector3 velocityChange = targetVelocity - rb.linearVelocity;
        velocityChange.y = 0; // No afectamos la gravedad

        Vector3 horizontalVelocity = new Vector3(moveDirection.x * moveSpeed, rb.linearVelocity.y, moveDirection.z * moveSpeed);
        rb.linearVelocity = horizontalVelocity;

        // Rotaci�n hacia la direcci�n de movimiento
        if (moveDirection.sqrMagnitude > 0.01f)
        {
            Quaternion targetRot = Quaternion.LookRotation(moveDirection);
            rb.rotation = Quaternion.Slerp(rb.rotation, targetRot, rotationSpeed * Time.fixedDeltaTime);
        }
    }
    private void HandleIdleSitLogic()
    {
        bool isMoving = moveInput.magnitude > movementThreshold;

        // 🟢 Si intenta moverse estando sentado, se levanta
        if (isSitting && isMoving)
        {
            // Inicia la animación de levantarse
            isSitting = false;
            anim.SetBool("IsSitting", false);

            // Se queda completamente quieto mientras se levanta
            canMove = false;
            rb.linearVelocity = Vector3.zero;
            rb.angularVelocity = Vector3.zero;
            idleTimer = 0f;
            return;
        }

        // 🟢 Si puede moverse normalmente
        if (canMove && isMoving)
        {
            idleTimer = 0f;
        }
        else if (!isMoving)
        {
            idleTimer += Time.deltaTime;

            // Si lleva quieto más del tiempo, se sienta
            if (!isSitting && idleTimer >= sitDelay)
            {
                isSitting = true;
                anim.SetBool("IsSitting", true);
                canMove = false;

                rb.linearVelocity = Vector3.zero;
                rb.angularVelocity = Vector3.zero;
            }
        }
    }
    private void CheckAnimationState()
    {
        AnimatorStateInfo state = anim.GetCurrentAnimatorStateInfo(0);

        // Si está en animaciones de transición, no puede moverse
        if (state.IsName("SitDown") || state.IsName("StandUp"))
        {
            canMove = false;

        }
        else if (state.IsName("IdleSit"))
        {
            rb.linearVelocity = Vector3.zero;
            rb.angularVelocity = Vector3.zero;
        }
        else
        {
            // Solo reactiva si no está en transición
            if (!isSitting)
                canMove = true;
        }
    }
    private void UpdateAnimatorParameters()
    {
        // Calcula velocidad horizontal
        float speed = new Vector3(rb.linearVelocity.x, 0, rb.linearVelocity.z).magnitude;
        anim.SetFloat("Speed", speed);
    }

    // Se puede llamar desde un evento externo o intro
    public void ForceStandUp()
    {
        isSitting = false;
        canMove = true;
        anim.SetBool("IsSitting", false);

        rb.linearVelocity = Vector3.zero;
        rb.angularVelocity = Vector3.zero;
    }
}
