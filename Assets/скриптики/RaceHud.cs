using System.Collections;
using UnityEngine;
using UnityEngine.UI;

public sealed class RaceHud : MonoBehaviour
{
    // В записи первый сигнал на 0,26 с, остальные идут через секунду.
    private const double FirstCountdownBeat = 0.26;

    [SerializeField] private Vodila car;
    [SerializeField] private Text progress;
    [SerializeField] private Text zoneTip;
    [SerializeField] private Text roadMessage;
    [SerializeField] private Text raceMessage;
    [SerializeField] private Text finishMessage;
    [SerializeField] private AudioSource raceSounds;
    [SerializeField] private AudioClip checkpointSound;
    [SerializeField] private AudioClip finishSound;

    private Rigidbody body;
    private Vector3 startPosition;
    private Quaternion startRotation;
    private float tipUntil;
    private float messageUntil;

    internal bool Racing { get; private set; }
    internal event System.Action Finished;

    private void Awake()
    {
        body = car.GetComponent<Rigidbody>();
        startPosition = body.position;
        startRotation = body.rotation;
    }

    private void OnEnable() => car.DrivingEvent += ShowRoadMessage;
    private void OnDisable() => car.DrivingEvent -= ShowRoadMessage;

    internal void ResetRace()
    {
        StopAllCoroutines();
        Racing = false;
        Time.timeScale = 0f;
        raceSounds.Stop();
        car.GetComponent<CarAudio>().StopAudio();
        body.position = startPosition;
        body.rotation = startRotation;
        StopCar();
        car.ResetDrive();
        car.GetComponent<ZoneCounter>().ResetZones();
        SetCard(finishMessage, null);
        SetCard(raceMessage, null);
        SetCard(zoneTip, null);
        SetCard(roadMessage, null);
        SetCard(progress, null);
    }

    private IEnumerator StartRace()
    {
        int zoneCount = car.GetComponent<ZoneCounter>().ZoneCount;
        SetCard(progress, $"Зоны 0 / {zoneCount}");

        double audioStart = AudioSettings.dspTime + 0.08;
        double fallbackStart = Time.realtimeSinceStartupAsDouble + 0.18;
        raceSounds.PlayScheduled(audioStart);
        for (int beat = 3; beat >= 0; beat--)
        {
            double offset = FirstCountdownBeat + (3 - beat);
            yield return new WaitUntil(() => AudioSettings.dspTime >= audioStart + offset ||
                Time.realtimeSinceStartupAsDouble >= fallbackStart + offset);
            SetCard(raceMessage, beat == 0 ? "СТАРТ!" : beat.ToString());
        }

        ShowZone(0, zoneCount);
        Racing = true;
        Time.timeScale = 1f;
        yield return new WaitForSeconds(0.8f);
        if (Racing) SetCard(raceMessage, null);
    }

    internal void BeginCountdown()
    {
        ResetRace();
        StartCoroutine(StartRace());
    }

    internal void ShowZone(int zonesPassed, int zoneCount)
    {
        if (zonesPassed > 0 && zonesPassed < zoneCount) raceSounds.PlayOneShot(checkpointSound);
        SetCard(progress, $"Зоны {zonesPassed} / {zoneCount}");
        string tip = zonesPassed switch
        {
            0 => "Мармеладный лес · Объезжайте препятствия",
            1 => "Шоколадные горы · Осторожно, камни",
            2 => "Карамельная долина · Объезжайте липкие кляксы",
            3 => "Ледяной городок · Рулите плавно",
            _ => null
        };
        SetCard(zoneTip, tip);
        tipUntil = Time.time + 5f;
        SetCard(roadMessage, null);
    }

    internal void FinishRace()
    {
        Racing = false;
        StopCar();
        Time.timeScale = 0f;
        raceSounds.PlayOneShot(finishSound);
        SetCard(raceMessage, null);
        SetCard(finishMessage, "Поздравляем, вы достигли финиша!");
        StartCoroutine(ShowFinishChoices());
    }

    private IEnumerator ShowFinishChoices()
    {
        yield return new WaitForSecondsRealtime(2f);
        Finished?.Invoke();
    }

    private void ShowRoadMessage(string eventId)
    {
        if (!Racing) return;

        string message = eventId switch
        {
            "road_bump" => "ТРЯСКА!",
            "caramel_enter" => "ЛИПКО!",
            "car_impact" => "СТОЛКНОВЕНИЕ!",
            "car_boost" => "УСКОРЕНИЕ!",
            "ice_enter" => "СКОЛЬЗКО!",
            _ => null
        };
        if (message == null) return;

        SetCard(roadMessage, message);
        messageUntil = Time.time + 2.5f;
    }

    private void Update()
    {
        if (Time.time >= tipUntil && zoneTip.transform.parent.gameObject.activeSelf)
            SetCard(zoneTip, null);
        if (Time.time >= messageUntil && roadMessage.transform.parent.gameObject.activeSelf)
            SetCard(roadMessage, null);
    }

    private void StopCar()
    {
        body.linearVelocity = Vector3.zero;
        body.angularVelocity = Vector3.zero;
    }

    private static void SetCard(Text label, string message)
    {
        label.text = message ?? "";
        label.transform.parent.gameObject.SetActive(message != null);
    }
}
