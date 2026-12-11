using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using UnityEngine;

namespace MOZA
{
    public class WheelInput : MonoBehaviour
    {
        const string Lib = "SDL2";
        [DllImport(Lib)] static extern int SDL_JoystickNumButtons(IntPtr device);
        [DllImport(Lib)] static extern byte SDL_JoystickGetButton(IntPtr device, int button);
        [DllImport(Lib)] static extern int SDL_JoystickNumHats(IntPtr device);
        [DllImport(Lib)] static extern byte SDL_JoystickGetHat(IntPtr device, int hat);
        IntPtr menuWheel;
        bool[] heldButtons;
        byte previousHat;
        int startButton;
        MainMenu menu;
        const uint Joystick = 0x200;
        [DllImport(Lib)] static extern int SDL_InitSubSystem(uint flags);
        [DllImport(Lib)] static extern void SDL_QuitSubSystem(uint flags);
        [DllImport(Lib)] static extern void SDL_PumpEvents();
        [DllImport(Lib)] static extern void SDL_FlushEvents(uint first, uint last);
        [DllImport(Lib)] static extern int SDL_NumJoysticks();
        [DllImport(Lib)] static extern IntPtr SDL_JoystickOpen(int index);
        [DllImport(Lib)] static extern void SDL_JoystickClose(IntPtr device);
        [DllImport(Lib)] static extern int SDL_JoystickGetAttached(IntPtr device);
        [DllImport(Lib)] static extern IntPtr SDL_JoystickName(IntPtr device);
        [DllImport(Lib)] static extern ushort SDL_JoystickGetVendor(IntPtr device);
        [DllImport(Lib)] static extern int SDL_JoystickNumAxes(IntPtr device);
        [DllImport(Lib)] static extern short SDL_JoystickGetAxis(IntPtr device, int axis);
        [DllImport(Lib)] static extern void SDL_JoystickUpdate();

        [Serializable] public class Axis { public string device; public int index, rest, end; }
        [Serializable] public class Profile { public Axis[] axes = new Axis[3]; }
        const string Key = "WheelAxes.v1";
        readonly Dictionary<string, IntPtr> devices = new Dictionary<string, IntPtr>();
        readonly List<Axis> neutral = new List<Axis>();
        readonly WheelRumble wheelRumble = new WheelRumble();
        Profile profile;
        bool steeringOnly;
        bool showSettings;
        int step = -1;
        static bool Same(Axis a, Axis b) => a != null && b != null && a.device == b.device && a.index == b.index;
        bool PedalsShareAxis() => Same(profile.axes[1], profile.axes[2]);
        bool HasConflict() => Same(profile.axes[0],profile.axes[1]) || Same(profile.axes[0],profile.axes[2]) || PedalsShareAxis();
        bool initialized;
        string message;
        Platforma platform;
        Vodila car;
        KeyboardDrivingTest keyboardTest;
        float nextRumble;
        static readonly string[] platformModes = { "2DOF", "4DOF", "Выкл." };
        static readonly string[] prompts = {"Поставьте руль прямо и отпустите педали", "Поверните руль до упора вправо и удерживайте", "Верните руль в центр и полностью нажмите только газ", "Отпустите газ и полностью нажмите только тормоз"};

        void Start()
        {
            keyboardTest = GetComponent<KeyboardDrivingTest>();
            platform = GetComponent<Platforma>();
            initialized = SDL_InitSubSystem(Joystick) == 0;
            if (!initialized) { Debug.LogWarning("Не удалось открыть ввод SDL."); return; }
            Scan();
            profile = JsonUtility.FromJson<Profile>(PlayerPrefs.GetString(Key,"{}"));
            if (!Ready())
                step = devices.Count > 0 ? 0 : -1;
            else if (HasConflict())
                BeginConflictRepair();
        }

