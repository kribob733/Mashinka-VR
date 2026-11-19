using UnityEngine;

[RequireComponent(typeof(BoxCollider))]
public class cherkash : MonoBehaviour
{
    private void OnTriggerEnter(Collider other)
    {
        if (other.attachedRigidbody != null && other.attachedRigidbody.TryGetComponent<Vodila>(out var car))
        {
            car.TouchCaramel();
            Debug.Log("Карамель!", this);
        }
    }

    private void OnTriggerStay(Collider other)
    {
        if (other.attachedRigidbody != null && other.attachedRigidbody.TryGetComponent<Vodila>(out var car))
            car.TouchCaramel();
    }
}

