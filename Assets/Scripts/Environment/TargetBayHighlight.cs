using UnityEngine;

/// <summary>
/// Provides clean visual feedback on the target parking bay pad and beacons.
/// Pulses gently while awaiting the player, and brightens when a vehicle enters the bay trigger.
/// </summary>
public class TargetBayHighlight : MonoBehaviour
{
    [SerializeField] private Renderer padRenderer;
    [SerializeField] private Renderer[] beaconRenderers;
    [SerializeField, Min(0.1f)] private float pulseSpeed = 2.4f;
    [SerializeField, Range(0.05f, 0.6f)] private float idleMinAlpha = 0.22f;
    [SerializeField, Range(0.1f, 0.8f)] private float idleMaxAlpha = 0.42f;
    [SerializeField, Range(0.2f, 0.9f)] private float occupiedAlpha = 0.62f;

    private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
    private static readonly int EmissionColorId = Shader.PropertyToID("_EmissionColor");

    private MaterialPropertyBlock propBlock;
    private bool vehicleInside;

    public bool IsVehicleInside => vehicleInside;

    private void Awake()
    {
        propBlock = new MaterialPropertyBlock();
    }

    private void Update()
    {
        float wave = 0.5f + 0.5f * Mathf.Sin(Time.time * pulseSpeed);
        Color tint = vehicleInside ? ParkingPalette.TargetReadyCyan : ParkingPalette.TargetGreenGlow;
        float alpha = vehicleInside
            ? Mathf.Lerp(occupiedAlpha - 0.1f, occupiedAlpha, wave)
            : Mathf.Lerp(idleMinAlpha, idleMaxAlpha, wave);

        if (padRenderer != null)
        {
            padRenderer.GetPropertyBlock(propBlock);
            propBlock.SetColor(BaseColorId, ParkingPalette.WithAlpha(tint, alpha));
            propBlock.SetColor(EmissionColorId, tint * (vehicleInside ? 0.85f : 0.35f + 0.2f * wave));
            padRenderer.SetPropertyBlock(propBlock);
        }

        if (beaconRenderers != null)
        {
            Color beaconEmission = tint * (vehicleInside ? 1.8f : 0.7f + 0.4f * wave);
            for (int i = 0; i < beaconRenderers.Length; i++)
            {
                Renderer beacon = beaconRenderers[i];
                if (beacon == null) continue;
                beacon.GetPropertyBlock(propBlock);
                propBlock.SetColor(BaseColorId, tint);
                propBlock.SetColor(EmissionColorId, beaconEmission);
                beacon.SetPropertyBlock(propBlock);
            }
        }
    }

    private void OnTriggerEnter(Collider other)
    {
        if (IsPlayerVehicle(other))
            vehicleInside = true;
    }

    private void OnTriggerExit(Collider other)
    {
        if (IsPlayerVehicle(other))
            vehicleInside = false;
    }

    private static bool IsPlayerVehicle(Collider other)
    {
        if (other == null) return false;
        if (other.CompareTag("Player")) return true;
        return other.GetComponentInParent<PlayerCarController>() != null;
    }
}
