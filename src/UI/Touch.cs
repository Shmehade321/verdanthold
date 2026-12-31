using Godot;
namespace Verdanthold;

/// <summary>Playing with fingers: a stick on the left, looking around anywhere else, and buttons that press the same controls as the keys do.</summary>
public sealed partial class Touch : Control
{
    /// <summary>True on phones and tablets. Start with --touch to try it with a mouse on a computer.</summary>
    public static bool On; public static Vector2 Stick;
    public Game G; bool more; double t, safeAt; Rect2 safe; Vector2 safeSize; int drawn;
    sealed class Finger { public string Id; public bool Move, Look; public Vector2 From, At; public double Since; public float Far; }
    readonly Dictionary<int, Finger> fingers = new(); const float Ring = 62, Hold = .32f, Slip = 14;
    // icons on a 24 x 24 grid: points of a line, lines split by |
    static readonly Dictionary<string, Vector2[][]> icons = new()
    {
        ["menu"] = L("8,6 8,18|16,6 16,18"), ["map"] = L("3,6 9,4 15,6 21,4 21,18 15,20 9,18 3,20 3,6|9,4 9,18|15,6 15,20"), ["undo"] = L("9,5 4,10 9,15|4,10 15,10 19,12 20,16 18,19"), ["redo"] = L("15,5 20,10 15,15|20,10 9,10 5,12 4,16 6,19"),
        ["tool"] = L("4,8 4,4 8,4|16,4 20,4 20,8|20,16 20,20 16,20|8,20 4,20 4,16|9,12 15,12|12,9 12,15"), ["more"] = L("5,11 5,13|12,11 12,13|19,11 19,13"), ["view"] = L("2,12 7,7 12,5 17,7 22,12 17,17 12,19 7,17 2,12|12,9 15,12 12,15 9,12 12,9"), ["photo"] = L("3,8 8,8 10,5 14,5 16,8 21,8 21,19 3,19 3,8|12,10 15,13 12,16 9,13 12,10"),
        ["chat"] = L("5,7 10,12 5,17|12,18 19,18"), ["jump"] = L("5,14 12,7 19,14"), ["sneak"] = L("5,10 12,17 19,10"), ["rotate"] = L("19,8 15,5 10,5 6,8 5,12 7,17 12,19 17,17|19,3 19,8 14,8"), ["pick"] = L("12,3 12,8|12,16 12,21|3,12 8,12|16,12 21,12|11,12 13,12"),
        ["break"] = L("4,9 8,5 14,4 19,7|13,8 5,20|19,7 20,11"), ["place"] = L("12,3 20,7 20,16 12,21 4,16 4,7 12,3|4,7 12,12 20,7|12,12 12,21"), ["shot"] = L("12,4 18,6 20,12 18,18 12,20 6,18 4,12 6,6 12,4"), ["leave"] = L("6,6 18,18|18,6 6,18"), ["inventory"] = L("4,4 10,4 10,10 4,10 4,4|14,4 20,4 20,10 14,10 14,4|4,14 10,14 10,20 4,20 4,14|14,14 20,14 20,20 14,20 14,14")
    };
    static Vector2[][] L(string s) => s.Split('|').Select(l => l.Split(' ').Select(p => { var q = p.Split(','); return new Vector2(int.Parse(q[0]), int.Parse(q[1])); }).ToArray()).ToArray();
    static readonly Dictionary<string, string> names = new() { ["menu"] = "Menu", ["tool"] = "Build", ["break"] = "Break", ["place"] = "Place", ["jump"] = "Jump", ["sneak"] = "Down", ["rotate"] = "Turn", ["pick"] = "Pick", ["photo"] = "Photo", ["map"] = "Map", ["undo"] = "Undo", ["inventory"] = "Items" };
    public static string Name(string id) => names.GetValueOrDefault(id, id);
    /// <summary>Puts help that speaks of a mouse into words for a touch screen.</summary>
    public static string Words(string s)
    {
        if (!On || s == null) return s; foreach (var (a, b) in new[] { (", Esc leaves", ""), (", Esc stops", ", Build stops"), ("Left click", "Break"), ("left click", "Break"), ("Right click", "Place"), ("right click", "Place"), ("Hold sneak", "Hold Down") }) s = s.Replace(a, b); return s;
    }
    /// <summary>Makes a page fit a small screen by drawing it smaller, never larger.</summary>
    public static void Fit(Control page, Vector2 room)
    {
        if (!On || page == null) return; var want = Vector2.One; foreach (var c in page.GetChildren()) if (c is Control k && !k.IsQueuedForDeletion() && !k.TopLevel) want = want.Max(k.GetCombinedMinimumSize()); var pad = new Vector2(24, 20); float s = Math.Min(1, Math.Min((room.X - pad.X) / want.X, (room.Y - pad.Y) / want.Y)); if (page.AnchorRight != 0) page.SetAnchorsPreset(LayoutPreset.TopLeft); page.Position = Vector2.Zero; page.Scale = new(s, s); page.Size = room / s;
    }
    /// <summary>The part of the page that no notch or rounded corner covers, in page units.</summary>
    public static Rect2 Safe(Control c)
    {
        var v = c.GetViewportRect().Size; var w = DisplayServer.WindowGetSize(); if (w.X <= 0 || w.Y <= 0 || !OS.HasFeature("mobile")) return new(Vector2.Zero, v); var a = (Rect2)DisplayServer.GetDisplaySafeArea(); var k = v / w; var r = new Rect2(a.Position * k, a.Size * k).Intersection(new(Vector2.Zero, v)); return r.Size.X < v.X / 2 || r.Size.Y < v.Y / 2 ? new(Vector2.Zero, v) : r;
    }
    /// <summary>Slides a page up while the on-screen keyboard would cover the box being typed in.</summary>
    public static void Lift(CanvasLayer l, double dt)
    {
        if (!On || l == null) return; float want = 0; var f = l.GetViewport().GuiGetFocusOwner(); if (f is LineEdit or TextEdit && l.IsAncestorOf(f)) { float k = l.GetViewport().GetVisibleRect().Size.Y / Math.Max(1, DisplayServer.WindowGetSize().Y), kb = DisplayServer.VirtualKeyboardGetHeight() * k; if (kb > 0) want = Math.Max(0, f.GetGlobalRect().End.Y + 16 - (l.GetViewport().GetVisibleRect().Size.Y - kb)); } l.Offset = new(0, Mathf.MoveToward(l.Offset.Y, -want, (float)dt * 2400));
    }