        void Scan()
        {
            wheelRumble.CloseDevice();
            foreach (var handle in devices.Values) SDL_JoystickClose(handle);
            devices.Clear();
            menuWheel = IntPtr.Zero;
            SDL_PumpEvents();
            for (int i=0; i<SDL_NumJoysticks(); i++)
            {
                var handle = SDL_JoystickOpen(i);
                if (handle == IntPtr.Zero) continue;
                string name = Marshal.PtrToStringUTF8(SDL_JoystickName(handle)) ?? "USB";
                // SDL видит устройства напрямую, даже без фирменного плагина.
                if (SDL_JoystickGetVendor(handle) == 0x046d || name.IndexOf("Logitech", StringComparison.OrdinalIgnoreCase) >= 0)
                {
                    SDL_JoystickClose(handle);
                    continue;
                }
                string id = name;
                for (int n=2; devices.ContainsKey(id); n++) id = name + " #" + n;
                devices.Add(id,handle);
                if (menuWheel == IntPtr.Zero && name.IndexOf("MOZA", StringComparison.OrdinalIgnoreCase) >= 0 && SDL_JoystickNumButtons(handle) > 0)
                {
                    menuWheel = handle;
                    heldButtons = new bool[SDL_JoystickNumButtons(handle)];
                    for (int b = 0; b < heldButtons.Length; b++)
                        heldButtons[b] = SDL_JoystickGetButton(handle, b) != 0;
                    startButton = PlayerPrefs.GetInt("MOZA.Start." + name, -1);
                    menu = FindFirstObjectByType<MainMenu>();
                }
                Debug.Log("Устройство ввода: " + id + ", осей: " + SDL_JoystickNumAxes(handle));
            }
        }

        void Update()
        {
            if (initialized)
            {
                SDL_PumpEvents();
                SDL_JoystickUpdate();
                SDL_FlushEvents(0x600,0x6ff);
            }

            if (MainMenu.IsOpen)
            {
                ReadMenuButtons();
                return;
            }
            if (Input.GetKeyDown(KeyCode.F2)) showSettings = !showSettings;
            if (showSettings && initialized && step >= 0 && Input.GetKeyDown(KeyCode.Return))
                Capture();
        }

        void ReadMenuButtons()
        {
            if (menuWheel == IntPtr.Zero || menu == null || SDL_JoystickGetAttached(menuWheel) == 0) return;
            byte hat = SDL_JoystickNumHats(menuWheel) > 0 ? SDL_JoystickGetHat(menuWheel, 0) : (byte)0;
            if (hat != previousHat && hat != 0) menu.MoveSelection(hat);
            previousHat = hat;
            for (int b = 0; b < heldButtons.Length; b++)
            {
                bool pressed = SDL_JoystickGetButton(menuWheel, b) != 0;
                bool clicked = pressed && !heldButtons[b];
                heldButtons[b] = pressed;
                if (!clicked || !MainMenu.IsOpen) continue;
                if (startButton < 0)
                {
                    startButton = b;
                    string name = Marshal.PtrToStringUTF8(SDL_JoystickName(menuWheel));
                    PlayerPrefs.SetInt("MOZA.Start." + name, b);
                    PlayerPrefs.Save();
                }
                if (b == startButton) menu.ConfirmSelection();
                else menu.MoveSelection(MainMenu.Down);
            }
        }

        void BeginConflictRepair()
        {
            steeringOnly = !PedalsShareAxis();
            step = 0;
        }

        bool Ready()
        {
            if (profile?.axes == null || profile.axes.Length != 3) return false;
            foreach (var a in profile.axes)
                if (a == null || string.IsNullOrEmpty(a.device) || !devices.TryGetValue(a.device,out var handle)
                    || SDL_JoystickGetAttached(handle)==0 || a.index<0 || a.index>=SDL_JoystickNumAxes(handle) || a.end==a.rest) return false;
            return true;
        }

        float Value(int slot)
        {
            var a = profile.axes[slot];
            float v = (SDL_JoystickGetAxis(devices[a.device],a.index)-a.rest)/(float)(a.end-a.rest);
            return Mathf.Abs(v)<0.025f ? 0f : Mathf.Clamp(v,-1f,1f);
        }

        public void Read(out float turn,out float gas,out float brake)
        {
            if (keyboardTest != null && keyboardTest.TryRead(out turn, out gas, out brake))
                return;

            turn=gas=brake=0f;
            if (step >= 0 || !Ready()) return;
            if (HasConflict()) { BeginConflictRepair(); return; }
            turn = Value(0);
            // Усиливаем отклик возле центра, сохраняя полный диапазон оси.
            turn *= 1.85f - 0.85f * Mathf.Abs(turn);
            gas = Mathf.Max(0f, Value(1));
            brake = Mathf.Max(0f, Value(2));
        }

