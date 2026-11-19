using UnityEngine;

[RequireComponent(typeof(Rigidbody), typeof(BoxCollider))]
public class GrayboxCar : MonoBehaviour
{
    private const float TopSpeed = 60f / 3.6f;
    private const float ReverseSpeed = 15f / 3.6f;

    [Tooltip("Коллайдеры дороги, бордюров и земли.")]
    [SerializeField] private Collider[] groundSurfaces = new Collider[0];

    private Rigidbody body;
    private BoxCollider chassis;
    private Vector3 smoothedNormal;
    private Vector3[] probeOffsets;
    private Vector3[] groundPoints = new Vector3[4];

    private void Awake()
    {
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
        // Стандартные оси Unity уже поддерживают WASD и стрелки.
        float vertical = Input.GetAxisRaw("Vertical");
        float steering = Input.GetAxisRaw("Horizontal");
        Drive(vertical > 0f, vertical < 0f, steering, Time.fixedDeltaTime);
    }

    private void Drive(bool throttle, bool reverse, float steering, float step)
    {
        if (!ReadGround(out Vector3 normal, out Vector3 surfacePoint))
            return;

        smoothedNormal = Vector3.Lerp(smoothedNormal, normal, step * 8f).normalized;

        // Направления движения лежат на поверхности дороги.
        Vector3 forward = Vector3.ProjectOnPlane(body.rotation * Vector3.forward, normal).normalized;
        Vector3 right = Vector3.Cross(normal, forward);
        Vector3 velocity = body.linearVelocity;
        float speed = Vector3.Dot(velocity, forward);
        float sideSpeed = Vector3.Dot(velocity, right);

        float targetSpeed = 0f;
        float acceleration = 2f;
        if (throttle || reverse)
        {
            targetSpeed = reverse ? -ReverseSpeed : TopSpeed;
            acceleration = TopSpeed / 7f;
        }
        // Не принимаем небольшое смещение от столкновения за движение в другую сторону.
        if (targetSpeed != 0f && speed * Mathf.Sign(targetSpeed) < -0.15f)
        {
            targetSpeed = 0f;
            acceleration = 10f;
        }

        float nextSpeed = Mathf.MoveTowards(speed, targetSpeed, acceleration * step);
        float nextSideSpeed = Mathf.MoveTowards(sideSpeed, 0f, 14f * step);
        float heightSpeed = FollowRoadHeight(normal, surfacePoint, step);
        body.linearVelocity = forward * nextSpeed + right * nextSideSpeed + normal * heightSpeed;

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
