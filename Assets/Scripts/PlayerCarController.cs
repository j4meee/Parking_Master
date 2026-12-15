using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// Simple front-wheel-drive controller for the Parking Master prototype.
/// W/S drive forward and reverse, A/D steer, and Space brakes.
/// </summary>
[RequireComponent(typeof(Rigidbody))]
public class PlayerCarController : MonoBehaviour
{
    [Header("Wheel colliders")]
    [SerializeField] private WheelCollider frontLeft;
    [SerializeField] private WheelCollider frontRight;
    [SerializeField] private WheelCollider rearLeft;
    [SerializeField] private WheelCollider rearRight;

    [Header("Optional wheel visuals")]
    [SerializeField] private Transform frontLeftVisual;
    [SerializeField] private Transform frontRightVisual;
    [SerializeField] private Transform rearLeftVisual;
    [SerializeField] private Transform rearRightVisual;

    [Header("Driving")]
    [SerializeField, Min(0f)] private float motorTorquePerFrontWheel = 400f;
    [SerializeField, Min(0f)] private float maxSteerAngle = 35f;
    [SerializeField, Min(0f)] private float steerResponse = 90f;
    [SerializeField, Min(0f)] private float maxSpeedKmh = 25f;
    [SerializeField, Min(0f)] private float brakeTorque = 2000f;
    [SerializeField] private Vector3 centerOfMassOffset = new Vector3(0f, -0.35f, 0f);

    private Rigidbody carBody;
    private float throttleInput;
    private float steeringInput;
    private bool brakeInput;
    private float currentSteerAngle;

    private void Awake()
    {
        carBody = GetComponent<Rigidbody>();
        carBody.centerOfMass = centerOfMassOffset;
    }

    private void Update()
    {
        // Read keyboard input here; apply WheelCollider physics in FixedUpdate.
        Keyboard keyboard = Keyboard.current;
        if (keyboard == null)
        {
            throttleInput = 0f;
            steeringInput = 0f;
            brakeInput = false;
            return;
        }

        throttleInput = 0f;
        if (keyboard.wKey.isPressed) throttleInput += 1f;
        if (keyboard.sKey.isPressed) throttleInput -= 1f;

        steeringInput = 0f;
        if (keyboard.aKey.isPressed) steeringInput -= 1f;
        if (keyboard.dKey.isPressed) steeringInput += 1f;

        brakeInput = keyboard.spaceKey.isPressed;
    }

    private void FixedUpdate()
    {
        float steerTarget = steeringInput * maxSteerAngle;
        currentSteerAngle = Mathf.MoveTowards(
            currentSteerAngle,
            steerTarget,
            steerResponse * Time.fixedDeltaTime);

        if (frontLeft != null) frontLeft.steerAngle = currentSteerAngle;
        if (frontRight != null) frontRight.steerAngle = currentSteerAngle;

        float forwardSpeedKmh = transform.InverseTransformDirection(carBody.linearVelocity).z * 3.6f;
        bool belowSpeedLimit = Mathf.Abs(forwardSpeedKmh) < maxSpeedKmh;
        float motorTorque = !brakeInput && belowSpeedLimit
            ? throttleInput * motorTorquePerFrontWheel
            : 0f;

        // Front-wheel drive: motor torque goes only to the two front wheels.
        if (frontLeft != null) frontLeft.motorTorque = motorTorque;
        if (frontRight != null) frontRight.motorTorque = motorTorque;
        if (rearLeft != null) rearLeft.motorTorque = 0f;
        if (rearRight != null) rearRight.motorTorque = 0f;

        float appliedBrake = brakeInput ? brakeTorque : 0f;
        ApplyBrake(frontLeft, appliedBrake);
        ApplyBrake(frontRight, appliedBrake);
        ApplyBrake(rearLeft, appliedBrake);
        ApplyBrake(rearRight, appliedBrake);
    }

    private void LateUpdate()
    {
        UpdateWheelVisual(frontLeft, frontLeftVisual);
        UpdateWheelVisual(frontRight, frontRightVisual);
        UpdateWheelVisual(rearLeft, rearLeftVisual);
        UpdateWheelVisual(rearRight, rearRightVisual);
    }

    private static void ApplyBrake(WheelCollider wheel, float torque)
    {
        if (wheel != null) wheel.brakeTorque = torque;
    }

    private static void UpdateWheelVisual(WheelCollider wheel, Transform visual)
    {
        if (wheel == null || visual == null) return;
        wheel.GetWorldPose(out Vector3 position, out Quaternion rotation);
        visual.SetPositionAndRotation(position, rotation);
    }
}