        void OnEnable()
        {
            car = GetComponent<Vodila>();
            if (car != null) car.DrivingEvent += OnDrivingEvent;
        }

        void OnDisable()
        {
            if (car != null) car.DrivingEvent -= OnDrivingEvent;
            wheelRumble.CloseDevice();
        }

        void OnApplicationFocus(bool focused)
        {
            if (!focused) wheelRumble.Stop();
        }

        void OnDrivingEvent(string eventId)
        {
            if (eventId != "road_bump" || !Application.isFocused || Time.timeScale == 0f ||
                Time.unscaledTime < nextRumble || step >= 0 || !Ready() || HasConflict())
                return;

            nextRumble = Time.unscaledTime + 0.25f;
            wheelRumble.Play(devices[profile.axes[0].device]);
        }

        void ReadRestPositions()
        {
            Scan();
            SDL_JoystickUpdate();
            neutral.Clear();
            foreach (var pair in devices)
                for(int i=0;i<SDL_JoystickNumAxes(pair.Value);i++)
                    neutral.Add(new Axis {device=pair.Key,index=i,rest=SDL_JoystickGetAxis(pair.Value,i)});
        }

        Axis FindMovedAxis()
        {
            int largestMovement = 2500;
            Axis chosen=null;
            foreach(var a in neutral)
            {
                if (step==1 && steeringOnly && (Same(a,profile.axes[1]) || Same(a,profile.axes[2]))) continue;
                if (step > 1 && Same(a, profile.axes[0])) continue;
                if (step == 3 && Same(a, profile.axes[1])) continue;
                var h=devices[a.device];
                if(SDL_JoystickGetAttached(h)==0) continue;
                int value=SDL_JoystickGetAxis(h,a.index);
                int delta=Math.Abs(value-a.rest);
                if (delta <= largestMovement) continue;
                largestMovement = delta;
                chosen=new Axis {device=a.device,index=a.index,rest=a.rest,end=value};
            }
            return chosen;
        }

        void Capture()
        {
            if (step==0)
            {
                ReadRestPositions();
                if(neutral.Count==0) {message="Оси не обнаружены. Проверьте устройства в joy.cpl.";return;}
                if (!steeringOnly) profile=new Profile();
            }
            else
            {
                Axis chosen = FindMovedAxis();
                if (chosen == null)
                {
                    message = "Свободная ось не обнаружена. Проверьте, что руль, газ и тормоз видны как отдельные оси в joy.cpl.";
                    return;
                }
                profile.axes[step-1]=chosen;
            }
            message="";
            step++;
            if (step==4 || (steeringOnly && step==2))
            {
                PlayerPrefs.SetString(Key,JsonUtility.ToJson(profile));
                PlayerPrefs.Save();
                steeringOnly=false;
                step=-1;
            }
        }

        void OnGUI()
        {
            if (!showSettings || MainMenu.IsOpen) return;

            float width = Mathf.Min(460f, Screen.width - 36f);
            GUILayout.BeginArea(new Rect(18, 18, width, Screen.height - 36f));
            GUILayout.BeginVertical(GUI.skin.box);
            GUILayout.Label("Настройки стенда");
            if (platform != null && platform.CanSelectMode)
            {
                int mode = GUILayout.SelectionGrid(platform.SelectedMode, platformModes, platformModes.Length);
                platform.SelectMode(mode);
            }
            if (initialized && step >= 0)
            {
                GUILayout.Label("Настройка руля и педалей");
                if (steeringOnly) GUILayout.Label("Исправление оси руля. Настройки педалей сохранены.");
                GUILayout.Label(prompts[step]);
                if (GUILayout.Button("Запомнить положение (Enter)")) Capture();
                GUILayout.Label(message);
            }
            else if (initialized && GUILayout.Button("Настроить руль и педали"))
            {
                Scan();
                steeringOnly = false;
                step = 0;
                message = "";
            }
            if (GUILayout.Button("Закрыть (F2)")) showSettings = false;
            GUILayout.EndVertical();
            GUILayout.EndArea();
        }

        void OnDestroy()
        {
            wheelRumble.Shutdown();
            foreach(var handle in devices.Values) SDL_JoystickClose(handle);
            if(initialized) SDL_QuitSubSystem(Joystick);
        }
    }
}
