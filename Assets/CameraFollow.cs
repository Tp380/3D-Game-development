using UnityEngine;

public class CameraFollow : MonoBehaviour
{
    [Header("Target Settings")]
    public Transform target; // Drag your car here

    [Header("Camera Positioning")]
    public Vector3 offset = new Vector3(0f, 3f, -6f); // Position relative to the car
    public float smoothSpeed = 10f; // How smoothly the camera catches up

    void FixedUpdate()
    {
        if (target == null) return;

        // Calculate the desired position behind the car (based on the car's rotation)
        Vector3 desiredPosition = target.position + target.TransformDirection(offset);

        // Smoothly interpolate between current camera position and desired position
        Vector3 smoothedPosition = Vector3.Lerp(transform.position, desiredPosition, smoothSpeed * Time.deltaTime);
        transform.position = smoothedPosition;

        // Make the camera look slightly above the car's center
        transform.LookAt(target.position + Vector3.up * 1.5f);
    }
}