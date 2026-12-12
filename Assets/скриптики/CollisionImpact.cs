using UnityEngine;


[RequireComponent(typeof(Vodila))]
public class CollisionImpact : MonoBehaviour
{
    private const float AttackTime = 0.04f;
    private const float PeakTime = 0.14f;
    private const float EndTime = 0.36f;
    private const float MaxImpactPitch = 2f;

    [SerializeField] private Collider[] roadSurfaces;

    private float peakPitch;
    private float impactTime = EndTime;
    private Vodila car;

    internal void ResetImpact() => impactTime = EndTime;

    private void Awake()
    {
        car = GetComponent<Vodila>();
    }

    internal float AdvanceImpact(float step)
    {
        impactTime = Mathf.Min(impactTime + step, EndTime);
        float attack = Mathf.Clamp01(impactTime / AttackTime);
        float release = Mathf.InverseLerp(PeakTime, EndTime, impactTime);
        return peakPitch * attack * (1f - Mathf.SmoothStep(0f, 1f, release));
    }

    private void OnCollisionEnter(Collision collision)
    {
        bool road = System.Array.IndexOf(roadSurfaces, collision.collider) >= 0;
        bool hit = false;
        float impactSpeed = 0f;
        for (int i = 0; i < collision.contactCount; i++)
        {
            Vector3 normal = collision.GetContact(i).normal;
            // Контакт сверху с дорогой не считается ударом.
            if (!road || normal.y < 0.5f)
            {
                hit = true;
                float speedIntoSurface = Vector3.Dot(collision.relativeVelocity, normal);
                impactSpeed = Mathf.Max(impactSpeed, speedIntoSurface);
            }
        }

        if (!hit)
            return;

        Debug.Log("столкновение!", this);
        if (impactSpeed < 0.6f || impactTime < PeakTime)
            return;

        peakPitch = Mathf.Lerp(0.85f, MaxImpactPitch, Mathf.InverseLerp(0.6f, 9f, impactSpeed));
        impactTime = 0f;
        car.EmitDrivingEvent("car_impact");
    }
}

