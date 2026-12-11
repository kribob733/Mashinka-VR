using UnityEngine;

[RequireComponent(typeof(BoxCollider))]
public class GravelZone : MonoBehaviour
{
    private void OnTriggerStay(Collider other)
    {
        Rigidbody body = other.attachedRigidbody;
        if (body != null && body.TryGetComponent<CarAudio>(out var audio))
            audio.TouchGravel();
    }

    private void OnTriggerEnter(Collider other)
    {
        Rigidbody body = other.attachedRigidbody;
        if (body != null && body.TryGetComponent<Vodila>(out var car))
        {
            car.GetComponent<Platforma>().Rock();
            car.EmitDrivingEvent("road_bump");
            Debug.Log("вибрация!", this);
        }
    }
}

