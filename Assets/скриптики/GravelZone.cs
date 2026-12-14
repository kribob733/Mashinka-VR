using UnityEngine;
[RequireComponent(typeof(BoxCollider))]
public class GravelZone : MonoBehaviour {
    private void OnTriggerStay(Collider other) {
        if (other.attachedRigidbody is Rigidbody body && body.TryGetComponent(out CarAudio audio))
            audio.TouchGravel();
    }
    private void OnTriggerEnter(Collider other) {
        var body = other.attachedRigidbody;
        if (body == null || !body.TryGetComponent(out Vodila car)) return;
        car.GetComponent<Platforma>().Rock();
        car.EmitDrivingEvent("road_bump");
    }
}
