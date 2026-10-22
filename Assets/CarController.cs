using UnityEngine;

public class CarController : MonoBehaviour
{
    [Header("Car Settings")]
    public float maxSpeed = 15f;
    public float acceleration = 10f;
    public float deceleration = 10f;
    public float turnSpeed = 80f;

    private float currentSpeed;
    private float moveInput;
    private float turnInput;
    private Rigidbody rb;

    void Start()
    {
        rb = GetComponent<Rigidbody>();
    }

    void Update()
    {
        // Get raw input (-1 to 1)
        moveInput = Input.GetAxis("Vertical");
        turnInput = Input.GetAxis("Horizontal");

        // Calculate target speed based on input
        float targetSpeed = moveInput * maxSpeed;

        // Smoothly accelerate or decelerate toward the target speed
        if (Mathf.Abs(moveInput) > 0.01f)
        {
            // Speeding up
            currentSpeed = Mathf.MoveTowards(currentSpeed, targetSpeed, acceleration * Time.deltaTime);
        }
        else
        {
            // Slowing down / coasting to a stop
            currentSpeed = Mathf.MoveTowards(currentSpeed, 0f, deceleration * Time.deltaTime);
        }
    }

    void FixedUpdate()
    {
        // Move the car forward and backward based on the smoothed current speed
        Vector3 moveDirection = transform.forward * currentSpeed * Time.fixedDeltaTime;
        rb.MovePosition(rb.position + moveDirection);

        // Only allow turning if the car is moving
        if (Mathf.Abs(currentSpeed) > 0.1f)
        {
            float turn = turnInput * turnSpeed * Time.fixedDeltaTime;
            Quaternion turnRotation = Quaternion.Euler(0f, turn, 0f);
            rb.MoveRotation(rb.rotation * turnRotation);
        }
    }
}