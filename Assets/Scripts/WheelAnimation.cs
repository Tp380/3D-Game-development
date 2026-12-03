using UnityEngine;

public class WheelAnimation : MonoBehaviour
{
    [Header("Assign Wheel Colliders and Meshes")]
    public WheelCollider[] wheelColliders; // Drag your 4 wheel colliders here
    public Transform[] wheelMeshes;         // Drag your 4 visual wheel meshes here in the exact same order

    void Update()
    {
        UpdateWheelPositions();
    }

    void UpdateWheelPositions()
    {
        for (int i = 0; i < wheelColliders.Length; i++)
        {
            Vector3 position;
            Quaternion rotation;

            // Get the physics position and rotation from the WheelCollider
            wheelColliders[i].GetWorldPose(out position, out rotation);

            // Apply it to the visual wheel mesh
            wheelMeshes[i].position = position;
            wheelMeshes[i].rotation = rotation;
        }
    }
}