    bool Active => On && G.Ready2 && !G.Demo && (G.Photo || !G.Hud.Busy);
    public override void _Ready() { MouseFilter = MouseFilterEnum.Ignore; Ui.Full(this); }
    IEnumerable<(string id, Vector2 at, float r)> Buttons()
    {
        float r = safe.End.X, b = Base, l = safe.Position.X + 40, top = safe.Position.Y + 38;
        if (G.Photo) { b = safe.End.Y; yield return ("shot", new(r - 60, b - 46), 36); yield return ("leave", new(l, top), 28); yield return ("jump", new(r - 140, b - 40), 30); yield return ("sneak", new(r - 212, b - 40), 30); yield break; }
        yield return ("menu", new(l, top), 28); yield return ("map", new(l + 66, top), 28); yield return ("tool", new(l + 132, top), 28); yield return ("undo", new(l + 198, top), 28); yield return ("more", new(l + 264, top), 28);
        if (more) { yield return ("redo", new(l + 198, top + 66), 28); yield return ("view", new(l + 132, top + 66), 28); yield return ("photo", new(l + 66, top + 66), 28); yield return ("chat", new(l, top + 66), 28); }
        yield return ("place", new(r - 66, b - 72), 42); yield return ("break", new(r - 164, b - 52), 36); yield return ("jump", new(r - 58, b - 172), 36);
        var p = G.P; if (p.Fly || p.InWater || p.Climb || p.Riding != null || p.Ground) yield return ("sneak", new(r - 146, b - 138), 30);
        if (G.Held?.Kind == Kind.Furniture || G.Edit.Preview) yield return ("rotate", new(r - 54, b - 262), 30); else if (G.Look.Any) yield return ("pick", new(r - 54, b - 262), 28);
        var h = Bar(); yield return ("inventory", new(h.End.X + 40, h.GetCenter().Y), 28);
    }
    /// <summary>The buttons on screen, for the checks.</summary>
    public (string id, Vector2 at, float r)[] Circles() => Buttons().ToArray();
    public Vector2 Where(string id) => Buttons().First(b => b.id == id).at;
    /// <summary>Where the hotbar is drawn.</summary>
    public Rect2 Bar() => Hud.Bar(Size.X, safe);
    /// <summary>The line that the stick and the buttons stand on: the bottom of the screen, or the top of the hotbar where there is no room beside it.</summary>
    float Base => safe.End.X - 207 < Bar().End.X + 75 || safe.Position.X + 120 + Ring > Bar().Position.X - 6 ? Bar().Position.Y - 6 : safe.End.Y;
    string Hit(Vector2 p) { string id = null; float best = 1e9f; foreach (var (i, at, r) in Buttons()) { float d = at.DistanceTo(p); if (d < r + 7 && d < best) { best = d; id = i; } } return id; }
    Vector2 Here(Vector2 p) => GetGlobalTransformWithCanvas().AffineInverse() * p;
    public override void _UnhandledInput(InputEvent e)
    {
        if (e is not InputEventScreenTouch { Pressed: true } s || !Active) return; var p = Here(s.Position); GetViewport().SetInputAsHandled(); Drop(s.Index); var f = new Finger { From = p, At = p, Since = t, Id = Hit(p) }; fingers[s.Index] = f;
        if (f.Id != null) { Press(f.Id); return; }
        if (!G.Photo && Bar() is var b && b.HasPoint(p)) { G.Slot = Math.Clamp((int)((p.X - b.Position.X) / Hud.Cell), 0, 8); G.Hud.Refresh(); f.Id = ""; return; }
        if (p.X < Size.X * .4f && p.Y > Size.Y * .3f && !fingers.Values.Any(x => x.Move)) f.Move = true; else f.Look = true;
    }
    public override void _Input(InputEvent e)
    {
        if (e is InputEventScreenDrag d && fingers.TryGetValue(d.Index, out var f))
        {
            var p = Here(d.Position); var by = p - f.At; f.At = p; f.Far = Math.Max(f.Far, p.DistanceTo(f.From)); GetViewport().SetInputAsHandled();
            if (f.Move) { var v = (p - f.From) / Ring; Stick = v.LengthSquared() > 1 ? v.Normalized() : v.Length() < .12f ? Vector2.Zero : v; Stick.Y = -Stick.Y; Keys.Fake("sprint", v.Y < -1.35f && Math.Abs(v.X) < 1.2f); } else if (f.Id != "" && (f.Look || f.Far > Slip)) G.LookBy(by * 1.9f);
        }
        else if (e is InputEventScreenTouch { Pressed: false } s && fingers.TryGetValue(s.Index, out var g)) { bool tap = g.Look && g.Id == null && g.Far < Slip && t - g.Since < Hold && Active && !s.Canceled; Drop(s.Index); if (tap && !G.Photo) G.Act("place"); GetViewport().SetInputAsHandled(); }
    }
    void Press(string id)
    {
        if (id == "more") { more = !more; return; } if (id == "menu") { G.Hud.OpenPause(); return; } if (id == "shot") { G.Screenshot(); return; } if (id == "leave") { G.SetPhoto(false); return; }
        bool hold = id is "jump" or "sneak" or "break" or "place"; if (hold) Keys.Fake(id, true); if (!G.Photo && id != "sneak") G.Act(id); if (id is "view" or "photo" or "chat") more = false;
    }
    void Drop(int i) { if (!fingers.Remove(i, out var f)) return; if (f.Move) { Stick = Vector2.Zero; Keys.Fake("sprint", false); } if (f.Id is "jump" or "sneak" or "break" or "place" && !fingers.Values.Any(o => o.Id == f.Id)) Keys.Fake(f.Id, false); }
    /// <summary>Whether this is a new press of the phone's Back button. Android tells every node about a press twice in one frame.</summary>
    public static bool Back(ref ulong last) { var now = Engine.GetProcessFrames(); if (now == last) return false; last = now; return true; }
    void DropAll() { foreach (var i in fingers.Keys.ToArray()) Drop(i); }
    public override void _Process(double dt)
    {
        t += dt; Visible = Active; if (t >= safeAt || Size != safeSize) { safeAt = t + .5; safeSize = Size; safe = Safe(this); } if (!Active) { DropAll(); return; }
        if (!G.Photo) foreach (var f in fingers.Values) if (f.Look && f.Id == null && f.Far < Slip && t - f.Since > Hold) { f.Id = "break"; Input.VibrateHandheld(18); Keys.Fake("break", true); G.Act("break"); break; }
        var h = new HashCode(); h.Add(Stick); h.Add(Size); h.Add(G.Hud.Clean); h.Add(G.Edit.Mode); foreach (var b in Buttons()) h.Add(b); foreach (var f in fingers.Values) { h.Add(f.Id); h.Add(f.Move); h.Add(f.From); } if (h.ToHashCode() is var now && now != drawn) { drawn = now; QueueRedraw(); }
    }
    public override void _ExitTree() => DropAll();
    public override void _Draw()
    {
        if (!Active || G.Hud.Clean) return; var mv = fingers.Values.FirstOrDefault(f => f.Move); var c = mv?.From ?? new Vector2(safe.Position.X + 120, (G.Photo ? safe.End.Y : Base) - 116); float a = mv != null ? .5f : .22f; DrawCircle(c, Ring, new(.04f, .055f, .045f, a * .7f)); DrawArc(c, Ring, 0, Mathf.Tau, 48, new(1, 1, 1, a), 1.6f, true); DrawCircle(c + new Vector2(Stick.X, -Stick.Y) * Ring * .72f, 25, new(Ui.Ink.R, Ui.Ink.G, Ui.Ink.B, a + .1f), true, -1, true);
        foreach (var (id, at, r) in Buttons())
        {
            bool on = fingers.Values.Any(f => f.Id == id) || id == "more" && more || id == "tool" && G.Edit.Mode; DrawCircle(at, r, on ? new(.30f, .27f, .14f, .85f) : new(.04f, .055f, .045f, .52f), true, -1, true); DrawArc(at, r, 0, Mathf.Tau, 40, on ? Ui.Accent : new(1, 1, 1, .26f), 1.5f, true); float k = r * 1.05f / 24;
            foreach (var l in icons[id]) DrawPolyline(l.Select(q => at + (q - new Vector2(12, 12)) * k).ToArray(), on ? Ui.Accent : new(Ui.Ink.R, Ui.Ink.G, Ui.Ink.B, .92f), 2.1f, true);
        }
    }
}
