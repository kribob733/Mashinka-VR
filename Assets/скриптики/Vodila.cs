using System;
using MOZA;
using UnityEngine;

[RequireComponent(typeof(Rigidbody), typeof(BoxCollider))]
public class Vodila : MonoBehaviour
{
    private const float TopSpeed = 76f / 3.6f;
    private const float BoostSpeed = 105f / 3.6f;
    private const float BoostDuration = 3f;
    private const float BoostTiltDuration = 0.44f;
    private const float CaramelSpeed = 6f / 3.6f;
    private const float CaramelSteering = 0.32f;
    private const float DriftStartSpeed = 40f / 3.6f;
    private const float AccelerationTime = 3.6f;
    private const float ReverseSpeed = 15f / 3.6f;
    private const float ReverseAccelerationTime = 1.75f;

    [Tooltip("Коллайдеры дороги, бордюров и земли.")]
    [SerializeField] private Collider[] groundSurfaces = new Collider[0];
    [SerializeField] private Transform cockpit;

    private WheelInput mozaInput;
    private Platforma platform;
    private Rigidbody body;
    private BoxCollider chassis;
    private Vector3 smoothedNormal;
    private Vector3[] probeOffsets;
    private Vector3[] groundPoints = new Vector3[4];
    private bool touchesCaramel;
    private IceZone touchedIce;
    private float iceTime;
    private float boostTimeRemaining;
    private float boostTiltTime;
    private Quaternion cockpitRestRotation;
    private float targetCockpitPitch;
    private float cockpitPitch;
    private bool accelerating;
    private bool braking;
    private bool onCaramel;
    private bool onIce;

    internal event Action<string> DrivingEvent;
    internal float Throttle { get; private set; }
    internal bool OnCaramel => onCaramel || touchesCaramel;
    internal float Brake { get; private set; }
    internal float IceSlip { get; private set; }

    internal void EmitDrivingEvent(string eventId)
    {
        DrivingEvent?.Invoke(eventId);
    }

    private void EmitOnEntry(bool active, ref bool wasActive, string eventId)
    {
        if (active && !wasActive)
            EmitDrivingEvent(eventId);
        wasActive = active;
    }

    private void Awake()
    {
        mozaInput = GetComponent<WheelInput>() ?? gameObject.AddComponent<WheelInput>();
        platform = GetComponent<Platforma>();
        body = GetComponent<Rigidbody>();
        chassis = GetComponent<BoxCollider>();
        body.constraints = RigidbodyConstraints.FreezeRotation;
        smoothedNormal = body.rotation * Vector3.up;
        if (cockpit != null) cockpitRestRotation = cockpit.localRotation;

        // Четыре точки проверки под передней и задней частью машины.
        float side = chassis.size.x * 0.35f;
        float end = chassis.size.z * 0.35f;
        probeOffsets = new Vector3[]
        {
            new Vector3(-side, 0f, -end),
            new Vector3(side, 0f, -end),
            new Vector3(-side, 0f, end),
            new Vector3(side, 0f, end)
        };
    }

    internal void ResetDrive()
    {
        Throttle = Brake = IceSlip = 0f;
        accelerating = braking = touchesCaramel = onCaramel = onIce = false;
        touchedIce = null;
        iceTime = boostTimeRemaining = boostTiltTime = 0f;
        smoothedNormal = body.rotation * Vector3.up;
        cockpitPitch = targetCockpitPitch = 0f;
        if (cockpit != null) cockpit.localRotation = cockpitRestRotation;
        platform.ResetRace();
    }

    private void Update()
    {
        if (cockpit == null) return;
        cockpitPitch = Mathf.MoveTowards(cockpitPitch, targetCockpitPitch, 28f * Time.deltaTime);
        cockpit.localRotation = cockpitRestRotation * Quaternion.Euler(cockpitPitch, 0f, 0f);
    }

    private void FixedUpdate()
    {
        mozaInput.Read(out float steering, out float gas, out float brake);
        Throttle = brake > 0f ? 0f : gas;
        Brake = brake;
        Drive(gas, brake, steering, Time.fixedDeltaTime);
    }

    internal void TouchCaramel()
    {
        touchesCaramel = true;
    }

