using UnityEngine;

public class ParkingZone : MonoBehaviour
{
    private enum ParkingDirection
    {
        Either,
        Forward,
        Reverse
    }

    public event System.Action OnParkingCompleted;
    
    private BoxCollider parkingBox;
    private BoxCollider carBox;

    private bool isFullyInside;

    [SerializeField] private float maxParkingAngle = 15f;
    [SerializeField] private ParkingDirection parkingDirection;
    private bool isAligned;

    [SerializeField] private float maxStopSpeed = 0.02f;
    private const float MaxStoppedAngularSpeed = 0.01f; // radians per second
    private Rigidbody carBody;
    private bool isStopped;

    [SerializeField] private float requiredParkingTime = 2f;
    private const double HoldBeforeConfirmation = 1.0;
    private double? validSince;
    private bool parkingCompleted = false;

    [SerializeField] private UIManager uiManager;

    private void Awake()
    {
        parkingBox = GetComponent<BoxCollider>();
    }

    private void OnTriggerEnter(Collider other)
    {
        PlayerCarController car =
            other.GetComponentInParent<PlayerCarController>();

        if (car != null && carBox == null)
        {
            carBox = car.GetComponent<BoxCollider>();
            carBody = car.GetComponent<Rigidbody>();

            Debug.Log("Car entered parking zone");
        }
    }

    private void FixedUpdate()
    {
        if (carBox == null || carBody == null) return;

        bool fullyInside = AreAllCornersInside();

        if (fullyInside != isFullyInside)
        {
            isFullyInside = fullyInside;

            Debug.Log(isFullyInside
                ? "All four corners inside!"
                : "Car is partially inside");

            if (isFullyInside)
            {
                isAligned = IsCarAligned();
                isStopped = IsCarStopped();

                Debug.Log(isAligned
                    ? "Car is aligned!"
                    : "Car is not aligned!");

                Debug.Log(isStopped
                    ? "Car has stopped!"
                    : "Car is moving!");
            }
        }

        if (!isFullyInside)
        {
            ResetParkingProgress();
            return;
        }

        bool aligned = IsCarAligned();

        if (aligned != isAligned)
        {
            isAligned = aligned;

            Debug.Log(isAligned
                ? "Car is aligned!"
                : "Car is not aligned!");
        }

        bool stopped = IsCarStopped();

        if (stopped != isStopped)
        {
            isStopped = stopped;

            Debug.Log(isStopped
                ? "Car has stopped!"
                : "Car is moving!");
        }
        CheckParkingCompletion();
    }

    private bool AreAllCornersInside()
    {
        Vector3 center = carBox.center;
        Vector3 half = carBox.size * 0.5f;

        for (int x = -1; x <= 1; x += 2)
        {
            for (int z = -1; z <= 1; z += 2)
            {
                Vector3 corner = center +
                    new Vector3(half.x * x, 0, half.z * z);

                Vector3 worldCorner =
                    carBox.transform.TransformPoint(corner);

                Vector3 localCorner =
                    parkingBox.transform.InverseTransformPoint(worldCorner)
                    - parkingBox.center;

                Vector3 limit = parkingBox.size * 0.5f;

                if (Mathf.Abs(localCorner.x) > limit.x ||
                    Mathf.Abs(localCorner.z) > limit.z)
                {
                    return false;
                }
            }
        }

        return true;
    }

    private bool IsCarAligned()
    {
        Vector3 carForward = carBox.transform.forward;
        Vector3 parkingForward = parkingBox.transform.forward;

        carForward.y = 0;
        parkingForward.y = 0;

        float angle = Vector3.Angle(carForward, parkingForward);

        angle = parkingDirection switch
        {
            ParkingDirection.Forward => angle,
            ParkingDirection.Reverse => 180f - angle,
            _ => Mathf.Min(angle, 180f - angle)
        };

        return angle <= maxParkingAngle;
    }

    private bool IsCarStopped()
    {
        float speed = carBody.linearVelocity.magnitude;

        return speed <= maxStopSpeed &&
               carBody.angularVelocity.magnitude <= MaxStoppedAngularSpeed;
    }

    private void OnTriggerExit(Collider other)
    {
        if (other == carBox)
        {
            carBox = null;
            carBody = null;

            isFullyInside = false;
            isAligned = false;
            isStopped = false;

            ResetParkingProgress();

            Debug.Log("Car exited parking zone");
        }
    }

    private void CheckParkingCompletion()
    {
        if (parkingCompleted) return;

        if (!isFullyInside || !isAligned || !isStopped)
        {
            ResetParkingProgress();
            return;
        }

        double now = Time.fixedTimeAsDouble;
        validSince ??= now;
        double confirmationTime = now - validSince.Value - HoldBeforeConfirmation;
        if (confirmationTime < 0.0)
        {
            if (uiManager != null)
                uiManager.UpdateParkingProgress(0f, "HOLD POSITION");
            return;
        }

        if (confirmationTime >= requiredParkingTime)
        {
            parkingCompleted = true;

            if (uiManager != null)
            {
                uiManager.UpdateParkingProgress(
                    1f, "PARKING SUCCESSFUL!"
                );
            }

            Debug.Log("PARKING SUCCESSFUL!");

            OnParkingCompleted?.Invoke();
        }
        else
        {
            float progress = (float)(confirmationTime / requiredParkingTime);

            if (uiManager != null)
            {
                uiManager.UpdateParkingProgress(
                    progress, "CONFIRMING PARKING"
                );
            }
        }
    }

    private void ResetParkingProgress()
    {
        if (parkingCompleted) return;

        validSince = null;

        if (uiManager != null)
        {
            uiManager.UpdateParkingProgress(
                0f, "ALIGN AND STOP"
            );
        }
    }
}
