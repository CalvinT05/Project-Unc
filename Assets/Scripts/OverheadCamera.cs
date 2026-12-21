using UnityEngine;
using UnityEngine.InputSystem;

/*

Mouse Panning Overhead Camera
- Variable offset, angle, and zoom
- Tracks player
- Offset using mouse position
- Movement smoothing

*/

public class OverheadCamera : MonoBehaviour
{
    [Header("Target")]
    [SerializeField] private Transform target;
    [SerializeField] private Vector3 targetOffset = new Vector3(0f, 1f, 0f);

    [Header("Angle and Distance")]
    [SerializeField] private float distance = 12f;
    [Range(20f, 85f)]
    [SerializeField] private float pitch = 55f;
    [Range(-180f, 180f)]
    [SerializeField] private float yaw = 0f;

    [Header("Smoothing")]
    [SerializeField] private float followSmoothTime = 0.25f;

    [Header("Mouse Lean")]
    [SerializeField] private bool mouseLean = true;
    [SerializeField] private float mouseLeanDistance = 3f;
    [Range(0f, 0.5f)]
    [SerializeField] private float mouseDeadZone = 0.15f;

    [Header("Zoom (optional)")]
    [SerializeField] private bool allowZoomChanges = true;
    [SerializeField] private float zoomSmoothTime = 0.4f;

    private Vector3 smoothedFocus;
    private Vector3 focusVelocity;
    private Vector3 lookAheadOffset;
    private float currentDistance;
    private float distanceVelocity;
    private float defaultDistance;

    private void Start()
    {
        if (target == null)
        {
            GameObject player = GameObject.FindGameObjectWithTag("Player");
            if (player != null) target = player.transform;
        }

        defaultDistance = distance;
        currentDistance = distance;

        if (target != null)
        {
            smoothedFocus = target.position + targetOffset;
            transform.position = ComputePosition(smoothedFocus);
            transform.rotation = Quaternion.Euler(pitch, yaw, 0f);
        }
    }

    private void LateUpdate()
    {
        if (target == null) return;

        // Smooth distance changes
        if (allowZoomChanges)
            currentDistance = Mathf.SmoothDamp(currentDistance, distance, ref distanceVelocity, zoomSmoothTime);
        else
            currentDistance = distance;

        // Only the focus point lags behind the player. Distance, pitch and yaw are applied
        // afterward, so they take effect immediately (or over zoomSmoothTime for distance).
        Vector3 focusPoint = target.position + targetOffset + lookAheadOffset + GetMouseLean();
        smoothedFocus = Vector3.SmoothDamp(smoothedFocus, focusPoint, ref focusVelocity, followSmoothTime);

        transform.position = ComputePosition(smoothedFocus);
        transform.rotation = Quaternion.Euler(pitch, yaw, 0f);
    }

    private Vector3 GetMouseLean()
    {
        if (!mouseLean || Mouse.current == null || !Application.isFocused) return Vector3.zero;

        // Cursor position relative to screen center, scaled so the same pixel distance
        // gives the same lean horizontally and vertically (1 = half the screen height)
        Vector2 offset = Mouse.current.position.ReadValue() - new Vector2(Screen.width, Screen.height) * 0.5f;
        Vector2 n = offset / (Screen.height * 0.5f);

        float magnitude = n.magnitude;
        if (magnitude <= mouseDeadZone) return Vector3.zero;

        // Remap so the lean starts at 0 at the edge of the dead zone and reaches full at magnitude 1
        float strength = Mathf.Clamp01((magnitude - mouseDeadZone) / (1f - mouseDeadZone));
        Vector2 dir = n / magnitude;

        // Screen up/right on the ground plane, following the camera's yaw
        Quaternion flat = Quaternion.Euler(0f, yaw, 0f);
        return flat * new Vector3(dir.x, 0f, dir.y) * (strength * mouseLeanDistance);
    }

    private Vector3 ComputePosition(Vector3 focusPoint)
    {
        Quaternion rotation = Quaternion.Euler(pitch, yaw, 0f);
        return focusPoint - rotation * Vector3.forward * currentDistance;
    }

    // Setters
    public void SetDistance(float newDistance) { distance = newDistance; }
    public void ResetDistance()  {distance = defaultDistance ;}

    // Swap the follow target (smoothed movement)
    public void SetTarget(Transform newTarget)
    {
        // If there was no target before, start the focus at the new one instead of gliding from the origin
        if (target == null)
            smoothedFocus = newTarget.position + targetOffset;

        target = newTarget;
    }
}