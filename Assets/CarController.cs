using UnityEngine;
using UnityEngine.InputSystem;

public class CarController : MonoBehaviour
{
    [Header("Wheel Colliders")]
    public WheelCollider frontLeftWheel;
    public WheelCollider frontRightWheel;
    public WheelCollider rearLeftWheel;
    public WheelCollider rearRightWheel;

    [Header("Wheel Meshes")]
    public Transform frontLeftMesh;
    public Transform frontRightMesh;
    public Transform rearLeftMesh;
    public Transform rearRightMesh;

    [Header("Car Settings")]
    public float maxMotorTorque = 6000f;
    public float brakeForce = 4000f;
    public float lowSpeedSteerAngle = 30f;      // Tight angle for low-speed maneuvering
    public float highSpeedSteerAngle = 8f;      // Restricted angle for high-speed stability
    public float topSpeedKMH = 160f;
    public float downforce = 50f;               // Aerodynamic downforce to keep rear planted

    private Rigidbody rb;
    private float moveInput;
    private float turnInput;
    public float currentSpeedKMH;

    void Start()
    {
        rb = GetComponent<Rigidbody>();
        
        // Lower center of mass below wheel axles to prevent chassis roll/lift
        rb.centerOfMass = new Vector3(0f, -0.4f, 0.1f);
    }

    void Update()
    {
        // Smooth exponential input interpolation
        float targetMove = 0f;
        if (Keyboard.current.wKey.isPressed || Keyboard.current.upArrowKey.isPressed) targetMove += 1f;
        if (Keyboard.current.sKey.isPressed || Keyboard.current.downArrowKey.isPressed) targetMove -= 1f;

        float targetTurn = 0f;
        if (Keyboard.current.dKey.isPressed || Keyboard.current.rightArrowKey.isPressed) targetTurn += 1f;
        if (Keyboard.current.aKey.isPressed || Keyboard.current.leftArrowKey.isPressed) targetTurn -= 1f;

        moveInput = Mathf.Lerp(moveInput, targetMove, Time.deltaTime * 5f);
        turnInput = Mathf.Lerp(turnInput, targetTurn, Time.deltaTime * 5f);

        currentSpeedKMH = rb.linearVelocity.magnitude * 3.6f;

        // Sync 3D wheel visual positions
        UpdateWheelVisuals(frontLeftWheel, frontLeftMesh);
        UpdateWheelVisuals(frontRightWheel, frontRightMesh);
        UpdateWheelVisuals(rearLeftWheel, rearLeftMesh);
        UpdateWheelVisuals(rearRightWheel, rearRightMesh);
    }

    void FixedUpdate()
    {
        // 1. Dynamic Speed Steering
        // Smoothly interpolates steering angle from 30 deg (low speed) down to 8 deg (top speed)
        float speedRatio = Mathf.Clamp01(currentSpeedKMH / topSpeedKMH);
        float currentSteerAngle = turnInput * Mathf.Lerp(lowSpeedSteerAngle, highSpeedSteerAngle, speedRatio);

        frontLeftWheel.steerAngle = currentSteerAngle;
        frontRightWheel.steerAngle = currentSteerAngle;

        // 2. Drive Torque
        float speedFactor = Mathf.Clamp01(1f - speedRatio);
        float calculatedTorque = moveInput * maxMotorTorque * speedFactor;

        if (currentSpeedKMH < topSpeedKMH)
        {
            frontLeftWheel.motorTorque = calculatedTorque;
            frontRightWheel.motorTorque = calculatedTorque;
            rearLeftWheel.motorTorque = calculatedTorque;
            rearRightWheel.motorTorque = calculatedTorque;
        }
        else
        {
            frontLeftWheel.motorTorque = 0f;
            frontRightWheel.motorTorque = 0f;
            rearLeftWheel.motorTorque = 0f;
            rearRightWheel.motorTorque = 0f;
        }

        // 3. Downforce Application
        // Applies downward force proportional to velocity squared to prevent rear lift
        rb.AddForce(-transform.up * downforce * rb.linearVelocity.magnitude);

        // 4. Angular Velocity Clamp (Prevents uncontrollable spins)
        Vector3 localAngularVelocity = transform.InverseTransformDirection(rb.angularVelocity);
        localAngularVelocity.y = Mathf.Clamp(localAngularVelocity.y, -1.2f, 1.2f);
        rb.angularVelocity = transform.TransformDirection(localAngularVelocity);

        // 5. Braking
        if (Keyboard.current.spaceKey.isPressed)
        {
            ApplyBraking(brakeForce);
        }
        else
        {
            ApplyBraking(0f);
        }
    }

    void ApplyBraking(float force)
    {
        frontLeftWheel.brakeTorque = force;
        frontRightWheel.brakeTorque = force;
        rearLeftWheel.brakeTorque = force;
        rearRightWheel.brakeTorque = force;
    }

    void UpdateWheelVisuals(WheelCollider collider, Transform mesh)
    {
        if (collider == null || mesh == null) return;

        Vector3 position;
        Quaternion rotation;
        collider.GetWorldPose(out position, out rotation);

        mesh.position = position;
        mesh.rotation = rotation;
    }
}