using UnityEngine;

public class ParkingZone : MonoBehaviour
{
    private BoxCollider parkingBox;
    private BoxCollider carBox;

    private bool isFullyInside;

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
            Debug.Log("Car entered parking zone");
        }
    }

    private void FixedUpdate()
    {
        if (carBox == null) return;

        bool fullyInside = AreAllCornersInside();

        if (fullyInside != isFullyInside)
        {
            isFullyInside = fullyInside;

            Debug.Log(isFullyInside
                ? "All four corners inside!"
                : "Car is partially inside");
        }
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

    private void OnTriggerExit(Collider other)
    {
        if (other == carBox)
        {
            carBox = null;
            isFullyInside = false;

            Debug.Log("Car exited parking zone");
        }
    }
}