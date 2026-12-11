using UnityEngine;

[RequireComponent(typeof(BoxCollider))]
public class BoostPad : MonoBehaviour
{
    private void OnTriggerEnter(Collider other)
    {
        Rigidbody body = other.attachedRigidbody;
        if (body != null && body.TryGetComponent<Vodila>(out var car))
        {
            car.StartBoost();
            Debug.Log("ускорение!", this);
        }
    }
}

