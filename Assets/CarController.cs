using UnityEngine;
using UnityEngine.InputSystem;

public class CarController : MonoBehaviour
{
 public float accelerationSpeed = 10f;
    public float maxSpeed = 20f;
    public float turnSpeed = 100f;

    private Rigidbody rb;
    private float moveInput;
    private float turnInput;

    void Start()
    {
        rb = GetComponent<Rigidbody>();
        rb.freezeRotation = true; 
    }

    void Update()
    {
        // Check for W/S or Up/Down arrow keys
        moveInput = 0f;
        if (Keyboard.current.wKey.isPressed || Keyboard.current.upArrowKey.isPressed) moveInput += 1f;
        if (Keyboard.current.sKey.isPressed || Keyboard.current.downArrowKey.isPressed) moveInput -= 1f;
        Debug.Log("Move input: " + moveInput);

        // Check for A/D or Left/Right arrow keys for steering
        turnInput = 0f;
        if (Keyboard.current.dKey.isPressed || Keyboard.current.rightArrowKey.isPressed) turnInput += 1f;
        if (Keyboard.current.aKey.isPressed || Keyboard.current.leftArrowKey.isPressed) turnInput -= 1f;
    }

    void FixedUpdate()
    {
        // Apply force scaled by mass
        Vector3 moveForce = transform.forward * moveInput * accelerationSpeed * rb.mass;
        rb.AddForce(moveForce, ForceMode.Force);

        // Cap the maximum speed
        if (rb.linearVelocity.magnitude > maxSpeed)
        {
            rb.linearVelocity = rb.linearVelocity.normalized * maxSpeed;
        }

        // Rotate the car based on steering input
        float turnAmount = turnInput * turnSpeed * Time.fixedDeltaTime;
        transform.Rotate(0, turnAmount, 0);
    } 
}
