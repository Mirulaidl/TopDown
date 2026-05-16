using UnityEngine;

public class Player : MonoBehaviour
{
    [Header("Movement Settings")]
    [SerializeField] private float acceleration = 2.0f;
    [SerializeField] private float deceleration = 2.0f;
    [SerializeField] private float maximumWalkVelocity = 0.5f;
    [SerializeField] private float maximumRunVelocity = 1.0f;

    [Header("Gravity")]
    [SerializeField] private float gravity = -9.81f;

    [Header("Rotation Settings")]
    [SerializeField] private float rotationSpeed = 15f;
    [SerializeField] private LayerMask groundLayer;
    [SerializeField] private float rotationOffset = 0f; // Adjust in Inspector to align cursor with character facing

    [Header("References")]
    [SerializeField] private Animator animator;

    private const float VelocitySnapThreshold = 0.03f;

    // Animator parameter hashes
    private int velocityZHash;
    private int velocityXHash;
    private int sheathPistolHash;

    private float velocityZ = 0.0f;
    private float velocityX = 0.0f;
    private float verticalVelocity = 0.0f;

    private bool forwardPressed;
    private bool backwardPressed;
    private bool leftPressed;
    private bool rightPressed;
    private bool runPressed;

    // Equip state — toggled by pressing E
    private bool isEquipped = false;

    private CharacterController cc;
    private Camera cam;

    // -------------------------------------------------------------------------
    // Unity Lifecycle
    // -------------------------------------------------------------------------

    void Start()
    {
        cc  = GetComponent<CharacterController>();
        cam = Camera.main;

        if (animator == null)
            animator = GetComponent<Animator>();

        velocityZHash   = Animator.StringToHash("Velocity Z");
        velocityXHash   = Animator.StringToHash("Velocity X");
        sheathPistolHash = Animator.StringToHash("SheathPistol");
    }

    void Update()
    {
        CacheInput();

        float currentMaxVelocity = runPressed ? maximumRunVelocity : maximumWalkVelocity;

        ChangeVelocity(currentMaxVelocity);
        LockOrResetVelocity(currentMaxVelocity);
        ApplyGravity();
        HandleMovement();
        HandleRotation();
        HandleEquip();
        UpdateAnimator();
    }

    // -------------------------------------------------------------------------
    // Input
    // -------------------------------------------------------------------------

    void CacheInput()
    {
        forwardPressed  = Input.GetKey(KeyCode.W);
        backwardPressed = Input.GetKey(KeyCode.S);
        leftPressed     = Input.GetKey(KeyCode.A);
        rightPressed    = Input.GetKey(KeyCode.D);
        runPressed      = Input.GetKey(KeyCode.LeftShift);
    }

    // -------------------------------------------------------------------------
    // Equip Toggle
    // -------------------------------------------------------------------------

    void HandleEquip()
    {
        // GetKeyDown ensures one toggle per press, not once per frame held
        if (Input.GetKeyDown(KeyCode.E))
        {
            isEquipped = !isEquipped;
            animator.SetBool(sheathPistolHash, isEquipped);
        }
    }

    // -------------------------------------------------------------------------
    // Velocity — Acceleration & Deceleration
    // -------------------------------------------------------------------------

    void ChangeVelocity(float currentMaxVelocity)
    {
        float accel = acceleration * Time.deltaTime;
        float decel = deceleration * Time.deltaTime;

        if (forwardPressed && velocityZ < currentMaxVelocity)
            velocityZ += accel;

        if (backwardPressed && velocityZ > -currentMaxVelocity)
            velocityZ -= accel;

        if (leftPressed && velocityX > -currentMaxVelocity)
            velocityX -= accel;

        if (rightPressed && velocityX < currentMaxVelocity)
            velocityX += accel;

        if (!forwardPressed && !backwardPressed)
        {
            if (velocityZ > 0.0f)
                velocityZ = Mathf.Max(velocityZ - decel, 0.0f);
            else if (velocityZ < 0.0f)
                velocityZ = Mathf.Min(velocityZ + decel, 0.0f);
        }

        if (!leftPressed && !rightPressed)
        {
            if (velocityX > 0.0f)
                velocityX = Mathf.Max(velocityX - decel, 0.0f);
            else if (velocityX < 0.0f)
                velocityX = Mathf.Min(velocityX + decel, 0.0f);
        }
    }

