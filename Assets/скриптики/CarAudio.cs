using UnityEngine;
[RequireComponent(typeof(Vodila), typeof(Rigidbody))]
public sealed class CarAudio : MonoBehaviour {
    private float gasVolume, rollVolume, gravelVolume, iceVolume;
    private const float FadeSeconds = 0.45f;
    private const float GravelGap = 0.2f;
    [SerializeField] private AudioSource gravel;
    [SerializeField] private AudioSource acceleration;
    [SerializeField] private AudioSource rolling;
    [SerializeField] private AudioSource ice;
    [SerializeField] private AudioSource effects;
    [SerializeField] private AudioSource raceMusic;
    [SerializeField] private AudioClip brake;
    [SerializeField] private AudioClip impact;
    [SerializeField] private AudioClip boost;
    [SerializeField] private AudioClip caramel;
    [SerializeField] private Vodila car;
    [SerializeField] private Rigidbody body;
    private bool driving;
    private float gravelUntil;
    private void Awake() {
        gasVolume = acceleration.volume;
        rollVolume = rolling.volume;
        gravelVolume = gravel.volume;
        iceVolume = ice.volume;
    }
    private void OnDisable() => StopAudio();
    private void Update() {
        if (Time.timeScale == 0f) {
            if (driving && !AudioListener.pause) StopAudio();
            return;
        }
        if (!driving) {
            acceleration.volume = rolling.volume = gravel.volume = ice.volume = 0f;
            if (raceMusic.clip != null) raceMusic.Play();
            driving = true;
        }
        bool sliding = car.IceSlip > 0f;
        bool pressingGas = !sliding && car.Throttle > 0.05f && !car.OnCaramel;
        bool coasting = !sliding && !pressingGas && car.Brake <= 0.05f &&
            Vector3.ProjectOnPlane(body.linearVelocity, Vector3.up).sqrMagnitude > 0.16f;
        FadeLoop(acceleration, pressingGas, sliding || car.OnCaramel ? 0.12f : FadeSeconds, gasVolume);
        FadeLoop(rolling, coasting, sliding ? 0.12f : FadeSeconds, rollVolume);
        FadeLoop(gravel, !sliding && Time.time < gravelUntil, 0.14f, gravelVolume);
        float blend = 1f - Mathf.Exp(-10f * Time.deltaTime);
        if (sliding && !ice.isPlaying) ice.Play();
        ice.volume = Mathf.Lerp(ice.volume, car.IceSlip * iceVolume, blend);
        if (!sliding && ice.volume < 0.005f && ice.isPlaying) ice.Stop();
    }
    internal void TouchGravel() => gravelUntil = Time.time + GravelGap;
    private static void FadeLoop(AudioSource source, bool audible, float seconds, float volume) {
        if (audible && !source.isPlaying) source.Play();
        source.volume = Mathf.MoveTowards(source.volume, audible ? volume : 0f, volume * Time.deltaTime / seconds);
        if (!audible && source.volume == 0f && source.isPlaying) source.Stop();
    }
    internal void StopAudio() {
        gravelUntil = 0f;
        gravel.Stop();
        acceleration.Stop();
        rolling.Stop();
        ice.Stop();
        effects.Stop();
        raceMusic.Stop();
        driving = false;
    }
    public void PlayEffect(string eventId) {
        if (!isActiveAndEnabled || Time.timeScale == 0f) return;
        switch (eventId) {
            case "car_brake": effects.PlayOneShot(brake, Mathf.Lerp(0.20f, 0.70f, car.Brake)); break;
            case "car_impact": effects.PlayOneShot(impact, 0.85f); break;
            case "road_bump": TouchGravel(); break;
            case "car_boost": effects.PlayOneShot(boost, 0.75f); break;
            case "caramel_enter": effects.PlayOneShot(caramel, 0.68f); break;
        }
    }
}
