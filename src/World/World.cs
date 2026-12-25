using System.Collections.Concurrent;
using Godot;
namespace Verdanthold;

/// <summary>Owns the loaded columns, streams them around the camera and turns edits into light and mesh jobs. Block changes happen on the main thread only.</summary>
public sealed partial class World : IDisposable
{
    public readonly ConcurrentDictionary<long, Column> Cols = new(); public readonly WorldGen Gen; public readonly Jobs Jobs = new(); public readonly ChunkView View; public SaveGame Save;
    readonly ConcurrentQueue<MeshResult> done = new(); readonly ConcurrentQueue<Column> ready = new(); readonly ConcurrentQueue<(Column, int)> lit = new(); int genBusy, lightBusy, meshBusy; public int MeshBusy => meshBusy;
    public int Radius { get; private set; } = 8; (int dx, int dz)[] order; public Vector3 Cam; int ccx = int.MaxValue, ccz; public event Action<Column> ColumnReady, ColumnGone; public event Action<Vector3I, ushort, ushort> Changed;
    public static long Key(int x, int z) => (long)x << 32 | (uint)z;
    public World(WorldGen g, SaveGame save, Node3D host) { Gen = g; Save = save; if (save != null) save.Found = LoadedSensors.Add; View = new ChunkView(host, this); SetRadius(8); }
    public void SetRadius(int r) { Radius = r; var l = new List<(int, int)>(); int R = r + 3; for (int z = -R; z <= R; z++) for (int x = -R; x <= R; x++) if (x * x + z * z <= R * R + 1) l.Add((x, z)); l.Sort((a, b) => (a.Item1 * a.Item1 + a.Item2 * a.Item2).CompareTo(b.Item1 * b.Item1 + b.Item2 * b.Item2)); order = l.ToArray(); ccx = int.MaxValue; }
    public Column Col(int cx, int cz) => Cols.TryGetValue(Key(cx, cz), out var c) ? c : null;
    Column lastCol;
    Column ColAt(int x, int z) { x >>= 5; z >>= 5; var l = lastCol; if (l != null && l.X == x && l.Z == z) return l; Cols.TryGetValue(Key(x, z), out l); if (l != null) lastCol = l; return l; }
    public ushort Get(int x, int y, int z) { var c = ColAt(x, z); return c == null || c.State < 2 ? (ushort)0 : c.Get(x, y, z); }
    public ushort Get(Vector3I p) => Get(p.X, p.Y, p.Z);
    public ushort Light(int x, int y, int z) { var c = ColAt(x, z); return c == null || c.State < 4 ? (ushort)0xF000 : c.Light(x, y, z); }
    public int TopSolid(int x, int z) { var c = ColAt(x, z); if (c == null || c.State < 2) return 0; for (int y = Math.Min(255, c.MaxY); y > 0; y--) if (Blocks.Has(c.Get(x, y, z), BF.Solid) && Blocks.Sh(c.Get(x, y, z)) != Shape.Leaves) return y; return 0; }
    public bool Loaded(int x, int z) { var c = ColAt(x, z); return c != null && c.State >= 4; }
    public bool Shown(int cx, int cz) { var c = Col(cx, cz); return c != null && c.State >= 5; }
    public Biome BiomeAt(int x, int z) { var c = ColAt(x, z); return c?.Biome == null ? Gen.At(x, z).B : (Biome)c.Biome[(z & 31) << 5 | x & 31]; }
    bool Neigh(int cx, int cz, int minState, out Column[] n) { n = new Column[9]; for (int z = 0; z < 3; z++) for (int x = 0; x < 3; x++) { if (!Cols.TryGetValue(Key(cx + x - 1, cz + z - 1), out var c) || c.State < minState) return false; n[z * 3 + x] = c; } return true; }

