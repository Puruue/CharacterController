using UnityEngine;
using KinematicCharacterController;

public class Controller : MonoBehaviour, ICharacterController
{
    [Header("Movement")]
    public float moveSpeed = 10f;

    [Header("Jump")]
    public float jumpSpeed = 7f;
    public float gravity = -25f;

    [Tooltip("How long jump input is remembered before landing")]
    public float jumpBufferTime = 0.15f;

    [Tooltip("How long you can still jump after leaving ground")]
    public float coyoteTime = 0.15f;

    [Tooltip("Cuts jump short when releasing jump button")]
    public float jumpCutMultiplier = 0.5f;

    [Header("Slope Settings")]
    public float maxSlopeAngle = 20f;

    private KinematicCharacterMotor motor;
    private Vector3 moveInput;

    // Jump state
    private float jumpBufferCounter;
    private float coyoteCounter;
    private bool isJumpHeld;

    void Awake()
    {
        motor = GetComponent<KinematicCharacterMotor>();
        motor.CharacterController = this;
    }

    void Update()
    {
        // Movement input
        float h = Input.GetAxisRaw("Horizontal");
        float v = Input.GetAxisRaw("Vertical");

        Vector3 input = new Vector3(h, 0f, v);
        moveInput = Vector3.ClampMagnitude(input, 1f);

        // Jump input
        if (Input.GetKeyDown(KeyCode.Space))
        {
            jumpBufferCounter = jumpBufferTime;
            isJumpHeld = true;
        }

        if (Input.GetKeyUp(KeyCode.Space))
        {
            isJumpHeld = false;
        }
    }

    public void UpdateVelocity(ref Vector3 currentVelocity, float deltaTime)
    {
        // Horizontal movement
        Vector3 moveDirection =
            transform.forward * moveInput.z +
            transform.right * moveInput.x;

        moveDirection = Vector3.ProjectOnPlane(moveDirection, Vector3.up);

        if (moveDirection.sqrMagnitude > 0.001f)
            moveDirection.Normalize();

        Vector3 horizontalVelocity = moveDirection * moveSpeed;

        // Timers
        if (motor.GroundingStatus.IsStableOnGround)
            coyoteCounter = coyoteTime;
        else
            coyoteCounter -= deltaTime;

        jumpBufferCounter -= deltaTime;

        float yVel = currentVelocity.y;

    
        // Jump
        if (jumpBufferCounter > 0f && coyoteCounter > 0f)
        {
            yVel = jumpSpeed;
            jumpBufferCounter = 0f;
            coyoteCounter = 0f;
        }
        
        // Gravity
        else if (!motor.GroundingStatus.IsStableOnGround)
        {
            yVel += gravity * deltaTime;

            // Variable jump height
            if (!isJumpHeld && yVel > 0f)
            {
                yVel *= jumpCutMultiplier;
            }
        }
        else
        {
            // Stick to ground
            yVel = -2f;
        }

        currentVelocity = new Vector3(
            horizontalVelocity.x,
            yVel,
            horizontalVelocity.z
        );
    }

    public void UpdateRotation(ref Quaternion currentRotation, float deltaTime)
    {
        if (moveInput.sqrMagnitude > 0.001f)
        {
            Vector3 lookDirection =
                transform.forward * moveInput.z +
                transform.right * moveInput.x;

            lookDirection.y = 0f;

            if (lookDirection.sqrMagnitude > 0.001f)
            {
                Quaternion targetRotation = Quaternion.LookRotation(lookDirection);
                currentRotation = Quaternion.Slerp(
                    currentRotation,
                    targetRotation,
                    deltaTime * 10f
                );
            }
        }
    }


    // Required KCC methods

    public void BeforeCharacterUpdate(float deltaTime) { }
    public void AfterCharacterUpdate(float deltaTime) { }
    public void PostGroundingUpdate(float deltaTime) { }

    public bool CanBeStableOnCollider(Collider coll)
    {
        if (!coll.gameObject.CompareTag("Default"))
            return false;

        if (!motor.GroundingStatus.IsStableOnGround)
            return true;

        float slopeAngle = Vector3.Angle(Vector3.up, motor.GroundingStatus.GroundNormal);
        return slopeAngle <= maxSlopeAngle;
    }

    public bool IsColliderValidForCollisions(Collider coll) => true;

    public void OnGroundHit(Collider coll, Vector3 normal, Vector3 point, ref HitStabilityReport report) { }
    public void OnMovementHit(Collider coll, Vector3 normal, Vector3 point, ref HitStabilityReport report) { }
    public void ProcessHitStabilityReport(Collider coll, Vector3 normal, Vector3 point, Vector3 velocity, Quaternion rotation, ref HitStabilityReport report) { }
    public void OnDiscreteCollisionDetected(Collider coll) { }
}
