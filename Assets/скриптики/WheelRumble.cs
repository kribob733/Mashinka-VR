using System;
using System.Runtime.InteropServices;

namespace MOZA
{
    internal sealed class WheelRumble
    {
        private const string Lib = "SDL2";
        private const uint Haptic = 0x1000;

        [DllImport(Lib)] private static extern int SDL_InitSubSystem(uint flags);
        [DllImport(Lib)] private static extern void SDL_QuitSubSystem(uint flags);
        [DllImport(Lib)] private static extern int SDL_JoystickIsHaptic(IntPtr joystick);
        [DllImport(Lib)] private static extern IntPtr SDL_HapticOpenFromJoystick(IntPtr joystick);
        [DllImport(Lib)] private static extern int SDL_HapticRumbleSupported(IntPtr device);
        [DllImport(Lib)] private static extern int SDL_HapticRumbleInit(IntPtr device);
        [DllImport(Lib)] private static extern int SDL_HapticRumblePlay(IntPtr device, float strength, uint durationMs);
        [DllImport(Lib)] private static extern int SDL_HapticRumbleStop(IntPtr device);
        [DllImport(Lib)] private static extern void SDL_HapticClose(IntPtr device);

        private bool initialized;
        private IntPtr joystick;
        private IntPtr device;

        internal void Play(IntPtr wheel)
        {
            if (wheel != joystick)
            {
                CloseDevice();
                joystick = wheel;
                OpenDevice(wheel);
            }

            if (device != IntPtr.Zero)
                SDL_HapticRumblePlay(device, 0.12f, 160);
        }

        private void OpenDevice(IntPtr wheel)
        {
            if (!initialized) initialized = SDL_InitSubSystem(Haptic) == 0;
            if (!initialized || SDL_JoystickIsHaptic(wheel) != 1) return;

            device = SDL_HapticOpenFromJoystick(wheel);
            if (device == IntPtr.Zero) return;
            if (SDL_HapticRumbleSupported(device) == 1 && SDL_HapticRumbleInit(device) == 0) return;

            SDL_HapticClose(device);
            device = IntPtr.Zero;
        }

        internal void CloseDevice()
        {
            if (device != IntPtr.Zero) SDL_HapticClose(device);
            device = IntPtr.Zero;
            joystick = IntPtr.Zero;
        }

        internal void Stop()
        {
            if (device != IntPtr.Zero) SDL_HapticRumbleStop(device);
        }

        internal void Shutdown()
        {
            CloseDevice();
            if (initialized) SDL_QuitSubSystem(Haptic);
            initialized = false;
        }
    }
}
