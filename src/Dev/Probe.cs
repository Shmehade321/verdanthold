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
    [System.Runtime.InteropServices.DllImport("kernel32")] static extern nint VirtualQuery(nint a, out Mbi m, nint n); struct Mbi { public nint Base, Alloc; public uint Prot; public ushort Part; public nint Size; public uint State, Protect, Type; }
    void Map() { nint a = 0; var by = new Dictionary<string, (long n, long c)>(); while (VirtualQuery(a, out var m, 48) != 0) { if (m.State == 0x1000) { long mb = (long)m.Size; string k = (m.Type == 0x20000 ? "private" : m.Type == 0x40000 ? "mapped" : "image") + " p" + m.Protect.ToString("x") + (mb < 1 << 20 ? " <1M" : mb < 8 << 20 ? " 1-8M" : mb < 64 << 20 ? " 8-64M" : " >64M"); var o = by.GetValueOrDefault(k); by[k] = (o.n + 1, o.c + mb); } nint nx = m.Base + m.Size; if (nx <= a) break; a = nx; } foreach (var kv in by.OrderByDescending(x => x.Value.c).Take(12)) GD.Print($"MAP {kv.Key}: {kv.Value.n} regions {kv.Value.c >> 20} MB"); }
    void Mem(string a)
    {
        var p = System.Diagnostics.Process.GetCurrentProcess(); long bl = 0, li = 0; int cols = 0; if (G is { } g) foreach (var c in g.W.Cols.Values) { cols++; foreach (var sec in c.Sec) { if (sec.Blocks != null) bl += 65536; if (sec.Light != null) li += 65536; } }
        if (a == "map") Map(); GD.Print($"MEM {a} ws={p.WorkingSet64 >> 20} private={p.PrivateMemorySize64 >> 20} gcheap={GC.GetTotalMemory(false) >> 20} gccommit={GC.GetGCMemoryInfo().TotalCommittedBytes >> 20} engine={(long)Performance.GetMonitor(Performance.Monitor.MemoryStatic) >> 20} cols={cols} blocks={bl >> 20} light={li >> 20} vram={(long)RenderingServer.GetRenderingInfo(RenderingServer.RenderingInfo.VideoMemUsed) >> 20} tex={(long)RenderingServer.GetRenderingInfo(RenderingServer.RenderingInfo.TextureMemUsed) >> 20} buf={(long)RenderingServer.GetRenderingInfo(RenderingServer.RenderingInfo.BufferMemUsed) >> 20}");
    }
    async Task Shot(string n) { await ToSignal(RenderingServer.Singleton, RenderingServer.SignalName.FramePostDraw); GetViewport().GetTexture().GetImage().SavePng($"{outDir}/{n}.png"); GD.Print("SHOT ", n); }
    async Task Settle(double s = 25) { await Frames(3); await Until(() => G.W.Settled, s); await Secs(.6); }
    async Task Do(string c, string a)
    {
        switch (c)
        {
            case "title": M.Title(); await Secs(a == "" ? 9 : float.Parse(a)); await Shot("title"); break;
            case "new": { var q = a.Split(','); var nm = "probe" + Environment.ProcessId; G = M.Create(nm, q[0] == "" ? "7" : q[0], q.Contains("flat"), !q.Contains("novil"), true); long t0 = System.Diagnostics.Stopwatch.GetTimestamp(); bool r = await Until(() => G.Ready2, 40); Check("world loads", r, $"{System.Diagnostics.Stopwatch.GetElapsedTime(t0).TotalSeconds:0.0} s"); G.Sky.Frozen = true; G.Ents.SetMeta("p", 1); break; }
            case "wait": await Secs(Nums(a)[0]); break; case "settle": await Settle(); break; case "shot": await Shot(a); break; case "cmd": GD.Print("> ", a, " = ", G.Run(a.Replace('_', ' '))); break;
            case "glide": G.Hot[8] = "t:glider"; G.P.Fly = false; G.P.Glide = true; G.P.Vel = G.P.Look * 16; break;
            case "rocket": G.Fx.Rocket(G.P.Eye + new Vector3(G.P.Look.X, 0, G.P.Look.Z).Normalized() * 28 + new Vector3(float.Parse(a), -4, 0), Vector3.Up * 21, 1.1f, null); break;
            case "houses": GD.Print(G.W.Gen.HouseList((int)G.P.Position.X, (int)G.P.Position.Z)); break;
            case "at": { var p = Nums(a); float y = p[1]; G.P.Fly = true; G.P.Riding = null; G.P.Seat = null; if (y < 0) y = G.W.Gen.At((int)p[0], (int)p[2]).H - y; G.P.Position = new(p[0], y, p[2]); G.P.Vel = Vector3.Zero; G.P.Yaw = Mathf.DegToRad(p[3]); G.P.Pitch = Mathf.DegToRad(p[4]); if (p.Length > 5) G.Sky.Hour = p[5]; if (p.Length > 6) { G.Sky.Rain = G.Sky.RainTarget = G.Sky.Wet = p[6]; } await Settle(); break; }
            case "find":
                {   // find:Biome,up,yaw,pitch,hour: the middle of the nearest good patch of a biome
                    var q = a.Split(','); var bi = Enum.Parse<Biome>(q[0]); for (int r = 90; r < 7000; r += 40) for (int k = 0; k < 24; k++) { float an = k * MathF.Tau / 24; int x = (int)(MathF.Cos(an) * r), z = (int)(MathF.Sin(an) * r); bool ok = true; for (int j = 0; j < 5 && ok; j++) ok = G.W.Gen.At(x + (j == 1 ? 40 : j == 2 ? -40 : 0), z + (j == 3 ? 40 : j == 4 ? -40 : 0)).B == bi; if (!ok) continue; GD.Print($"FOUND {bi} {x},{z}"); await Do("at", $"{x},-{q[1]},{z},{q[2]},{q[3]},{q[4]}"); return; }
                    break;
                }
            case "cave":
                {   // cave:yaw,pitch: the nearest open cave below, without lava close by
                    var c0 = Game.Fl(G.P.Position); for (int r = 0; r < 90; r += 3) for (int k = 0; k < 24; k++) { int x = c0.X + (int)(MathF.Cos(k * .2618f) * r), z = c0.Z + (int)(MathF.Sin(k * .2618f) * r); for (int y = 20; y < 55; y++) { bool ok = true; for (int j = 0; j < 27 && ok; j++) ok = G.W.Get(new Vector3I(x + (j % 3 - 1) * 2, y + j / 9 * 2, z + (j / 3 % 3 - 1) * 2)) == 0; if (!ok) continue; GD.Print($"CAVE {x},{y},{z}"); await Do("at", $"{x + .5f},{y + 1},{z + .5f},{a},12"); return; } }
                    break;
                }
            case "sea":
                {   // sea:warm|cold|any,depth below the surface,pitch,hour: the nearest open water with enough depth
                    var q = a.Split(','); for (int r = 60; r < 6000; r += 24) for (int k = 0; k < 24; k++) { float an = k * MathF.Tau / 24; int x = (int)(MathF.Cos(an) * r), z = (int)(MathF.Sin(an) * r); var s = G.W.Gen.At(x, z); if (s.H > 54 || s.H < 44 || q[0] == "warm" && s.Temp < .1f || q[0] == "cold" && s.Temp > -.15f) continue; GD.Print($"SEA {x},{z} floor {s.H:0} temp {s.Temp:0.00}"); await Do("at", $"{x},{64 - float.Parse(q[1])},{z},{Mathf.RadToDeg(MathF.Atan2(-x, -z)):0},{q[2]},{q[3]}"); return; }
                    break;
                }
            case "spawn": { G.P.Fly = false; G.Sky.Hour = 9.5f; await Settle(); break; } case "hud": G.Hud.Visible = a != "0"; break; case "clean": G.Hud.Clean = a != "0"; break; case "debug": G.Hud.Debug = true; break; case "view": G.P.View = int.Parse(a); break; case "slot": G.Slot = int.Parse(a); G.Hud.Refresh(); break; case "give": G.Give(a); break;
            case "furn": { var q = a.Split(','); float V(int i) => float.Parse(q[i], System.Globalization.CultureInfo.InvariantCulture); int gy = G.W.TopSolid(Mathf.FloorToInt(V(1)), Mathf.FloorToInt(V(3))) + 1; G.Furn.Place(q[0], new(V(1), gy + V(2), V(3)), (int)V(4), q.Length > 6 ? (int)V(6) : -1, q.Length > 5 ? q[5].Replace('_', ' ').Replace('~', '\n').Replace('^', '_') : null); await Frames(2); break; }
            case "mob": { var q = a.Split(','); float V(int i) => float.Parse(q[i], System.Globalization.CultureInfo.InvariantCulture); int gy = G.W.TopSolid(Mathf.FloorToInt(V(1)), Mathf.FloorToInt(V(2))) + 1; var m = G.Ents.Spawn(q[0], new(V(1), gy + V(3), V(2)), true); if (m != null) { m.Yaw = m.WantYaw = V(4); m.Stay = q.Length > 5 && q[5] == "sit"; m.Air = q.Length > 5 && q[5] == "fly"; m.Aloft = 60; m.Goal = new(0, V(3), 0); m.Think = 30; } await Frames(2); break; }
            case "sign": { G.Hud.OpenSign(G.Furn.Live.Last(f => (FurnDefs.ByKey[f.Type].Act & FA.Text) != 0)); await Secs(.4); break; }
            case "bp": { var q = Nums(a); int gy = G.W.TopSolid((int)q[0], (int)q[2]); G.Edit.A = new((int)q[0], gy + (int)q[1], (int)q[2]); G.Edit.B = new((int)q[3], gy + (int)q[4], (int)q[5]); G.Edit.Mode = true; G.Edit.Do("copy"); G.Edit.StartPreview(); await Secs(.5); break; }
            case "inv": G.Hud.OpenInventory(); await Frames(3); if (a != "") ((InventoryScreen)G.Hud.Screen).Test(a); await Secs(.4); break; case "pause": G.Hud.OpenPause(); await Frames(2); if (a != "") ((PauseScreen)G.Hud.Screen).OpenSettings(int.Parse(a)); await Secs(.4); break; case "map": G.Hud.OpenMap(); await Until(() => (G.Hud.Screen as MapScreen)?.Done == true, 12); await Secs(.4); break; case "tools": G.Hud.OpenTools(); await Secs(.3); break; case "close": G.Hud.CloseAll(); break;
            case "load": await Load(a); break;
            case "updatepage": { Updater.Found = new Updater(); Updater.Found.Info = new() { Version = "1.0.1", Notes = new[] { "An example of what changed, as a player would read it.", "Worlds open faster." } }; Updater.Found.Pick = new() { Size = 64900944 }; M.Title(); await Secs(6); await Shot("update-button"); M.FindChildren("*", "Button", true, false).Cast<Button>().First(x => x.Text.StartsWith("Update to")).EmitSignal(BaseButton.SignalName.Pressed); await Secs(.6); await Shot("update-page"); Updater.Found = null; break; }
            case "update": await RealUpdate(a); break;
            case "fronts": await Fronts(a); break; case "garden": await Garden(int.Parse(a)); break;
            case "secs": LoadSecs = double.Parse(a); break;
            case "kind": G.W.View.ShowKind(int.Parse(a[..1]), a[1] == '+'); await Frames(3); break;
            case "x": { var e = G.Sky.Env.Environment; switch (a) { case "steps0": G.Sky.Mat.SetShaderParameter("steps", 0); break; case "steps12": G.Sky.Mat.SetShaderParameter("steps", 12); break; case "steps26": G.Sky.Mat.SetShaderParameter("steps", 26); break; case "glow0": e.GlowEnabled = false; break; case "leaf0": G.W.View.LeafShadow = false; G.W.Rebuild(); break; case "sh100": G.Sky.Sun.DirectionalShadowMaxDistance = 100; break; case "split2": G.Sky.Sun.DirectionalShadowMode = DirectionalLight3D.ShadowMode.Parallel2Splits; break; case "blend0": G.Sky.Sun.DirectionalShadowBlendSplits = false; break; case "hq": RenderingServer.EnvironmentSetSsaoQuality(RenderingServer.EnvironmentSsaoQuality.Low, true, .5f, 2, 50, 300); break; case "world0": G.W.View.Show(false); break; case "hud0": G.Hud.Visible = false; break; case "sky0": e.BackgroundMode = Godot.Environment.BGMode.Color; e.AmbientLightSource = Godot.Environment.AmbientSource.Color; e.ReflectedLightSource = Godot.Environment.ReflectionSource.Disabled; break; case "post0": e.SsaoEnabled = false; e.GlowEnabled = false; GetViewport().ScreenSpaceAA = Viewport.ScreenSpaceAAEnum.Disabled; break; case "d30": GetViewport().Disable3D = true; break; case "game0": G.ProcessMode = ProcessModeEnum.Disabled; break; case "furn0": G.Furn.Visible = false; break; case "ents0": G.Ents.Visible = false; break; case "stat": { var by = G.W.View.Count(); GD.Print("COST TRIS " + string.Join(" ", by)); break; } case "far0": foreach (var kid in G.GetChildren()) if (kid is FarLand f) { f.ProcessMode = ProcessModeEnum.Disabled; f.Scale = Vector3.One * .0001f; } break; } await Settle(); await Secs(1); break; }
            case "set": { var q = a.Split('='); var pi = typeof(SettingsData).GetProperty(q[0]); pi.SetValue(Settings.D, Convert.ChangeType(q[1], pi.PropertyType, System.Globalization.CultureInfo.InvariantCulture)); Settings.ApplyFrame(GetWindow()); Settings.ApplyWorld(G); await Settle(); await Secs(1); break; }
            case "cost": { var rid = GetViewport().GetViewportRid(); RenderingServer.ViewportSetMeasureRenderTime(rid, true); await Secs(.7); double rc = 0, gp = 0; int n = 0; ulong t0 = Time.GetTicksMsec(); while (Time.GetTicksMsec() - t0 < 2500) { await Frames(1); gp += RenderingServer.ViewportGetMeasuredRenderTimeGpu(rid); rc += RenderingServer.ViewportGetMeasuredRenderTimeCpu(rid); n++; } GD.Print($"COST {a} gpu={gp / n:0.00}ms rcpu={rc / n:0.00}ms fps={n / 2.5:0} draws={RenderingServer.GetRenderingInfo(RenderingServer.RenderingInfo.TotalDrawCallsInFrame)} tris={RenderingServer.GetRenderingInfo(RenderingServer.RenderingInfo.TotalPrimitivesInFrame) / 1e6:0.0}M"); break; }
            case "bench": await Bench(a); break; case "tests": await Tests(a); break; case "mem": Mem(a); break; case "trim": Tidy.Run(); break; case "zoo": Zoo(); await Secs(1.5); break; default: GD.PrintErr("unknown step ", c); bad++; break;
        }
    }
    public static double LoadSecs = 10;
    [System.Runtime.InteropServices.DllImport("kernel32")] static extern nint OpenThread(uint a, bool b, uint id); [System.Runtime.InteropServices.DllImport("kernel32")] static extern int GetThreadDescription(nint h, out nint d); [System.Runtime.InteropServices.DllImport("kernel32")] static extern bool CloseHandle(nint h);
    static string Name(int id) { var h = OpenThread(0x0800, false, (uint)id); if (h == 0) return ""; GetThreadDescription(h, out var d); CloseHandle(h); return d == 0 ? "" : System.Runtime.InteropServices.Marshal.PtrToStringUni(d); }
    static Dictionary<string, double> Threads() { var o = new Dictionary<string, double>(); foreach (System.Diagnostics.ProcessThread t in System.Diagnostics.Process.GetCurrentProcess().Threads) try { o[$"{t.Id}/{Name(t.Id)}/{t.StartAddress:x}"] = t.TotalProcessorTime.TotalMilliseconds; } catch { } return o; }
    /// <summary>load:NAME: how hard the game works the computer for ten seconds with the settings a player has, not at full speed.</summary>
    async Task Load(string n)
    {
        Settings.D.Vsync = true; Settings.ApplyFrame(GetWindow()); await Secs(2); var p = System.Diagnostics.Process.GetCurrentProcess(); var c0 = p.TotalProcessorTime; var th0 = Threads(); long t0 = System.Diagnostics.Stopwatch.GetTimestamp(), a0 = GC.GetTotalAllocatedBytes(); ulong f0 = Engine.GetProcessFrames(); GD.Print($"LOADSTART {n} {DateTime.Now:HH:mm:ss}"); while (System.Diagnostics.Stopwatch.GetElapsedTime(t0).TotalSeconds < LoadSecs) await Frames(1);
        var th1 = Threads(); GD.Print("LOAD threads ms/s: " + string.Join("  ", th1.Where(x => th0.ContainsKey(x.Key)).Select(x => (x.Key, x.Value - th0[x.Key])).OrderByDescending(x => x.Item2).Take(9).Select(x => $"{x.Key}:{x.Item2 / LoadSecs:0}")) + $" process={Performance.GetMonitor(Performance.Monitor.TimeProcess) * 1000:0.0}ms");
        p.Refresh(); double s = System.Diagnostics.Stopwatch.GetElapsedTime(t0).TotalSeconds, cpu = (p.TotalProcessorTime - c0).TotalSeconds / s; GD.Print($"LOAD {n} {DateTime.Now:HH:mm:ss} fps={(Engine.GetProcessFrames() - f0) / s:0} cpu={cpu * 100:0}% of one core, {cpu * 100 / Environment.ProcessorCount:0.0}% of all alloc={(GC.GetTotalAllocatedBytes() - a0) / s / 1e6:0.0}MB/s ram={p.WorkingSet64 >> 20}MB private={p.PrivateMemorySize64 >> 20}MB screen={DisplayServer.ScreenGetRefreshRate():0}Hz");
    }
    void Zoo()
    {   // a line of every creature, half turned to the camera and standing still
        var o = G.P.Position + new Vector3(-9, 0, -5); float x = 0; foreach (var k in Rig.Animals.Concat(new[] { "villager0", "villager1", "villager2", "villager3" })) { var sw = System.Diagnostics.Stopwatch.StartNew(); var q = Rig.Get(k); double ms = sw.Elapsed.TotalMilliseconds; int tr = q.Skin.Tris; var p = o + new Vector3(x + q.Len * .5f, 0, 0); x += q.Len + .55f; p.Y = G.W.TopSolid(Mathf.FloorToInt(p.X), Mathf.FloorToInt(p.Z)) + 1; var u = new Puppet(q, .3f) { Position = p, Rotation = new(0, q.Human ? .25f : .8f, 0) }; G.AddChild(u); u.Pose(.01f, 0); u.Light(new(1, 0, 0, 0)); GD.Print($"RIG {k} {ms:0} ms {tr} tris x={p.X:0.0}"); }
    }
    // tests and benchmark live in ProbeTests.cs
}
