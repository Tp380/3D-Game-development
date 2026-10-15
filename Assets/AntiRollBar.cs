using UnityEngine;

public class AntiRollBar : MonoBehaviour
{
    public WheelCollider WheelFrontLeft;
    public WheelCollider WheelFrontRight;
    public WheelCollider WheelRearLeft;
    public WheelCollider WheelRearRight;

    public float AntiRollForce = 5000f;

    private Rigidbody rb;

    void Start()
    {
        rb = GetComponent<Rigidbody>();
    }

    void FixedUpdate()
    {
        ApplyAntiRoll(WheelFrontLeft, WheelFrontRight);
        ApplyAntiRoll(WheelRearLeft, WheelRearRight);
    }

    void ApplyAntiRoll(WheelCollider w1, WheelCollider w2)
{
    WheelHit hit;
    float travel1 = 1.0f;
    float travel2 = 1.0f;

    bool grounded1 = w1.GetGroundHit(out hit);
    if (grounded1)
        travel1 = (-w1.transform.InverseTransformPoint(hit.point).y - w1.radius) / w1.suspensionDistance;

    bool grounded2 = w2.GetGroundHit(out hit);
    if (grounded2)
        travel2 = (-w2.transform.InverseTransformPoint(hit.point).y - w2.radius) / w2.suspensionDistance;

    float antiRollForce = (travel1 - travel2) * AntiRollForce;

    // Apply forces downward on the compressed side and upward on the uncompressed side
    if (grounded1)
        rb.AddForceAtPosition(w1.transform.up * antiRollForce, w1.transform.position);
    if (grounded2)
        rb.AddForceAtPosition(w2.transform.up * -antiRollForce, w2.transform.position);
}
}