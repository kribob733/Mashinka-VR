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

    private void Awake()
    {
        body = car.GetComponent<Rigidbody>();
        startPosition = body.position;
        startRotation = body.rotation;
    }

    private void OnEnable() => car.DrivingEvent += ShowRoadMessage;
    private void OnDisable() => car.DrivingEvent -= ShowRoadMessage;

    private IEnumerator StartRace()
    {
        body.position = startPosition;
        body.rotation = startRotation;
        StopCar();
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
        yield return new WaitForSecondsRealtime(0.8f);
        if (Racing) SetCard(raceMessage, null);
    }

    internal void BeginCountdown() => StartCoroutine(StartRace());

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
        tipUntil = Time.unscaledTime + 5f;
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
        messageUntil = Time.unscaledTime + 2.5f;
    }

    private void Update()
    {
        if (Time.unscaledTime >= tipUntil && zoneTip.transform.parent.gameObject.activeSelf)
            SetCard(zoneTip, null);
        if (Time.unscaledTime >= messageUntil && roadMessage.transform.parent.gameObject.activeSelf)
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
