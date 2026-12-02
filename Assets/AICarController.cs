using UnityEngine;

public class AICarController : MonoBehaviour
{
    [Header("Navigation")]
    public WaypointPath path;
    public float waypointReachDistance = 8f;
    private int currentWaypointIndex = 0;

    [Header("Car Settings")]
    public float maxSpeed = 38f;
    public float acceleration = 20f;
    public float braking = 35f;
    public float turnSpeed = 140f;
    [Range(0.3f, 1f)] public float cornerSlowdownFactor = 0.45f;

    [Header("Wheel Visuals")]
    public Transform frontLeftWheel;
    public Transform frontRightWheel;
    public Transform rearLeftWheel;
    public Transform rearRightWheel;
    public float wheelRadius = 0.35f;
    public float maxSteerAngle = 25f;

    private float currentSpeed;
    private float turnInput;
    private float wheelSpinAngle = 0f;
    private Rigidbody rb;

    void Start()
    {
        rb = GetComponent<Rigidbody>();
        rb.isKinematic = true;
        rb.interpolation = RigidbodyInterpolation.Interpolate;
    }

    void Update()
    {
        RotateWheels();
    }

    private void RotateWheels()
    {
        float circumference = 2f * Mathf.PI * Mathf.Max(wheelRadius, 0.05f);
        float spinDegrees = (currentSpeed * Time.deltaTime / circumference) * 360f;
        wheelSpinAngle = (wheelSpinAngle + spinDegrees) % 360f;

        float steerAngle = turnInput * maxSteerAngle;

        if (frontLeftWheel != null)
            frontLeftWheel.localRotation = Quaternion.Euler(wheelSpinAngle, steerAngle, 0f);
        if (frontRightWheel != null)
            frontRightWheel.localRotation = Quaternion.Euler(wheelSpinAngle, steerAngle, 0f);
        if (rearLeftWheel != null)
            rearLeftWheel.localRotation = Quaternion.Euler(wheelSpinAngle, 0f, 0f);
        if (rearRightWheel != null)
            rearRightWheel.localRotation = Quaternion.Euler(wheelSpinAngle, 0f, 0f);
    }

    void FixedUpdate()
    {
        if (path == null || path.nodes.Count == 0) return;

        Transform target = path.nodes[currentWaypointIndex];
        Vector3 directionToTarget = target.position - transform.position;
        directionToTarget.y = 0f;

        if (directionToTarget.magnitude < waypointReachDistance)
        {
            currentWaypointIndex = (currentWaypointIndex + 1) % path.nodes.Count;
            target = path.nodes[currentWaypointIndex];
            directionToTarget = target.position - transform.position;
            directionToTarget.y = 0f;
        }

        // Look ahead to the next waypoint to brake early before corners
        int nextIndex = (currentWaypointIndex + 1) % path.nodes.Count;
        Vector3 directionToNext = path.nodes[nextIndex].position - transform.position;
        directionToNext.y = 0f;

        float currentAngle = Mathf.Abs(Vector3.SignedAngle(transform.forward, directionToTarget, Vector3.up));
        float upcomingAngle = Mathf.Abs(Vector3.SignedAngle(transform.forward, directionToNext, Vector3.up));
        float sharpTurnAngle = Mathf.Max(currentAngle, upcomingAngle * 0.85f);

        float signedAngle = Vector3.SignedAngle(transform.forward, directionToTarget, Vector3.up);
        turnInput = Mathf.Clamp(signedAngle / 25f, -1f, 1f);

        float targetSpeed = (sharpTurnAngle > 20f) ? maxSpeed * cornerSlowdownFactor : maxSpeed;
        float rate = (targetSpeed < currentSpeed) ? braking : acceleration;
        currentSpeed = Mathf.MoveTowards(currentSpeed, targetSpeed, rate * Time.fixedDeltaTime);

        // Move and turn directly toward the waypoints
        rb.MovePosition(rb.position + transform.forward * currentSpeed * Time.fixedDeltaTime);

        if (Mathf.Abs(currentSpeed) > 0.1f)
        {
            float turn = turnInput * turnSpeed * Time.fixedDeltaTime;
            rb.MoveRotation(rb.rotation * Quaternion.Euler(0f, turn, 0f));
        }
    }
}