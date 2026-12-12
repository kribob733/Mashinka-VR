using UnityEngine;
using UnityEngine.Serialization;

[RequireComponent(typeof(Vodila), typeof(Rigidbody))]
public sealed class CarAudio : MonoBehaviour
{
    private const float DrivingSoundVolume = 0.35f;
    private const float FadeSeconds = 0.45f;
    private const float GravelGap = 0.2f;

    [FormerlySerializedAs("engine")]
    [SerializeField] private AudioSource gravel;
    [FormerlySerializedAs("cabin")]
    [SerializeField] private AudioSource acceleration;
    [SerializeField] private AudioSource rolling;
    [SerializeField] private AudioSource ice;
    [SerializeField] private AudioSource effects;
    [SerializeField] private AudioSource raceMusic;
    [SerializeField] private AudioClip brake;
    [SerializeField] private AudioClip impact;
    [SerializeField] private AudioClip boost;
    [SerializeField] private AudioClip caramel;

    private Vodila car;
    private Rigidbody body;
    private bool driving;
    private float musicVolume;
    private float gravelUntil;

    private void Awake()
    {
        car = GetComponent<Vodila>();
        body = GetComponent<Rigidbody>();
        musicVolume = raceMusic.volume;
    }

    private void OnEnable() => car.DrivingEvent += PlayEffect;

    private void OnDisable()
    {
        car.DrivingEvent -= PlayEffect;
        StopAudio();
    }

    private void Update()
    {
        if (Time.timeScale == 0f)
        {
            if (driving && !AudioListener.pause) StopAudio();
            return;
        }

        if (!driving)
        {
            acceleration.volume = rolling.volume = gravel.volume = ice.volume = 0f;
            raceMusic.volume = musicVolume * MainMenu.MusicVolume;
            if (raceMusic.clip != null) raceMusic.Play();

            driving = true;
        }

        bool sliding = car.IceSlip > 0f;
        bool pressingGas = !sliding && car.Throttle > 0.05f && !car.OnCaramel;
        bool coasting = !sliding && !pressingGas && car.Brake <= 0.05f &&
            Vector3.ProjectOnPlane(body.linearVelocity, Vector3.up).sqrMagnitude > 0.16f;
        FadeLoop(acceleration, pressingGas, sliding || car.OnCaramel ? 0.12f : FadeSeconds);
        FadeLoop(rolling, coasting, sliding ? 0.12f : FadeSeconds);
        FadeLoop(gravel, !sliding && Time.time < gravelUntil, 0.14f, 0.27f);

        float blend = 1f - Mathf.Exp(-10f * Time.deltaTime);
        if (sliding && !ice.isPlaying) ice.Play();
        ice.volume = Mathf.Lerp(ice.volume, car.IceSlip * 0.37f, blend);
        if (!sliding && ice.volume < 0.005f && ice.isPlaying) ice.Stop();
    }

    internal void TouchGravel() => gravelUntil = Time.time + GravelGap;

    private static void FadeLoop(AudioSource source, bool audible, float seconds, float volume = DrivingSoundVolume)
    {
        if (audible && !source.isPlaying) source.Play();
        source.volume = Mathf.MoveTowards(source.volume, audible ? volume : 0f, volume * Time.deltaTime / seconds);
        if (!audible && source.volume == 0f && source.isPlaying) source.Stop();
    }

    internal void StopAudio()
    {
        gravelUntil = 0f;
        gravel.Stop();
        acceleration.Stop();
        rolling.Stop();
        ice.Stop();
        effects.Stop();
        raceMusic.Stop();
        driving = false;
    }

    private void PlayEffect(string eventId)
    {
        if (Time.timeScale == 0f) return;

        switch (eventId)
        {
            case "car_brake": effects.PlayOneShot(brake, Mathf.Lerp(0.20f, 0.70f, car.Brake)); break;
            case "car_impact": effects.PlayOneShot(impact, 0.85f); break;
            case "road_bump": TouchGravel(); break;
            case "car_boost": effects.PlayOneShot(boost, 0.75f); break;
            case "caramel_enter": effects.PlayOneShot(caramel, 0.68f); break;
        }
    }
}