    // ---- edits ----
    readonly HashSet<(int, int, int)> dirtySec = new(); readonly HashSet<(int, int)> dirtyLight = new();
    static byte LightClass(ushort b) => Blocks.Opaque(b) ? (byte)255 : Blocks.Has(b, BF.Sink) ? (byte)254 : Blocks.Attn[b >> 4];
    public bool Set(int x, int y, int z, ushort b, bool notify = true)
    {
        if ((uint)y >= 256) return false; var c = ColAt(x, z); if (c == null || c.State < 4) return false; ushort was = c.Get(x, y, z); if (was == b) return false; c.Set(x, y, z, b); c.Modified = true; int s = y >> 5, lx = x & 31, ly = y & 31, lz = z & 31;
        for (int dy = ly == 0 ? -1 : 0; dy <= (ly == 31 ? 1 : 0); dy++) for (int dz = lz == 0 ? -1 : 0; dz <= (lz == 31 ? 1 : 0); dz++) for (int dx = lx == 0 ? -1 : 0; dx <= (lx == 31 ? 1 : 0); dx++) if ((uint)(s + dy) < 8) dirtySec.Add((c.X + dx, s + dy, c.Z + dz));
        if (LightClass(was) != LightClass(b) || Blocks.EmitOf(was) != Blocks.EmitOf(b) || was >> 4 == Blocks.LightAir || b >> 4 == Blocks.LightAir) for (int dz = -1; dz <= 1; dz++) for (int dx = -1; dx <= 1; dx++) { if (dx < 0 && lx > 15 || dx > 0 && lx < 16 || dz < 0 && lz > 15 || dz > 0 && lz < 16) continue; dirtyLight.Add((c.X + dx, c.Z + dz)); }
        Changed?.Invoke(new(x, y, z), was, b); Watch(new(x, y, z), was, b); if (notify) Notify(x, y, z); return true;
    }
    public bool Set(Vector3I p, ushort b, bool notify = true) => Set(p.X, p.Y, p.Z, b, notify);
    void FlushEdits()
    {
        if (dirtySec.Count == 0 && dirtyLight.Count == 0) return; var secs = dirtySec.ToArray(); dirtySec.Clear();
        if (dirtyLight.Count == 0) { foreach (var (x, s, z) in secs) Remesh(x, s, z, -1000); return; }
        var ls = dirtyLight.ToArray(); dirtyLight.Clear(); int left = ls.Length; var after = new ConcurrentBag<(int, int, int)>(secs);
        foreach (var (lx, lz) in ls) Jobs.Add(-2000, () => { try { if (Neigh(lx, lz, 2, out var n) && n[4].State >= 4) { int ch; lock (n[4]) ch = Lighting.Inst.Run(n); for (int s = 0; s < 8; s++) if ((ch >> s & 1) != 0) after.Add((lx, s, lz)); } } finally { if (Interlocked.Decrement(ref left) == 0) foreach (var (x, s, z) in after.Distinct()) Remesh(x, s, z, -1000); } });
    }
    /// <summary>Asks for a fresh mesh of one section. Safe from any thread.</summary>
    void Remesh(int x, int s, int z, float pri)
    {
        if (!Neigh(x, z, 4, out var n) || n[4].State < 5 && n[4].Lod < 0) return; var sec = n[4].Sec[s]; int rev = Interlocked.Increment(ref sec.MeshRev); Jobs.Add(pri, () => { if (sec.MeshRev != rev) return; var r = Mesher.Inst.Build(n, s, Math.Max(0, n[4].Lod), rev); done.Enqueue(r); });
    }

