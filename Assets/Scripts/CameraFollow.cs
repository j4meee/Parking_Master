using UnityEngine;

/// <summary>
/// Smooth third-person camera that follows the player car from behind.
/// </summary>
public class CameraFollow : MonoBehaviour
{
    [SerializeField] private Transform target;
    [SerializeField, Min(0.1f)] private float distance = 7f;
    [SerializeField, Min(0f)] private float height = 3.5f;
    [SerializeField, Min(0f)] private float lookHeight = 0.9f;
    [SerializeField, Min(0.1f)] private float positionSmoothTime = 0.2f;
    [SerializeField, Min(0.1f)] private float rotationSharpness = 8f;

    private Vector3 positionVelocity;

    private void Start()
    {
        if (target == null)
        {
            PlayerCarController car = FindFirstObjectByType<PlayerCarController>();
            if (car != null)
                target = car.transform;
        }

        if (target != null)
        {
            transform.position = GetDesiredPosition();
            transform.LookAt(GetLookPoint());
        }
    }

    private void LateUpdate()
    {
        if (target == null)
            return;

        transform.position = Vector3.SmoothDamp(
            transform.position,
            GetDesiredPosition(),
            ref positionVelocity,
            positionSmoothTime);

        Quaternion desiredRotation = Quaternion.LookRotation(GetLookPoint() - transform.position);
        float blend = 1f - Mathf.Exp(-rotationSharpness * Time.deltaTime);
        transform.rotation = Quaternion.Slerp(transform.rotation, desiredRotation, blend);
    }

    private Vector3 GetDesiredPosition()
    {
        return target.TransformPoint(new Vector3(0f, height, -distance));
    }

    private Vector3 GetLookPoint()
    {
        return target.position + Vector3.up * lookHeight;
    }
}
