using UnityEngine;

[RequireComponent(typeof(Rigidbody))]
public class ZoneCounter : MonoBehaviour
{
    [SerializeField] private BoxCollider[] zoneLines;
    [SerializeField] private BoxCollider finishBarrier;

    private Rigidbody car;
    private int zonesPassed;

    private void Awake()
    {
        car = GetComponent<Rigidbody>();
    }

    private void OnTriggerStay(Collider other)
    {
        // Линии идут по порядку: горы, карамель, лёд, финиш.
        if (zonesPassed >= zoneLines.Length || other != zoneLines[zonesPassed])
            return;

        Vector3 forward = other.transform.forward;
        // Засчитываем линию, когда центр машины проехал её вперёд.
        if (Vector3.Dot(car.position - other.transform.position, forward) <= 0f ||
            Vector3.Dot(car.linearVelocity, forward) <= 0f)
            return;

        zonesPassed++;
        Debug.Log($"Зоны: {zonesPassed}/{zoneLines.Length}");

        if (zonesPassed == 3)
            finishBarrier.enabled = false;

        if (zonesPassed == 4)
        {
            GetComponent<Platforma>().Finish();
            Debug.Log("победа!");
        }
    }
}

