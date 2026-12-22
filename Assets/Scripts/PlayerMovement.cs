using UnityEngine;
using UnityEngine.InputSystem;

/*

WASD Movement
- Variable acceleration + drag
- Variable model turn speed
- Relative to point (camera)
- Works with rigid body physics

*/

[RequireComponent(typeof(Rigidbody))]
[RequireComponent(typeof(CapsuleCollider))]
public class PlayerMovement : MonoBehaviour
{
    [Header("Movement")]
    [Tooltip("Movement is relative to this object")]
    [SerializeField] private Transform referencePoint;
    [Tooltip("Max player speed")]
    [SerializeField] private float baseSpeed = 1.8f;
    [SerializeField] private float acceleration = 10f;
    [SerializeField] private float turnSpeed = 6f;

    [Header("Horizontal Friction")]
    [Tooltip("Proportional slowing to velocity")]
    [SerializeField] private float drag = 3f;
    [Tooltip("Constant slowing")]
    [SerializeField] private float constantBraking = 2f;

    private Rigidbody rb;
    private Vector2 moveInput;
    private Vector3 currentVelocity { get{ return rb.linearVelocity; } }
    private Vector3 lockedFacing = Vector3.forward;
    private float facingLockUntil;

    private void Awake()
    {
        rb = GetComponent<Rigidbody>();
        rb.constraints = RigidbodyConstraints.FreezeRotationX | RigidbodyConstraints.FreezeRotationZ;
        rb.interpolation = RigidbodyInterpolation.Interpolate;

        // Zero collider friction stops the player sticking to walls
        CapsuleCollider capsule = GetComponent<CapsuleCollider>();
        PhysicsMaterial slippery = new PhysicsMaterial("PlayerNoFriction")
        {
            frictionCombine = PhysicsMaterialCombine.Minimum,
            dynamicFriction = 0f,
            staticFriction = 0f
        };
        capsule.material = slippery;

        lockedFacing = transform.forward;
    }

    private void Update()
    {
        Vector2 input = Vector2.zero;
        Keyboard kb = Keyboard.current;
        if (kb != null)
        {
            if (kb.dKey.isPressed) input.x += 1f;
            if (kb.aKey.isPressed) input.x -= 1f;
            if (kb.wKey.isPressed) input.y += 1f;
            if (kb.sKey.isPressed) input.y -= 1f;
        }
        moveInput = Vector2.ClampMagnitude(input, 1f);
    }

    // Temporarily overrides mouse and movement facing
    public void FaceDirection(Vector3 direction, float duration)
    {
        direction.y = 0f;
        if (direction.sqrMagnitude < 0f)
            return;

        lockedFacing = direction.normalized;
        facingLockUntil = Time.time + duration;
    }

    private void FixedUpdate()
    {
        float dt = Time.fixedDeltaTime;

        // Direction of movement is relative to the camera
        Vector3 camForward = referencePoint != null ? referencePoint.forward : Vector3.forward;
        Vector3 camRight = referencePoint != null ? referencePoint.right : Vector3.right;
        camForward.y = 0f;
        camRight.y = 0f;
        camForward.Normalize();
        camRight.Normalize();

        Vector3 moveDir = camForward * moveInput.y + camRight * moveInput.x;
        float inputStrength = moveDir.magnitude;

        // Calculate initial horizontal (x, z) velocity
        Vector3 initialHorizontal = new Vector3(currentVelocity.x, 0f, currentVelocity.z);
        Vector3 finalHorizontal = initialHorizontal;

        // Calculate horizontal velocity after drag
        float speed = initialHorizontal.magnitude;
        if (speed > 0f)
        {
            float newSpeed = Mathf.Max(0f, speed - (speed * drag + constantBraking) * dt);
            finalHorizontal *= newSpeed / speed;
        }

        // Add velocity capped by the top speed
        if (inputStrength > 0f)
        {
            Vector3 dir = moveDir / inputStrength;
            float speedMargin = baseSpeed * inputStrength - Vector3.Dot(finalHorizontal, dir);
            if (speedMargin > 0f)
                finalHorizontal += dir * Mathf.Min(acceleration * dt, speedMargin);
        }

        rb.AddForce(finalHorizontal - initialHorizontal, ForceMode.VelocityChange);

        Vector3 turnTarget = Vector3.zero;
        if (Time.time < facingLockUntil)
            turnTarget = lockedFacing;
        else if (inputStrength > 0f)
            turnTarget = moveDir / inputStrength;

        if (turnTarget.sqrMagnitude > 0f)
        {
            Quaternion targetRotation = Quaternion.LookRotation(turnTarget);
            rb.MoveRotation(Quaternion.Slerp(rb.rotation, targetRotation, turnSpeed * dt));
        }
    }
}