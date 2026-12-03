using UnityEngine;

public class WheelSteer : MonoBehaviour
{
    [Header("Front Wheel Pivots")]
    public Transform frontLeftPivot;
    public Transform frontRightPivot;

    [Header("Steering Settings")]
    public float maxSteerAngle = 30f;
    public float steerSpeed = 10f;
    public bool usePlayerInput = true;

    private float currentSteerAngle;
    private Vector3 lastForward;

    void Start()
    {
        lastForward = transform.forward;
    }

    void Update()
    {
        float targetAngle = 0f;

        if (usePlayerInput)
        {
            targetAngle = Input.GetAxis("Horizontal") * maxSteerAngle;
        }
        else if (Time.deltaTime > 0f)
        {
            // Automatically calculate steering angle from the AI car's turn rate
            float turnRate = Vector3.SignedAngle(lastForward, transform.forward, Vector3.up) / Time.deltaTime;
            targetAngle = Mathf.Clamp(turnRate * 0.4f, -maxSteerAngle, maxSteerAngle);
            lastForward = transform.forward;
        }

        currentSteerAngle = Mathf.Lerp(currentSteerAngle, targetAngle, steerSpeed * Time.deltaTime);

        if (frontLeftPivot != null)
            frontLeftPivot.localRotation = Quaternion.Euler(0f, currentSteerAngle, 0f);

        if (frontRightPivot != null)
            frontRightPivot.localRotation = Quaternion.Euler(0f, currentSteerAngle, 0f);
    }
}