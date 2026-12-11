using UnityEngine;
#if BHAPTICS_SDK2
using Bhaptics.SDK2;
#endif

[RequireComponent(typeof(Vodila))]
public sealed class BhapticsCarFeedback : MonoBehaviour
{
#if BHAPTICS_SDK2
    private Vodila car;

    private void Awake()
    {
        car = GetComponent<Vodila>();
    }

    private void OnEnable()
    {
        car.DrivingEvent += PlayHaptic;
    }

    private void OnDisable()
    {
        car.DrivingEvent -= PlayHaptic;
    }

    private void PlayHaptic(string eventId)
    {
        bool strongPulse = eventId is "car_impact" or "road_bump" or "car_boost";
        BhapticsLibrary.PlayParam(eventId, intensity: strongPulse ? 1.45f : 1.25f, duration: 1.1f, requestId: 701);
    }
#endif
}
