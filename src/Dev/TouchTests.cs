using Godot;
namespace Verdanthold;

public sealed partial class Probe
{
    /// <summary>Sends real touch events through the window and checks what the player does.</summary>
    async Task TouchAll()
    {
        float scale = Settings.D.Ui; bool was = Touch.On; Touch.On = true; Main.ApplyUi(GetWindow()); var pad = new Touch { G = G }; G.Hud.AddChild(pad); G.Hud.CloseAll(); await Frames(3); var P = G.P; var o = new Vector3(40.5f, gy + 1, 40.5f); P.Fly = false; P.Position = o; P.Vel = Vector3.Zero; P.Yaw = 0; P.Pitch = 0; await Secs(.5);
        Vector2 To(Vector2 p) => pad.GetGlobalTransformWithCanvas() * p; var size = pad.Size;
        void Put(int i, Vector2 p, bool on) => GetViewport().PushInput(new InputEventScreenTouch { Index = i, Position = To(p), Pressed = on }, true); void Slide(int i, Vector2 p) => GetViewport().PushInput(new InputEventScreenDrag { Index = i, Position = To(p) }, true);
        string[] Over(Rect2 r) => pad.Circles().Where(b => b.at.DistanceTo(b.at.Clamp(r.Position, r.End)) < b.r).Select(b => b.id).ToArray(); // buttons that touch a rectangle
        async Task Tap(string id, double s = .06) { var p = pad.Where(id); Put(5, p, true); await Secs(s); Put(5, p, false); await Frames(2); }
        try
        {
            var st = new Vector2(130, size.Y - 130); Put(0, st, true); Slide(0, st + new Vector2(0, -55)); await Secs(1); float walked = o.Z - P.Position.Z; Check("stick walks forward", walked > 2, $"{walked:0.0} m"); bool ran = P.Sprint; Slide(0, st + new Vector2(0, -110)); await Secs(.2); Check("pushing far runs", !ran && P.Sprint);
            float yaw = P.Yaw; var m = size * new Vector2(.6f, .4f); Put(1, m, true); Slide(1, m + new Vector2(100, 0)); await Frames(2); Check("second finger looks around while walking", P.Yaw < yaw - .2f && Touch.Stick.Y > .9f, $"{P.Yaw - yaw:0.00}"); Put(1, m, false); Put(0, st, false); await Secs(.6); Check("letting go stops", Touch.Stick == Vector2.Zero && !Keys.Down("sprint") && new Vector2(P.Vel.X, P.Vel.Z).Length() < .1f);
            float y = P.Position.Y; Put(2, pad.Where("jump"), true); await Secs(.2); Check("jump button", P.Position.Y > y + .5f); Put(2, pad.Where("jump"), false); await Secs(.8); await Tap("jump"); await Tap("jump"); Check("two taps on jump fly", P.Fly); P.Fly = false; await Secs(.8);
            P.Position = o; P.Yaw = 0; P.Pitch = -.7f; G.Slot = 0; G.Hot[0] = "brick"; await Secs(.3); var c = G.Look.Cell + G.Look.Normal; Put(3, m, true); await Secs(.08); Put(3, m, false); await Secs(.1); Check("tap places a block", W.Get(c) == B("brick")); Put(3, m, true); await Secs(.45); Put(3, m, false); await Secs(.1); Check("holding breaks it", W.Get(c) == 0); Check("nothing stays pressed", !Keys.Down("break") && !Keys.Down("place"));
            void Mouse(bool on) => Input.ParseInputEvent(new InputEventMouseButton { ButtonIndex = MouseButton.Left, Pressed = on, Position = To(m), GlobalPosition = To(m) }); // a phone also reports a finger as the left mouse button
            Mouse(true); await Frames(3); Check("a finger is not a mouse button", Input.IsMouseButtonPressed(MouseButton.Left) && !Keys.Down("break")); Mouse(false); await Frames(3);
            await Tap("place"); Check("place button", W.Get(c) == B("brick")); await Tap("undo"); Check("undo button", W.Get(c) == 0); var bar = new Vector2(size.X / 2 + Hud.Cell * 2, size.Y - 40); Put(4, bar, true); Put(4, bar, false); Check("hotbar slot by touch", G.Slot == 6, $"{G.Slot}"); G.Slot = 0;
            await Tap("inventory"); Check("inventory button", G.Hud.InvOpen); Check("controls step aside", !pad.Visible); G.Hud.CloseTop(); await Frames(2); await Tap("menu"); Check("menu button", G.Hud.Screen is PauseScreen); G.Hud.CloseAll(); await Frames(2); await Tap("map"); Check("map button", G.Hud.MapOpen); G.Hud.CloseAll();
            foreach (var ui in new[] { 1f, 1.25f, 1.5f })
            {
                Settings.D.Ui = ui; Main.ApplyUi(GetWindow()); await Frames(4); var over = Over(pad.Bar().Grow(6)); Check($"buttons leave the hotbar free at {ui * 100:0}%", over.Length == 0, string.Join(",", over));
                G.SetPhoto(true); await Frames(4); over = Over(G.Hud.PhotoCard); Check($"photo buttons leave the panel free at {ui * 100:0}%", over.Length == 0, string.Join(",", over)); G.SetPhoto(false);
            }
            Settings.D.Ui = scale; Main.ApplyUi(GetWindow()); await Frames(4);
            G.Hot[0] = "brick"; P.Position = o; P.Yaw = 0; P.Pitch = -.7f; await Secs(.3); Put(6, pad.Where("break"), true); await Frames(2); Put(7, m, true); await Secs(.45); Put(7, m, false); await Frames(2); Check("a second finger does not end breaking", Keys.Down("break")); Put(6, pad.Where("break"), false); await Frames(2); Check("letting go of Break ends it", !Keys.Down("break"));
            var bp = G.Look.Cell; G.Edit.A = G.Edit.B = bp; G.Edit.Do("copy"); G.Edit.StartPreview(); Check("help for a blueprint names a button", Touch.Words("mirrors it, Esc stops").EndsWith("Build stops")); G.Act("tool"); Check("the Build button stops a blueprint", !G.Edit.Preview && G.Hud.Screen == null); G.Edit.Mode = false; G.Edit.A = G.Edit.B = null; await Frames(2);
            G.Hud.OpenInventory(); await Frames(2); for (int i = 0; i < 2; i++) G.Notification((int)NotificationWMGoBackRequest); Check("one press of Back closes one page", G.Hud.Screen == null); await Frames(2);
            foreach (var (n, open) in new (string, Action)[] { ("inventory", G.Hud.OpenInventory), ("builder tools", G.Hud.OpenTools), ("pause", G.Hud.OpenPause), ("map", G.Hud.OpenMap) }) { open(); await Frames(4); var page = G.Hud.Screen; var room = page.GetViewportRect().Size; bool fits = page.GetChildren().OfType<Control>().All(k => k.TopLevel || k.GetCombinedMinimumSize().X * page.Scale.X <= room.X && k.GetCombinedMinimumSize().Y * page.Scale.Y <= room.Y); Check($"{n} fits the screen", fits, $"scale {page.Scale.X:0.00}"); G.Hud.CloseAll(); }
        }
        finally { pad.QueueFree(); Touch.On = was; Settings.D.Ui = scale; Touch.Stick = Vector2.Zero; Main.ApplyUi(GetWindow()); G.Edit.Mode = false; G.Hud.CloseAll(); Keys.ClearFake(); await Frames(2); }
    }
}
