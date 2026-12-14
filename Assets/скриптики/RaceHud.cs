using System.Collections;
using UnityEngine;
using UnityEngine.UI;
public sealed class RaceHud : MonoBehaviour {
    [SerializeField] private Animator countdown;
    [SerializeField] private Vodila car;
    [SerializeField] private Text progress;
    [SerializeField] private Text zoneTip;
    [SerializeField] private Text roadMessage;
    [SerializeField] private Text raceMessage;
    [SerializeField] private Text finishMessage;
    [SerializeField] private AudioSource raceSounds;
    [SerializeField] private AudioClip checkpointSound;
    [SerializeField] private AudioClip finishSound;
    [SerializeField] private Rigidbody body;
    [SerializeField] private CarAudio carAudio;
    [SerializeField] private ZoneCounter zones;
    [SerializeField] private string[] zoneTips;
    [SerializeField] private UnityEngine.Events.UnityEvent finished;
    private Vector3 startPosition;
    private Quaternion startRotation;
    internal bool Racing { get; private set; }
    private void Awake() {
        startPosition = body.position;
        startRotation = body.rotation;
    }
    internal void ResetRace() {
        StopAllCoroutines();
        countdown.enabled = false;
        CancelInvoke();
        Racing = false;
        Time.timeScale = 0f;
        raceSounds.Stop();
        carAudio.StopAudio();
        body.position = startPosition;
        body.rotation = startRotation;
        StopCar();
        car.ResetDrive();
        zones.ResetZones();
        SetCard(finishMessage, null);
        SetCard(raceMessage, null);
        SetCard(zoneTip, null);
        SetCard(roadMessage, null);
        SetCard(progress, null);
    }
    internal void BeginCountdown() {
        ResetRace();
        SetCard(progress, $"Зоны 0 / {zones.ZoneCount}");
        countdown.enabled = true;
        countdown.Play("Countdown", 0, 0f);
        raceSounds.Play();
    }
    public void ShowBeat(string text) => SetCard(raceMessage, text);
    public void StartDriving() {
        ShowBeat("СТАРТ!");
        ShowZone(0, zones.ZoneCount);
        Racing = true;
        Time.timeScale = 1f;
    }
    public void EndCountdown() {
        SetCard(raceMessage, null);
        countdown.enabled = false;
    }
    internal void ShowZone(int zonesPassed, int zoneCount) {
        if (zonesPassed > 0 && zonesPassed < zoneCount) raceSounds.PlayOneShot(checkpointSound);
        SetCard(progress, $"Зоны {zonesPassed} / {zoneCount}");
        SetCard(zoneTip, zonesPassed < zoneTips.Length ? zoneTips[zonesPassed] : null);
        CancelInvoke(nameof(HideTip));
        Invoke(nameof(HideTip), 5f);
        SetCard(roadMessage, null);
    }
    internal void FinishRace() {
        Racing = false;
        StopCar();
        Time.timeScale = 0f;
        raceSounds.PlayOneShot(finishSound);
        SetCard(raceMessage, null);
        SetCard(finishMessage, "Поздравляем, вы достигли финиша!");
        StartCoroutine(ReturnAfterFinish());
    }
    private IEnumerator ReturnAfterFinish() {
        yield return new WaitForSecondsRealtime(2f);
        finished.Invoke();
    }
    public void ShowRoadMessage(string eventId) {
        if (!isActiveAndEnabled || !Racing) return;
        string message = eventId switch {
            "road_bump" => "ТРЯСКА!",
            "caramel_enter" => "ЛИПКО!",
            "car_impact" => "СТОЛКНОВЕНИЕ!",
            "car_boost" => "УСКОРЕНИЕ!",
            "ice_enter" => "СКОЛЬЗКО!",
            _ => null
        };
        if (message == null) return;
        SetCard(roadMessage, message);
        CancelInvoke(nameof(HideMessage));
        Invoke(nameof(HideMessage), 2.5f);
    }
    private void HideTip() => SetCard(zoneTip, null);
    private void HideMessage() => SetCard(roadMessage, null);
    private void StopCar() {
        body.linearVelocity = Vector3.zero;
        body.angularVelocity = Vector3.zero;
    }
    private static void SetCard(Text label, string message) {
        label.text = message ?? "";
        label.transform.parent.gameObject.SetActive(message != null);
    }
}
