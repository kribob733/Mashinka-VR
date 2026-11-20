using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using UnityEngine;

public class WheelInput : MonoBehaviour
{
    const string Lib = "SDL2";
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
    [DllImport(Lib)] static extern int SDL_JoystickNumAxes(IntPtr device);
    [DllImport(Lib)] static extern short SDL_JoystickGetAxis(IntPtr device, int axis);
    [DllImport(Lib)] static extern void SDL_JoystickUpdate();

    [Serializable] public class Axis { public string device; public int index, rest, end; }
    [Serializable] public class Profile { public Axis[] axes = new Axis[3]; }
    const string Key = "WheelAxes.v1";
    readonly Dictionary<string, IntPtr> devices = new Dictionary<string, IntPtr>();
    readonly List<Axis> neutral = new List<Axis>();
    Profile profile;
    int step = -1;
    bool initialized;
    string message;
    static readonly string[] prompts = {"Поставьте руль прямо и отпустите педали", "Поверните руль до упора вправо и удерживайте", "Верните руль в центр и полностью нажмите только газ", "Отпустите газ и полностью нажмите только тормоз"};

    void Start()
    {
        initialized = SDL_InitSubSystem(Joystick) == 0;
        if (!initialized) { Debug.LogWarning("Не удалось открыть ввод SDL."); return; }
        Scan();
        profile = JsonUtility.FromJson<Profile>(PlayerPrefs.GetString(Key,"{}"));
        if (!Ready() && devices.Count > 0 && LogitechG29.Runtime.LogitechG29.Current == null) step = 0;
    }

    void Scan()
    {
        foreach (var handle in devices.Values) SDL_JoystickClose(handle);
        devices.Clear();
        SDL_PumpEvents();
        for (int i=0; i<SDL_NumJoysticks(); i++)
        {
            var handle = SDL_JoystickOpen(i);
            if (handle == IntPtr.Zero) continue;
            string name = Marshal.PtrToStringUTF8(SDL_JoystickName(handle)) ?? "USB";
            string id = name;
            for (int n=2; devices.ContainsKey(id); n++) id = name + " #" + n;
            devices.Add(id,handle);
            Debug.Log("Устройство ввода: " + id + ", осей: " + SDL_JoystickNumAxes(handle));
        }
    }

    void Update()
    {
        if (!initialized) return;
        SDL_PumpEvents();
        SDL_JoystickUpdate();
        SDL_FlushEvents(0x600,0x6ff);
        if (Input.GetKeyDown(KeyCode.F2)) { Scan(); step = 0; message = ""; }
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

    public bool Read(out float turn,out float gas,out float brake)
    {
        turn=gas=brake=0f;
        if (step>=0) return true;
        if (!Ready()) return false;
        turn=Value(0); gas=Mathf.Max(0,Value(1)); brake=Mathf.Max(0,Value(2));
        return true;
    }

    void Capture()
    {
        if (step==0)
        {
            Scan();
            SDL_JoystickUpdate();
            neutral.Clear();
            foreach (var pair in devices)
                for(int i=0;i<SDL_JoystickNumAxes(pair.Value);i++)
                    neutral.Add(new Axis {device=pair.Key,index=i,rest=SDL_JoystickGetAxis(pair.Value,i)});
            if(neutral.Count==0) {message="Оси не обнаружены. Проверьте устройства в joy.cpl.";return;}
            profile=new Profile();
        }
        else
        {
            int largest=2500;
            Axis chosen=null;
            foreach(var a in neutral)
            {
                var h=devices[a.device];
                if(SDL_JoystickGetAttached(h)==0) continue;
                int value=SDL_JoystickGetAxis(h,a.index);
                int delta=Math.Abs(value-a.rest);
                if(delta<=largest) continue;
                largest=delta;
                chosen=new Axis {device=a.device,index=a.index,rest=a.rest,end=value};
            }
            if(chosen==null) { message="Движение оси не обнаружено. Удерживайте положение и повторите.";return;}
            profile.axes[step-1]=chosen;
        }
        message="";
        if (++step==4)
        {
            PlayerPrefs.SetString(Key,JsonUtility.ToJson(profile));
            PlayerPrefs.Save();
            step=-1;
        }
    }

    void OnGUI()
    {
        if(step<0) return;
        GUILayout.BeginArea(new Rect(18,18,540,230),GUI.skin.box);
        GUILayout.Label("Настройка руля и педалей");
        GUILayout.Label(string.Join(", ",devices.Keys));
        GUILayout.Label(prompts[step]);
        if(GUILayout.Button("Запомнить положение")) Capture();
        GUILayout.Label(message);
        GUILayout.EndArea();
    }

    void OnDestroy()
    {
        foreach(var handle in devices.Values) SDL_JoystickClose(handle);
        if(initialized) SDL_QuitSubSystem(Joystick);
    }
}
