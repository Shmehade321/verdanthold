using System.Net.Http; using System.Security.Cryptography; using System.Text.Json; using System.Text.RegularExpressions; using Godot;
namespace Verdanthold;

/// <summary>What a release says about itself. tools\release.ps1 writes and signs it.</summary>
public sealed class UpdateInfo
{
    public string Version { get; set; } public string Art { get; set; } public string[] Notes { get; set; } = Array.Empty<string>(); public UpdateFile Full { get; set; } public UpdateFile Small { get; set; }
}
public sealed class UpdateFile { public string File { get; set; } public long Size { get; set; } public string Sha256 { get; set; } }

/// <summary>
/// Looks for a newer release, downloads its installer and starts it. Nothing is trusted because of where it came from:
/// the notice must carry a signature made with the project's key, and the installer must match the size and SHA-256 in the notice.
/// </summary>
public sealed class Updater
{
    public const string Page = "https://github.com/Shmehade321/verdanthold/releases";
    public const string Key = "MFkwEwYHKoZIzj0CAQYIKoZIzj0DAQcDQgAE3tOzBvcthB9Fca2h+2tMYD09cQNqd9AwXf8196adPLESXT1Vd3wYxPzjWLxCNUH9Be6G1d7DP/pjwdMkHbByyQ==";
    const int MaxNotice = 64 << 10; const long MaxFile = 2L << 30;
    public static bool Asked; public static Updater Found;

    readonly string feed, files, key, current, game, store; readonly System.Net.Http.HttpClient web;
    public UpdateInfo Info; public UpdateFile Pick; public float Progress; public string Ready;

    public static string Current => (string)ProjectSettings.GetSetting("application/config/version", "0.0.0");
    public static string GameDir => System.IO.Path.GetDirectoryName(OS.GetExecutablePath());
    /// <summary>True for a copy made by the installer. Other copies are only told about a new version.</summary>
    public static bool Installed => System.IO.File.Exists(System.IO.Path.Combine(GameDir, "unins000.exe"));
    static string Store => ProjectSettings.GlobalizePath("user://updates");

    public Updater() : this(Page + "/latest/download/", Page + "/download/v{0}/", Key, Current, GameDir, Store) { }
    public Updater(string feed, string files, string key, string current, string game, string store)
    {
        (this.feed, this.files, this.key, this.current, this.game, this.store) = (feed, files, key, current, game, store);
        web = new System.Net.Http.HttpClient { Timeout = TimeSpan.FromSeconds(20) }; web.DefaultRequestHeaders.UserAgent.ParseAdd("Verdanthold");
    }

    /// <summary>Removes installers left over from the last update.</summary>
    public static void Tidy() { try { if (System.IO.Directory.Exists(Store)) System.IO.Directory.Delete(Store, true); } catch (Exception e) { GD.Print("updates folder: ", e.Message); } }

    /// <summary>True when a newer version with a valid signature is out.</summary>
    public async Task<bool> Check()
    {
        var text = await Small(feed + "update.json"); var sig = await Small(feed + "update.json.sig");
        using var k = ECDsa.Create(); k.ImportSubjectPublicKeyInfo(Convert.FromBase64String(key), out _);
        if (!k.VerifyData(text, sig, HashAlgorithmName.SHA256)) throw new InvalidOperationException("the update notice is not signed by this project");
        var i = JsonSerializer.Deserialize(text, JsonTypes.Default.UpdateInfo);
        if (!Version.TryParse(i.Version, out var v) || v.ToString(3) != i.Version || !Good(i.Full) || i.Small != null && !Good(i.Small)) throw new InvalidOperationException("the update notice is damaged");
        if (v <= Version.Parse(current)) return false;
        Info = i; Pick = i.Full;
        // hashing the art takes a second or two, so it happens only when there is something to fetch
        var art = System.IO.Path.Combine(game, "Art.pck"); if (i.Small != null && i.Art != null && System.IO.File.Exists(art) && await Task.Run(() => { using var f = System.IO.File.OpenRead(art); return Hash(f); }) == i.Art.ToLowerInvariant()) Pick = i.Small;
        return true;
    }
    static bool Good(UpdateFile f) => f?.File != null && Regex.IsMatch(f.File, @"\AVerdanthold-(Setup|Update)-[0-9.]+\.exe\z") && f.Size is > 0 and < MaxFile && f.Sha256 != null && Regex.IsMatch(f.Sha256, @"\A[0-9a-f]{64}\z");
    static string Hash(System.IO.Stream s) => Convert.ToHexStringLower(SHA256.HashData(s));
    async Task<byte[]> Small(string url)
    {
        using var stop = new CancellationTokenSource(TimeSpan.FromSeconds(20)); using var r = await web.GetAsync(url, HttpCompletionOption.ResponseHeadersRead, stop.Token); r.EnsureSuccessStatusCode(); using var s = await r.Content.ReadAsStreamAsync(stop.Token);
        var b = new byte[MaxNotice + 1]; int n = await s.ReadAtLeastAsync(b, b.Length, false, stop.Token); if (n > MaxNotice) throw new InvalidOperationException("the update notice is too large"); return b[..n];
    }

