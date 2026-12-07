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
    [HideInInspector] public float speedMultiplier = 1f;

    [Header("Collision & Ground Settings")]
    public LayerMask groundLayer;

    [Header("Wheel Visuals")]
    public Transform frontLeftWheel;
    public Transform frontRightWheel;
    public Transform rearLeftWheel;
    public Transform rearRightWheel;
    public float wheelRadius = 0.35f;
    public float maxSteerAngle = 25f;

    private float currentSpeed;
    public float CurrentSpeed => currentSpeed;
    private float turnInput;
    private float wheelSpinAngle = 0f;
    private Rigidbody rb;
    private BoxCollider boxCol;

    void Start()
    {
        rb = GetComponent<Rigidbody>();
        boxCol = GetComponent<BoxCollider>();

        rb.isKinematic = true;
        rb.interpolation = RigidbodyInterpolation.Interpolate;

        CarEngineAudio engineAudio = GetComponent<CarEngineAudio>();
        if (engineAudio == null)
            engineAudio = gameObject.AddComponent<CarEngineAudio>();
        engineAudio.Configure(false);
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

        int nextIndex = (currentWaypointIndex + 1) % path.nodes.Count;
        Vector3 directionToNext = path.nodes[nextIndex].position - transform.position;
        directionToNext.y = 0f;

        float currentAngle = Mathf.Abs(Vector3.SignedAngle(transform.forward, directionToTarget, Vector3.up));
        float upcomingAngle = Mathf.Abs(Vector3.SignedAngle(transform.forward, directionToNext, Vector3.up));
        float sharpTurnAngle = Mathf.Max(currentAngle, upcomingAngle * 0.85f);

        float signedAngle = Vector3.SignedAngle(transform.forward, directionToTarget, Vector3.up);
        turnInput = Mathf.Clamp(signedAngle / 25f, -1f, 1f);

        float effectiveMaxSpeed = maxSpeed * speedMultiplier;
        float targetSpeed = (sharpTurnAngle > 20f) ? effectiveMaxSpeed * cornerSlowdownFactor : effectiveMaxSpeed;
        float rate = (targetSpeed < currentSpeed) ? braking : acceleration;
        currentSpeed = Mathf.MoveTowards(currentSpeed, targetSpeed, rate * Time.fixedDeltaTime);

        Vector3 flatForward = Vector3.ProjectOnPlane(transform.forward, Vector3.up).normalized;
        Vector3 nextPosition = rb.position + flatForward * currentSpeed * Time.fixedDeltaTime;

        Quaternion nextRotation = rb.rotation;
        if (Mathf.Abs(currentSpeed) > 0.1f)
        {
            float turn = turnInput * turnSpeed * Time.fixedDeltaTime;
            nextRotation = rb.rotation * Quaternion.Euler(0f, turn, 0f);
        }

        // Follow bridge/terrain elevation and slope while ignoring this car's own colliders
        float axleOffset = boxCol != null ? boxCol.size.z * transform.lossyScale.z * 0.4f : 1.5f;
        Vector3 forwardFlat = Vector3.ProjectOnPlane(nextRotation * Vector3.forward, Vector3.up).normalized;

        Vector3 frontOrigin = nextPosition + forwardFlat * axleOffset + Vector3.up * 3.5f;
        Vector3 rearOrigin = nextPosition - forwardFlat * axleOffset + Vector3.up * 3.5f;

        bool hitFront = ProbeGround(frontOrigin, out RaycastHit frontHit);
        bool hitRear = ProbeGround(rearOrigin, out RaycastHit rearHit);

        if (hitFront && hitRear)
        {
            nextPosition.y = (frontHit.point.y + rearHit.point.y) * 0.5f;

            Vector3 slopeForward = (frontHit.point - rearHit.point).normalized;
            Vector3 avgNormal = (frontHit.normal + rearHit.normal).normalized;
            Quaternion slopeRotation = Quaternion.LookRotation(slopeForward, avgNormal);
            nextRotation = Quaternion.Slerp(nextRotation, slopeRotation, 20f * Time.fixedDeltaTime);
        }
        else if (hitFront || hitRear)
        {
            RaycastHit singleHit = hitFront ? frontHit : rearHit;
            nextPosition.y = singleHit.point.y;
        }

        rb.MovePosition(nextPosition);
        rb.MoveRotation(nextRotation);
    }

    private bool ProbeGround(Vector3 origin, out RaycastHit bestHit)
    {
        bestHit = default;
        RaycastHit[] hits = Physics.RaycastAll(origin, Vector3.down, 8f, groundLayer, QueryTriggerInteraction.Ignore);

        float closestDist = float.MaxValue;
        bool found = false;

        foreach (RaycastHit hit in hits)
        {
            // Ignore any collider attached to this AI car
            if (hit.collider.transform.IsChildOf(transform))
                continue;

            if (hit.distance < closestDist)
            {
                closestDist = hit.distance;
                bestHit = hit;
                found = true;
            }
        }

        return found;
    }
}