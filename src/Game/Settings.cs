using System.Text.Json; using Godot;
namespace Verdanthold;

public sealed class SettingsData
{
    public int Quality { get; set; } = -1; public int View { get; set; } = 8; public float Fov { get; set; } = 75; public float Sens { get; set; } = 1; public bool Bob { get; set; } = true; public bool InvertY { get; set; } public float Master { get; set; } = .8f; public float Music { get; set; } = .5f; public float Ambient { get; set; } = .8f; public bool Full { get; set; } = true; public bool Vsync { get; set; } = true; public int FpsCap { get; set; } = 0; public float RenderScale { get; set; } = 1; public int Shadows { get; set; } = 3; public bool Ao { get; set; } = true; public int Aa { get; set; } = 1; public bool Haze { get; set; } public bool Reflect { get; set; } public int Textures { get; set; } = 0; public int Plants { get; set; } = 2; public float Ui { get; set; } = 1; public float DayMinutes { get; set; } = 20; public bool Hints { get; set; } = true; public bool Updates { get; set; } = true; public Dictionary<string, int> Keys { get; set; } = new();
}
/// <summary>Player settings, saved as JSON, with graphics levels picked from the machine on first start.</summary>
public static class Settings
{
    public static SettingsData D = new(); static string Path => ProjectSettings.GlobalizePath("user://settings.json"); public static readonly string[] Levels = { "Low", "Medium", "High", "Ultra", "Custom" }; public static string Gpu = ""; public static bool Integrated;
    public static void Load(bool save = true) { noSave = !save; Gpu = RenderingServer.GetVideoAdapterName(); Integrated = RenderingServer.GetVideoAdapterType() == RenderingDevice.DeviceType.IntegratedGpu || Gpu.Contains("Intel") && !Gpu.Contains("Arc"); try { if (save && System.IO.File.Exists(Path)) D = JsonSerializer.Deserialize(System.IO.File.ReadAllText(Path), JsonTypes.Default.SettingsData) ?? new(); } catch (Exception e) { GD.PrintErr("settings: ", e.Message); } if (D.Quality < 0) Preset(Guess()); foreach (var (k, v) in D.Keys) if (Keys.Map.ContainsKey(k)) Keys.Map[k] = v; } static bool noSave;
    /// <summary>How much of the resolution to draw. Mac and phone screens have far more pixels than their graphics chip should fill, and packed so tightly that nobody sees the difference.</summary>
    static float Fit(int q) { if (noSave || !OperatingSystem.IsMacOS() && !OS.HasFeature("mobile")) return 1; var s = DisplayServer.ScreenGetSize(); float want = q switch { 0 => 1.0e6f, 1 => 1.6e6f, 2 => 2.3e6f, _ => 3.7e6f }; return Math.Clamp(MathF.Round(MathF.Sqrt(want / Math.Max(1, (float)s.X * s.Y)) * 20) / 20, .5f, 1); }
    static int Guess()
    {
        long ram = (long)(ulong)OS.GetMemoryInfo()["physical"].AsInt64() >> 30; if (OS.HasFeature("mobile")) return ram >= 7 ? 1 : 0; if (Gpu.StartsWith("Apple M")) return Gpu.Contains("Max") || Gpu.Contains("Ultra") ? 3 : Gpu.Contains("Pro") ? 2 : 1;
        if (Integrated || Environment.ProcessorCount <= 4 || ram < 7) return 0; if (Gpu.Contains("RTX 40") || Gpu.Contains("RTX 50") || Gpu.Contains("RTX 308") || Gpu.Contains("RTX 309") || Gpu.Contains("RX 7") || Gpu.Contains("RX 69") || Gpu.Contains("RX 9")) return 3; if (Gpu.Contains("RTX") || Gpu.Contains("RX 6") || Gpu.Contains("Arc")) return 2; return 1; }
    public static void Preset(int q)
    {
        D.Quality = q; (D.View, D.Shadows, D.Ao, D.Aa, D.Haze, D.Reflect, D.Textures, D.Plants, D.RenderScale) = q switch { 0 => (5, 1, false, 0, false, false, 1, 1, .77f), 1 => (7, 2, false, 1, false, false, 1, 1, 1f), 2 => (10, 3, true, 1, false, false, 0, 2, 1f), _ => (14, 4, true, 2, true, true, 0, 3, 1f) }; D.RenderScale = Math.Min(D.RenderScale, Fit(q));
    }
    public static void Save() { if (noSave) return; D.Keys = new(Keys.Map); try { System.IO.File.WriteAllText(Path + ".tmp", JsonSerializer.Serialize(D, JsonTypes.Default.SettingsData)); System.IO.File.Move(Path + ".tmp", Path, true); } catch (Exception e) { GD.PrintErr("settings: ", e.Message); } }
    /// <summary>Applies everything that is not part of a world.</summary>
    public static void ApplyWindow(Window w) { w.Mode = D.Full ? Window.ModeEnum.Fullscreen : w.Mode is Window.ModeEnum.Fullscreen ? Window.ModeEnum.Windowed : w.Mode; ApplyFrame(w); }
    public static void ApplyFrame(Window w)
    {
        DisplayServer.WindowSetVsyncMode(D.Vsync ? DisplayServer.VSyncMode.Enabled : DisplayServer.VSyncMode.Disabled); Engine.MaxFps = D.FpsCap; var v = w.GetViewport(); v.Scaling3DScale = D.RenderScale; v.Scaling3DMode = D.RenderScale < .99f ? Viewport.Scaling3DModeEnum.Fsr : Viewport.Scaling3DModeEnum.Bilinear; v.FsrSharpness = .35f; v.Msaa3D = D.Aa == 2 ? Viewport.Msaa.Msaa2X : Viewport.Msaa.Disabled; v.ScreenSpaceAA = D.Aa >= 1 ? Viewport.ScreenSpaceAAEnum.Smaa : Viewport.ScreenSpaceAAEnum.Fxaa; v.TextureMipmapBias = D.RenderScale < .99f ? -.4f : -.1f; RenderingServer.DirectionalShadowAtlasSetSize(D.Shadows switch { 0 => 256, 1 => 1024, 2 => 2048, 3 => 4096, _ => 6144 }, true); RenderingServer.DirectionalSoftShadowFilterSetQuality(D.Shadows switch { <= 1 => RenderingServer.ShadowQuality.Hard, 2 => RenderingServer.ShadowQuality.SoftVeryLow, 3 => RenderingServer.ShadowQuality.SoftLow, _ => RenderingServer.ShadowQuality.SoftMedium });
    }
    public static void ApplyWorld(Game g)
    {
        Mats.Init(D.Textures); g.Sky.DayMinutes = D.DayMinutes; g.Sky.Quality(D.Shadows, D.Ao, D.Haze, D.Reflect, D.Quality == 0); g.P.BaseFov = D.Fov; g.P.Sens = D.Sens; g.P.Bob = D.Bob; g.Sky.ViewDist = D.View * 32; if (g.W.Radius != D.View) g.W.SetRadius(D.View); g.W.View.LeafShadow = D.Shadows >= 1; float fr = D.Plants switch { 0 => 0, 1 => 22, 2 => 46, _ => 70 }; g.W.View.FuzzRange = fr; Mats.Fuzz.SetShaderParameter("fade_end", Math.Max(1, fr)); if (Mats.Plants != D.Plants) { Mats.Plants = D.Plants; g.W.Rebuild(); } Mats.Solid.SetShaderParameter("quality", D.Quality == 0 ? 0 : 2); g.Fx.Scale = D.Quality == 0 ? .5f : 1; g.Ents.Cap = D.Quality == 0 ? 14 : 26; g.Audio.Volumes();
    }
}
