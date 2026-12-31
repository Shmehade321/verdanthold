using Godot;
namespace Verdanthold;

/// <summary>Rebindable controls. Mouse buttons are stored as negative numbers.</summary>
public static class Keys
{
    public static readonly (string id, string name, int def)[] All = { ("forward", "Move forward", (int)Key.W), ("back", "Move back", (int)Key.S), ("left", "Move left", (int)Key.A), ("right", "Move right", (int)Key.D), ("jump", "Jump / fly up (double tap to fly)", (int)Key.Space), ("sneak", "Sneak / fly down", (int)Key.Shift), ("sprint", "Sprint", (int)(OperatingSystem.IsMacOS() ? Key.Alt : Key.Ctrl)) /* a Mac turns Ctrl and click into a right click */, ("inventory", "Inventory", (int)Key.E), ("break", "Break", -1), ("place", "Place / use", -2), ("pick", "Pick block", -3), ("rotate", "Rotate furniture", (int)Key.R), ("zoom", "Zoom", (int)Key.C), ("view", "Change view", (int)Key.F5), ("undo", "Undo last edit", (int)Key.Z), ("redo", "Redo", (int)Key.Y), ("chat", "Commands", (int)Key.T), ("map", "Map", (int)Key.M), ("photo", "Photo mode", (int)Key.P), ("tool", "Builder tools", (int)Key.B), ("debug", "Show details", (int)Key.F3), ("hud", "Hide interface", (int)Key.F1), ("shot", "Save screenshot", (int)Key.F2), ("full", "Fullscreen", (int)Key.F11) };
    public static readonly Dictionary<string, int> Map = All.ToDictionary(k => k.id, k => k.def); static readonly HashSet<int> fake = new();
    public static void Fake(string id, bool on) { if (on) fake.Add(Map[id]); else fake.Remove(Map[id]); }
    public static void ClearFake() => fake.Clear();
    public static bool Down(string id) { int c = Map[id]; if (fake.Contains(c)) return true; return c < 0 ? !Touch.On /* a finger also counts as the left button */ && Input.IsMouseButtonPressed((MouseButton)(-c)) : Input.IsPhysicalKeyPressed((Key)c); }
    public static string Name(string id) => Touch.On ? Touch.Name(id) : NameOf(Map[id]);
    public static string NameOf(int c) => c < 0 ? c switch { -1 => "Left click", -2 => "Right click", -3 => "Middle click", _ => "Mouse " + -c } : OS.GetKeycodeString(DisplayServer.KeyboardGetKeycodeFromPhysical((Key)c)) is { Length: > 0 } n ? n : ((Key)c).ToString();
    public static float Axis(string p, string n) => (Down(p) ? 1 : 0) - (Down(n) ? 1 : 0);
    public static int Code(InputEvent e) => e switch { InputEventKey k => (int)k.PhysicalKeycode, InputEventMouseButton m => -(int)m.ButtonIndex, _ => 0 };
    public static bool Is(InputEvent e, string id) => e.IsPressed() && !e.IsEcho() && Code(e) == Map[id];
    public static string Label(int c) => c switch { -1 => "Left mouse", -2 => "Right mouse", -3 => "Middle mouse", < 0 => "Mouse " + -c, _ => OS.GetKeycodeString((Key)c) }; public static string Label(string id) => Label(Map[id]);
}