    /// <summary>Downloads the installer and checks it. A broken connection is picked up where it stopped, a few times. A file that does not match is deleted.</summary>
    public async Task Download(CancellationToken stop)
    {
        System.IO.Directory.CreateDirectory(store); var to = System.IO.Path.Combine(store, Pick.File); Progress = 0; bool good = false; if (Ready == to && await Task.Run(() => Same(to), stop)) { Progress = 1; return; } Ready = null;
        try
        {
            using (var f = System.IO.File.Create(to)) for (int left = 5; ; left--)
            {
                try { await Fetch(f, stop); break; }
                catch (Exception e) when (left > 0 && !stop.IsCancellationRequested && (e is System.IO.IOException or HttpRequestException { StatusCode: null } or OperationCanceledException)) { GD.Print("update download: ", e.Message); await Task.Delay(Retry, stop); }
            }
            good = await Task.Run(() => Same(to), stop);
            if (!good) throw new InvalidOperationException("the download does not match the update notice"); Ready = to;
        }
        finally { if (!good) try { System.IO.File.Delete(to); } catch (System.IO.IOException) { } }
    }
    bool Same(string file) { try { using var f = System.IO.File.OpenRead(file); return f.Length == Pick.Size && Hash(f) == Pick.Sha256; } catch (System.IO.FileNotFoundException) { return false; } }
    public int Retry = 3000;
    async Task Fetch(System.IO.FileStream f, CancellationToken stop)
    {
        using var q = new HttpRequestMessage(HttpMethod.Get, string.Format(files, Info.Version) + Pick.File); if (f.Length > 0) q.Headers.Range = new(f.Length, null);
        using var r = await web.SendAsync(q, HttpCompletionOption.ResponseHeadersRead, stop); r.EnsureSuccessStatusCode(); if (r.StatusCode != System.Net.HttpStatusCode.PartialContent || r.Content.Headers.ContentRange?.From != f.Length) f.SetLength(0); f.Position = f.Length;
        using var s = await r.Content.ReadAsStreamAsync(stop); var b = new byte[1 << 17];
        while (f.Length <= Pick.Size)
        {
            using var idle = CancellationTokenSource.CreateLinkedTokenSource(stop); idle.CancelAfter(TimeSpan.FromSeconds(60)); int k = await s.ReadAsync(b, idle.Token); if (k == 0) return;
            await f.WriteAsync(b.AsMemory(0, k), stop); Progress = Math.Min(1, (float)((double)f.Length / Pick.Size));
        }
    }

    /// <summary>Starts the installer, which waits for the game to close and opens the new version. The file is checked once more and kept from being swapped until it runs.</summary>
    void Install(CancellationToken stop)
    {
        using var f = new System.IO.FileStream(Ready, System.IO.FileMode.Open, System.IO.FileAccess.Read, System.IO.FileShare.Read); if (f.Length != Pick.Size || Hash(f) != Pick.Sha256) throw new InvalidOperationException("the installer was changed after the download");
        var p = new System.Diagnostics.ProcessStartInfo(Ready) { UseShellExecute = false }; foreach (var a in new[] { "/SILENT", "/SUPPRESSMSGBOXES", "/NORESTART", "/FROMGAME=1", "/DIR=" + game }) p.ArgumentList.Add(a);
        // asking Windows can take a minute; the installer changes nothing before the game closes, so it can still be stopped here
        stop.ThrowIfCancellationRequested(); using var run = Launch(p); if (!stop.IsCancellationRequested) return; try { run?.Kill(true); } catch (InvalidOperationException) { } throw new OperationCanceledException(stop);
    }
    public Func<System.Diagnostics.ProcessStartInfo, System.Diagnostics.Process> Launch = System.Diagnostics.Process.Start; public int Hold = 10000, Limit = 600000; public bool Held;
    /// <summary>Installs. An antivirus may hold a new file for some minutes while it looks at it, and Windows then says that access is denied. So this keeps trying, away from the main thread, because even asking can take a minute.</summary>
    public async Task Start(CancellationToken stop)
    {
        Held = false; var since = System.Diagnostics.Stopwatch.StartNew();
        while (true)
        {
            try { await Task.Run(() => Install(stop), stop); return; }
            catch (System.ComponentModel.Win32Exception e) when (e.NativeErrorCode == 5) { GD.Print("update: the installer is held, ", since.ElapsedMilliseconds / 1000, " s so far"); if (since.ElapsedMilliseconds + Hold > Limit) throw new InvalidOperationException("your antivirus has not released the installer yet. You can try again later"); Held = true; }
            await Task.Delay(Hold, stop);
        }
    }
}
