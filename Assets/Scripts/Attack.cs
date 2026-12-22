using UnityEngine;
using UnityEngine.InputSystem;

/*

Basic Attack
- Hitbox size + offset customization
- Rigid body knockback from origin or contact point
- Attacks face aim and rotate player
- Attack cooldown

*/

public class SimpleAttack : MonoBehaviour
{
    public enum PushDirection
    {
        AimDirection,
        AwayFromPlayer
    }

    [Header("Hitbox")]
    [SerializeField] private Vector3 boxSize = new Vector3(1.5f, 1f, 1.5f);
    [Tooltip("Where the hitbox sits, relative to the player (x = right, y = up, z = forward). " +
             "The player's pivot is at its feet.")]
    [SerializeField] private Vector3 hitboxOffset = new Vector3(0f, 0f, 1f);

    [Header("Knockback")]
    [SerializeField] private float knockbackForce = 6f;
    [SerializeField] private float upwardLift = 0.3f;
    [SerializeField] private LayerMask hitLayers = ~0;

    [Tooltip("Swing: push the way the player faces. Away From Player: push outward from the player toward the target.")]
    [SerializeField] private PushDirection pushDirection = PushDirection.AimDirection;

    [Tooltip("On: push at the spot that was hit (adds spin)." +
             "Off: push from the target's center (no spin).")]
    [SerializeField] private bool pushAtContactPoint = true;

    [Header("Timing")]
    [Tooltip("Seconds between pressing the button and the hit landing.")]
    [SerializeField] private float attackDelay = 0.25f;
    [Tooltip("Minimum seconds between the end of one attack and the start of the next.")]
    [SerializeField] private float cooldown = 0.5f;
    [Tooltip("How long the player keeps facing the attack direction after the hit")]
    [SerializeField] private float facingLockTime = 0.5f;

    private float nextAttackTime;
    private bool isAttacking;
    private PlayerMovement movement;
    private PlayerAim playerAim;

    private void Awake()
    {
        movement = GetComponent<PlayerMovement>();
        playerAim = GetComponent<PlayerAim>();
    }

    private Vector3 GetHitboxCenter(Quaternion facing) => transform.position + facing * hitboxOffset;

    private void Update()
    {
        Mouse mouse = Mouse.current;
        Keyboard kb = Keyboard.current;

        bool pressed = (mouse != null && mouse.leftButton.wasPressedThisFrame) ||
                       (kb != null && kb.spaceKey.wasPressedThisFrame);

        if (pressed && !isAttacking && Time.time >= nextAttackTime)
            StartCoroutine(AttackRoutine());
    }

    // If the player is disabled mid wind-up, the coroutine stops, so make sure we can attack again
    private void OnDisable()
    {
        isAttacking = false;
    }

    private System.Collections.IEnumerator AttackRoutine()
    {
        isAttacking = true;

        // Aim is decided at the moment of the click, even though the hit lands later
        Vector3 aim = playerAim != null ? playerAim.GetAimDirectionOrFacing() : transform.forward;
        aim.y = 0f;
        aim.Normalize();

        // The body turns toward the aim during the wind-up and stays there for a moment after the hit
        if (movement != null)
            movement.FaceDirection(aim, attackDelay + facingLockTime);

        if (attackDelay > 0f)
            yield return new WaitForSeconds(attackDelay);

        ApplyHit(aim);

        nextAttackTime = Time.time + cooldown;
        isAttacking = false;
    }

    private void ApplyHit(Vector3 aim)
    {
        Quaternion aimRotation = Quaternion.LookRotation(aim);
        Vector3 center = GetHitboxCenter(aimRotation);
        Collider[] hits = Physics.OverlapBox(center, boxSize * 0.5f, aimRotation, hitLayers, QueryTriggerInteraction.Ignore);

        // One body can have several colliders, so remember who is already hit
        var alreadyHit = new System.Collections.Generic.HashSet<Rigidbody>();

        foreach (Collider hit in hits)
        {
            Rigidbody body = hit.attachedRigidbody;
            if (body == null) continue;
            if (body.gameObject == gameObject) continue; // don't hit ourselves
            if (!alreadyHit.Add(body)) continue;

            Vector3 flatDirection;
            if (pushDirection == PushDirection.AimDirection)
            {
                flatDirection = aim;
            }
            else
            {
                flatDirection = body.position - transform.position;
                if (flatDirection.sqrMagnitude < 0f) flatDirection = aim; // push towards aim if target right on top of us
            }
            flatDirection.y = 0f;
            Vector3 direction = (flatDirection.normalized + Vector3.up * upwardLift).normalized;

            if (pushAtContactPoint)
            {
                Vector3 contactPoint = hit.ClosestPoint(center);
                body.AddForceAtPosition(direction * knockbackForce, contactPoint, ForceMode.Impulse);
            }
            else
            {
                body.AddForce(direction * knockbackForce, ForceMode.Impulse);
            }
        }
    }

    // Hitbox debugging
    private void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.red;
        Gizmos.matrix = Matrix4x4.TRS(GetHitboxCenter(transform.rotation), transform.rotation, Vector3.one);
        Gizmos.DrawWireCube(Vector3.zero, boxSize);
    }
}
