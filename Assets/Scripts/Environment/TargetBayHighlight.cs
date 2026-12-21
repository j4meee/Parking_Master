using UnityEngine;

/// <summary>
/// Provides clean visual feedback on the target parking bay pad and beacons.
/// Pulses gently while awaiting the player, shifts to cyan when a vehicle enters the bay,
/// and smoothly intensifies into bright emerald as alignment/hold progress builds to a completed park.
/// </summary>
public class TargetBayHighlight : MonoBehaviour
{
    [SerializeField] private Renderer padRenderer;
    [SerializeField] private Renderer[] beaconRenderers;
    [SerializeField, Min(0.1f)] private float pulseSpeed = 2.4f;
    [SerializeField, Range(0.05f, 0.6f)] private float idleMinAlpha = 0.22f;
    [SerializeField, Range(0.1f, 0.8f)] private float idleMaxAlpha = 0.42f;
    [SerializeField, Range(0.2f, 0.9f)] private float occupiedAlpha = 0.62f;
    [SerializeField, Range(0.4f, 1f)] private float completedAlpha = 0.88f;

    private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
    private static readonly int EmissionColorId = Shader.PropertyToID("_EmissionColor");

    private MaterialPropertyBlock propBlock;
    private bool vehicleInside;
    private float parkingProgress;
    private bool completed;

    /// <summary>True while the player vehicle is inside the bay trigger volume.</summary>
    public bool IsVehicleInside => vehicleInside;

    /// <summary>Normalized hold/alignment progress (0..1) supplied by the HUD or gameplay layer.</summary>
    public float ParkingProgress => parkingProgress;

    /// <summary>True when the bay has reached full parking progress.</summary>
    public bool IsCompleted => completed;

    private void Awake()
    {
        propBlock = new MaterialPropertyBlock();
    }

    /// <summary>
    /// Smoothly drives the bay visuals from 0 (idle) to 1 (completed emerald).
    /// Safe to call every frame from UIManager.UpdateParkingProgress / ParkingZone.
    /// </summary>
    public void SetParkingProgress(float normalizedProgress)
    {
        parkingProgress = Mathf.Clamp01(normalizedProgress);
        completed = parkingProgress >= 0.995f;
    }

    /// <summary>Locks the bay into its bright completed emerald state (or releases it).</summary>
    public void SetCompleted(bool isCompleted)
    {
        completed = isCompleted;
        parkingProgress = isCompleted ? 1f : 0f;
    }

    /// <summary>Restores the bay to its idle pulsing state (used on level restart / ResetHUD).</summary>
    public void ResetHighlight()
    {
        completed = false;
        parkingProgress = 0f;
        vehicleInside = false;
    }

    private void Update()
    {
        // Unscaled time keeps the bay gently alive even while the Result/Pause overlay freezes gameplay.
        float wave = 0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * pulseSpeed);

        Color tint;
        float alpha;
        float padEmission;
        float beaconEmission;

        if (completed)
        {
            tint = ParkingPalette.TargetGreenGlow;
            alpha = Mathf.Lerp(completedAlpha - 0.04f, completedAlpha, wave);
            padEmission = Mathf.Lerp(1.45f, 1.85f, wave);
            beaconEmission = Mathf.Lerp(2.30f, 2.85f, wave);
        }
        else if (vehicleInside)
        {
            tint = Color.Lerp(ParkingPalette.TargetReadyCyan, ParkingPalette.TargetGreenGlow, parkingProgress);
            float occupiedBlend = Mathf.Lerp(occupiedAlpha - 0.08f, Mathf.Lerp(occupiedAlpha, completedAlpha, parkingProgress), wave);
            alpha = occupiedBlend;
            padEmission = Mathf.Lerp(0.80f, 1.35f, parkingProgress) + 0.18f * wave;
            beaconEmission = Mathf.Lerp(1.70f, 2.45f, parkingProgress) + 0.32f * wave;
        }
        else
        {
            tint = ParkingPalette.TargetGreenGlow;
            alpha = Mathf.Lerp(idleMinAlpha, idleMaxAlpha, wave);
            padEmission = 0.35f + 0.20f * wave;
            beaconEmission = 0.70f + 0.40f * wave;
        }

        if (padRenderer != null)
        {
            padRenderer.GetPropertyBlock(propBlock);
            propBlock.SetColor(BaseColorId, ParkingPalette.WithAlpha(tint, alpha));
            propBlock.SetColor(EmissionColorId, ToEmission(tint, padEmission));
            padRenderer.SetPropertyBlock(propBlock);
        }

        if (beaconRenderers != null)
        {
            Color beaconColor = ToEmission(tint, beaconEmission);
            for (int i = 0; i < beaconRenderers.Length; i++)
            {
                Renderer beacon = beaconRenderers[i];
                if (beacon == null) continue;
                beacon.GetPropertyBlock(propBlock);
                propBlock.SetColor(BaseColorId, tint);
                propBlock.SetColor(EmissionColorId, beaconColor);
                beacon.SetPropertyBlock(propBlock);
            }
        }
    }

    private static Color ToEmission(Color tint, float strength)
    {
        return new Color(tint.r * strength, tint.g * strength, tint.b * strength, 1f);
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
