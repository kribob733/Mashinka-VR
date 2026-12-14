using System;
using _4DOF;
using UnityEngine;
// Одна машина формирует один пакет для X-DOF на каждом шаге физики.
[RequireComponent(typeof(Rigidbody), typeof(CollisionImpact))]
public class Platforma : MonoBehaviour {
    private const float RockDuration = 0.75f;
    private const string ModePreference = "XDOF.Mode";
    private readonly MotionTelemetrySender sender = new MotionTelemetrySender();
    [SerializeField] private CollisionImpact impact;
    [SerializeField] private Rigidbody body;
    private Vector3 previousVelocity;
    private float previousHeading;
    private float rockTime;
    private float caramelTime;
    private float currentRoll;
    private bool focused = true;
    private bool finished;
    private bool paused;
    [SerializeField] private UnityEngine.UI.Button[] modeButtons;
    private bool canSelectMode;
    private int selectedMode = -1;
    private void OnEnable() {
        ResetMotion();
#if UNITY_STANDALONE_WIN || UNITY_EDITOR_WIN
        var args = Environment.GetCommandLineArgs();
        bool Has(string flag) => Array.IndexOf(args, flag) >= 0;
        bool useTwoDof = Has("-platforma-2dof");
        bool fourDof = Has("-platforma-4dof") || Has("-platforma");
        if (useTwoDof && fourDof) {
            Debug.LogWarning("X-DOF: выберите один режим платформы: 2DOF или 4DOF.");
            return;
        }
        if (useTwoDof || fourDof) {
            ApplyMode(useTwoDof ? 0 : 1);
            return;
        }
#if !UNITY_EDITOR
        canSelectMode = true;
        modeButtons[0].transform.parent.gameObject.SetActive(true);
        ApplyMode(Mathf.Clamp(PlayerPrefs.GetInt(ModePreference, 0), 0, 2));
#endif
#endif
    }
    public void SelectMode(int mode) {
        if (!canSelectMode || mode == selectedMode || mode < 0 || mode > 2) return;
        ApplyMode(mode);
        PlayerPrefs.SetInt(ModePreference, mode);
        PlayerPrefs.Save();
    }
    private void ApplyMode(int mode) {
        ResetMotion();
        sender.Stop();
        selectedMode = mode;
        for (int i = 0; i < modeButtons.Length; i++)
            modeButtons[i].interactable = i != mode;
        string platformMode = mode == 0 ? "2DOF" : mode == 1 ? "4DOF" : "выключен";
        Debug.Log($"X-DOF: выбран режим {platformMode}");
        if (mode != 2)
            sender.Start();
    }
    public void Rock() {
        if (rockTime <= 0f)
            rockTime = RockDuration;
    }
    public void Finish() { finished = true; ResetMotion(); }
    internal void ResetRace() {
        finished = false;
        impact.ResetImpact();
        ResetMotion();
    }
    private void ResetMotion() {
        previousVelocity = body.linearVelocity;
        previousHeading = transform.eulerAngles.y;
        rockTime = caramelTime = currentRoll = 0f;
        sender.Data.Reset();
    }
    private void OnApplicationFocus(bool focus) { focused = focus; if (body != null) ResetMotion(); }
    private void OnApplicationPause(bool value) { paused = value; if (body != null) ResetMotion(); }
    private void Update() { if (Time.timeScale == 0f) ResetMotion(); }
    private void OnDisable() { sender.Data.Reset(); sender.Dispose(); }
    internal void Send(float acceleration, float steering, float speed, float sideSpeed,
        float pedalTilt, float boostTilt, bool caramel, float icePush, float step) {
        if (paused || !focused || finished || Time.timeScale == 0f) {
            ResetMotion();
            return;
        }
        Vector3 localAcceleration = transform.InverseTransformDirection((body.linearVelocity - previousVelocity) / step);
        float heading = transform.eulerAngles.y;
        float yaw = Mathf.DeltaAngle(previousHeading, heading) / step;
        previousVelocity = body.linearVelocity;
        previousHeading = heading;
        float pitch = Mathf.Clamp(-acceleration * 0.12f, -0.75f, 0.8f) + pedalTilt * (pedalTilt < 0f ? 0.95f : 0.53f) - boostTilt * 2f;
        UpdateRoll(steering, speed, sideSpeed, yaw, icePush, caramel, step);
        float rockElapsed = RockDuration - rockTime;
        float rockEnvelope = Mathf.SmoothStep(0f, 1f, Mathf.Min(rockElapsed / 0.08f, rockTime / 0.22f));
        float vibration = Mathf.Sin(rockElapsed * 2.4f * 2f * Mathf.PI) * rockEnvelope;
        rockTime = Mathf.Max(0f, rockTime - step);
        float impactPitch = impact.AdvanceImpact(step);
        if (impactPitch > 0f) pitch = impactPitch;
        else pitch += Mathf.Clamp(Mathf.DeltaAngle(0f, transform.eulerAngles.x), -6f, 6f) * 0.1f;
        bool twoDof = selectedMode == 0;
        sender.Data.Set(Mathf.Clamp(pitch + vibration * 0.75f, -2f, 2f),
            Mathf.Clamp(currentRoll, -2f, 2f), twoDof ? 0f : Mathf.Clamp(yaw, -35f, 35f),
            twoDof ? 0f : Mathf.Clamp(acceleration, -3f, 3f),
            twoDof ? 0f : Mathf.Clamp(localAcceleration.x, -2f, 2f),
            twoDof ? 0f : Mathf.Clamp(localAcceleration.y * 0.15f + vibration * 1.4f, -1.5f, 1.5f));
    }
    private void UpdateRoll(float steering, float speed, float sideSpeed, float yaw, float icePush, bool caramel, float step) {
        float moving = Mathf.Clamp01(Mathf.Abs(speed) / 7f);
        float roll = steering * Mathf.Lerp(0.16f, 0.8f, moving) + icePush * 0.4f;
        roll += moving * (Mathf.Clamp(yaw / 95f, -1f, 1f) * 0.88f -
            Mathf.Clamp(sideSpeed / 3f, -1f, 1f) * 0.85f);
        caramelTime = caramel ? caramelTime + step : 0f;
        roll += Mathf.Sin(caramelTime * 3f) * 0.8f * Mathf.Clamp01(Mathf.Abs(speed));
        currentRoll = Mathf.MoveTowards(currentRoll, roll, 8f * step);
    }
    internal void NoGround() => ResetMotion();
}
