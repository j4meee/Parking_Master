using UnityEngine;

public class ParkingZone : MonoBehaviour
{
    private bool isCarInside = false;

    private void OnTriggerEnter(Collider other)
    {
        if (other.GetComponentInParent<PlayerCarController>() != null)
        {
            isCarInside = true;
            Debug.Log("Car entered parking zone");
        }
    }

    private void OnTriggerExit(Collider other)
    {
        if (other.GetComponentInParent<PlayerCarController>() != null)
        {
            isCarInside = false;
            Debug.Log("Car exited parking zone");
        }
    }
}