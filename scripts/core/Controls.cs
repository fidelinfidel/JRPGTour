using System;
using System.Collections.Generic;
using System.Linq;
using Godot;

namespace JRPGTour;

/// <summary>
/// Input actions and what they're bound to. Each action has a key, an alternate key (which can be empty) and a
/// gamepad button; the player changes them on the Controls screen (<see cref="ControlsScreen"/>). They belong to
/// the computer, not the save file, so they're kept in user://controls.cfg.
/// Keys are physical (by place on the keyboard), so WASD stays put on other layouts.
/// </summary>
public static class Controls
{
    public const string Up = "move_up", Down = "move_down", Left = "move_left", Right = "move_right";
    public const string Confirm = "confirm", Cancel = "cancel", Dash = "dash";

    /// <summary>The binding slots of an action.</summary>
    public const int MainKey = 0, AltKey = 1, Pad = 2, SlotCount = 3;

    /// <summary>An empty key slot.</summary>
    public const long Empty = 0;

    static readonly (string action, long[] slots)[] Defaults =
    {
        (Up, Slots(Key.Up, Key.W, JoyButton.DpadUp)),
        (Down, Slots(Key.Down, Key.S, JoyButton.DpadDown)),
        (Left, Slots(Key.Left, Key.A, JoyButton.DpadLeft)),
        (Right, Slots(Key.Right, Key.D, JoyButton.DpadRight)),
        (Confirm, Slots(Key.Z, Key.Enter, JoyButton.A)),
        (Cancel, Slots(Key.X, Key.Escape, JoyButton.B)),
        (Dash, Slots(Key.Shift, Key.None, JoyButton.X)),
    };

    /// <summary>Every action, in the order the Controls screen lists them.</summary>
    public static readonly string[] Actions = Defaults.Select(d => d.action).ToArray();

    /// <summary>Where the bindings are kept. Tests point this somewhere else.</summary>
    internal static string FilePath = "user://controls.cfg";

    static Dictionary<string, long[]> _bound = DefaultBindings();

    static long[] Slots(Key main, Key alt, JoyButton pad) => new[] { (long)main, (long)alt, (long)pad };
    static Dictionary<string, long[]> DefaultBindings() => Defaults.ToDictionary(d => d.action, d => (long[])d.slots.Clone());

    /// <summary>Sets the actions up from the player's saved bindings, or the defaults.</summary>
    public static void Register()
    {
        _bound = Load() ?? DefaultBindings();
        Apply();
    }

    /// <summary>The key or button in a slot (a Key, or a JoyButton for Pad).</summary>
    public static long Bound(string action, int slot) => _bound[action][slot];

    /// <summary>
    /// Puts a key or button in a slot and saves. If another slot had it, that slot gets this one's old key, so
    /// nothing is bound twice and no action is ever left without a key.
    /// </summary>
    public static void Bind(string action, int slot, long code)
    {
        long old = _bound[action][slot];
        if (old == code) return;
        foreach (var slots in _bound.Values)
            for (int s = 0; s < SlotCount; s++)
                if (s == Pad == (slot == Pad) && slots[s] == code) slots[s] = old;
        _bound[action][slot] = code;
        Apply();
        Save();
    }

    public static void ResetToDefaults()
    {
        _bound = DefaultBindings();
        Apply();
        Save();
    }

    static void Apply()
    {
        foreach (var (action, slots) in _bound)
        {
            if (InputMap.HasAction(action)) InputMap.ActionEraseEvents(action);
            else InputMap.AddAction(action);
            foreach (int s in new[] { MainKey, AltKey })
                if (slots[s] != Empty) InputMap.ActionAddEvent(action, new InputEventKey { PhysicalKeycode = (Key)slots[s] });
            // Device -1: any gamepad, not just the first.
            InputMap.ActionAddEvent(action, new InputEventJoypadButton { ButtonIndex = (JoyButton)slots[Pad], Device = -1 });
        }
    }

    static void Save()
    {
        var file = new ConfigFile();
        foreach (var (action, slots) in _bound)
        {
            file.SetValue(action, "key", slots[MainKey]);
            file.SetValue(action, "alternate", slots[AltKey]);
            file.SetValue(action, "gamepad", slots[Pad]);
        }
        var error = file.Save(FilePath);
        if (error != Error.Ok) GD.PushError($"Couldn't save the controls to {FilePath}: {error}");
    }

    /// <summary>The saved bindings, or null if there are none or the file is damaged (a gap or a double binding
    /// could leave the player unable to use the menus).</summary>
    static Dictionary<string, long[]>? Load()
    {
        var file = new ConfigFile();
        if (file.Load(FilePath) != Error.Ok) return null;
        var bound = new Dictionary<string, long[]>();
        foreach (var action in Actions)
        {
            long Value(string key) => file.GetValue(action, key, -1) is { VariantType: Variant.Type.Int } v ? v.AsInt64() : -1;
            bound[action] = new[] { Value("key"), Value("alternate"), Value("gamepad") };
        }
        var keys = bound.Values.SelectMany(s => new[] { s[MainKey], s[AltKey] }).Where(k => k != Empty).ToList();
        var pads = bound.Values.Select(s => s[Pad]).ToList();
        bool good = keys.All(k => Enum.IsDefined((Key)k)) && pads.All(b => b >= 0 && b < (long)JoyButton.Max)
            && keys.Distinct().Count() == keys.Count && pads.Distinct().Count() == pads.Count
            && bound.Values.All(s => s[MainKey] != Empty || s[AltKey] != Empty);
        if (good) return bound;
        GD.PushWarning($"{FilePath} is damaged; using the default controls.");
        return null;
    }

    // ------------------------------------------------------------------ names for the screen

    public static string ActionName(string action) => action switch
    {
        Up => "Up", Down => "Down", Left => "Left", Right => "Right",
        Confirm => "Confirm", Cancel => "Cancel / Menu", Dash => "Dash", _ => action,
    };

    /// <summary>What to call the key or button in a slot; keys are named as printed on this keyboard's layout.</summary>
    public static string SlotName(string action, int slot)
    {
        long code = Bound(action, slot);
        if (slot == Pad) return PadName((JoyButton)code);
        if (code == Empty) return "-";
        var key = (Key)code;
        if (DisplayServer.GetName() != "headless" && DisplayServer.KeyboardGetKeycodeFromPhysical(key) is var printed and not Key.None)
            key = printed;
        return key switch
        {
            Key.KpEnter => "Num Enter",
            Key.Pageup => "Page Up",
            Key.Pagedown => "Page Down",
            _ => OS.GetKeycodeString(key).Replace("Kp ", "Num "),
        };
    }

    static string PadName(JoyButton button) => button switch
    {
        JoyButton.DpadUp => "D-Pad Up", JoyButton.DpadDown => "D-Pad Down",
        JoyButton.DpadLeft => "D-Pad Left", JoyButton.DpadRight => "D-Pad Right",
        JoyButton.LeftShoulder => "LB", JoyButton.RightShoulder => "RB",
        JoyButton.LeftStick => "L Stick", JoyButton.RightStick => "R Stick",
        JoyButton.A or JoyButton.B or JoyButton.X or JoyButton.Y or JoyButton.Back or JoyButton.Start or JoyButton.Guide => button.ToString(),
        _ => $"Button {(int)button}",
    };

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
