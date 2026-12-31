using Godot;
namespace Verdanthold;

/// <summary>Program entry: title screen over a live world, starting and leaving worlds, and the developer modes used by the build and test scripts.</summary>
public sealed partial class Main : Node3D
{
    public Dictionary<string, string> Args = new(); Game game; CanvasLayer ui; Control menu; Node3D pivot; double t; Control panel; public static Main I; Vector3 orbit;
    public override async void _Ready()
    {
        I = this; foreach (var a in OS.GetCmdlineUserArgs()) { var k = a.TrimStart('-').Split('=', 2); Args[k[0]] = k.Length > 1 ? k[1] : ""; }
        try
        {
            if (Has("art")) { ArtPack.Write(Args["art"]); GetTree().Quit(); return; } if (Has("phoneart")) { MobileArt.Run(Args["phoneart"]); GetTree().Quit(); return; }
            if (Has("plants")) { await PlantCards.Run(this, Args["plants"], Args["out"], Args.GetValueOrDefault("only")); GetTree().Quit(); return; } if (Has("pack")) { Packer.Run(Args["pack"]); GetTree().Quit(); return; } if (Has("models")) { ModelBuilder.Run(Args["models"], Args.GetValueOrDefault("only"), Args.GetValueOrDefault("part")); GetTree().Quit(); return; } if (Has("icons")) { await IconMaker.Run(this); GetTree().Quit(); return; }
        }
        catch (Exception e) { GD.PrintErr(e); GetTree().Quit(1); return; }
        if (!ArtPack.Load()) { OS.Alert("Art.pck is missing or damaged. Please install Verdanthold again.", "Verdanthold"); GetTree().Quit(1); return; }
        running = new System.Threading.Mutex(false, "VerdantholdRunning"); // the installer waits until this is gone
        bool phone = OS.HasFeature("mobile"); Touch.On = phone || Has("touch"); if (Touch.On && !phone) Input.EmulateTouchFromMouse = true; GetTree().QuitOnGoBack = false; bool probe = Has("probe"); Settings.Load(!probe); if (Args.TryGetValue("quality", out var q)) Settings.Preset(int.Parse(q)); if (Args.TryGetValue("viewdist", out var vd)) Settings.D.View = int.Parse(vd); if (probe) { Settings.D.Full = false; Settings.D.Vsync = false; Settings.D.Hints = false; Game.NoPause = true; } GetTree().AutoAcceptQuit = false; Settings.ApplyWindow(GetWindow()); ApplyUi(GetWindow()); GetWindow().SizeChanged += () => ApplyUi(GetWindow()); if (!Touch.On) GetWindow().MinSize = new(960, 600); Mats.Init(Settings.D.Textures); Items.Init(); if (probe) { Pace = Has("pace"); AddChild(new Probe { M = this }); if (Has("stall")) AddChild(new Stall()); return; } Title();
    }
    public static void ApplyUi(Window w) { var (high, wide, lo, hi) = Touch.On ? (600f, 1150f, .5f, 5f) : (900f, 1400f, .55f, 3f); w.ContentScaleFactor = Math.Clamp(Math.Min(w.Size.Y / high, w.Size.X / wide), lo, hi) * Settings.D.Ui; }
    public Game Play(SaveGame s, bool demo = false) { Drop(); game = new Game(); game.Setup(s, demo); game.Quit += () => CallDeferred(nameof(Title)); AddChild(game); return game; }
    void Drop() { home = false; if (game != null) { RemoveChild(game); game.Free(); game = null; GC.Collect(); } ui?.QueueFree(); ui = null; menu = null; panel = null; fadeIn = null; } // the page and the fade die with ui, so the next title must not touch them
    public void Title()
    {
        var info = new WorldInfo { Seed = 7, Name = "", Hour = 17.1f }; Play(new SaveGame(ProjectSettings.GlobalizePath("user://title")) { Info = info }, true); game.Sky.Hour = 17.1f; orbit = game.W.Gen.Spawn; orbit.Y = game.W.Gen.At((int)orbit.X, (int)orbit.Z).H; Input.MouseMode = Input.MouseModeEnum.Visible; ui = new CanvasLayer { Layer = 10 }; AddChild(ui); menu = Ui.Full(new Control { Theme = Ui.Theme }); ui.AddChild(menu); var g = new GradientTexture2D { Gradient = new Gradient { Colors = new[] { new Color(.02f, .03f, .024f, .86f), new Color(.02f, .03f, .024f, 0) }, Offsets = new[] { 0f, 1f } }, FillFrom = new(0, 0), FillTo = new(1, 0) }; var gr = new TextureRect { Texture = g, StretchMode = TextureRect.StretchModeEnum.Scale, ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize, MouseFilter = Control.MouseFilterEnum.Ignore }; menu.AddChild(gr); gr.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.LeftWide); gr.AnchorRight = .62f; gr.OffsetRight = 0; fadeIn = Ui.Full(new ColorRect { Color = new(.055f, .075f, .06f), MouseFilter = Control.MouseFilterEnum.Ignore }); Home(); ui.AddChild(fadeIn); LookForUpdate();
    }
    ColorRect fadeIn; System.Threading.Mutex running; bool home; ulong back;
    void Panel(Control c) { home = false; panel?.QueueFree(); panel = new MarginContainer(); panel.AddThemeConstantOverride("margin_left", Touch.On ? 32 + (int)Touch.Safe(menu).Position.X : 72); panel.AddThemeConstantOverride("margin_top", Touch.On ? 16 : 64); panel.AddThemeConstantOverride("margin_bottom", Touch.On ? 16 : 48); menu.AddChild(panel); panel.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.LeftWide); c.SizeFlagsVertical = Control.SizeFlags.ShrinkCenter; panel.AddChild(c); }
    void Home()
    {
        var l = SaveGame.List(); var v = Ui.V(10, Ui.Text("Verdanthold", 92, Ui.Ink, true), Ui.Text("Build anything. Furnish it. Live in it.", 20, Ui.Dim), new Control { CustomMinimumSize = new(0, 26) }); if (l.Count > 0) { var (d, i) = l[0]; var b = Ui.Btn("Continue  " + i.Name, () => Play(new SaveGame(d)), 330); v.AddChild(b); } if (Updater.Found != null) v.AddChild(Ui.Btn("Update to " + Updater.Found.Info.Version, () => Panel(Ui.Card(new UpdatePanel { U = Updater.Found, Back = Home })), 330)); v.AddChild(Ui.Btn("New world", NewWorld, 330)); if (l.Count > 0) v.AddChild(Ui.Btn("Worlds", Worlds, 330)); v.AddChild(Ui.Btn("Settings", () => { var c = Ui.Card(new SettingsPanel { G = game, Done = () => { Settings.Save(); Home(); } }); Panel(c); }, 330)); v.AddChild(Ui.Btn("Credits", Credits, 330)); v.AddChild(Ui.Btn("Report a problem", Report, 330)); if (!OS.HasFeature("mobile")) v.AddChild(Ui.Btn("Quit", () => GetTree().Quit(), 330)); foreach (var c in v.GetChildren()) if (c is Button b) { b.SizeFlagsHorizontal = Control.SizeFlags.ShrinkBegin; b.CustomMinimumSize = new(330, 46); b.AddThemeFontSizeOverride("font_size", 18); } Panel(v); home = true;
    }
    /// <summary>Asks once per start whether a newer version is out. Being offline is normal and says nothing.</summary>
    async void LookForUpdate()
    {
        if (Updater.Asked || !Settings.D.Updates || Has("probe") || OS.HasFeature("editor") || !OperatingSystem.IsWindows()) return; /* the installer is for Windows */ Updater.Asked = true; Updater.Tidy();
        try { var u = new Updater(); if (!await u.Check()) return; Updater.Found = u; if (home && IsInstanceValid(menu)) Home(); } catch (Exception e) { GD.Print("update check: ", e.Message); }
    }
    bool Has(string k) => Args.ContainsKey(k);
    void NewWorld()
    {
        var n = new LineEdit { Text = "My world", CustomMinimumSize = new(420, 42), MaxLength = 40 }; var s = new LineEdit { PlaceholderText = "Leave empty for a surprise", MaxLength = 40 }; bool flat = false, vil = true; Button Tg(string a, string b, Action<bool> f) { Button q = null; bool on = false; q = Ui.Btn(a, () => { on = !on; q.Text = on ? b : a; f(on); }); return q; } var c = Ui.V(9, Ui.Text("New world", 32, Ui.Ink, true), Ui.Text("Name", 15, Ui.Dim), n, Ui.Text("Seed, a word or a number", 15, Ui.Dim), s, Tg("Land: natural", "Land: flat building ground", x => flat = x), Tg("Villages: yes", "Villages: no", x => vil = !x), new Control { CustomMinimumSize = new(0, 8) }, Ui.Btn("Create", () => Create(n.Text, s.Text, flat, vil)), Ui.Btn("Back", Home)); Panel(Ui.Card(c)); if (!Touch.On) { n.GrabFocus(); n.SelectAll(); }
    }
    public static int SeedOf(string s) { s = s.Trim(); if (s == "") return Random.Shared.Next(1, 999999); if (int.TryParse(s, out var v)) return v; uint h = 2166136261; foreach (char c in s) h = (h ^ c) * 16777619; return (int)(h & 0x7fffffff); }
    public Game Create(string name, string seed, bool flat, bool vil, bool probe = false) { name = name.Trim() == "" ? "World" : name.Trim(); var safe = string.Concat(name.Select(c => char.IsLetterOrDigit(c) || c is ' ' or '-' ? c : '_')).Trim(); if (safe == "") safe = "world"; var root = probe ? ProjectSettings.GlobalizePath("user://probe") : SaveGame.Root; var d = $"{root}/{safe}"; int k = 2; while (System.IO.Directory.Exists(d)) d = $"{root}/{safe} {k++}"; var s = new SaveGame(d); s.Info.Name = name; s.Info.Seed = SeedOf(seed); s.Info.Flat = flat; s.Info.Structures = vil; s.SaveInfo(); return Play(s); }
    void Worlds()
    {
        var v = Ui.V(6); foreach (var (d, i) in SaveGame.List()) { var dir = d; var inf = i; var del = Ui.Btn("Delete", null, 84); int step = 0; del = Ui.Btn("Delete", () => { if (step++ == 0) { del.Text = "Sure?"; return; } SaveGame.Trash(dir); Worlds(); }, 84, OS.HasFeature("mobile") ? "Deletes the world" : "Moves the world to the Recycle Bin"); var when = DateTime.TryParse(i.LastPlayed, out var w) ? w.ToString("d MMM yyyy, HH:mm") : ""; var b = Ui.Btn($"{i.Name}\n{when}   seed {i.Seed}{(i.Flat ? "   flat" : "")}", () => Play(new SaveGame(dir)), 420); b.Alignment = HorizontalAlignment.Left; b.CustomMinimumSize = new(420, 60); v.AddChild(Ui.H(6, b, del)); } var sc = new ScrollContainer { CustomMinimumSize = new(530, 460), HorizontalScrollMode = ScrollContainer.ScrollMode.Disabled }; sc.AddChild(v); Panel(Ui.Card(Ui.V(10, Ui.Text("Worlds", 32, Ui.Ink, true), sc, Ui.Btn("Back", Home))));
    }
    const string Repo = "https://github.com/Shmehade321/verdanthold";
    /// <summary>Opens the bug form in the browser. Nothing is sent from the game; the player fills in and sends the form.</summary>
    void Report()
    {
        var l = Ui.Text("This opens a form on GitHub, with your game version and system filled in. You need a free GitHub account to send it.\n\nReports are public. Leave out your real name, email address and anything else you want to keep private, and check pictures for them too.\n\nIf you found a security problem, use the private form instead.", 16); l.AutowrapMode = TextServer.AutowrapMode.WordSmart; l.CustomMinimumSize = new(520, 0);
        Panel(Ui.Card(Ui.V(10, Ui.Text("Report a problem", 32, Ui.Ink, true), l, Ui.Btn("Open the public form", () => OS.ShellOpen($"{Repo}/issues/new?template=bug.yml&version={Updater.Current}&system={OS.GetName()}")), Ui.Btn("Report a security problem privately", () => OS.ShellOpen(Repo + "/security/advisories/new")), Ui.Btn("Back", Home))));
    }
    void Credits()
    {
        var l = new RichTextLabel { Threaded = true, FocusMode = Control.FocusModeEnum.None, CustomMinimumSize = new(650, 480) }; l.AddThemeFontSizeOverride("normal_font_size", 14); void Show(string file) { l.Text = FileAccess.GetFileAsString("res://" + file); l.ScrollToLine(0); } Show("THIRD_PARTY.txt");
        Panel(Ui.Card(Ui.V(10, Ui.Text("Credits", 32, Ui.Ink, true), Ui.H(8, Ui.Btn("Works by others", () => Show("THIRD_PARTY.txt"), 160), Ui.Btn("Licence of the game", () => Show("LICENSE"), 180), Ui.Btn("Engine libraries", () => Show("LIBRARIES.txt"), 160)), l, Ui.Btn("Back", Home))));
    }
    /// <summary>Frames per second to hold to while nobody is playing: few in the background, half in menus. Loading always runs at full speed.</summary>
    public static int Rest(bool focused, bool loading, bool menu) => loading ? 0 : !focused ? 10 : menu ? 30 : 0;
    public bool Pace = true;
    public override void _Process(double dt)
    {
        if (Pace) { int cap = Settings.D.FpsCap, rest = Rest(GetWindow().HasFocus(), game == null || game.Progress < .99f && (game.Demo || !game.Ready2), game is { Demo: true } or { Paused: true }), want = rest == 0 ? cap : cap == 0 ? rest : Math.Min(cap, rest); if (Engine.MaxFps != want) Engine.MaxFps = want; }
        if (Touch.On && menu != null) { Touch.Fit(menu, menu.GetViewportRect().Size); Touch.Lift(ui, dt); }
        if (game is not { Demo: true }) return; t += dt; if (fadeIn != null) { float a = game.Progress > .95f ? 1 : 0; fadeIn.Color = fadeIn.Color with { A = Mathf.MoveToward(fadeIn.Color.A, 1 - a, (float)dt * .8f) }; if (fadeIn.Color.A <= 0) { fadeIn.QueueFree(); fadeIn = null; } } float an = .55f + (float)t * .012f; var c = orbit + new Vector3(MathF.Sin(an) * 52, 27 + MathF.Sin((float)t * .05f) * 2, MathF.Cos(an) * 52); float gy = game.W.Gen.At((int)c.X, (int)c.Z).H + 7; if (c.Y < gy) c.Y = gy; game.P.Position = c; game.P.Cam.GlobalPosition = c; game.P.Cam.LookAt(orbit + new Vector3(0, 2, -6) + game.P.Cam.GlobalBasis.X * -12); game.P.Yaw = game.P.Cam.Rotation.Y;
    }
    public override void _ExitTree() => Rig.Stop();
    public override void _Notification(int what) { if (what == NotificationWMCloseRequest) { game?.SaveNow(true); GetTree().Quit(); } else if (what == NotificationWMGoBackRequest && menu != null && Touch.Back(ref back)) { if (home) GetTree().Quit(); else { Settings.Save(); Home(); } } }
}
