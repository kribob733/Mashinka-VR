using System;
using UnityEngine;
using UnityEngine.InputSystem;

public sealed class KeyboardDrivingTest : MonoBehaviour
{
    private bool available;

    private void Awake()
    {
        available = Application.isEditor ||
            Array.IndexOf(Environment.GetCommandLineArgs(), "-keyboard-test") >= 0;
    }

    internal bool TryRead(out float steering, out float gas, out float brake)
    {
        steering = gas = brake = 0f;
        var keyboard = Keyboard.current;
        if (!available || !isActiveAndEnabled || keyboard == null)
            return false;

        bool left = keyboard.aKey.isPressed;
        bool right = keyboard.dKey.isPressed;
        bool accelerate = keyboard.wKey.isPressed || keyboard.yKey.isPressed;
        bool braking = keyboard.sKey.isPressed;

        steering = (right ? 1f : 0f) - (left ? 1f : 0f);
        gas = accelerate ? 1f : 0f;
        brake = braking ? 1f : 0f;
        return left || right || accelerate || braking;
    }
}
