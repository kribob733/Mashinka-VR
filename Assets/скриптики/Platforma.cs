using System;
using _4DOF;
using UnityEngine;

// Одна машина формирует один пакет для X-DOF на каждом шаге физики.
[RequireComponent(typeof(Rigidbody), typeof(ay_bolna))]
public class Platforma : MonoBehaviour
{
    private const float RockDuration = 0.75f;
    private readonly MotionTelemetrySender sender = new MotionTelemetrySender();
    private ay_bolna impact;
    private Rigidbody body;
    private Vector3 previousVelocity;
    private float previousHeading;
    private float rockTime;
    private float caramelTime;
    private bool focused = true;
    private bool finished;
    private bool paused;
    private bool twoDof;
    private string platformMode = "выключен";
    private readonly double[] diagnosticFrame = new double[MotionTelemetryData.ChannelCount];

    internal string DiagnosticText()
    {
        sender.Data.CopyTo(diagnosticFrame);
        string state = finished ? "финиш" : paused || Time.timeScale == 0f ? "пауза" :
            !focused ? "окно игры без фокуса" : rockTime > 0f ? "камни" : "заезд";
        return $"X-DOF [{platformMode}]: {sender.Status} | {state}\n" +
               $"{MotionTelemetrySender.MapName} | исходящий кадр игры\n" +
               $"Pitch {diagnosticFrame[0]:F2}   Roll {diagnosticFrame[1]:F2}   Yaw {diagnosticFrame[2]:F2}\n" +
               $"Surge {diagnosticFrame[3]:F2}   Sway {diagnosticFrame[4]:F2}   Heave {diagnosticFrame[5]:F2}";
    }

    private void OnEnable()
    {
        body = GetComponent<Rigidbody>();
        impact = GetComponent<ay_bolna>();
        ResetMotion();
#if UNITY_STANDALONE_WIN || UNITY_EDITOR_WIN
        string[] args = Environment.GetCommandLineArgs();
        twoDof = Array.IndexOf(args, "-platforma-2dof") >= 0;
        bool fourDof = Array.IndexOf(args, "-platforma-4dof") >= 0 ||
            Array.IndexOf(args, "-platforma") >= 0;
        if (twoDof && fourDof)
        {
            platformMode = "конфликт флагов";
            Debug.LogWarning("X-DOF: выберите один режим платформы: 2DOF или 4DOF.");
            return;
        }
        if (twoDof || fourDof)
        {
            platformMode = twoDof ? "2DOF" : "4DOF";
            Debug.Log($"X-DOF: выбран режим {platformMode}");
            sender.Start();
        }
        else
        {
            platformMode = "без флага запуска";
        }
#endif
    }

    public void Rock()
    {
        if (rockTime <= 0f)
            rockTime = RockDuration;
    }
    public void Finish() { finished = true; ResetMotion(); }

    private void ResetMotion()
    {
        previousVelocity = body.linearVelocity;
        previousHeading = transform.eulerAngles.y;
        rockTime = 0f;
        caramelTime = 0f;
        sender.Data.Reset();
    }

    private void OnApplicationFocus(bool focus) { focused = focus; if (body != null) ResetMotion(); }
    private void OnApplicationPause(bool value) { paused = value; if (body != null) ResetMotion(); }
    private void Update() { if (Time.timeScale == 0f) ResetMotion(); }
    private void OnDisable() { sender.Data.Reset(); sender.Dispose(); }

    internal void Send(float acceleration, float steering, float speed, bool boost,
        bool caramel, float icePush, float step)
    {
        if (paused || !focused || finished || Time.timeScale == 0f)
        {
            ResetMotion();
            return;
        }

        float moving = Mathf.Clamp01(Mathf.Abs(speed) / 7f);
        Vector3 localAcceleration = transform.InverseTransformDirection((body.linearVelocity - previousVelocity) / step);
        float heading = transform.eulerAngles.y;
        float yaw = Mathf.DeltaAngle(previousHeading, heading) / step;
        previousVelocity = body.linearVelocity;
        previousHeading = heading;

        float pitch = Mathf.Clamp(-acceleration * 0.16f, -1f, 1.2f);
        if (boost) pitch = -1.6f;
        float roll = steering * moving + icePush * 0.2f;
        caramelTime = caramel ? caramelTime + step : 0f;
        roll += Mathf.Sin(caramelTime * 3f) * 0.8f * Mathf.Clamp01(Mathf.Abs(speed));
        float rockElapsed = RockDuration - rockTime;
        float rockEnvelope = Mathf.SmoothStep(0f, 1f, Mathf.Min(rockElapsed / 0.08f, rockTime / 0.22f));
        float vibration = Mathf.Sin(rockElapsed * 2.4f * 2f * Mathf.PI) * rockEnvelope;
        rockTime = Mathf.Max(0f, rockTime - step);
        float impactPitch = impact.AdvanceImpact(step);
        if (impactPitch > 0f) pitch = impactPitch;
        else pitch += Mathf.Clamp(Mathf.DeltaAngle(0f, transform.eulerAngles.x), -6f, 6f) * 0.1f;

        sender.Data.Set(Mathf.Clamp(pitch + vibration * 0.75f, -2f, 2f),
            Mathf.Clamp(roll, -2f, 2f), twoDof ? 0f : Mathf.Clamp(yaw, -35f, 35f),
            twoDof ? 0f : Mathf.Clamp(acceleration, -3f, 3f),
            twoDof ? 0f : Mathf.Clamp(localAcceleration.x, -2f, 2f),
            twoDof ? 0f : Mathf.Clamp(localAcceleration.y * 0.15f + vibration * 1.4f, -1.5f, 1.5f));
    }

    internal void NoGround() => ResetMotion();
}
