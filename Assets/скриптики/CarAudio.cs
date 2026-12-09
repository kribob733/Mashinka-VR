using UnityEngine;

[RequireComponent(typeof(Vodila), typeof(Rigidbody))]
public sealed class CarAudio : MonoBehaviour
{
    [SerializeField] private AudioSource engine;
    [SerializeField] private AudioSource cabin;
    [SerializeField] private AudioSource ice;
    [SerializeField] private AudioSource effects;
    [SerializeField] private AudioClip brake;
    [SerializeField] private AudioClip impact;
    [SerializeField] private AudioClip stones;
    [SerializeField] private AudioClip boost;
    [SerializeField] private AudioClip caramel;

    private Vodila car;
    private Rigidbody body;
    private bool driving;

    private void Awake()
    {
        car = GetComponent<Vodila>();
        body = GetComponent<Rigidbody>();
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
            if (driving) StopAudio();
            return;
        }

        if (!driving)
        {
            engine.pitch = 0.8f;
            engine.volume = 0.24f;
            cabin.volume = ice.volume = 0f;
            engine.Play();
            cabin.Play();
            ice.Play();
            driving = true;
        }

        float speed = Mathf.Clamp01(body.linearVelocity.magnitude / 22f);
        float revs = car.IsAcceleratingForward ? Mathf.Clamp01(0.35f + speed * 0.65f + car.Throttle * 0.2f) : 0f;
        float blend = 1f - Mathf.Exp(-10f * Time.deltaTime);
        engine.pitch = Mathf.Lerp(engine.pitch, 0.8f + revs * 0.95f, blend);
        engine.volume = Mathf.Lerp(engine.volume, 0.24f + revs * 0.19f, blend);
        cabin.pitch = 0.85f + speed * 0.4f;
        cabin.volume = Mathf.Lerp(cabin.volume, speed * 0.25f, blend);
        ice.volume = Mathf.Lerp(ice.volume, car.IceSlip * 0.37f, blend);
    }

    private void StopAudio()
    {
        engine.Stop();
        cabin.Stop();
        ice.Stop();
        effects.Stop();
        driving = false;
    }

    private void PlayEffect(string eventId)
    {
        if (Time.timeScale == 0f) return;

        switch (eventId)
        {
            case "car_brake": effects.PlayOneShot(brake, Mathf.Lerp(0.20f, 0.70f, car.Brake)); break;
            case "car_impact": effects.PlayOneShot(impact, 0.85f); break;
            case "road_bump": effects.PlayOneShot(stones, 0.65f); break;
            case "car_boost": effects.PlayOneShot(boost, 0.75f); break;
            case "caramel_enter": effects.PlayOneShot(caramel, 0.68f); break;
        }
    }
}
