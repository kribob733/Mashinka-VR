using UnityEngine;

[RequireComponent(typeof(BoxCollider))]
public class brbrbrbr : MonoBehaviour
{
    private void OnTriggerEnter(Collider other)
    {
        Rigidbody body = other.attachedRigidbody;
        if (body != null && body.TryGetComponent<Vodila>(out _))
            Debug.Log("вибрация!", this);
    }
}

