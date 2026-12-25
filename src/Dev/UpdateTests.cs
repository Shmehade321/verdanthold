using System.Net; using System.Security.Cryptography; using System.Text.Json; using Godot; using RandomNumberGenerator = System.Security.Cryptography.RandomNumberGenerator;
namespace Verdanthold;

/// <summary>Update checks against a small web server on this computer, with a key made for the test.</summary>
public sealed partial class Probe
{
    async Task Updates()
    {
        using var key = ECDsa.Create(ECCurve.NamedCurves.nistP256); using var other = ECDsa.Create(ECCurve.NamedCurves.nistP256); var pub = Convert.ToBase64String(key.ExportSubjectPublicKeyInfo());
        var dir = System.IO.Path.Combine(System.IO.Path.GetTempPath(), "verdanthold-test-" + System.Environment.ProcessId); var store = System.IO.Path.Combine(dir, "store"); System.IO.Directory.CreateDirectory(dir);
        int cuts = 0, resumed = 0; var web = new Dictionary<string, byte[]>(); using var srv = new HttpListener(); int port = 41000 + System.Environment.ProcessId % 8000; var at = $"http://localhost:{port}/"; srv.Prefixes.Add(at); srv.Start();
        _ = Task.Run(async () => { try { while (true) { var c = await srv.GetContextAsync(); try { if (web.TryGetValue(c.Request.Url.AbsolutePath, out var b)) if (cuts > 0) { cuts--; int from = 0; if (c.Request.Headers["Range"] is { } rg) { from = int.Parse(rg[6..^1]); c.Response.StatusCode = 206; c.Response.Headers["Content-Range"] = $"bytes {from}-{b.Length - 1}/{b.Length}"; resumed = from; } c.Response.ContentLength64 = b.Length - from; await c.Response.OutputStream.WriteAsync(b.AsMemory(from, cuts > 0 ? 400000 : b.Length - from)); if (cuts > 0) { await c.Response.OutputStream.FlushAsync(); await Task.Delay(300); c.Response.Abort(); continue; } } else await c.Response.OutputStream.WriteAsync(b); else c.Response.StatusCode = 404; c.Response.Close(); } catch (HttpListenerException) { } } } catch (Exception) { } });
        try
        {
            var full = RandomNumberGenerator.GetBytes(3 << 20); var small = RandomNumberGenerator.GetBytes(1 << 20); var art = RandomNumberGenerator.GetBytes(4096); System.IO.File.WriteAllBytes(System.IO.Path.Combine(dir, "Art.pck"), art); string Sha(byte[] b) => Convert.ToHexStringLower(SHA256.HashData(b));
            UpdateInfo Info(string v, string name = null) => new() { Version = v, Art = Sha(art), Notes = new[] { "Test" }, Full = new() { File = name ?? $"Verdanthold-Setup-{v}.exe", Size = full.Length, Sha256 = Sha(full) }, Small = new() { File = $"Verdanthold-Update-{v}.exe", Size = small.Length, Sha256 = Sha(small) } };
            void Put(UpdateInfo i, ECDsa by) { var t = JsonSerializer.SerializeToUtf8Bytes(i); web["/update.json"] = t; web["/update.json.sig"] = by.SignData(t, HashAlgorithmName.SHA256); web[$"/{i.Full.File}"] = full; web[$"/{i.Small.File}"] = small; }
            Updater New(string cur = "1.0.0") => new(at, at, pub, cur, dir, store) { Retry = 50 }; async Task<string> Fault(Func<Task> f) { try { await f(); return null; } catch (Exception e) { return e.Message; } }
            Put(Info("1.0.1"), key); var u = New(); Check("finds a newer version", await u.Check() && u.Info.Version == "1.0.1"); Check("same art takes the small update", u.Pick == u.Info.Small); await u.Download(default); Check("download matches", System.IO.File.ReadAllBytes(u.Ready).AsSpan().SequenceEqual(small));
            u = New(); await u.Check(); cuts = 3; await u.Download(default); Check("broken download goes on where it stopped", resumed > 400000 && u.Ready != null, $"from byte {resumed}"); cuts = 0;
            System.IO.File.AppendAllText(u.Ready, "x"); int ran = 0; u.Launch = _ => { ran++; return null; }; var f0 = await Fault(() => u.Start(default)); Check("changed installer does not start", f0 != null && ran == 0, f0);
            // an antivirus that holds the file for a while, one that never lets go, and another fault
            await u.Download(default); int asked = 0; void Deny(int code) => throw new System.ComponentModel.Win32Exception(code); u.Hold = 5; u.Launch = p => { if (++asked < 4) Deny(5); ran++; return null; }; await u.Start(default); Check("waits until the antivirus releases the installer", ran == 1 && asked == 4 && u.Held, $"{asked} tries");
            asked = 0; u.Limit = 300; u.Launch = _ => { asked++; System.Threading.Thread.Sleep(100); Deny(5); return null; }; var f3 = await Fault(() => u.Start(default)); Check("says so when it is never released", f3 != null && f3.Contains("antivirus"), f3); Check("slow refusals count towards the limit", asked is > 0 and < 5, $"{asked} tries"); u.Limit = 600000; web.Clear(); Check("trying again needs no second download", await Fault(() => u.Download(default)) == null && u.Ready != null); Put(Info("1.0.1"), key);
            asked = 0; u.Launch = _ => { asked++; Deny(225); return null; }; Check("a file called harmful is not tried again", await Fault(() => u.Start(default)) != null && asked == 1); u.Hold = 5000; u.Launch = _ => { Deny(5); return null; }; using (var quit = new CancellationTokenSource(200)) Check("waiting can be cancelled", await Fault(() => u.Start(quit.Token)) != null && quit.IsCancellationRequested);
            asked = 0; u.Launch = _ => { asked++; return null; }; Check("cancelled before the start does not start", await Fault(() => u.Start(new CancellationToken(true))) != null && asked == 0);
            using (var quit = new CancellationTokenSource()) { int id = 0; u.Launch = _ => { var p = System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo("ping.exe", "-n 30 127.0.0.1") { UseShellExecute = false, CreateNoWindow = true, RedirectStandardOutput = true }); id = p.Id; quit.Cancel(); return p; }; var f4 = await Fault(() => u.Start(quit.Token)); await Task.Delay(300); bool gone; try { using var p = System.Diagnostics.Process.GetProcessById(id); gone = p.HasExited; } catch (ArgumentException) { gone = true; } Check("cancelled while Windows was deciding stops the installer", f4 != null && id != 0 && gone); }
            Check("same version is not offered", !await New("1.0.1").Check()); Check("older version is not offered", !await New("1.1.0").Check()); Check("1.0.10 is newer than 1.0.9", await Newer("1.0.10", "1.0.9")); async Task<bool> Newer(string a, string b) { Put(Info(a), key); return await New(b).Check(); }
            System.IO.File.WriteAllText(System.IO.Path.Combine(dir, "Art.pck"), "old"); Put(Info("1.0.1"), key); u = New(); await u.Check(); Check("other art takes the full installer", u.Pick == u.Info.Full);
            web["/Verdanthold-Setup-1.0.1.exe"] = full.Select((b, i) => i == 99 ? (byte)(b ^ 1) : b).ToArray(); var f1 = await Fault(() => u.Download(default)); Check("tampered download is refused", f1 != null && u.Ready == null && !System.IO.File.Exists(System.IO.Path.Combine(store, u.Pick.File)), f1);
            web["/Verdanthold-Setup-1.0.1.exe"] = full[..^5]; Check("short download is refused", await Fault(() => u.Download(default)) != null && u.Ready == null); web["/Verdanthold-Setup-1.0.1.exe"] = full.Concat(new byte[9]).ToArray(); Check("long download is refused", await Fault(() => u.Download(default)) != null && u.Ready == null);
            Put(Info("1.0.1"), other); var f2 = await Fault(() => New().Check()); Check("notice signed by someone else is refused", f2 != null, f2); Put(Info("1.0.1"), key); web["/update.json"][20] ^= 1; Check("changed notice is refused", await Fault(() => New().Check()) != null);
            Put(Info("1.0.1", "..\\Verdanthold-Setup-1.0.1.exe"), key); Check("file name cannot leave the folder", await Fault(() => New().Check()) != null); web["/update.json"] = new byte[70 << 10]; Check("huge notice is refused", await Fault(() => New().Check()) != null); web.Clear(); Check("no release yet is not a crash", await Fault(() => New().Check()) != null);
        }
        finally { srv.Stop(); System.IO.Directory.Delete(dir, true); }
    }
    /// <summary>Takes a real signed release from a local folder server and installs it, to try the whole way before publishing. The project's key is still required.</summary>
    async Task RealUpdate(string port)
    {
        var at = $"http://localhost:{int.Parse(port)}/"; var u = new Updater(at, at, Updater.Key, Updater.Current, Updater.GameDir, ProjectSettings.GlobalizePath("user://updates")); if (!await u.Check()) { Check("update offered", false); return; }
        GD.Print($"PROBE {Updater.Current} to {u.Info.Version}, {u.Pick.File}, {u.Pick.Size >> 20} MB"); await u.Download(default); await u.Start(default); GD.Print("PROBE installer started"); GetTree().Quit();
    }
}
