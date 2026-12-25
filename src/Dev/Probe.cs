using Godot;
namespace Verdanthold;

/// <summary>Drives the real game from the command line: runs checks, takes pictures and measures speed. Nothing here runs in normal play.</summary>
public sealed partial class Probe : Node
{
    public Main M; string outDir; int ok, bad; Game G; readonly List<string> fails = new();
    public override async void _Ready()
    {
        outDir = M.Args.GetValueOrDefault("out", "."); if (!M.Args.ContainsKey("sound")) Settings.D.Master = 0; var root = ProjectSettings.GlobalizePath("user://probe"); int id = Environment.ProcessId;
        try { foreach (var step in M.Args["probe"].Split(';')) { var a = step.Split(':', 2); await Do(a[0], a.Length > 1 ? a[1] : ""); } } catch (Exception e) { GD.PrintErr("PROBE CRASH ", e); bad++; }
        GD.Print($"PROBE {ok} ok, {bad} failed{(bad > 0 ? ": " + string.Join(" | ", fails) : "")}"); M.Args.Clear(); GetTree().Quit(bad > 0 ? 1 : 0);
    }
    public async Task Frames(int n) { for (int i = 0; i < n; i++) await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame); }
    /// <summary>Waits in game time, so a stalled display does not shorten a check.</summary>
    public async Task Secs(double s) { double end = Time.GetTicksMsec() + s * 4000 + 1000; while (s > 0 && Time.GetTicksMsec() < end) { await Frames(1); s -= Math.Min(GetProcessDeltaTime(), .1); } }
    public async Task<bool> Until(Func<bool> f, double s) { double t = Time.GetTicksMsec() + s * 1000; while (Time.GetTicksMsec() < t) { if (f()) return true; await Frames(1); } return f(); }
    public void Check(string n, bool v, string info = "") { if (v) ok++; else { bad++; fails.Add(n); } GD.Print($"{(v ? "ok  " : "FAIL")} {n} {info}"); }
    static float[] Nums(string s) => s.Split(',').Select(x => float.Parse(x, System.Globalization.CultureInfo.InvariantCulture)).ToArray();
    async Task Shot(string n) { await ToSignal(RenderingServer.Singleton, RenderingServer.SignalName.FramePostDraw); GetViewport().GetTexture().GetImage().SavePng($"{outDir}/{n}.png"); GD.Print("SHOT ", n); }
    async Task Settle(double s = 25) { await Frames(3); await Until(() => G.W.Settled, s); await Secs(.6); }
    async Task Do(string c, string a)
    {
        switch (c)
        {
            case "title": M.Title(); await Secs(a == "" ? 9 : float.Parse(a)); await Shot("title"); break;
            case "new": { var q = a.Split(','); var nm = "probe" + Environment.ProcessId; G = M.Create(nm, q[0] == "" ? "7" : q[0], q.Contains("flat"), !q.Contains("novil"), true); long t0 = System.Diagnostics.Stopwatch.GetTimestamp(); bool r = await Until(() => G.Ready2, 40); Check("world loads", r, $"{System.Diagnostics.Stopwatch.GetElapsedTime(t0).TotalSeconds:0.0} s"); G.Sky.Frozen = true; G.Ents.SetMeta("p", 1); break; }
            case "wait": await Secs(Nums(a)[0]); break; case "settle": await Settle(); break; case "shot": await Shot(a); break; case "cmd": GD.Print("> ", a, " = ", G.Run(a.Replace('_', ' '))); break;
            case "at": { var p = Nums(a); float y = p[1]; G.P.Fly = true; G.P.Riding = null; G.P.Seat = null; if (y < 0) y = G.W.Gen.At((int)p[0], (int)p[2]).H - y; G.P.Position = new(p[0], y, p[2]); G.P.Vel = Vector3.Zero; G.P.Yaw = Mathf.DegToRad(p[3]); G.P.Pitch = Mathf.DegToRad(p[4]); if (p.Length > 5) G.Sky.Hour = p[5]; if (p.Length > 6) { G.Sky.Rain = G.Sky.RainTarget = G.Sky.Wet = p[6]; } await Settle(); break; }
            case "spawn": { G.P.Fly = false; G.Sky.Hour = 9.5f; await Settle(); break; } case "hud": G.Hud.Visible = a != "0"; break; case "clean": G.Hud.Clean = a != "0"; break; case "debug": G.Hud.Debug = true; break; case "view": G.P.View = int.Parse(a); break; case "slot": G.Slot = int.Parse(a); G.Hud.Refresh(); break; case "give": G.Give(a); break;
            case "inv": G.Hud.OpenInventory(); await Frames(3); if (a != "") ((InventoryScreen)G.Hud.Screen).Test(a); await Secs(.4); break; case "pause": G.Hud.OpenPause(); await Frames(2); if (a != "") ((PauseScreen)G.Hud.Screen).OpenSettings(int.Parse(a)); await Secs(.4); break; case "map": G.Hud.OpenMap(); await Until(() => (G.Hud.Screen as MapScreen)?.Done == true, 12); await Secs(.4); break; case "tools": G.Hud.OpenTools(); await Secs(.3); break; case "close": G.Hud.CloseAll(); break;
            case "bench": await Bench(a); break; case "tests": await Tests(a); break; case "zoo": Zoo(); await Secs(1.5); break; default: GD.PrintErr("unknown step ", c); bad++; break;
        }
    }
    void Zoo() { var f = new Vector3(G.P.Look.X, 0, G.P.Look.Z).Normalized(); var s = f.Cross(Vector3.Up); int i = 0; foreach (var k in Rig.Animals.Append("villager").Append("villager").Append("villager")) { var p = G.P.Position + f * (4.5f + i / 6 * 3) + s * ((i % 6 - 2.5f) * 1.9f); p.Y = G.W.TopSolid(Mathf.FloorToInt(p.X), Mathf.FloorToInt(p.Z)) + 1; var m = G.Ents.Spawn(k, p, true); m.Yaw = m.WantYaw = G.P.Yaw + .9f; m.Think = 60; m.Speed = 0; i++; } }
    // tests and benchmark live in ProbeTests.cs
}
