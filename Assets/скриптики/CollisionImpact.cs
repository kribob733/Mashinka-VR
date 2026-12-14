using UnityEngine;
[RequireComponent(typeof(Vodila))]
public class CollisionImpact : MonoBehaviour {
    private const float AttackTime = 0.04f;
    private const float PeakTime = 0.14f;
    private const float EndTime = 0.36f;
    private const float MaxImpactPitch = 2f;
    [SerializeField] private Collider[] roadSurfaces;
    private float peakPitch;
    private float impactTime = EndTime;
    [SerializeField] private Vodila car;
    internal void ResetImpact() => impactTime = EndTime;
    internal float AdvanceImpact(float step) {
        impactTime = Mathf.Min(impactTime + step, EndTime);
        float attack = Mathf.Clamp01(impactTime / AttackTime);
        float release = Mathf.InverseLerp(PeakTime, EndTime, impactTime);
        return peakPitch * attack * (1f - Mathf.SmoothStep(0f, 1f, release));
    }
    private void OnCollisionEnter(Collision collision) {
        bool road = System.Array.IndexOf(roadSurfaces, collision.collider) >= 0;
        float impactSpeed = 0f;
        for (int i = 0; i < collision.contactCount; i++) {
            Vector3 normal = collision.GetContact(i).normal;
            if (road && normal.y >= 0.5f) continue;
            impactSpeed = Mathf.Max(impactSpeed, Vector3.Dot(collision.relativeVelocity, normal));
        }
        if (impactSpeed < 0.6f || impactTime < PeakTime)
            return;
        Debug.Log("столкновение!", this);
        peakPitch = Mathf.Lerp(0.85f, MaxImpactPitch, Mathf.InverseLerp(0.6f, 9f, impactSpeed));
        impactTime = 0f;
        car.EmitDrivingEvent("car_impact");
    }
}
