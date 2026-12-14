using System;
using System.Collections;
using Unity.XR.CoreUtils;
using UnityEngine;
using UnityEngine.SpatialTracking;
using UnityEngine.XR;
using UnityEngine.XR.Management;
using UnityEngine.XR.OpenXR;
namespace QuestVR {
    [RequireComponent(typeof(Camera), typeof(TrackedPoseDriver))]
    public class SeatedVR : MonoBehaviour {
        [SerializeField] private XROrigin origin;
        [SerializeField] private TrackedPoseDriver poseDriver;
        private XRManagerSettings manager;
        private XRDisplaySubsystem display;
        private bool ownsLoader;
        private Vector3 seat;
        private Quaternion seatHeading;
        private bool headTracked;
        private bool needsCentering = true;

        private void Awake() {
            seat = origin.transform.localPosition;
            seatHeading = origin.transform.localRotation;
        }
        private IEnumerator Start() {
            yield return null;
            string[] args = Environment.GetCommandLineArgs();
            if (Array.IndexOf(args, "-no-vr") >= 0) yield break;
            if (Application.platform != RuntimePlatform.WindowsPlayer && Array.IndexOf(args, "-vr") < 0)
                yield break;
            Debug.Log("OpenXR: автоматическое подключение при запуске игры.");
            Connect();
        }
        private void Connect() {
            poseDriver.enabled = false;
            origin.transform.SetLocalPositionAndRotation(seat, seatHeading);
            StopSession();
            needsCentering = true;
            Application.runInBackground = true;
            manager = XRGeneralSettings.Instance?.Manager;
            if (manager != null && manager.activeLoader == null) {
                manager.InitializeLoaderSync();
                ownsLoader = manager.activeLoader != null;
            }
            if (manager?.activeLoader is not OpenXRLoader loader) {
                Debug.LogWarning("OpenXR недоступен. Проверьте подключение Quest Link и активную среду OpenXR.");
                return;
            }
            if (ownsLoader && !loader.Start()) {
                Debug.LogWarning("OpenXR: не удалось запустить сессию " + OpenXRRuntime.name + ". Проверьте, что Quest Link запущен в шлеме.");
                StopSession();
                return;
            }
            display = loader.GetLoadedSubsystem<XRDisplaySubsystem>();
            poseDriver.enabled = true;
            Debug.Log("OpenXR: среда " + OpenXRRuntime.name + ", ожидание отслеживания шлема.");
            Application.onBeforeRender += TrackHead;
        }
        public void CenterOrReconnect() {
            if (display == null || !display.running || !headTracked) Connect();
            else needsCentering = true;
        }
        private void TrackHead() {
            headTracked = display != null && display.running &&
                InputDevices.GetDeviceAtXRNode(XRNode.Head).TryGetFeatureValue(CommonUsages.isTracked, out bool tracked) && tracked;
            if (!headTracked || !needsCentering) return;
            var rig = origin.transform;
            Quaternion relative = Quaternion.Inverse(rig.rotation) * transform.rotation;
            Quaternion heading = seatHeading * Quaternion.Inverse(Quaternion.Euler(0f, relative.eulerAngles.y, 0f));
            rig.SetLocalPositionAndRotation(seat - heading * origin.CameraInOriginSpacePos, heading);
            needsCentering = false;
            Debug.Log("OpenXR: камера отцентрирована над сиденьем.");
        }
        private void StopSession() {
            Application.onBeforeRender -= TrackHead;
            if (ownsLoader && manager.activeLoader != null) manager.DeinitializeLoader();
            ownsLoader = false;
            headTracked = false;
            display = null;
        }
        private void OnDestroy() => StopSession();
    }
}