    internal void StartBoost()
    {
        boostTimeRemaining = BoostDuration;
        boostTiltTime = BoostTiltDuration;
        EmitDrivingEvent("car_boost");
    }

    internal void TouchIce(IceZone ice)
    {
        touchedIce = ice;
    }

    private void Drive(float pedal, float brake, float steering, float step)
    {
        bool caramel = touchesCaramel;
        if (caramel) steering *= CaramelSteering;
        IceZone ice = caramel ? null : touchedIce;
        touchedIce = null;
        if (ice == null)
            iceTime = 0f;
        boostTimeRemaining = brake > 0f ? 0f : Mathf.Max(0f, boostTimeRemaining - step);
        boostTiltTime = Mathf.Max(0f, boostTiltTime - step);
        bool boosting = boostTimeRemaining > 0f && !caramel;

        // Клякса отмечает контакт заново на каждом шаге физики.
        float speedLimit = boosting ? BoostSpeed : TopSpeed;
        if (caramel)
            speedLimit = CaramelSpeed;
        else if (ice != null)
            speedLimit *= ice.SpeedMultiplier;
        touchesCaramel = false;

        if (!ReadGround(out Vector3 normal, out Vector3 surfacePoint))
        {
            onCaramel = caramel;
            IceSlip = 0f;
            targetCockpitPitch = 0f;
            platform.NoGround();
            return;
        }

        smoothedNormal = Vector3.Lerp(smoothedNormal, normal, step * 8f).normalized;

        // Направления движения лежат на поверхности дороги.
        Vector3 forward = Vector3.ProjectOnPlane(body.rotation * Vector3.forward, normal).normalized;
        Vector3 right = Vector3.Cross(normal, forward);
        Vector3 velocity = body.linearVelocity;
        float speed = Vector3.Dot(velocity, forward);
        float sideSpeed = Vector3.Dot(velocity, right);
        // Отдельный импульс запускается заново на каждой стрелке, даже если бонус скорости ещё действует.
        float boostTilt = Mathf.Sin(Mathf.PI * boostTiltTime / BoostTiltDuration);
        float pedalTilt = brake > 0f ? brake * Mathf.Clamp01(speed / 2f) : -pedal;
        if (caramel) pedalTilt *= CaramelSteering;
        targetCockpitPitch = pedalTilt * 2.4f - boostTilt * 4f;

        EmitOnEntry(pedal >= 0.1f && brake == 0f && !boosting, ref accelerating, "car_accelerate");
        EmitOnEntry(brake >= 0.1f && speed > 0.5f, ref braking, "car_brake");
        EmitOnEntry(caramel, ref onCaramel, "caramel_enter");
        EmitOnEntry(ice != null, ref onIce, "ice_enter");

        // Чем выше скорость и сильнее поворот, тем медленнее гасится боковое скольжение.
        float drift = Mathf.InverseLerp(DriftStartSpeed, TopSpeed, speed) * Mathf.Abs(steering);
        float grip = Mathf.Lerp(14f, 9f, drift);
        float sidePush = 0f;
        if (ice != null)
        {
            grip = ice.Grip;
            steering = ice.SteerOnIce(steering, iceTime, speed, out sidePush);
            iceTime += step;
        }
        float nextSpeed = NextSpeed(speed, speedLimit, pedal, brake, boosting, step, out float targetSpeed);
        float nextSideSpeed = Mathf.MoveTowards(sideSpeed, 0f, grip * step) + sidePush * step;
        IceSlip = ice == null ? 0f : Mathf.InverseLerp(0.06f, 0.75f, Mathf.Abs(nextSideSpeed))
            * Mathf.InverseLerp(0.5f, 3f, Mathf.Abs(speed));
        Vector3 roadVelocity = Vector3.ClampMagnitude(forward * nextSpeed + right * nextSideSpeed, speedLimit);
        float heightSpeed = FollowRoadHeight(normal, surfacePoint, step);
        platform.Send((nextSpeed - speed) / step, steering, speed, sideSpeed, pedalTilt, boostTilt, caramel, sidePush, step);
        body.linearVelocity = roadVelocity + normal * heightSpeed;

        // Тяга позволяет повернуть даже при трогании с места.
        float turnRate = Mathf.Lerp(105f, 55f, Mathf.Abs(speed) / TopSpeed);
        float steeringStrength = Mathf.InverseLerp(0.15f, 1.5f, Mathf.Abs(speed));
        float direction = Mathf.Sign(speed);
        if (targetSpeed != 0f)
        {
            steeringStrength = Mathf.Max(steeringStrength, 0.6f);
            direction = Mathf.Sign(targetSpeed);
        }
        forward = Quaternion.AngleAxis(steering * turnRate * steeringStrength * direction * step, normal) * forward;
        body.MoveRotation(Quaternion.LookRotation(
            Vector3.ProjectOnPlane(forward, smoothedNormal), smoothedNormal));
    }

