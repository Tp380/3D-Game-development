using UnityEngine;

public class WaterZone : MonoBehaviour
{
    [Range(0.2f, 1f)]
    public float waterSpeedMultiplier = 0.6f;

    private void OnTriggerEnter(Collider other)
    {
        CarController player = other.GetComponentInParent<CarController>();
        if (player != null)
            player.speedMultiplier = waterSpeedMultiplier;
    }

    private void OnTriggerExit(Collider other)
    {
        CarController player = other.GetComponentInParent<CarController>();
        if (player != null)
            player.speedMultiplier = 1f;
    }
}