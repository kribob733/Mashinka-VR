using UnityEngine;
[RequireComponent(typeof(Rigidbody))]
public class ZoneCounter : MonoBehaviour {
    [SerializeField] private BoxCollider[] zoneLines;
    [SerializeField] private BoxCollider finishBarrier;
    [SerializeField] private RaceHud raceHud;
    [SerializeField] private Rigidbody car;
    [SerializeField] private Platforma platform;
    private int zonesPassed;
    internal int ZoneCount => zoneLines.Length;
    internal void ResetZones() {
        zonesPassed = 0;
        finishBarrier.enabled = true;
    }
    private void OnTriggerStay(Collider other) {
        if (!raceHud.Racing || zonesPassed >= zoneLines.Length || other != zoneLines[zonesPassed])
            return;
        Vector3 forward = other.transform.forward;
        if (Vector3.Dot(car.position - other.transform.position, forward) <= 0f ||
            Vector3.Dot(car.linearVelocity, forward) <= 0f)
            return;
        zonesPassed++;
        raceHud.ShowZone(zonesPassed, zoneLines.Length);
        if (zonesPassed == ZoneCount - 1) finishBarrier.enabled = false;
        if (zonesPassed < ZoneCount) return;
        platform.Finish();
        raceHud.FinishRace();
    }
}