    // -------------------------------------------------------------------------
    // Velocity — Clamping & Snapping
    // -------------------------------------------------------------------------

    void LockOrResetVelocity(float currentMaxVelocity)
    {
        if (!forwardPressed && !backwardPressed && Mathf.Abs(velocityZ) < VelocitySnapThreshold)
            velocityZ = 0.0f;

        if (!leftPressed && !rightPressed && Mathf.Abs(velocityX) < VelocitySnapThreshold)
            velocityX = 0.0f;

        velocityZ = ClampAndSnap(velocityZ, forwardPressed, backwardPressed, runPressed, currentMaxVelocity);
        velocityX = ClampAndSnap(velocityX, rightPressed, leftPressed, runPressed, currentMaxVelocity);
    }

    float ClampAndSnap(float velocity, bool positivePressed, bool negativePressed, bool isRunning, float max)
    {
        if (positivePressed)
        {
            if (isRunning && velocity > max)
                velocity = max;
            else if (velocity > max)
            {
                velocity -= deceleration * Time.deltaTime;
                if (velocity < max) velocity = max;
            }
            else if (velocity < max && velocity > max - VelocitySnapThreshold)
                velocity = max;
        }

        if (negativePressed)
        {
            if (isRunning && velocity < -max)
                velocity = -max;
            else if (velocity < -max)
            {
                velocity += deceleration * Time.deltaTime;
                if (velocity > -max) velocity = -max;
            }
            else if (velocity > -max && velocity < -max + VelocitySnapThreshold)
                velocity = -max;
        }

        return velocity;
    }

    // -------------------------------------------------------------------------
    // Gravity
    // -------------------------------------------------------------------------

    void ApplyGravity()
    {
        if (cc.isGrounded && verticalVelocity < 0f)
            verticalVelocity = -2f;
        else
            verticalVelocity += gravity * Time.deltaTime;
    }

    // -------------------------------------------------------------------------
    // Movement
    // -------------------------------------------------------------------------

    void HandleMovement()
    {
        Vector3 planarMove = transform.right * velocityX + transform.forward * velocityZ;
        planarMove = Vector3.ClampMagnitude(planarMove, maximumRunVelocity);

        Vector3 finalMove = planarMove + Vector3.up * verticalVelocity;
        cc.Move(finalMove * Time.deltaTime);
    }

    // -------------------------------------------------------------------------
    // Rotation
    // -------------------------------------------------------------------------

    void HandleRotation()
    {
        Ray ray = cam.ScreenPointToRay(Input.mousePosition);

        if (Physics.Raycast(ray, out RaycastHit hit, 100f, groundLayer))
        {
            Vector3 lookPoint = new Vector3(hit.point.x, transform.position.y, hit.point.z);
            Vector3 direction = (lookPoint - transform.position).normalized;

            if (direction.sqrMagnitude > 0.01f)
            {
                Quaternion targetRotation = Quaternion.LookRotation(direction) * Quaternion.Euler(0f, rotationOffset, 0f);
                transform.rotation = Quaternion.Slerp(transform.rotation, targetRotation, rotationSpeed * Time.deltaTime);
            }
        }
    }

    // -------------------------------------------------------------------------
    // Animator
    // -------------------------------------------------------------------------

    void UpdateAnimator()
    {
        // Blend Tree parameter mapping:
        //   Pos X = Velocity Z (forward/back)
        //   Pos Y = Velocity X (strafe left/right)
        //
        // Clip positions:
        //   Idle         Pos X:  0     Pos Y:  0
        //   Walking      Pos X:  0.5   Pos Y:  0
        //   Running      Pos X:  1     Pos Y:  0
        //   Left Turn    Pos X:  0     Pos Y: -1
        //   Right Turn   Pos X:  0     Pos Y:  1
        //
        // SheathPistol (bool) — true = equipped, false = unequipped
        //   Set via E key toggle in HandleEquip()

        float normalizedZ = velocityZ / maximumRunVelocity;
        float normalizedX = velocityX / maximumRunVelocity;

        animator.SetFloat(velocityZHash, normalizedZ);
        animator.SetFloat(velocityXHash, normalizedX);
    }
}