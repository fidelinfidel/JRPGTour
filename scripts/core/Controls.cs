using Godot;

namespace JRPGTour;

/// <summary>
/// Input actions, registered in code so the defaults match RPG Maker
/// (arrows/WASD move, Z/Enter/Space confirm, X/Esc cancel, Shift dash).
/// Actions already defined in Project Settings > Input Map are left alone.
/// </summary>
public static class Controls
{
    public const string Up = "move_up", Down = "move_down", Left = "move_left", Right = "move_right";
    public const string Confirm = "confirm", Cancel = "cancel", Dash = "dash";

    public static void Register()
    {
        Add(Up, new[] { Key.Up, Key.W }, new[] { JoyButton.DpadUp });
        Add(Down, new[] { Key.Down, Key.S }, new[] { JoyButton.DpadDown });
        Add(Left, new[] { Key.Left, Key.A }, new[] { JoyButton.DpadLeft });
        Add(Right, new[] { Key.Right, Key.D }, new[] { JoyButton.DpadRight });
        Add(Confirm, new[] { Key.Z, Key.Enter, Key.Space, Key.KpEnter }, new[] { JoyButton.A });
        Add(Cancel, new[] { Key.X, Key.Escape }, new[] { JoyButton.B });
        Add(Dash, new[] { Key.Shift }, new[] { JoyButton.X });
    }

    static void Add(string action, Key[] keys, JoyButton[] buttons)
    {
        if (InputMap.HasAction(action))
            return;
        InputMap.AddAction(action);
        foreach (var k in keys)
            InputMap.ActionAddEvent(action, new InputEventKey { PhysicalKeycode = k });
        foreach (var b in buttons)
            InputMap.ActionAddEvent(action, new InputEventJoypadButton { ButtonIndex = b });
    }

    /// <summary>RPG Maker style 4-direction input: 2 down, 4 left, 6 right, 8 up, 0 none.</summary>
    public static int Dir4()
    {
        if (Input.IsActionPressed(Down)) return 2;
        if (Input.IsActionPressed(Left)) return 4;
        if (Input.IsActionPressed(Right)) return 6;
        if (Input.IsActionPressed(Up)) return 8;
        return 0;
    }
}