    private float NextSpeed(float speed, float speedLimit, float pedal, float brake, bool boosting, float step, out float targetSpeed)
    {
        targetSpeed = 0f;
        float acceleration = 2f;
        if (boosting)
        {
            targetSpeed = speedLimit;
            acceleration = 85f;
        }
        else if (brake > 0f)
        {
            if (speed <= 0.05f && pedal == 0f && brake >= 0.1f)
            {
                targetSpeed = -Mathf.Min(ReverseSpeed, speedLimit);
                acceleration = brake * ReverseSpeed / ReverseAccelerationTime;
            }
            else
            {
                acceleration = 12f * brake;
            }
        }
        else if (pedal > 0f)
        {
            targetSpeed = speedLimit;
            acceleration = pedal * TopSpeed / AccelerationTime;
        }
        // Не принимаем небольшое смещение от столкновения за движение в другую сторону.
        if (targetSpeed != 0f && speed * Mathf.Sign(targetSpeed) < -0.15f)
        {
            targetSpeed = 0f;
            acceleration = 10f;
        }
        return Mathf.MoveTowards(speed, targetSpeed, acceleration * step);
    }

    private float FollowRoadHeight(Vector3 normal, Vector3 surfacePoint, float step)
    {
        // SmoothDamp плавно удерживает днище чуть выше дороги.
        Vector3 center = body.position + body.rotation * chassis.center;
        float height = Vector3.Dot(center - surfacePoint, normal);
        float targetHeight = chassis.size.y / 2f + 0.035f;
        float heightSpeed = Vector3.Dot(body.linearVelocity, normal);
        float nextHeight = Mathf.SmoothDamp(height, targetHeight, ref heightSpeed, 0.2f, 4f, step);

        // Компенсируем притяжение к дороге, которое Unity добавит на этом шаге.
        return (nextHeight - height) / step - Vector3.Dot(Physics.gravity, normal) * step;
    }

    private bool ReadGround(out Vector3 normal, out Vector3 surfacePoint)
    {
        normal = Vector3.zero;
        surfacePoint = Vector3.zero;
        int contacts = 0;
        for (int i = 0; i < probeOffsets.Length; i++)
        {
            Vector3 origin = body.position + body.rotation * (chassis.center + probeOffsets[i])
                + Vector3.up * 0.4f;
            if (!FindRoadBelow(origin, out RaycastHit hit))
                continue;

            groundPoints[i] = hit.point;
            normal += hit.normal;
            surfacePoint += hit.point;
            contacts++;
        }

        if (contacts == 0)
            return false;

        surfacePoint /= contacts;
        if (contacts == 4)
        {
            // Уклон считаем по четырём точкам, чтобы стыки треугольников не трясли кузов.
            Vector3 along = groundPoints[2] + groundPoints[3] - groundPoints[0] - groundPoints[1];
            Vector3 across = groundPoints[1] + groundPoints[3] - groundPoints[0] - groundPoints[2];
            normal = Vector3.Cross(along, across);
        }
        normal.Normalize();
        return true;
    }

    private bool FindRoadBelow(Vector3 origin, out RaycastHit groundHit)
    {
        groundHit = new RaycastHit();
        float nearest = 1.8f;
        bool found = false;
        Ray ray = new Ray(origin, Vector3.down);
        foreach (Collider road in groundSurfaces)
        {
            if (road != null && road.Raycast(ray, out RaycastHit hit, nearest))
            {
                groundHit = hit;
                nearest = hit.distance;
                found = true;
            }
        }
        return found;
    }
}
