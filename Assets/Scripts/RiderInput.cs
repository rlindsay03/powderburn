using UnityEngine;
using UnityEngine.InputSystem;

public static class RiderInput
{
    const float Deadzone = 0.2f;

    static Keyboard Kb => Keyboard.current;
    static Gamepad Pad => Gamepad.current;

    static bool Held(Key k) => Kb != null && Kb[k].isPressed;
    static bool Pressed(Key k) => Kb != null && Kb[k].wasPressedThisFrame;

    static float Axis(Key neg1, Key pos1, Key neg2, Key pos2, float stick)
    {
        float v = 0f;
        if (Held(neg1) || Held(neg2)) v -= 1f;
        if (Held(pos1) || Held(pos2)) v += 1f;
        if (Mathf.Abs(stick) > Deadzone && Mathf.Abs(stick) > Mathf.Abs(v)) v = stick;
        return Mathf.Clamp(v, -1f, 1f);
    }

    public static float Steer =>
        Axis(Key.A, Key.D, Key.LeftArrow, Key.RightArrow, Pad != null ? Pad.leftStick.x.ReadValue() : 0f);

    public static float Lean =>
        Axis(Key.S, Key.W, Key.DownArrow, Key.UpArrow, Pad != null ? Pad.leftStick.y.ReadValue() : 0f);

    public static bool Jump =>
        Held(Key.Space) || (Pad != null && Pad.buttonSouth.isPressed);

    public static bool Boost =>
        Held(Key.LeftShift) || (Pad != null && (Pad.rightTrigger.ReadValue() > 0.5f || Pad.rightShoulder.isPressed));

    public static int Grab
    {
        get
        {
            if (Held(Key.J) || (Pad != null && Pad.buttonWest.isPressed)) return 1;
            if (Held(Key.K) || (Pad != null && Pad.buttonNorth.isPressed)) return 2;
            if (Held(Key.L) || (Pad != null && Pad.buttonEast.isPressed)) return 3;
            return 0;
        }
    }

    public static bool ResetPressed =>
        Pressed(Key.R) || (Pad != null && Pad.selectButton.wasPressedThisFrame);
}
