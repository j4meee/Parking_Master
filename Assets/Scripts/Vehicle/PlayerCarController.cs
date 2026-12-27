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
    [SerializeField, Min(0f)] private float maxSteerAngle = 37f;
    [SerializeField, Min(0f)] private float steerResponse = 105f;
    [SerializeField, Min(0f)] private float maxSpeedKmh = 25f;
    [SerializeField, Min(0f)] private float brakeTorque = 2000f;
    [SerializeField] private Vector3 centerOfMassOffset = new Vector3(0f, -0.35f, 0f);
    [SerializeField] private Vector3 frontWheelLocalPosition = new Vector3(0.85f, 0.34f, 1.2f);
    [SerializeField] private Vector3 rearWheelLocalPosition = new Vector3(0.85f, 0.34f, -0.83f);
    [SerializeField, Min(0.05f)] private float wheelRadius = 0.34f;

    private Rigidbody carBody;
    private float throttleInput;
    private float steeringInput;
    private bool brakeInput;
    private float currentSteerAngle;
    private bool cursorCaptured;
    private Transform[] frontLeftVisuals;
    private Transform[] frontRightVisuals;
    private Transform[] rearLeftVisuals;
    private Transform[] rearRightVisuals;

    private void Awake()
    {
        carBody = GetComponent<Rigidbody>();
        carBody.mass = 1500f;
        carBody.interpolation = RigidbodyInterpolation.Interpolate;
        carBody.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
        carBody.centerOfMass = centerOfMassOffset;

        // Use a simple chassis collider so the imported render meshes stay visual only.
        BoxCollider bodyCollider = GetComponent<BoxCollider>();
        if (bodyCollider == null)
            bodyCollider = gameObject.AddComponent<BoxCollider>();
        bodyCollider.center = new Vector3(0f, 0.72f, 0f);
        bodyCollider.size = new Vector3(1.65f, 0.72f, 3.8f);

        // Imported car packs sometimes include non-convex mesh colliders, which cannot
        // be used on a moving Rigidbody. The box collider above handles the chassis.
        foreach (MeshCollider meshCollider in GetComponentsInChildren<MeshCollider>(true))
            meshCollider.enabled = false;

        if (frontLeft == null && frontRight == null && rearLeft == null && rearRight == null)
            CreateDefaultWheelColliders();

        frontLeftVisuals = frontLeftVisual != null
            ? new[] { frontLeftVisual }
            : FindWheelVisuals(leftSide: true, frontAxle: true);
        frontRightVisuals = frontRightVisual != null
            ? new[] { frontRightVisual }
            : FindWheelVisuals(leftSide: false, frontAxle: true);
        rearLeftVisuals = rearLeftVisual != null
            ? new[] { rearLeftVisual }
            : FindWheelVisuals(leftSide: true, frontAxle: false);
        rearRightVisuals = rearRightVisual != null
            ? new[] { rearRightVisual }
            : FindWheelVisuals(leftSide: false, frontAxle: false);
    }

    private void CreateDefaultWheelColliders()
    {
        frontLeft = CreateWheel("Front Left WheelCollider", new Vector3(-frontWheelLocalPosition.x, frontWheelLocalPosition.y, frontWheelLocalPosition.z));
        frontRight = CreateWheel("Front Right WheelCollider", frontWheelLocalPosition);
        rearLeft = CreateWheel("Rear Left WheelCollider", new Vector3(-rearWheelLocalPosition.x, rearWheelLocalPosition.y, rearWheelLocalPosition.z));
        rearRight = CreateWheel("Rear Right WheelCollider", rearWheelLocalPosition);
    }

    private WheelCollider CreateWheel(string wheelName, Vector3 localPosition)
    {
        GameObject wheelObject = new GameObject(wheelName);
        wheelObject.transform.SetParent(transform, false);
        wheelObject.transform.localPosition = localPosition;

        WheelCollider wheel = wheelObject.AddComponent<WheelCollider>();
        wheel.radius = wheelRadius;
        wheel.suspensionDistance = 0.2f;
        wheel.mass = 25f;
        wheel.wheelDampingRate = 0.5f;

        JointSpring suspension = wheel.suspensionSpring;
        suspension.spring = 35000f;
        suspension.damper = 4500f;
        suspension.targetPosition = 0.5f;
        wheel.suspensionSpring = suspension;
        return wheel;
    }

    private void Update()
    {
        KeepCursorHidden();

        ReadDrivingInput();
    }

    private void OnEnable()
    {
        // Physics may run before Update after resuming from pause.
        ReadDrivingInput();
    }

    private void ReadDrivingInput()
    {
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

    private void KeepCursorHidden()
    {
        if (Cursor.lockState != CursorLockMode.Locked)
            Cursor.lockState = CursorLockMode.Locked;
        if (Cursor.visible)
            Cursor.visible = false;
        cursorCaptured = true;
    }

    private void OnApplicationFocus(bool hasFocus)
    {
        if (hasFocus && isActiveAndEnabled)
            KeepCursorHidden();
    }

    private void OnDisable()
    {
        if (!cursorCaptured)
            return;

        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
        cursorCaptured = false;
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
        UpdateWheelVisuals(frontLeft, frontLeftVisuals);
        UpdateWheelVisuals(frontRight, frontRightVisuals);
        UpdateWheelVisuals(rearLeft, rearLeftVisuals);
        UpdateWheelVisuals(rearRight, rearRightVisuals);
    }

    private Transform[] FindWheelVisuals(bool leftSide, bool frontAxle)
    {
        var matches = new System.Collections.Generic.List<Transform>();
        foreach (Transform child in GetComponentsInChildren<Transform>(true))
        {
            // In the imported car prefab, each wheel's tyre and rim meshes sit under
            // a brake-hub transform at the wheel center. Syncing that parent turns
            // the complete wheel assembly together.
            if (!child.name.StartsWith("brakes", System.StringComparison.OrdinalIgnoreCase))
                continue;

            Vector3 localPosition = transform.InverseTransformPoint(child.position);
            bool isFrontWheel = localPosition.z > 0.5f;
            if (isFrontWheel != frontAxle || Mathf.Abs(localPosition.x) <= 0.5f)
                continue;
            if ((localPosition.x < 0f) != leftSide)
                continue;

            matches.Add(child);
        }

        return matches.ToArray();
    }

    private static void UpdateWheelVisuals(WheelCollider wheel, Transform[] visuals)
    {
        if (wheel == null || visuals == null)
            return;

        wheel.GetWorldPose(out Vector3 position, out Quaternion rotation);
        foreach (Transform visual in visuals)
        {
            if (visual != null)
                visual.SetPositionAndRotation(position, rotation);
        }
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
