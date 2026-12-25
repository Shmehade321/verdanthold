using System.Collections.Concurrent; using Godot;
namespace Verdanthold;

/// <summary>The larger signal machines: comparator, observer, dispenser, note block, powered and detector rails, daylight sensor.</summary>
public sealed partial class World
{
    readonly Dictionary<Vector3I, int> levels = new(); readonly HashSet<Vector3I> seen = new(), sensors = new(); public readonly ConcurrentBag<Vector3I> LoadedSensors = new();
    /// <summary>Tells observers beside p that it changed, and forgets what a removed machine held.</summary>
    void Watch(Vector3I p, ushort was, ushort b)
    {
        for (int f = 0; f < 6; f++) { var q = p - Blocks.Face[f]; ushort o = Get(q); if (o >> 4 == Blocks.Observer && (o & 7) == f && seen.Add(q)) Sched(q, 2); }
        if (was >> 4 != b >> 4) { if (was >> 4 == Blocks.Dispenser || was >> 4 == Blocks.Hopper) Keep(p, null); if (was >> 4 == Blocks.Comparator) levels.Remove(p); if (b >> 4 == Blocks.Sensor) sensors.Add(p); if (was >> 4 is var w && (w == Blocks.Note || w == Blocks.Dispenser)) powered.Remove(p); }
    }
    public string Kept(Vector3I p) => Col(p.X >> 5, p.Z >> 5)?.Data.GetValueOrDefault(p.Y << 10 | (p.Z & 31) << 5 | p.X & 31);
    public void Keep(Vector3I p, string s) { var c = Col(p.X >> 5, p.Z >> 5); if (c == null) return; int k = p.Y << 10 | (p.Z & 31) << 5 | p.X & 31; lock (c.Furn) if (s == null) c.Data.Remove(k); else c.Data[k] = s; c.Modified = true; }
    /// <summary>Signal strength 0 to 15 that a gives to the cell to.</summary>
    int Power(Vector3I a, Vector3I to) { ushort b = Get(a); if (b >> 4 == Blocks.Comparator) return (b & 4) != 0 && a + Blocks.Facing[b & 3] == to ? levels.GetValueOrDefault(a, 15) : 0; if (b >> 4 == Blocks.Wire) return b & 15; return Powers(a, to) ? 15 : 0; }
    void Compare(Vector3I p, ushort b)
    {
        int f = b & 3; var side = Blocks.Facing[(f + 1) & 3]; var back = p - Blocks.Facing[f]; int A = Math.Max(Power(back, p), Fullness(back)); int S(Vector3I q) { ushort o = Get(q); return o >> 4 == Blocks.Wire || Blocks.Sh(o) == Shape.Repeater || Blocks.All[o >> 4].Key == "signal_block" ? Power(q, p) : 0; } int B = Math.Max(S(p + side), S(p - side)); int v = (b & 8) != 0 ? Math.Max(0, A - B) : A >= B ? A : 0;
        int was = (b & 4) != 0 ? levels.GetValueOrDefault(p, 15) : 0; if (v == was && levels.ContainsKey(p)) return; levels[p] = v; if (v > 0 != ((b & 4) != 0)) Set(p, (ushort)(b ^ 4)); Around(p + Blocks.Facing[f], 0); Touch(p + Blocks.Facing[f]);
    }
    /// <summary>How full the furniture standing in a cell is, 0 to 15.</summary>
    int Fullness(Vector3I c) { if (G == null) return 0; if (Get(c) >> 4 is var ci && (ci == Blocks.Dispenser || ci == Blocks.Hopper)) return Kept(c) != null ? 15 : 0; var m = (Vector3)c + new Vector3(.5f, .4f, .5f); foreach (var f in G.Furn.Live) { if (f.Pos.DistanceTo(m) > 3 || !FurnDefs.ByKey.TryGetValue(f.Type, out var d)) continue; if ((d.Act & (FA.Store | FA.Item)) == 0 || !Furniture.Bounds(d, f.Pos, f.Rot).Grow(.15f).HasPoint(m)) continue; if ((d.Act & FA.Item) != 0) return string.IsNullOrEmpty(f.Data) ? 0 : 1 + (f.State & 7); int n = (f.Data ?? "").Split('|').Count(s => s != ""); return n == 0 ? 0 : 1 + n * 14 / 27; } return 0; }
    void Machine(Vector3I p, ushort b)
    {
        int id = b >> 4, st = b & 15; if (id == Blocks.Hopper) { Pass(p, st & 7); return; } if (id == Blocks.Observer) { if ((st & 8) != 0) { Set(p, (ushort)(b & ~8)); Around(p - Blocks.Face[st & 7], 0); } else if (seen.Contains(p)) { Set(p, (ushort)(b | 8)); Around(p - Blocks.Face[st & 7], 0); Sched(p, 3); } seen.Remove(p); return; }
        bool pw = Powered(p, null), mem = powered.Contains(p); if (pw == mem) return; if (pw) powered.Add(p); else powered.Remove(p); if (!pw || G == null) return; if (id == Blocks.Note) Ring(p, b); else Dispense(p, b);
    }
    /// <summary>A hopper takes one item at a time from the cupboard or hopper above it and hands it to whatever it points at. A signal stops it.</summary>
    void Pass(Vector3I p, int f)
    {
        if (G == null || Powered(p, null)) return; bool moved = false; var to = p + Blocks.Face[f]; string has = Kept(p); if (has != null && Give(to, has)) { Keep(p, null); has = null; moved = true; } if (has == null && Take(p + Vector3I.Up) is { } got) { Keep(p, got); moved = true; } if (moved) { G.Audio.Play("click", p, .15f); foreach (var d in Blocks.Face) { Touch(p + d); Touch(to + d); } Sched(p, 8); }
    }
    FurnItem Store(Vector3I c) { var m = (Vector3)c + new Vector3(.5f, .4f, .5f); foreach (var f in G.Furn.Live) if (f.Pos.DistanceTo(m) < 3 && FurnDefs.ByKey.TryGetValue(f.Type, out var d) && (d.Act & FA.Store) != 0 && Furniture.Bounds(d, f.Pos, f.Rot).Grow(.15f).HasPoint(m)) return f; return null; }
    string Take(Vector3I c) { if (Get(c) >> 4 == Blocks.Hopper) { var k = Kept(c); if (k != null) Keep(c, null); return k; } if (Store(c) is not { } f) return null; var q = (f.Data ?? "").Split('|'); int i = Array.FindIndex(q, s => s != ""); if (i < 0) return null; var it = q[i]; q[i] = ""; f.Data = string.Join('|', q); G.Furn.ColOf(f).Modified = true; return it; }
    bool Give(Vector3I c, string it) { int id = Get(c) >> 4; if (id == Blocks.Hopper || id == Blocks.Dispenser) { if (Kept(c) != null) return false; Keep(c, it); return true; } if (Store(c) is not { } f) return false; var q = (f.Data ?? "").Split('|').ToList(); while (q.Count < 27) q.Add(""); int i = q.IndexOf(""); if (i < 0) return false; q[i] = it; f.Data = string.Join('|', q); G.Furn.ColOf(f).Modified = true; return true; }
    static readonly string[] voices = { "note_harp", "note_bass", "note_bell", "note_drum", "note_flute" };
    /// <summary>The block underneath picks the instrument: wood is a bass, glass a bell, stone a drum, cloth a flute, anything else a harp.</summary>
    public void Ring(Vector3I p, ushort b) { ushort u = Get(p + Vector3I.Down); int v = u == 0 ? 0 : Blocks.All[u >> 4].Sound switch { Snd.Wood => 1, Snd.Glass => 2, Snd.Stone => 3, Snd.Cloth => 4, _ => 0 }; G.Audio.Note(voices[v], (Vector3)p + Vector3.One * .5f, MathF.Pow(2, ((b & 15) - 6) / 12f)); G.Fx.Sparkle((Vector3)p + new Vector3(.5f, 1.15f, .5f)); }
    void Dispense(Vector3I p, ushort b)
    {
        var d = Blocks.Face[b & 7]; var q = p + d; var it = Items.Get(Kept(p)); var mid = (Vector3)q + Vector3.One * .5f; if (it == null) { G.Audio.Play("click", p, .6f); return; } ushort o = Get(q); bool free = Blocks.Has(o, BF.Replace); G.Audio.Play("pop", mid, .6f); G.Fx.Smoke(mid - (Vector3)d * .3f, .15f, .4f);
        if (it.Kind == Kind.Block) { if (it.Block.Id == Blocks.Tnt) { if (free) { Set(q, 0); G.Ents.Tnt(q); } return; } ushort put = Blocks.Default(it.Block.Id); if (o >> 4 == it.Block.Id) Set(q, 0); else if (free && Supported(q, put)) Set(q, put); return; } if (it.Kind != Kind.Tool) return; var k = it.Key[2..];
        if (k is "bucket_water" or "bucket_lava") { int l = k == "bucket_water" ? Blocks.Water : Blocks.Lava; if (o == Blocks.Default(l)) Set(q, 0); else if (free) Set(q, Blocks.Default(l)); } else if (k == "bucket") { if (Blocks.Sh(o) is Shape.Water or Shape.Lava) Set(q, 0); } else if (k == "firework") G.Fx.Rocket(mid, (Vector3)d * 5 + Vector3.Up * 18, 1.3f, G.Audio); else if (k == "lighter") { if (o >> 4 == Blocks.Tnt) Ignite(q); else G.Fx.Flame(mid, .2f); } else if (k == "growth") { if (o >> 4 == Blocks.Wheat) Set(q, (ushort)(o & ~15 | 7)); else if (Blocks.TreeOf(o) is { } tr) GrowTree(tr, q); G.Fx.Sparkle(mid); }
        else if (k is "boat" or "minecart") { if (G.Ents.Vehicles.Count < 40) G.AddVehicle(k == "boat" ? new Boat { Position = (Vector3)q + new Vector3(.5f, .1f, .5f) } : new Cart { Position = (Vector3)q + new Vector3(.5f, .1f, .5f) }); } else if (k.StartsWith("spawn_") && G.Ents.Mobs.Count < 60) G.Ents.Spawn(k[6..], mid - Vector3.Up * .4f, true);
    }
    // ---- rails ----
    void PowerRail(Vector3I p, ushort b) { var ax = (b & 1) != 0 ? Vector3I.Right : Vector3I.Back; bool pw = Powered(p, null); foreach (var d in new[] { ax, -ax }) for (int i = 1, y = 0; i <= 8 && !pw; i++) { var q = p + d * i + Vector3I.Up * y; if (Get(q) >> 4 != Blocks.RailPower) { if (Get(q + Vector3I.Up) >> 4 == Blocks.RailPower) { y++; q += Vector3I.Up; } else if (Get(q + Vector3I.Down) >> 4 == Blocks.RailPower) { y--; q += Vector3I.Down; } else break; } pw = Powered(q, null); } if (pw != ((b & 8) != 0)) { Set(p, (ushort)(b ^ 8)); foreach (var d in new[] { ax, -ax }) for (int y = -1; y < 2; y++) Touch(p + d + Vector3I.Up * y); } }
    public void RailOn(Vector3I c) { ushort b = Get(c); if (b >> 4 != Blocks.RailDetect || (b & 8) != 0) return; Set(c, (ushort)(b | 8)); Around(c, 0); Sched(c, 8); G?.Audio.Play("click", c, .4f); }
    void DetectRail(Vector3I p, ushort b) { if ((b & 8) == 0) return; if (G != null && G.Ents.Vehicles.Any(v => v is Cart && (v.Position - ((Vector3)p + new Vector3(.5f, .1f, .5f))).Length() < .9f)) { Sched(p, 8); return; } Set(p, (ushort)(b & ~8)); Around(p, 0); }
    // ---- daylight ----
    void Daylight() { while (LoadedSensors.TryTake(out var n)) sensors.Add(n); if (sensors.Count == 0 || G == null) return; foreach (var p in sensors.ToArray()) { if (!Loaded(p.X, p.Z)) continue; ushort b = Get(p); if (b >> 4 != Blocks.Sensor) { sensors.Remove(p); continue; } bool lit = G.Sky.SunDir.Y > .06f && Light(p.X, p.Y, p.Z) >> 12 > 7, on = lit != ((b & 8) != 0); if (on != ((b & 1) != 0)) { Set(p, (ushort)(b ^ 1)); Around(p, 0); } } }
}
