using System;
using System.Collections;
using Unity.XR.CoreUtils;
using UnityEngine;
using UnityEngine.SpatialTracking;
using UnityEngine.XR;
using UnityEngine.XR.Management;
using UnityEngine.XR.OpenXR;

namespace QuestVR
{
    [RequireComponent(typeof(Camera), typeof(TrackedPoseDriver))]
    public class SeatedVR : MonoBehaviour
    {
        [SerializeField] private XROrigin origin;

        private TrackedPoseDriver poseDriver;
        private XRManagerSettings manager;
        private XRDisplaySubsystem display;
        private bool ownsLoader;
        private bool connectionRequested;
        private Vector3 seat;
        private Quaternion seatHeading;
        private bool headTracked;
        private bool needsCentering = true;

        internal string Status { get; private set; } = "выключен";

        private void Awake()
        {
            poseDriver = GetComponent<TrackedPoseDriver>();
            seat = origin.transform.localPosition;
            seatHeading = origin.transform.localRotation;
        }

        private IEnumerator Start()
        {
            yield return null;
            string[] args = Environment.GetCommandLineArgs();
            if (Array.IndexOf(args, "-no-vr") >= 0) yield break;

            if (Application.platform != RuntimePlatform.WindowsPlayer && Array.IndexOf(args, "-vr") < 0)
                yield break;

            Debug.Log("OpenXR: автоматическое подключение при запуске игры.");
            Connect();
        }

        private void Connect()
        {
            connectionRequested = true;
            poseDriver.enabled = false;
            origin.transform.SetLocalPositionAndRotation(seat, seatHeading);
            StopSession();
            needsCentering = true;
            Application.runInBackground = true;
            manager = XRGeneralSettings.Instance?.Manager;
            if (manager != null && manager.activeLoader == null)
            {
                manager.InitializeLoaderSync();
                ownsLoader = manager.activeLoader != null;
            }

            if (!(manager?.activeLoader is OpenXRLoader loader))
            {
                Status = "среда недоступна (F4 — повтор)";
                Debug.LogWarning("OpenXR недоступен. Проверьте подключение Quest Link и активную среду OpenXR.");
                return;
            }

            if (ownsLoader && !loader.Start())
            {
                Status = "ошибка запуска сессии (F4 — повтор)";
                Debug.LogWarning("OpenXR: не удалось запустить сессию " + OpenXRRuntime.name + ". Проверьте, что Quest Link запущен в шлеме.");
                StopSession();
                return;
            }

            display = loader.GetLoadedSubsystem<XRDisplaySubsystem>();
            poseDriver.enabled = true;
            Status = "ожидание сессии Link (F4 — повтор)";
            Debug.Log("OpenXR: среда " + OpenXRRuntime.name + ", ожидание отслеживания шлема.");
            Application.onBeforeRender += TrackHead;
        }

        private void Update()
        {
            if (Input.GetKeyDown(KeyCode.F3)) needsCentering = true;
            if (Input.GetKeyDown(KeyCode.F4) && (display == null || !display.running || !headTracked))
                Connect();
        }

        internal void LogRaceStart(Camera camera)
        {
            if (!connectionRequested) return;

            LogRaceFrame("нажата кнопка «Играть»", camera);
            StartCoroutine(LogRaceFrames(camera));
        }

        private IEnumerator LogRaceFrames(Camera camera)
        {
            yield return new WaitForEndOfFrame();
            LogRaceFrame("конец первого кадра после закрытия меню", camera);

            int firstFrame = Time.frameCount;
            float startTime = Time.realtimeSinceStartup;
            yield return new WaitForSecondsRealtime(2f);
            float fps = (Time.frameCount - firstFrame) / (Time.realtimeSinceStartup - startTime);
            LogRaceFrame($"заезд, средняя частота {fps:F1} кадр/с", camera);
        }

        private void LogRaceFrame(string phase, Camera camera)
        {
            bool displayRunning = display != null && display.running;
            int renderPasses = displayRunning ? display.GetRenderPassCount() : 0;
            Debug.Log($"OpenXR: {phase}. {Status}; XR-дисплей={displayRunning}, проходов={renderPasses}, " +
                $"стерео={camera.stereoEnabled}, камера активна={camera.isActiveAndEnabled}, " +
                $"координаты камеры={camera.transform.position:F2}, timeScale={Time.timeScale}, API={SystemInfo.graphicsDeviceType}.");
        }

        private void TrackHead()
        {
            headTracked = false;
            if (display == null || !display.running)
            {
                Status = "ожидание сессии Link (F4 — повтор)";
                return;
            }

            var head = InputDevices.GetDeviceAtXRNode(XRNode.Head);
            if (!head.TryGetFeatureValue(CommonUsages.isTracked, out bool tracked) || !tracked)
            {
                Status = "сессия активна, ожидание позы шлема";
                return;
            }

            headTracked = true;
            if (needsCentering)
            {
                Transform originTransform = origin.transform;
                Vector3 headPosition = origin.CameraInOriginSpacePos;
                Quaternion headRotation = Quaternion.Inverse(originTransform.rotation) * transform.rotation;
                Quaternion headHeading = Quaternion.Euler(0f, headRotation.eulerAngles.y, 0f);
                Quaternion centeredHeading = seatHeading * Quaternion.Inverse(headHeading);
                originTransform.SetLocalPositionAndRotation(seat - centeredHeading * headPosition, centeredHeading);
                needsCentering = false;
                Debug.Log("OpenXR: камера отцентрирована над сиденьем.");
            }
            Status = "шлем отслеживается (F3 — центр камеры)";
        }

        private void StopSession()
        {
            Application.onBeforeRender -= TrackHead;
            if (ownsLoader && manager.activeLoader != null) manager.DeinitializeLoader();
            ownsLoader = false;
            headTracked = false;
            display = null;
        }

        private void OnDestroy() => StopSession();
    }
}
