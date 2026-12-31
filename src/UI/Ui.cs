using Godot;
namespace Verdanthold;

/// <summary>Shared look of every menu: dark moss glass, warm brass accents, one font family.</summary>
public static class Ui
{
    public static readonly Color Panel = new(.050f, .066f, .055f, .93f), Panel2 = new(.095f, .120f, .100f, .92f), Line = new(.62f, .56f, .40f, .22f), Ink = new(.945f, .935f, .895f), Dim = new(.70f, .71f, .66f), Accent = new(.925f, .710f, .345f), Moss = new(.33f, .47f, .29f); public static FontFile Body, Head; static Theme theme;
    public static StyleBoxFlat Box(Color c, int r = 8, int m = 10, Color? line = null) { var s = new StyleBoxFlat { BgColor = c, AntiAliasing = true }; s.SetCornerRadiusAll(r); s.SetContentMarginAll(m); if (line is { } l) { s.BorderColor = l; s.SetBorderWidthAll(1); } return s; }
    public static Theme Theme
    {
        get
        {
            if (theme != null) return theme; Body = GD.Load<FontFile>("res://assets/fonts/Barlow-Medium.ttf"); Head = GD.Load<FontFile>("res://assets/fonts/BarlowCondensed-SemiBold.ttf"); var t = theme = new Theme { DefaultFont = Body, DefaultFontSize = 16 };
            foreach (var k in new[] { "Button", "OptionButton", "CheckButton" }) { t.SetStylebox("normal", k, Box(new(.145f, .180f, .150f, .96f), 7, 9, new Color(1, 1, 1, .055f))); t.SetStylebox("hover", k, Box(new(.17f, .215f, .165f, .97f), 7, 9, Accent * new Color(1, 1, 1, .55f))); t.SetStylebox("pressed", k, Box(new(.30f, .27f, .14f, 1), 7, 9, Accent)); t.SetStylebox("hover_pressed", k, Box(new(.33f, .30f, .16f, 1), 7, 9, Accent)); t.SetStylebox("disabled", k, Box(new(.08f, .09f, .08f, .5f), 7, 9)); t.SetStylebox("focus", k, Box(Colors.Transparent, 7, 9, Accent)); t.SetColor("font_color", k, Ink); t.SetColor("font_hover_color", k, Colors.White); t.SetColor("font_pressed_color", k, Accent); t.SetColor("font_hover_pressed_color", k, Accent); t.SetColor("font_disabled_color", k, Dim * new Color(1, 1, 1, .5f)); t.SetColor("font_focus_color", k, Colors.White); }
            t.SetStylebox("panel", "PanelContainer", Box(Panel, 12, 18, Line)); t.SetStylebox("normal", "LineEdit", Box(new(.02f, .028f, .022f, .95f), 7, 9, Line)); t.SetStylebox("focus", "LineEdit", Box(Colors.Transparent, 7, 9, Accent)); t.SetColor("font_color", "LineEdit", Ink); t.SetColor("font_placeholder_color", "LineEdit", Dim * new Color(1, 1, 1, .7f)); t.SetColor("font_color", "Label", Ink); t.SetStylebox("panel", "TooltipPanel", Box(new(.03f, .04f, .033f, .97f), 6, 8, Line)); t.SetColor("font_color", "TooltipLabel", Ink); t.SetFontSize("font_size", "TooltipLabel", 15); t.SetStylebox("panel", "PopupMenu", Box(Panel, 8, 8, Line)); t.SetStylebox("hover", "PopupMenu", Box(new(.30f, .27f, .14f, 1), 5, 4)); t.SetColor("font_color", "PopupMenu", Ink);
            var gr = Box(new(.16f, .19f, .165f, 1), 4, 0); gr.ContentMarginTop = gr.ContentMarginBottom = 3; t.SetStylebox("slider", "HSlider", gr); var ga = Box(Accent, 4, 0); ga.ContentMarginTop = ga.ContentMarginBottom = 3; t.SetStylebox("grabber_area", "HSlider", ga); t.SetStylebox("grabber_area_highlight", "HSlider", ga); var im = Image.CreateEmpty(18, 18, false, Image.Format.Rgba8); for (int y = 0; y < 18; y++) for (int x = 0; x < 18; x++) { float d = new Vector2(x - 8.5f, y - 8.5f).Length(); im.SetPixel(x, y, new(Ink.R, Ink.G, Ink.B, Math.Clamp(8.5f - d, 0, 1))); } var kn = ImageTexture.CreateFromImage(im); foreach (var g in new[] { "grabber", "grabber_highlight", "grabber_disabled" }) t.SetIcon(g, "HSlider", kn);
            var sb = Box(new(.0f, .0f, .0f, .25f), 4, 0); sb.ContentMarginLeft = sb.ContentMarginRight = 4; t.SetStylebox("scroll", "VScrollBar", sb); foreach (var g in new[] { "grabber", "grabber_highlight", "grabber_pressed" }) t.SetStylebox(g, "VScrollBar", Box(new(.55f, .50f, .36f, g == "grabber" ? .6f : .95f), 4, 0)); return t;
        }
    }
    public static Label Text(string s, int size = 16, Color? c = null, bool head = false) { var l = new Label { Text = Touch.Words(s) }; l.AddThemeFontSizeOverride("font_size", size); if (c is { } k) l.AddThemeColorOverride("font_color", k); if (head) l.AddThemeFontOverride("font", Head); return l; }
    public static Button Btn(string s, Action a, int w = 0, string tip = null) { var b = new Button { Text = s, CustomMinimumSize = new(w, 40), TooltipText = tip ?? "", MouseDefaultCursorShape = Control.CursorShape.PointingHand, MouseFilter = Touch.On ? Control.MouseFilterEnum.Pass : Control.MouseFilterEnum.Stop /* a list scrolls when a finger drags its buttons */ }; b.Pressed += () => { Game.I?.Audio.Ui("ui", .35f); a(); }; return b; }
    public static T Full<T>(T c) where T : Control { c.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect); return c; }
    public static VBoxContainer V(int gap, params Control[] k) { var b = new VBoxContainer(); b.AddThemeConstantOverride("separation", gap); foreach (var i in k) b.AddChild(i); return b; }
    public static HBoxContainer H(int gap, params Control[] k) { var b = new HBoxContainer(); b.AddThemeConstantOverride("separation", gap); foreach (var i in k) b.AddChild(i); return b; }
    public static PanelContainer Card(Control c, Vector2 min = default) { var p = new PanelContainer { CustomMinimumSize = min }; p.AddChild(c); return p; }
    public static CenterContainer Center(Control c) { var p = Full(new CenterContainer()); p.AddChild(c); return p; }
    public static Control Grow(Control c) { c.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill; return c; }
    public static ColorRect Shade(float a) => Full(new ColorRect { Color = new(.01f, .016f, .012f, a) });
}
/// <summary>A grid of item squares drawn in one go, so thousands of items cost nothing.</summary>
public sealed partial class Slots : Control
{
    public Func<int, Item> At; public int Count, Cols = 9, Cell = 58, Selected = -1; public Action<int, InputEventMouseButton> Click; public int Hover = -1; public bool Frame = true, Label; public Func<int, string> Num;
    public Slots() { MouseFilter = MouseFilterEnum.Pass; MouseExited += () => { Hover = -1; QueueRedraw(); }; TextureFilter = TextureFilterEnum.LinearWithMipmaps; } public void Refresh(int n) { Count = n; CustomMinimumSize = new(Cols * Cell, Math.Max(1, (n + Cols - 1) / Cols) * Cell); QueueRedraw(); }
    static readonly StyleBoxFlat a = Ui.Box(new(.255f, .295f, .262f, .90f), 7, 10, new Color(1, 1, 1, .035f)), h = Ui.Box(new(.25f, .30f, .23f, .95f), 7, 10, new(.92f, .71f, .34f, .5f)), s = Ui.Box(new(.29f, .26f, .13f, .95f), 7, 10, Ui.Accent); static Slots() { s.SetBorderWidthAll(2); }
    Vector2 down; int Pos(Vector2 p) { int x = (int)(p.X / Cell), y = (int)(p.Y / Cell); int i = y * Cols + x; return p.X < 0 || p.Y < 0 || x >= Cols || i >= Count ? -1 : i; }
    public override void _GuiInput(InputEvent e) { if (e is InputEventMouseMotion m) { int i = Pos(m.Position); if (i != Hover) { Hover = i; QueueRedraw(); } } else if (Touch.On && e is InputEventMouseButton { ButtonIndex: MouseButton.Left } t) { if (t.Pressed) down = t.GlobalPosition; else if (t.GlobalPosition.DistanceTo(down) < 14 && Pos(t.Position) is >= 0 and var k) Click?.Invoke(k, t); } /* a finger may start to scroll here */ else if (e is InputEventMouseButton { Pressed: true } b && b.ButtonIndex is MouseButton.Left or MouseButton.Right or MouseButton.Middle) { int i = Pos(((InputEventMouseButton)e).Position); if (i >= 0) { Click?.Invoke(i, (InputEventMouseButton)e); AcceptEvent(); } } }
    public override string _GetTooltip(Vector2 at) { int i = Pos(at); return i < 0 ? "" : At(i)?.Name ?? ""; }
    public override void _Draw()
    {
        var clip = GetParentOrNull<ScrollContainer>(); int y0 = 0, y1 = (Count + Cols - 1) / Cols; if (clip != null) { y0 = Math.Max(0, clip.ScrollVertical / Cell - 1); y1 = Math.Min(y1, (int)((clip.ScrollVertical + clip.Size.Y) / Cell) + 2); }
        for (int i = y0 * Cols; i < Math.Min(Count, y1 * Cols); i++) { var r = new Rect2(i % Cols * Cell + 2, i / Cols * Cell + 2, Cell - 4, Cell - 4); DrawStyleBox(i == Selected ? s : i == Hover ? h : a, r); var it = At(i); if (it != null) { if (!Label) Icons.Draw(this, it, r.Grow(-3)); else { int fs = Cell > 100 ? 15 : 13; float q = Cell - 4 - (Cell > 100 ? 38 : 32); Icons.Draw(this, it, new Rect2(r.Position.X + (r.Size.X - q) / 2, r.Position.Y + 3, q, q)); int ln = Ui.Body.GetStringSize(it.Name, fontSize: fs).X > r.Size.X - 6 ? 2 : 1; DrawMultilineString(Ui.Body, r.Position + new Vector2(3, r.Size.Y - (ln == 2 ? fs + 6 : 7)), it.Name, HorizontalAlignment.Center, r.Size.X - 6, fs, 2, modulate: i == Hover || i == Selected ? Ui.Ink : new Color(.80f, .82f, .76f)); } } if (Num?.Invoke(i) is { } n) DrawString(Ui.Body, r.Position + new Vector2(5, 14), n, fontSize: 11, modulate: Ui.Dim); }
    }
}
