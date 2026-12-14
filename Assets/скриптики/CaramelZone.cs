using UnityEngine;
[RequireComponent(typeof(BoxCollider))]
public class CaramelZone : MonoBehaviour {
    private void OnTriggerEnter(Collider other) => OnTriggerStay(other);
    private void OnTriggerStay(Collider other) {
        if (other.attachedRigidbody is Rigidbody body && body.TryGetComponent(out Vodila car))
            car.TouchCaramel();
    }
}
