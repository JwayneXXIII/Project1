using UnityEngine;
using UnityEngine.InputSystem;

[RequireComponent(typeof(Rigidbody))]
public class PlayerMovement : MonoBehaviour
{
    [Header("Movement")]
    [SerializeField] private float moveSpeed = 6f;
    [SerializeField] private float jumpStrength = 7f;
    [SerializeField] private float airControlMultiplier = 0.5f;

    [Header("Grounding")]
    [SerializeField] private Transform groundCheck;
    [SerializeField] private float groundCheckRadius = 0.2f;
    [SerializeField] private LayerMask groundMask = ~0;

    [Header("Input (new Input System)")]
    [Tooltip("Optional: assign Move (Vector2) and Jump (Button) actions from your InputAction asset.")]
    [SerializeField] private InputActionReference moveAction;
    [SerializeField] private InputActionReference jumpAction;

    [Header("Animation")]
    [SerializeField] private Animator animator;

    private Rigidbody rb;
    private Vector2 moveInput;
    private bool jumpQueued;
    private bool isGrounded;
    private float yVel;

    // Fallback actions if no asset is assigned
    private InputAction _fallbackMove;
    private InputAction _fallbackJump;

    private void Awake()
    {
        rb = GetComponent<Rigidbody>();
        rb.interpolation = RigidbodyInterpolation.Interpolate;
        rb.constraints = RigidbodyConstraints.FreezeRotation;

        // Create fallback actions if none provided
        if (moveAction == null)
        {
            _fallbackMove = new InputAction("Move", binding: "<Gamepad>/leftStick");
            _fallbackMove.AddCompositeBinding("2DVector")
                .With("Up", "<Keyboard>/w")
                .With("Down", "<Keyboard>/s")
                .With("Left", "<Keyboard>/a")
                .With("Right", "<Keyboard>/d");
        }
        if (jumpAction == null)
        {
            _fallbackJump = new InputAction("Jump", binding: "<Keyboard>/space");
            _fallbackJump.AddBinding("<Gamepad>/buttonSouth");
        }
    }

    private void OnEnable()
    {
        (moveAction ? moveAction.action : _fallbackMove)?.Enable();
        (jumpAction ? jumpAction.action : _fallbackJump)?.Enable();

        (jumpAction ? jumpAction.action : _fallbackJump).performed += OnJumpPerformed;
    }

    private void OnDisable()
    {
        (jumpAction ? jumpAction.action : _fallbackJump).performed -= OnJumpPerformed;
        (moveAction ? moveAction.action : _fallbackMove)?.Disable();
        (jumpAction ? jumpAction.action : _fallbackJump)?.Disable();
    }

    private void OnJumpPerformed(InputAction.CallbackContext ctx)
    {
        jumpQueued = true;
    }

    private void Update()
    {
        moveInput = (moveAction ? moveAction.action : _fallbackMove).ReadValue<Vector2>();

        // Ground check
        isGrounded = Physics.CheckSphere(
            groundCheck ? groundCheck.position : (transform.position + Vector3.down * 0.9f),
            groundCheckRadius,
            groundMask,
            QueryTriggerInteraction.Ignore);

        // Animator parameters
        if (animator)
        {
            Vector3 horizontalVel = rb.linearVelocity; horizontalVel.y = 0f;
            float speed = horizontalVel.magnitude;
            yVel = rb.linearVelocity.y;

            animator.SetFloat("Speed", speed);      // 0..moveSpeed-ish
            animator.SetBool("IsGrounded", isGrounded);
            animator.SetFloat("YVelocity", yVel);
        }
    }

    private void FixedUpdate()
    {
        // Compute movement relative to camera
        Vector3 camForward = Vector3.forward;
        Vector3 camRight = Vector3.right;
        if (Camera.main)
        {
            var cam = Camera.main.transform;
            camForward = Vector3.ProjectOnPlane(cam.forward, Vector3.up).normalized;
            camRight = Vector3.ProjectOnPlane(cam.right, Vector3.up).normalized;
        }
        Vector3 wishDir = (camForward * moveInput.y + camRight * moveInput.x);
        wishDir = wishDir.sqrMagnitude > 1e-3f ? wishDir.normalized : Vector3.zero;

        float control = isGrounded ? 1f : airControlMultiplier;
        Vector3 targetVel = wishDir * moveSpeed * control;

        // Preserve vertical velocity, set horizontal directly for responsive control
        Vector3 vel = rb.linearVelocity;
        Vector3 horiz = new Vector3(targetVel.x, 0f, targetVel.z);
        rb.linearVelocity = new Vector3(horiz.x, vel.y, horiz.z);

        // Rotate to face move direction
        if (wishDir != Vector3.zero)
        {
            Quaternion look = Quaternion.LookRotation(wishDir, Vector3.up);
            rb.MoveRotation(Quaternion.Slerp(rb.rotation, look, 0.15f));
        }

        // Jump
        if (jumpQueued && isGrounded)
        {
            Vector3 v = rb.linearVelocity;
            v.y = 0f; // consistent jump height
            rb.linearVelocity = v;
            rb.AddForce(Vector3.up * jumpStrength, ForceMode.VelocityChange);
        }
        jumpQueued = false;
    }

    // Helpful gizmos
    private void OnDrawGizmosSelected()
    {
        if (groundCheck)
        {
            Gizmos.color = Color.green;
            Gizmos.DrawWireSphere(groundCheck.position, groundCheckRadius);
        }
    }
}