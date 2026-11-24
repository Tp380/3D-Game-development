using UnityEngine;

public class CarController : MonoBehaviour
{
    [Header("Car Settings")]
    public float maxSpeed = 40f;
    public float acceleration = 10f;
    public float deceleration = 10f;
    public float turnSpeed = 100f;

    [Header("Collision Settings")]
    public LayerMask wallLayer;

    private float currentSpeed;
    private float moveInput;
    private float turnInput;
    private Rigidbody rb;
    private BoxCollider boxCol;

    void Start()
    {
        rb = GetComponent<Rigidbody>();
        boxCol = GetComponent<BoxCollider>();
        rb.isKinematic = true;
        rb.interpolation = RigidbodyInterpolation.Interpolate;
    }

    void Update()
    {
        moveInput = Input.GetAxis("Vertical");
        turnInput = Input.GetAxis("Horizontal");

        float targetSpeed = moveInput * maxSpeed;

        if (Mathf.Abs(moveInput) > 0.01f)
            currentSpeed = Mathf.MoveTowards(currentSpeed, targetSpeed, acceleration * Time.deltaTime);
        else
            currentSpeed = Mathf.MoveTowards(currentSpeed, 0f, deceleration * Time.deltaTime);
    }

    void FixedUpdate()
    {
        float moveDistance = currentSpeed * Time.fixedDeltaTime;
        Vector3 moveVector = transform.forward * moveDistance;
        Vector3 nextPosition = rb.position;
        float buffer = 0.25f;

        // 1. Move forward/backward with wall sliding
        if (Mathf.Abs(moveDistance) > 0.001f)
        {
            Vector3 direction = moveVector.normalized;

            if (rb.SweepTest(direction, out RaycastHit hit, Mathf.Abs(moveDistance) + buffer, QueryTriggerInteraction.Ignore) &&
                ((1 << hit.collider.gameObject.layer) & wallLayer) != 0)
            {
                Vector3 normal = new Vector3(hit.normal.x, 0f, hit.normal.z).normalized;
                Vector3 slideMove = Vector3.ProjectOnPlane(moveVector, normal);

                float headOnFactor = Mathf.Abs(Vector3.Dot(direction, normal));
                currentSpeed *= (1f - headOnFactor * 0.08f);

                if (slideMove.magnitude > 0.001f &&
                    !rb.SweepTest(slideMove.normalized, out _, slideMove.magnitude + buffer, QueryTriggerInteraction.Ignore))
                {
                    nextPosition += slideMove;
                }
            }
            else
            {
                nextPosition += moveVector;
            }
        }

        // 2. Rotate safely without clipping into walls
        Quaternion nextRotation = rb.rotation;
        if (Mathf.Abs(currentSpeed) > 0.1f)
        {
            float turn = turnInput * turnSpeed * Time.fixedDeltaTime;
            Quaternion candidateRotation = rb.rotation * Quaternion.Euler(0f, turn, 0f);

            if (boxCol != null)
            {
                Vector3 worldCenter = nextPosition + candidateRotation * Vector3.Scale(boxCol.center, transform.lossyScale);
                Vector3 halfExtents = Vector3.Scale(boxCol.size * 0.5f, transform.lossyScale);

                if (!Physics.CheckBox(worldCenter, halfExtents, candidateRotation, wallLayer, QueryTriggerInteraction.Ignore))
                {
                    nextRotation = candidateRotation;
                }
            }
            else
            {
                nextRotation = candidateRotation;
            }
        }

        // 3. Smooth 360-degree collision separation against AI cars (front, sides, and rear)
        if (boxCol != null)
        {
            Vector3 worldCenter = nextPosition + nextRotation * Vector3.Scale(boxCol.center, transform.lossyScale);
            Vector3 halfExtents = Vector3.Scale(boxCol.size * 0.5f, transform.lossyScale);

            Collider[] overlaps = Physics.OverlapBox(worldCenter, halfExtents, nextRotation, ~0, QueryTriggerInteraction.Ignore);
            foreach (Collider other in overlaps)
            {
                if (other == boxCol || other.GetComponentInParent<AICarController>() == null)
                    continue;

                if (Physics.ComputePenetration(
                    boxCol, nextPosition, nextRotation,
                    other, other.transform.position, other.transform.rotation,
                    out Vector3 pushDir, out float pushDist))
                {
                    pushDir.y = 0f;
                    if (pushDir.sqrMagnitude > 0.0001f)
                    {
                        nextPosition += pushDir.normalized * pushDist;
                        currentSpeed *= 0.98f; // Tiny 2% rub penalty, no bounce-back stutter
                    }
                }
            }
        }

        rb.MovePosition(nextPosition);
        rb.MoveRotation(nextRotation);
    }
}