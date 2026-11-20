using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.XR;
using UnityEngine.XR.Management;

// Камера уже стоит над сиденьем. Начальное положение шлема принимаем за центр.
public class SeatedVR : MonoBehaviour
{
    private XRManagerSettings manager;
    private Vector3 seat, firstPosition;
    private Quaternion firstHeading;
    private bool centered;

    private IEnumerator Start()
    {
        if (System.Array.IndexOf(System.Environment.GetCommandLineArgs(), "-vr") < 0) yield break;
        Application.runInBackground = true;
        seat = transform.localPosition;
        manager = XRGeneralSettings.Instance.Manager;
        yield return manager.InitializeLoader();
        if (manager.activeLoader == null)
        {
            Debug.LogWarning("OpenXR недоступен. Проверьте подключение Quest Link и активную среду OpenXR.");
            yield break;
        }
        manager.StartSubsystems();
        Debug.Log("OpenXR: запущен " + UnityEngine.XR.OpenXR.OpenXRRuntime.name);
        var inputs = new List<XRInputSubsystem>();
        SubsystemManager.GetSubsystems(inputs);
        foreach (var input in inputs) input.TrySetTrackingOriginMode(TrackingOriginModeFlags.Device);
        Application.onBeforeRender += TrackHead;
    }

    private void TrackHead()
    {
        var head = InputDevices.GetDeviceAtXRNode(XRNode.Head);
        if (!head.TryGetFeatureValue(CommonUsages.isTracked, out bool tracked) || !tracked ||
            !head.TryGetFeatureValue(CommonUsages.centerEyePosition, out var position) ||
            !head.TryGetFeatureValue(CommonUsages.centerEyeRotation, out var rotation)) return;
        if (!centered)
        {
            firstPosition = position;
            firstHeading = Quaternion.Inverse(Quaternion.Euler(0f, rotation.eulerAngles.y, 0f));
            centered = true;
            Debug.Log("OpenXR: получена поза головы, камера отцентрирована над сиденьем.");
        }
        transform.SetLocalPositionAndRotation(seat + firstHeading * (position - firstPosition), firstHeading * rotation);
    }

    private void OnDestroy()
    {
        Application.onBeforeRender -= TrackHead;
        if (manager != null && manager.activeLoader != null)
        {
            manager.StopSubsystems();
            manager.DeinitializeLoader();
        }
    }
}
