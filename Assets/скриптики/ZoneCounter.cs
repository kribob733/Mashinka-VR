using UnityEngine;

[RequireComponent(typeof(Rigidbody))]
public class ZoneCounter : MonoBehaviour
{
    [SerializeField] private BoxCollider[] zoneLines;
    [SerializeField] private BoxCollider finishBarrier;
    [SerializeField] private RaceHud raceHud;

    private Rigidbody car;
    private int zonesPassed;
    internal int ZoneCount => zoneLines.Length;

    internal void ResetZones()
    {
        zonesPassed = 0;
        finishBarrier.enabled = true;
    }

    private void Awake()
    {
        car = GetComponent<Rigidbody>();
    }

    private void OnTriggerStay(Collider other)
    {
        // Линии идут по порядку: горы, карамель, лёд, финиш.
        if (!raceHud.Racing || zonesPassed >= zoneLines.Length || other != zoneLines[zonesPassed])
            return;

        Vector3 forward = other.transform.forward;
        // Засчитываем линию, когда центр машины проехал её вперёд.
        if (Vector3.Dot(car.position - other.transform.position, forward) <= 0f ||
            Vector3.Dot(car.linearVelocity, forward) <= 0f)
            return;

        zonesPassed++;
        raceHud.ShowZone(zonesPassed, zoneLines.Length);
        Debug.Log($"Зоны: {zonesPassed}/{zoneLines.Length}");

        if (zonesPassed == zoneLines.Length - 1)
            finishBarrier.enabled = false;

        if (zonesPassed == zoneLines.Length)
        {
            GetComponent<Platforma>().Finish();
            raceHud.FinishRace();
            Debug.Log("победа!");
        }
    }
}