    // ---- streaming ----
    int LodFor(float d) => d < 3.2f ? 0 : d < 6.2f ? 1 : 2; public double UploadMs = 2.0; public int Shows; int scan;
    public void Update(Vector3 cam, Vector3 fwd, double budgetScale = 1)
    {
        Cam = cam; int cx = Mathf.FloorToInt(cam.X) >> 5, cz = Mathf.FloorToInt(cam.Z) >> 5; if (cx != ccx || cz != ccz) { ccx = cx; ccz = cz; Unload(); scan = 0; View.Dirty = true; }
        while (ready.TryDequeue(out var c)) { ColumnReady?.Invoke(c); }
        FlushEdits();
        int gl = Jobs.Count * 2 + 2, ll = Jobs.Count * 2, ml = Jobs.Count * 2 + 2; bool all = true; var f2 = new Vector2(fwd.X, fwd.Z).Normalized();
        for (int i = scan; i < order.Length; i++)
        {
            if (Volatile.Read(ref genBusy) >= gl && Volatile.Read(ref lightBusy) >= ll || Volatile.Read(ref meshBusy) >= ml) { all = false; break; } var (dx, dz) = order[i]; int x = cx + dx, z = cz + dz; float d = MathF.Sqrt(dx * dx + dz * dz); long k = Key(x, z); float pri = d - (d > 1.5f ? (dx * f2.X + dz * f2.Y) * .45f : 2);
            if (!Cols.TryGetValue(k, out var c)) { all = false; if (genBusy >= gl) continue; c = new Column(x, z) { State = 1 }; Cols[k] = c; Interlocked.Increment(ref genBusy); var cc = c; Jobs.Add(pri + 4, () => { try { if (Save == null || !Save.LoadColumn(cc, Gen)) Gen.Generate(cc); cc.State = 2; ready.Enqueue(cc); } finally { Interlocked.Decrement(ref genBusy); } }); continue; }
            if (d > Radius + 1.5f) continue; if (c.State == 1 || c.State == 3) { all = false; continue; }
            if (c.State == 2) { all = false; if (lightBusy >= ll || !Neigh(x, z, 2, out var n)) continue; c.State = 3; Interlocked.Increment(ref lightBusy); Jobs.Add(pri + 2, () => { try { lock (n[4]) Lighting.Inst.Run(n); n[4].State = 4; } finally { Interlocked.Decrement(ref lightBusy); } }); continue; }
            if (d > Radius + .1f) continue; int lod = LodFor(d); if (c.State == 4 && c.Lod < 0 || c.State == 5 && c.Lod != lod && (lod < c.Lod || d > (c.Lod == 0 ? 4.4f : 7.4f)))
            {
                all = false; if (meshBusy >= ml || !Neigh(x, z, 4, out var n)) continue; bool first = c.Lod < 0; c.Lod = lod; Interlocked.Increment(ref meshBusy);
                Jobs.Add(pri, () => { try { for (int s = 0; s < 8; s++) { var sec = n[4].Sec[s]; if (!first && !sec.Any) continue; int rev = Interlocked.Increment(ref sec.MeshRev); done.Enqueue(Mesher.Inst.Build(n, s, lod, rev)); } n[4].State = 5; } finally { Interlocked.Decrement(ref meshBusy); } });
            }
        }
        if (all) scan = order.Length; long t0 = System.Diagnostics.Stopwatch.GetTimestamp(); double lim = UploadMs * budgetScale; while (done.TryDequeue(out var r)) { if (Cols.TryGetValue(Key(r.Col.X, r.Col.Z), out var live) && live == r.Col) { var sec = r.Col.Sec[r.S]; if (r.Rev >= sec.Applied) { sec.Applied = r.Rev; View.Apply(r); Shows++; } } if (System.Diagnostics.Stopwatch.GetElapsedTime(t0).TotalMilliseconds > lim) break; }
        View.Cull(cam);
    }
    public bool Settled => scan >= order.Length && done.IsEmpty && meshBusy == 0;
    public void Rescan() => scan = 0;
    void Unload()
    {
        int R = Radius + 4; foreach (var kv in Cols) { var c = kv.Value; int dx = c.X - ccx, dz = c.Z - ccz; if (dx * dx + dz * dz <= R * R || c.State is 1 or 3) continue; Drop(c); }
    }
    void Drop(Column c) { ColumnGone?.Invoke(c); if (c.Modified) Save?.SaveColumn(c); View.Remove(c); Cols.TryRemove(Key(c.X, c.Z), out _); if (lastCol == c) lastCol = null; }
    public void SaveAll() { if (Save == null) return; foreach (var c in Cols.Values) if (c.Modified && c.State >= 2) { Save.SaveColumn(c); c.Modified = false; } }
    /// <summary>Forces every section to be built again, after a quality change.</summary>
    public void Rebuild() { foreach (var c in Cols.Values) if (c.State == 5) { c.State = 4; c.Lod = -1; } scan = 0; }
    public void Dispose() { SaveAll(); Jobs.Dispose(); View.Dispose(); Cols.Clear(); }
}
