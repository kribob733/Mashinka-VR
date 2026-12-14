using UnityEngine;
[RequireComponent(typeof(BoxCollider))]
public class BoostPad : MonoBehaviour {
    private void OnTriggerEnter(Collider other) {
        if (other.attachedRigidbody is Rigidbody body && body.TryGetComponent(out Vodila car))
            car.StartBoost();
    }
}
