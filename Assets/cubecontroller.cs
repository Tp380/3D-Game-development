using UnityEngine;

public class CubeController : MonoBehaviour
{
    // Adjust these speeds in the Unity Inspector to make the cube faster or slower
    public float moveSpeed = 5.0f;
    public float turnSpeed = 100.0f;

    void Update()
    {
        // Get input for moving forward and backward (W/S or Up/Down arrow keys)
        float moveInput = Input.GetAxis("Vertical") * moveSpeed * Time.deltaTime;
        
        // Get input for turning left and right (A/D or Left/Right arrow keys)
        float turnInput = Input.GetAxis("Horizontal") * turnSpeed * Time.deltaTime;

        // Move the cube forward and backward along its own z-axis
        transform.Translate(Vector3.forward * moveInput);

        // Rotate the cube left and right around its y-axis
        transform.Rotate(Vector3.up * turnInput);
    }
}