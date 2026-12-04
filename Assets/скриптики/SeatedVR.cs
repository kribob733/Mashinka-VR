using System;
using System.Collections;
using UnityEngine;
using UnityEngine.XR;
using UnityEngine.XR.Management;
using UnityEngine.XR.OpenXR;

namespace QuestVR
{
    [RequireComponent(typeof(Camera))]
    public class SeatedVR : MonoBehaviour
    {
        private XRManagerSettings manager;
        private bool ownsLoader;
        private Vector3 seat;
        private Vector3 centerPosition;
        private Quaternion inverseCenterHeading;
        private bool needsCentering = true;

        internal string Status { get; private set; } = "выключен";

        private IEnumerator Start()
        {
            if (Array.IndexOf(Environment.GetCommandLineArgs(), "-vr") < 0) yield break;

            seat = transform.localPosition;
            Status = "запуск OpenXR";
            yield return null;

            manager = XRGeneralSettings.Instance?.Manager;
            if (manager != null && manager.activeLoader == null)
            {
                manager.InitializeLoaderSync();
                ownsLoader = manager.activeLoader != null;
                if (ownsLoader) manager.StartSubsystems();
            }

            if (!(manager?.activeLoader is OpenXRLoader loader))
            {
                Status = "недоступен, проверьте Quest Link";
                Debug.LogWarning("OpenXR недоступен. Проверьте подключение Quest Link и активную среду OpenXR.");
                yield break;
            }

            Application.runInBackground = true;
            loader.GetLoadedSubsystem<XRInputSubsystem>()?.TrySetTrackingOriginMode(TrackingOriginModeFlags.Device);
            Status = "ожидание позы шлема";
            Debug.Log("OpenXR: запущен " + OpenXRRuntime.name);
            Application.onBeforeRender += TrackHead;
        }

        private void Update()
        {
            if (Input.GetKeyDown(KeyCode.F3)) needsCentering = true;
        }

        private void TrackHead()
        {
            var head = InputDevices.GetDeviceAtXRNode(XRNode.Head);
            if (!head.TryGetFeatureValue(CommonUsages.isTracked, out bool tracked) || !tracked ||
                !head.TryGetFeatureValue(CommonUsages.centerEyePosition, out var position) ||
                !head.TryGetFeatureValue(CommonUsages.centerEyeRotation, out var rotation))
            {
                Status = "ожидание позы шлема";
                return;
            }

            if (needsCentering)
            {
                centerPosition = position;
                inverseCenterHeading = Quaternion.Inverse(Quaternion.Euler(0f, rotation.eulerAngles.y, 0f));
                needsCentering = false;
                Debug.Log("OpenXR: камера отцентрирована над сиденьем.");
            }

            transform.SetLocalPositionAndRotation(
                seat + inverseCenterHeading * (position - centerPosition),
                inverseCenterHeading * rotation);
            Status = "шлем отслеживается (F3 — центр камеры)";
        }

        private void OnDestroy()
        {
            Application.onBeforeRender -= TrackHead;
            if (ownsLoader && manager.activeLoader != null) manager.DeinitializeLoader();
        }
    }
}
