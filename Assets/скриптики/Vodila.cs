using UnityEngine;

[RequireComponent(typeof(Rigidbody), typeof(BoxCollider))]
public class Vodila : MonoBehaviour
{
    private const float TopSpeed = 70f / 3.6f;
    private const float BoostSpeed = 95f / 3.6f;
    private const float BoostDuration = 2f;
    private const float CaramelSpeed = 6f / 3.6f;
    private const float DriftStartSpeed = 40f / 3.6f;
    private const float AccelerationTime = 4f;
    private const float ReverseSpeed = 15f / 3.6f;
    private const float ReverseAccelerationTime = 1.75f;

    [Tooltip("Коллайдеры дороги, бордюров и земли.")]
    [SerializeField] private Collider[] groundSurfaces = new Collider[0];

    private WheelInput wheelInput;
    private Platforma platform;
    private Rigidbody body;
    private BoxCollider chassis;
    private Vector3 smoothedNormal;
    private Vector3[] probeOffsets;
    private Vector3[] groundPoints = new Vector3[4];
    private bool touchesCaramel;
    private zanos touchedIce;
    private float iceTime;
    private float boostTimeRemaining;

    private void Awake()
    {
        wheelInput = GetComponent<WheelInput>() ?? gameObject.AddComponent<WheelInput>();
        platform = GetComponent<Platforma>();
        body = GetComponent<Rigidbody>();
        chassis = GetComponent<BoxCollider>();
        body.constraints = RigidbodyConstraints.FreezeRotation;
        smoothedNormal = body.rotation * Vector3.up;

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

    private void FixedUpdate()
    {
        // Без руля машина получает нулевой ввод.
        float vertical = 0f;
        float steering = 0f;
        float brake = 0f;
        var wheel = LogitechG29.Runtime.LogitechG29.Current;
        if (wheel == null && LogitechG29.Runtime.LogitechG29.All.Count > 0)
            wheel = LogitechG29.Runtime.LogitechG29.All[0];
        if (wheel != null && wheel.added)
        {
            steering = wheel.Steering.ReadValue();
            vertical = Mathf.Max(0f, wheel.Throttle.ReadValue() - 0.03f) / 0.97f;
            brake = Mathf.Max(0f, wheel.Brake.ReadValue() - 0.03f) / 0.97f;
            if (wheel.Shifter7.isPressed) vertical = -vertical;
        }
        if (wheelInput.Read(out float turn, out float gas, out float stop))
        {
            steering = turn;
            vertical = gas;
            brake = stop;
        }
        Drive(vertical, brake, steering, Time.fixedDeltaTime);
    }

    internal void TouchCaramel()
    {
        touchesCaramel = true;
    }

    internal void StartBoost()
    {
        boostTimeRemaining = BoostDuration;
    }

    internal void TouchIce(zanos ice)
    {
        touchedIce = ice;
    }

    private void Drive(float pedal, float brake, float steering, float step)
    {
        bool reverse = pedal < 0f;
        bool caramel = touchesCaramel;
        zanos ice = touchesCaramel ? null : touchedIce;
        touchedIce = null;
        if (ice == null)
            iceTime = 0f;
        boostTimeRemaining = Mathf.Max(0f, boostTimeRemaining - step);
        bool boosting = boostTimeRemaining > 0f && brake == 0f && !reverse && !touchesCaramel;

        // Клякса отмечает контакт заново на каждом шаге физики.
        float speedLimit = boosting ? BoostSpeed : TopSpeed;
        if (touchesCaramel)
            speedLimit = CaramelSpeed;
        else if (ice != null)
            speedLimit *= ice.SpeedMultiplier;
        touchesCaramel = false;

        if (!ReadGround(out Vector3 normal, out Vector3 surfacePoint))
        {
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

        float targetSpeed = 0f;
        float acceleration = 2f;
        if (boosting)
        {
            targetSpeed = speedLimit;
            acceleration = 80f;
        }
        else if (brake > 0f)
        {
            acceleration = 10f * brake;
        }
        else if (pedal != 0f)
        {
            targetSpeed = reverse ? -Mathf.Min(ReverseSpeed, speedLimit) : speedLimit;
            acceleration = Mathf.Abs(pedal) * (reverse ? ReverseSpeed / ReverseAccelerationTime : TopSpeed / AccelerationTime);
        }
        // Не принимаем небольшое смещение от столкновения за движение в другую сторону.
        if (targetSpeed != 0f && speed * Mathf.Sign(targetSpeed) < -0.15f)
        {
            targetSpeed = 0f;
            acceleration = 10f;
        }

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
        float nextSpeed = Mathf.MoveTowards(speed, targetSpeed, acceleration * step);
        float nextSideSpeed = Mathf.MoveTowards(sideSpeed, 0f, grip * step) + sidePush * step;
        Vector3 roadVelocity = Vector3.ClampMagnitude(forward * nextSpeed + right * nextSideSpeed, speedLimit);
        float heightSpeed = FollowRoadHeight(normal, surfacePoint, step);
        platform.Send((nextSpeed - speed) / step, steering, speed, boosting, caramel, sidePush, step);
        body.linearVelocity = roadVelocity + normal * heightSpeed;

        // С газом можно повернуть руль даже после полной остановки у препятствия.
        float turnRate = Mathf.Lerp(85f, 45f, Mathf.Abs(speed) / TopSpeed);
        float steeringStrength = Mathf.InverseLerp(0.3f, 2f, Mathf.Abs(speed));
        float direction = Mathf.Sign(speed);
        if (targetSpeed != 0f)
        {
            steeringStrength = Mathf.Max(steeringStrength, 0.45f);
            direction = Mathf.Sign(targetSpeed);
        }
        forward = Quaternion.AngleAxis(steering * turnRate * steeringStrength * direction * step, normal) * forward;
        body.MoveRotation(Quaternion.LookRotation(
            Vector3.ProjectOnPlane(forward, smoothedNormal), smoothedNormal));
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
