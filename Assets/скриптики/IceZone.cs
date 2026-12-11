using UnityEngine;

[RequireComponent(typeof(BoxCollider))]
public class IceZone : MonoBehaviour
{
    [SerializeField, Range(0.1f, 1f)] private float speedMultiplier = 0.88f;
    [SerializeField, Min(0f)] private float slideGrip = 1.1f;
    [SerializeField, Range(0.1f, 1f)] private float steeringMultiplier = 0.65f;
    [SerializeField, Min(0f)] private float sidePush = 6f;

    internal float SpeedMultiplier => speedMultiplier;
    internal float Grip => slideGrip;

    internal float SteerOnIce(float input, float seconds, float speed, out float sideAcceleration)
    {
        // Косинус даёт сильный толчок сразу, затем меняет его сторону.
        float moving = Mathf.Clamp01(Mathf.Abs(speed) / 7f);
        float push = sidePush * Mathf.Cos(seconds * 8f - 0.7f);
        sideAcceleration = (push + 1.5f) * moving;

        // Когда машину сносит вбок, кузов разворачивает в обратную сторону.
        return Mathf.Clamp(input * steeringMultiplier - push * moving * 0.09f, -1f, 1f);
    }

    private void OnTriggerEnter(Collider other)
    {
        MarkContact(other);
    }

    private void OnTriggerStay(Collider other)
    {
        MarkContact(other);
    }

    private void MarkContact(Collider other)
    {
        Rigidbody body = other.attachedRigidbody;
        if (body != null && body.TryGetComponent<Vodila>(out var car))
            car.TouchIce(this);
    }
}

