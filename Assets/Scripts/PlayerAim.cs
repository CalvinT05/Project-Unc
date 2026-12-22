using UnityEngine;
using UnityEngine.InputSystem;

/*

Get class for player aim
- Get aim on what the player is hovering over
- Get the horizontal aim at the direction of the mouse

*/

public class PlayerAim : MonoBehaviour
{
    [SerializeField] private Camera aimCamera;
    [Tooltip("Height above the player's position of the invisible plane the mouse ray is projected onto. About chest height.")]
    [SerializeField] private float aimHeight = 0.5f;
    [Tooltip("Ignore the mouse when it is closer than this to the player, where the direction flips wildly.")]
    [SerializeField] private float minAimDistance = 0.2f;

    private void Awake()
    {
        if (aimCamera == null)
            aimCamera = Camera.main;
    }

    // The point on the aim plane under the mouse. False if there is no camera or mouse.
    public bool TryGetAimPoint(out Vector3 point)
    {
        point = transform.position;

        Mouse mouse = Mouse.current;
        if (aimCamera == null || mouse == null)
            return false;

        Ray ray = aimCamera.ScreenPointToRay(mouse.position.ReadValue());
        Plane aimPlane = new Plane(Vector3.up, transform.position + Vector3.up * aimHeight);
        if (!aimPlane.Raycast(ray, out float hitDistance))
            return false;

        point = ray.GetPoint(hitDistance);
        return true;
    }

    // Horizontal direction from the player toward the mouse. False if it can't be worked out.
    public bool TryGetAimDirection(out Vector3 direction)
    {
        direction = transform.forward;

        if (!TryGetAimPoint(out Vector3 point))
            return false;

        Vector3 toMouse = point - transform.position;
        toMouse.y = 0f;
        if (toMouse.magnitude < minAimDistance)
            return false;

        direction = toMouse.normalized;
        return true;
    }

    // Get aim direction, or the way the player is currently facing if there is none.
    public Vector3 GetAimDirectionOrFacing()
    {
        if (TryGetAimDirection(out Vector3 direction))
            return direction;

        Vector3 facing = transform.forward;
        facing.y = 0f;
        return facing.normalized;
    }
}