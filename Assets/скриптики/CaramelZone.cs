using UnityEngine;

[RequireComponent(typeof(BoxCollider))]
public class CaramelZone : MonoBehaviour
{
    private void OnTriggerEnter(Collider other)
    {
        if (TouchCaramel(other)) Debug.Log("Карамель!", this);
    }

    private void OnTriggerStay(Collider other) => TouchCaramel(other);

    private static bool TouchCaramel(Collider other)
    {
        var body = other.attachedRigidbody;
        if (body == null || !body.TryGetComponent<Vodila>(out var car)) return false;
        car.TouchCaramel();
        return true;
    }
}
