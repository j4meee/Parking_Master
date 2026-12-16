using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// Smooth third-person camera that follows the player car from behind.
/// </summary>
public class CameraFollow : MonoBehaviour
{
    [SerializeField] private Transform target;
    [SerializeField, Min(0.1f)] private float distance = 8f;
    [SerializeField, Range(5f, 80f)] private float elevationAngle = 22f;
    [SerializeField, Min(0f)] private float mouseSensitivity = 0.045f;
    [SerializeField] private Vector2 elevationLimits = new Vector2(5f, 80f);
    [SerializeField, Min(0f)] private float lookHeight = 0.9f;

    private float yaw;

    private void Start()
    {
        if (target == null)
        {
            PlayerCarController car = FindFirstObjectByType<PlayerCarController>();
            if (car != null)
                target = car.transform;
        }

        if (target != null)
            UpdateOrbitPose();
    }

    private void LateUpdate()
    {
        if (target == null)
            return;

        HandleMouseLook();
        UpdateOrbitPose();
    }

    private Vector3 GetDesiredPosition()
    {
        Quaternion carHeading = Quaternion.Euler(0f, target.eulerAngles.y, 0f);
        Quaternion yawOrbit = Quaternion.Euler(0f, yaw, 0f);
        float elevationRadians = elevationAngle * Mathf.Deg2Rad;
        Vector3 orbitDirection = new Vector3(
            0f,
            Mathf.Sin(elevationRadians),
            -Mathf.Cos(elevationRadians));
        Vector3 offset = carHeading * (yawOrbit * orbitDirection) * distance;
        return GetLookPoint() + offset;
    }

    private Vector3 GetLookPoint()
    {
        return target.position + Vector3.up * lookHeight;
    }

    private void HandleMouseLook()
    {
        Mouse mouse = Mouse.current;
        if (mouse == null)
            return;

        Vector2 mouseDelta = mouse.delta.ReadValue();
        yaw += mouseDelta.x * mouseSensitivity;
        elevationAngle = Mathf.Clamp(
            elevationAngle - mouseDelta.y * mouseSensitivity,
            elevationLimits.x,
            elevationLimits.y);
    }

    private void UpdateOrbitPose()
    {
        Vector3 position = GetDesiredPosition();
        transform.SetPositionAndRotation(
            position,
            Quaternion.LookRotation(GetLookPoint() - position, Vector3.up));
    }
}
