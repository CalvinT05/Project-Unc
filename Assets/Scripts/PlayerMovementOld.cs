using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// Rigidbody version of the slow, weighty third-person WASD movement.
/// Setup:
///  1. On the player object, REMOVE the CharacterController and the old ElderMovement script.
///  2. Add a Rigidbody and a CapsuleCollider (then add this script).
///  3. Assign the camera (or leave empty to auto-use Camera.main).
/// Rotation is frozen and friction is zeroed in code, so you don't need to set those up by hand.
/// </summary>
[RequireComponent(typeof(Rigidbody))]
[RequireComponent(typeof(CapsuleCollider))]
public class PlayerMovementTest : MonoBehaviour
{
    [Header("Movement (slow and weighty)")]
    [SerializeField] private float baseSpeed = 1.8f;
    [SerializeField] private float acceleration = 4f;
    [SerializeField] private float deceleration = 6f;
    [SerializeField] private float turnSpeed = 6f;

    [Header("References")]
    [SerializeField] private Transform cameraTransform;

    private Rigidbody rb;
    private Vector2 moveInput;   // read in Update, used in FixedUpdate
    private bool boosted;
    private float boostTimer;

    public bool IsBoosted => boosted;

    // Unity 6 renamed Rigidbody.velocity to linearVelocity
    private Vector3 CurrentVelocity
    {
        get
        {
            return rb.linearVelocity;
        }
    }

    private void Awake()
    {
        rb = GetComponent<Rigidbody>();

        // Keep the player upright and make movement smooth
        rb.constraints = RigidbodyConstraints.FreezeRotationX | RigidbodyConstraints.FreezeRotationZ;
        rb.interpolation = RigidbodyInterpolation.Interpolate; // smooths motion for the camera
        rb.collisionDetectionMode = CollisionDetectionMode.Continuous;
        rb.useGravity = true;

        // Zero friction stops the player sticking to walls
        CapsuleCollider capsule = GetComponent<CapsuleCollider>();
        PhysicsMaterial slippery = new PhysicsMaterial("PlayerNoFriction");
        slippery.frictionCombine = PhysicsMaterialCombine.Minimum;
        slippery.dynamicFriction = 0f;
        slippery.staticFriction = 0f;
        capsule.material = slippery;

        if (cameraTransform == null && Camera.main != null)
            cameraTransform = Camera.main.transform;
    }

    private void Update()
    {
        // Read input here so no key presses are missed between physics steps
        float h = 0f;
        float v = 0f;
        Keyboard kb = Keyboard.current;
        if (kb != null)
        {
            if (kb.dKey.isPressed) h += 1f;
            if (kb.aKey.isPressed) h -= 1f;
            if (kb.wKey.isPressed) v += 1f;
            if (kb.sKey.isPressed) v -= 1f;
        }
        moveInput = new Vector2(h, v);

        UpdateBoostTimer();
    }

    private void FixedUpdate()
    {
        // Camera-relative direction on the ground plane
        Vector3 camForward = cameraTransform != null ? cameraTransform.forward : Vector3.forward;
        Vector3 camRight = cameraTransform != null ? cameraTransform.right : Vector3.right;
        camForward.y = 0f;
        camRight.y = 0f;
        camForward.Normalize();
        camRight.Normalize();

        Vector2 input = moveInput.sqrMagnitude > 1f ? moveInput.normalized : moveInput;
        Vector3 moveDir = camForward * input.y + camRight * input.x;

        // Work out how much the horizontal velocity should change this physics step
        Vector3 currentVel = CurrentVelocity;
        Vector3 currentHorizontal = new Vector3(currentVel.x, 0f, currentVel.z);
        
        Vector3 targetHorizontal = moveDir * baseSpeed;
        float rate = moveDir.sqrMagnitude > 0.01f ? acceleration : deceleration;

        Vector3 newHorizontal = Vector3.MoveTowards(currentHorizontal, targetHorizontal, rate * Time.fixedDeltaTime);
        Vector3 change = newHorizontal - currentHorizontal;

        // VelocityChange ignores mass and leaves gravity and vertical motion alone
        rb.AddForce(change, ForceMode.VelocityChange);

        // Turn slowly toward the direction of travel
        if (moveDir.sqrMagnitude > 0.01f)
        {
            Quaternion targetRot = Quaternion.LookRotation(moveDir);
            rb.MoveRotation(Quaternion.Slerp(rb.rotation, targetRot, turnSpeed * Time.fixedDeltaTime));
        }
    }

    // --- Hooks for later ---------------------------------------------------

    /// <summary>Call from a pickup or item use. Starts a timed boost.</summary>
    public void ApplyBoost(float duration)
    {
        boosted = true;
        boostTimer = duration;
    }

    /// <summary>Shove the player, e.g. from an enemy hit. Works because physics owns the movement.</summary>
    public void ApplyKnockback(Vector3 direction, float force)
    {
        rb.AddForce(direction.normalized * force, ForceMode.VelocityChange);
    }

    private void UpdateBoostTimer()
    {
        if (!boosted) return;
        boostTimer -= Time.deltaTime;
        if (boostTimer <= 0f)
        {
            boosted = false;
            // Crash effects would go here.
        }
    }
}