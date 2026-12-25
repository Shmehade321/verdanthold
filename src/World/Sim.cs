using Godot;
namespace Verdanthold;

/// <summary>Everything that changes on its own: flowing water and lava, falling sand, plants, and signal machines. Runs 20 times a second.</summary>
public sealed partial class World
{
    public Game G; readonly PriorityQueue<Vector3I, long> due = new(); readonly HashSet<(Vector3I, int)> queued = new(); public long Now; readonly Random rnd = new(); double acc; int quiet;
    public void Wake(Vector3I p) => Touch(p);
    void Sched(Vector3I p, int d) { if (queued.Add((p, 0))) due.Enqueue(p, Now + d); }
    void Notify(int x, int y, int z) { var p = new Vector3I(x, y, z); Touch(p); foreach (var d in Blocks.Face) Touch(p + d); foreach (var f in Blocks.Facing) { TouchWire(p + f + Vector3I.Up); TouchWire(p + f + Vector3I.Down); } }
    void TouchWire(Vector3I p) { if (Get(p) >> 4 == Blocks.Wire) Sched(p, 1); }
    void Touch(Vector3I p)
    {
        ushort b = Get(p); if (b == 0) return; int id = b >> 4; var s = Blocks.Shapes[id]; if (s == Shape.Water) Sched(p, 4); else if (s == Shape.Lava) Sched(p, 12); else if (Blocks.Has(b, BF.Falls)) Sched(p, 2); else if (s is Shape.Wire or Shape.Repeater or Shape.Door or Shape.Gate or Shape.Trapdoor or Shape.Piston || id == Blocks.LampSw || id == Blocks.Tnt || id == Blocks.TorchPow || id == Blocks.Note || id == Blocks.Dispenser || id == Blocks.Hopper || id == Blocks.RailPower || id == Blocks.Observer && (b & 8) != 0 || id == Blocks.RailDetect && (b & 8) != 0) Sched(p, id == Blocks.Comparator || id == Blocks.Observer ? 2 : id == Blocks.RailDetect ? 8 : s == Shape.Repeater ? ((b & 8) != 0 ? 8 : 2) : id == Blocks.TorchPow ? 2 : 1); else if (s == Shape.Button && (b & 8) != 0) Sched(p, 20); else if (s == Shape.Plate && (b & 1) != 0) Sched(p, 12);
        if (!Supported(p, b)) { G?.Fx.Break(p, b, this); Set(p, 0); }
    }
    public bool Supported(Vector3I p, ushort b)
    {
        var s = Blocks.Sh(b); int st = b & 15; bool Sol(Vector3I q) { ushort o = Get(q); return Blocks.Opaque(o) || Blocks.Sh(o) is Shape.Slab or Shape.Stairs or Shape.Wall or Shape.Fence or Shape.Column or Shape.Leaves or Shape.Beam or Shape.Panel or Shape.Machine or Shape.Sensor || Blocks.Has(o, BF.Glass); }
        switch (s) { case Shape.Torch: st &= 7; return st == 0 ? Sol(p + Vector3I.Down) : Sol(p + Blocks.Facing[st - 1]); case Shape.Lever: case Shape.Button: st &= 7; return st == 0 ? Sol(p + Vector3I.Down) : st == 5 ? Sol(p + Vector3I.Up) : Sol(p + Blocks.Facing[st - 1]); case Shape.Ladder: case Shape.Vine: return Sol(p + Blocks.Facing[st & 3]) || Get(p + Vector3I.Up) == b; case Shape.Lily: return Get(p + Vector3I.Down) >> 4 == Blocks.Water; case Shape.Crop: return Get(p + Vector3I.Down) >> 4 == Blocks.Farmland; case Shape.Door: return (st & 8) != 0 ? Blocks.Sh(Get(p + Vector3I.Down)) == Shape.Door : Blocks.Sh(Get(p + Vector3I.Up)) == Shape.Door && Sol(p + Vector3I.Down); }
        return !Blocks.Has(b, BF.NeedsFloor) || Sol(p + Vector3I.Down);
    }
    public void Tick(double dt, Vector3 cam)
    {
        acc = Math.Min(acc + dt, .15); while (acc >= .05) { acc -= .05; Now++; Step(cam); if (Now % 20 == 0) Daylight(); }
    }
    void Step(Vector3 cam)
    {
        int n = 0; while (n < 900 && due.TryPeek(out _, out long at) && at <= Now) { var p = due.Dequeue(); queued.Remove((p, 0)); Run(p); n++; }
        int cx = Mathf.FloorToInt(cam.X) >> 5, cz = Mathf.FloorToInt(cam.Z) >> 5; if (G?.Save?.Info.NoGrowth != true) for (int i = 0; i < 90; i++) { var c = Col(cx + rnd.Next(-3, 4), cz + rnd.Next(-3, 4)); if (c == null || c.State < 5) continue; int s = rnd.Next(1, 6); if (c.Sec[s].Blocks == null) continue; int x = rnd.Next(32), y = s * 32 + rnd.Next(32), z = rnd.Next(32); ushort b = c.Get(x, y, z); if (Blocks.Has(b, BF.Tick)) Grow(new(c.X * 32 + x, y, c.Z * 32 + z), b); }
    }
    void Grow(Vector3I p, ushort b)
    {
        int id = b >> 4; if (id == Blocks.Grass) { if (Blocks.Opaque(Get(p + Vector3I.Up))) { Set(p, Blocks.Default(Blocks.Dirt), false); return; } var q = p + new Vector3I(rnd.Next(-1, 2), rnd.Next(-2, 2), rnd.Next(-1, 2)); if (Get(q) == Blocks.Default(Blocks.Dirt) && !Blocks.Has(Get(q + Vector3I.Up), BF.Opaque) && Get(q + Vector3I.Up) >> 4 != Blocks.Water && Light(q.X, q.Y + 1, q.Z) >> 12 > 8) Set(q, Blocks.Default(Blocks.Grass), false); }
        else if (id == Blocks.Wheat) { if ((b & 7) < 7 && rnd.Next(3) == 0) Set(p, (ushort)(b + 1), false); } else if (Blocks.TreeOf(b) is { } tr && rnd.Next(5) == 0) GrowTree(tr, p);
    }
    public void GrowTree(string kind, Vector3I p) { Set(p, 0, false); Trees.Grow(kind, rnd.Next(), p.X, p.Y, p.Z, (x, y, z, b, f) => { ushort was = Get(x, y, z); if (was == 0 || Blocks.Has(was, BF.Replace) || f && Blocks.Sh(was) == Shape.Leaves) Set(x, y, z, b, false); }); }
    void Run(Vector3I p)
    {
        ushort b = Get(p); if (b == 0 || !Loaded(p.X, p.Z)) return; int id = b >> 4, st = b & 15; var s = Blocks.Shapes[id];
        if (s is Shape.Water or Shape.Lava) { Fluid(p, b); return; }
        if (Blocks.Has(b, BF.Falls)) { ushort u = Get(p + Vector3I.Down); if (p.Y > 0 && Blocks.Has(u, BF.Replace)) { Set(p, 0); if (G != null) G.Ents.Fall(p, b); else { var q = p; while (q.Y > 1 && Blocks.Has(Get(q + Vector3I.Down), BF.Replace)) q += Vector3I.Down; Set(q, b); } } return; }
        if (id == Blocks.Wire) { Net(p); return; } if (id == Blocks.Comparator) { Compare(p, b); return; } if (s == Shape.Machine || id == Blocks.Note) { Machine(p, b); return; } if (id == Blocks.RailPower) { PowerRail(p, b); return; } if (id == Blocks.RailDetect) { DetectRail(p, b); return; }
        if (s == Shape.Button) { if ((st & 8) != 0) { Set(p, (ushort)(b & ~8)); Around(p, b); } return; } if (s == Shape.Plate) { if (G != null && G.Ents.AnyOn(p)) { Sched(p, 6); return; } if (st != 0) { Set(p, (ushort)(b & ~15)); Around(p, b); } return; }
        bool pw = s == Shape.Repeater ? Powers(p + -Blocks.Facing[st & 3], p) : id == Blocks.TorchPow ? Powered(p + ((st & 7) == 0 ? Vector3I.Down : Blocks.Facing[(st & 7) - 1]), p) : Powered(p, null);
        if (s == Shape.Repeater) { if (pw != ((st & 4) != 0)) { Set(p, (ushort)(b ^ 4)); Around(p + Blocks.Facing[st & 3], 0); } return; } if (id == Blocks.TorchPow) { if (pw == ((st & 8) == 0)) Set(p, (ushort)(b ^ 8)); return; }
        if (id == Blocks.LampSw) { if (pw != ((st & 1) != 0)) Set(p, (ushort)(b ^ 1), false); return; } if (id == Blocks.Tnt) { if (pw) Ignite(p); return; }
        if (s is Shape.Door or Shape.Gate or Shape.Trapdoor) { if (s == Shape.Door) { if ((st & 8) != 0) { p += Vector3I.Down; b = Get(p); if (Blocks.Sh(b) != Shape.Door) return; st = b & 15; } pw = Powered(p, null) || Powered(p + Vector3I.Up, null); } bool open = (st & 4) != 0, mem = powered.Contains(p); if (pw == mem) return; if (pw) powered.Add(p); else powered.Remove(p); if (open != pw) Toggle(p); return; }
        if (s == Shape.Piston) { if (pw != ((st & 8) != 0)) Push(p, b, pw); }
    }
    readonly HashSet<Vector3I> powered = new(); public void Ripple(Vector3I p) => Around(p, 0); void Around(Vector3I p, ushort b) { foreach (var d in Blocks.Face) { Touch(p + d); foreach (var e in Blocks.Face) Touch(p + d + e); } }
    /// <summary>Presses the plate a player or animal is standing on.</summary>
    public void Tread(Vector3 at) { var c = new Vector3I(Mathf.FloorToInt(at.X), Mathf.FloorToInt(at.Y + .05f), Mathf.FloorToInt(at.Z)); ushort b = Get(c); if (Blocks.Sh(b) != Shape.Plate || (b & 1) != 0) return; Set(c, (ushort)(b | 1)); Around(c, b); G?.Audio.Play("click", c, .4f); }
    public void Ignite(Vector3I p) { Set(p, 0); G?.Ents.Tnt(p); }
    public void Toggle(Vector3I p)
    {
        ushort b = Get(p); var s = Blocks.Sh(b); ushort n = (ushort)(b ^ 4); Set(p, n, false); if (s == Shape.Door) { var o = (b & 8) != 0 ? p + Vector3I.Down : p + Vector3I.Up; ushort q = Get(o); if (q >> 4 == b >> 4) { Set(o, (ushort)(q ^ 4), false); } } G?.Audio.Play((n & 4) != 0 ? "open" : "close", (Vector3)p + Vector3.One * .5f, .6f);
    }
    // ---- signals ----
    /// <summary>Does the block at a send power into the cell to?</summary>
    bool Powers(Vector3I a, Vector3I to)
    {
        ushort b = Get(a); int id = b >> 4, st = b & 15; if (id == Blocks.Wire) return st > 0 && a.Y >= to.Y; if (id == Blocks.Lever || id == Blocks.Button) return (st & 8) != 0; if (id == Blocks.PlateStone) return st != 0; if (id == Blocks.TorchPow) return (st & 8) == 0; if (id == Blocks.Observer) return (st & 8) != 0 && a - Blocks.Face[st & 7] == to; if (id == Blocks.RailDetect) return (st & 8) != 0; if (id == Blocks.Sensor) return (st & 1) != 0; if (id == Blocks.Repeater || id == Blocks.Comparator) return (st & 4) != 0 && a + Blocks.Facing[st & 3] == to; if (Blocks.All[id].Key == "signal_block") return true;
        if (Blocks.Opaque(b)) foreach (var d in Blocks.Face) { var q = a + d; if (q == to) continue; ushort o = Get(q); int t = o >> 4, m = o & 7; if ((t == Blocks.Lever || t == Blocks.Button) && (o & 8) != 0 && q + (m == 0 ? Vector3I.Down : m == 5 ? Vector3I.Up : Blocks.Facing[m - 1]) == a) return true; if (t == Blocks.PlateStone && (o & 15) != 0 && d == Vector3I.Up) return true; if (t == Blocks.Observer && (o & 8) != 0 && q - Blocks.Face[m & 7] == a) return true; if (t == Blocks.RailDetect && (o & 8) != 0 && d == Vector3I.Up) return true; if ((t == Blocks.Repeater || t == Blocks.Comparator) && (o & 4) != 0 && q + Blocks.Facing[o & 3] == a) return true; if (t == Blocks.Wire && (o & 15) > 0 && d == Vector3I.Up && Get(to) >> 4 != Blocks.Wire) return true; }
        return false;
    }
    bool Powered(Vector3I p, Vector3I? skip) { foreach (var d in Blocks.Face) if (p + d != skip && Powers(p + d, p)) return true; return false; }
    /// <summary>Works out the strength of a whole connected run of wire at once.</summary>
    void Net(Vector3I start)
    {
        var net = new Dictionary<Vector3I, int> { [start] = 0 }; var q = new Queue<Vector3I>(); q.Enqueue(start); IEnumerable<Vector3I> Next(Vector3I p) { foreach (var f in Blocks.Facing) { var a = p + f; if (Get(a) >> 4 == Blocks.Wire) yield return a; else if (Blocks.Opaque(Get(a))) { if (!Blocks.Opaque(Get(p + Vector3I.Up)) && Get(a + Vector3I.Up) >> 4 == Blocks.Wire) yield return a + Vector3I.Up; } else if (Get(a + Vector3I.Down) >> 4 == Blocks.Wire) yield return a + Vector3I.Down; } }
        while (q.Count > 0 && net.Count < 3000) { var p = q.Dequeue(); foreach (var a in Next(p)) if (net.TryAdd(a, 0)) q.Enqueue(a); }
        var pq = new PriorityQueue<Vector3I, int>(); foreach (var p in net.Keys.ToArray()) { int src = 0; foreach (var d in Blocks.Face) { var a = p + d; if (Get(a) >> 4 == Blocks.Wire) continue; src = Math.Max(src, Power(a, p)); if (src == 15) break; } if (src > 0) { net[p] = src; pq.Enqueue(p, -src); } }
        while (pq.TryDequeue(out var p, out int v)) { v = -v; if (net[p] != v || v <= 1) continue; foreach (var a in Next(p)) if (net.TryGetValue(a, out int o) && o < v - 1) { net[a] = v - 1; pq.Enqueue(a, -(v - 1)); } }
        var ch = new List<Vector3I>(); foreach (var (p, v) in net) { ushort b = Get(p); if ((b & 15) != v) { Set(p, (ushort)(Blocks.Wire << 4 | v), false); ch.Add(p); } queued.Remove((p, 0)); } foreach (var p in ch) foreach (var d in Blocks.Face) { var a = p + d; if (Get(a) >> 4 != Blocks.Wire) Touch(a); if (d == Vector3I.Down || Blocks.Opaque(Get(a))) foreach (var e in Blocks.Face) if (Get(a + e) >> 4 != Blocks.Wire) Touch(a + e); }
    }
    void Push(Vector3I p, ushort b, bool ext)
    {
        var d = Blocks.Face[b & 7]; if (ext) { var line = new List<Vector3I>(); var q = p + d; while (!Blocks.Has(Get(q), BF.Replace)) { ushort o = Get(q); if (line.Count >= 10 || o >> 4 == Blocks.Bedrock || o >> 4 == Blocks.PistonHead || o >> 4 == Blocks.Dispenser || Blocks.Sh(o) is Shape.Door or Shape.Piston && (o & 8) != 0 || q.Y is < 1 or > 254) return; line.Add(q); q += d; } for (int i = line.Count - 1; i >= 0; i--) Set(line[i] + d, Get(line[i])); Set(p, (ushort)(b | 8), false); Set(p + d, (ushort)(Blocks.PistonHead << 4 | b & 7)); G?.Ents.Shove(p + d, d); }
        else { Set(p, (ushort)(b & ~8), false); if (Get(p + d) >> 4 == Blocks.PistonHead) { ushort pull = b >> 4 == Blocks.Sticky ? Get(p + d * 2) : (ushort)0; if (pull != 0 && !Blocks.Has(pull, BF.Replace) && pull >> 4 != Blocks.Bedrock && pull >> 4 != Blocks.Dispenser && Blocks.Sh(pull) is not (Shape.Door or Shape.PistonHead or Shape.Piston)) { Set(p + d * 2, 0); Set(p + d, pull); } else Set(p + d, 0); } }
        G?.Audio.Play("piston", (Vector3)p, .6f);
    }
    // ---- fluids ----
    void Fluid(Vector3I p, ushort b)
    {
        int id = b >> 4, st = b & 15; bool lava = id == Blocks.Lava; int step = lava ? 2 : 1, other = lava ? Blocks.Water : Blocks.Lava, delay = lava ? 12 : 4; foreach (var d in Blocks.Face) if (Get(p + d) >> 4 == other) { if (lava) { Set(p, st == 0 ? Blocks.Default(Blocks.Obsidian) : Blocks.B("cobblestone")); G?.Audio.Play("hiss", p, .5f); return; } }
        if (st != 0)
        {
            int want = 99; bool fall = Get(p + Vector3I.Up) >> 4 == id; if (fall) want = 8; else { int src = 0; foreach (var f in Blocks.Facing) { ushort o = Get(p + f); if (o >> 4 != id) continue; int l = o & 15; if (l == 0) src++; if (l >= 8) l = 0; want = Math.Min(want, l + step); } if (!lava && src >= 2 && (Blocks.Has(Get(p + Vector3I.Down), BF.Solid) || Get(p + Vector3I.Down) == Blocks.Default(id))) want = 0; }
            if (!fall && want > 7) { Set(p, 0); return; } if (want != st) { Set(p, (ushort)(id << 4 | want)); return; }
        }
        ushort dn = Get(p + Vector3I.Down); if (p.Y > 0 && Flows(dn, id)) { if (dn != (id << 4 | 8) && dn != id << 4) Wash(p + Vector3I.Down, (ushort)(id << 4 | 8)); if (st != 0) return; } else if (dn >> 4 == id && st != 0) return;
        int lv = (st >= 8 ? 0 : st) + step; if (lv > 7) return; int best = 9, bits = 0; for (int f = 0; f < 4; f++) { if (!Flows(Get(p + Blocks.Facing[f]), id)) continue; int e = Drop(p + Blocks.Facing[f], id, 0, f); if (e < best) { best = e; bits = 0; } if (e == best) bits |= 1 << f; }
        for (int f = 0; f < 4; f++) if ((bits >> f & 1) != 0) { var q = p + Blocks.Facing[f]; ushort o = Get(q); if (o >> 4 == id && ((o & 15) == 0 || (o & 15) >= 8 || (o & 15) <= lv)) continue; Wash(q, (ushort)(id << 4 | lv)); }
    }
    int Drop(Vector3I p, int id, int depth, int from) { if (Flows(Get(p + Vector3I.Down), id)) return depth; if (depth >= 4) return 8; int b = 8; for (int f = 0; f < 4; f++) { if (f == ((from + 2) & 3)) continue; var q = p + Blocks.Facing[f]; if (Flows(Get(q), id)) b = Math.Min(b, Drop(q, id, depth + 1, f)); } return b; }
    static bool Flows(ushort b, int id) => b >> 4 == id ? (b & 15) != 0 : b == 0 || Blocks.Has(b, BF.Replace) && Blocks.Sh(b) != Shape.Water && Blocks.Sh(b) != Shape.Lava || Blocks.Sh(b) is Shape.Wire or Shape.Torch or Shape.Carpet or Shape.Lever or Shape.Button or Shape.Plate or Shape.Rail or Shape.Repeater;
    void Wash(Vector3I p, ushort b) { ushort o = Get(p); if (o >> 4 == Blocks.LightAir) return; if (o != 0 && o >> 4 != b >> 4) G?.Fx.Break(p, o, this); Set(p, b); }
}
