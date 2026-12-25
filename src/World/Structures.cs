using Godot;
namespace Verdanthold;

/// <summary>Villages of furnished houses. Each house is built from its seed alone, so any column can place just the part it covers.</summary>
public sealed partial class WorldGen
{
    const int VG = 384; sealed class Village { public bool Real; public Vector3I C; public List<House> Houses = new(); public List<Vector3I> Lamps = new(); public List<(Vector3I a, Vector3I b)> Paths = new(); }
    sealed class House { public int X, Y, Z, W, D, Floors, Face, Style, Seed; public bool Show; } readonly System.Collections.Concurrent.ConcurrentDictionary<(int, int), Lazy<Village>> villages = new();
    Village VillageAt(int gx, int gz) => villages.GetOrAdd((gx, gz), k => new Lazy<Village>(() => MakeVillage(k.Item1, k.Item2))).Value;
    public Vector3I? NearestVillage(int x, int z) { Vector3I? b = null; int gx = Mathf.FloorToInt((float)x / VG), gz = Mathf.FloorToInt((float)z / VG); for (int j = -4; j <= 4; j++) for (int i = -4; i <= 4; i++) { var v = VillageAt(gx + i, gz + j); if (v.Real && (b == null || Dist(v.C, x, z) < Dist(b.Value, x, z))) b = v.C; } return b; }
    static float Dist(Vector3I a, int x, int z) => (a.X - x) * (float)(a.X - x) + (a.Z - z) * (float)(a.Z - z);
    Village MakeVillage(int gx, int gz)
    {
        var v = new Village(); if (Flat || !Structures) return v; var r = new Random((int)Hash.U(gx, gz, Seed, 501)); bool home = gx == 0 && gz == 0 || gx == -1 && gz == -1; if (gx == 0 && gz == 0) { v.C = Spawn; } else { if (r.NextDouble() > .5) return v; v.C = new(gx * VG + 90 + r.Next(VG - 180), 0, gz * VG + 90 + r.Next(VG - 180)); if (Dist(v.C, Spawn.X, Spawn.Z) < 200 * 200) return v; }
        var s = At(v.C.X, v.C.Z); if (s.B is Biome.Ocean or Biome.Mountain or Biome.Beach or Biome.Swamp || s.H < SEA + 2 || s.H > 110) if (!(gx == 0 && gz == 0)) return v; v.C.Y = (int)s.H; v.Real = true; bool sp = gx == 0 && gz == 0; int style = s.B switch { Biome.Desert or Biome.Badlands => 2, Biome.Taiga or Biome.SnowTaiga or Biome.Tundra => 1, Biome.Cherry => 3, _ => 0 };
        int n = sp ? 7 : 5 + r.Next(6); double a = r.NextDouble() * 6.28; for (int i = 0; i < n * 4 && v.Houses.Count < n; i++)
        {
            a += 2.4; float rad = 17 + 6.2f * i * .7f; int w = 9 + r.Next(3) * 2, d = 9 + r.Next(2) * 2; int x = v.C.X + (int)(Math.Cos(a) * rad), z = v.C.Z + (int)(Math.Sin(a) * rad); int dx = v.C.X - x, dz = v.C.Z - z; int face = Math.Abs(dx) > Math.Abs(dz) ? (dx > 0 ? 3 : 1) : (dz > 0 ? 0 : 2); if (sp && v.Houses.Count == 0) { x = v.C.X; z = v.C.Z - 15; face = 0; w = 13; d = 11; }
            float lo = 999, hi = -999; for (int k = 0; k < 9; k++) { float h = At(x + (k % 3 - 1) * w / 2, z + (k / 3 - 1) * d / 2).H; lo = Math.Min(lo, h); hi = Math.Max(hi, h); } if ((hi - lo > 5 || lo < SEA + 1) && !(sp && v.Houses.Count == 0)) continue; if (v.Houses.Any(o => Math.Abs(o.X - x) < (o.W + w) / 2 + 4 && Math.Abs(o.Z - z) < (o.D + d) / 2 + 4)) continue;
            var ho = new House { X = x, Z = z, Y = (int)MathF.Ceiling((lo + hi * 2) / 3), W = w, D = d, Floors = sp && v.Houses.Count == 0 ? 2 : r.Next(2) == 0 && w > 9 ? 2 : 1, Face = face, Style = style, Seed = r.Next(), Show = sp && v.Houses.Count == 0 }; v.Houses.Add(ho); var f = Blocks.Facing[face]; var door = new Vector3I(x, ho.Y, z) + f * ((face & 1) == 0 ? d / 2 + 2 : w / 2 + 2); v.Paths.Add((door, v.C)); v.Lamps.Add(door + new Vector3I(f.Z, 0, f.X) * 3);
        }
        return v;
    }
    IEnumerable<Village> VillagesNear(int x, int z, int r) { int x0 = Mathf.FloorToInt((float)(x - r) / VG), x1 = Mathf.FloorToInt((float)(x + r) / VG), z0 = Mathf.FloorToInt((float)(z - r) / VG), z1 = Mathf.FloorToInt((float)(z + r) / VG); for (int j = z0; j <= z1; j++) for (int i = x0; i <= x1; i++) { var v = VillageAt(i, j); if (v.Real) yield return v; } }
    bool InVillage(int x, int z) { foreach (var v in VillagesNear(x, z, 100)) { foreach (var h in v.Houses) if (Math.Abs(x - h.X) < h.W / 2 + 6 && Math.Abs(z - h.Z) < h.D / 2 + 6) return true; foreach (var (a, b) in v.Paths) if (SegDist(a, b, x, z) < 4) return true; } return false; }
    static float SegDist(Vector3I a, Vector3I b, float x, float z) { float dx = b.X - a.X, dz = b.Z - a.Z, t = Math.Clamp(((x - a.X) * dx + (z - a.Z) * dz) / Math.Max(1, dx * dx + dz * dz), 0, 1); dx = a.X + dx * t - x; dz = a.Z + dz * t - z; return MathF.Sqrt(dx * dx + dz * dz); }
    int Top(int c) { int y = 220; while (y > 1 && (buf[y << 10 | c] == 0 || !Blocks.Has(buf[y << 10 | c], BF.Opaque))) y--; return y; }
    void Build(Column col, int ox, int oz)
    {
        foreach (var v in VillagesNear(ox + 16, oz + 16, 140))
        {
            if (Math.Abs(v.C.X - ox - 16) > 140 || Math.Abs(v.C.Z - oz - 16) > 140) continue; ushort path = B("cobble_road"), path2 = B("stone_path");
            for (int z = 0; z < 32; z++) for (int x = 0; x < 32; x++) { float d = 99; foreach (var (a, b) in v.Paths) d = Math.Min(d, SegDist(a, b, ox + x, oz + z)); float dc = MathF.Sqrt(Dist(v.C, ox + x, oz + z)); d = Math.Min(d, dc - 4.5f); float w = 1.35f + nd.At((ox + x) / 5f, (oz + z) / 5f) * .5f; if (d > w) continue; int c = z << 5 | x, y = Top(c); if (y < SEA - 1 || buf[(y + 1) << 10 | c] >> 4 == Blocks.Water) continue; buf[y << 10 | c] = dc < 5.6f ? path2 : path; for (int k = 1; k < 3; k++) if (Blocks.Sh(buf[(y + k) << 10 | c]) is Shape.Cross or Shape.Snow or Shape.Slab) buf[(y + k) << 10 | c] = 0; }
            Set2 s = new(this, col, ox, oz); foreach (var h in v.Houses) if (Math.Abs(h.X - ox - 16) < 32 && Math.Abs(h.Z - oz - 16) < 32) Raise(h, s); Well(v.C, s);
            foreach (var l in v.Lamps) { int lx = l.X - ox, lz = l.Z - oz; if ((uint)lx < 32 && (uint)lz < 32) { int y = Top(lz << 5 | lx) + 1; if (y > SEA) { for (int k = 0; k < 6; k++) buf[(y + k) << 10 | lz << 5 | lx] = 0; s.F("street_lamp_01", l.X + .5f, y, l.Z + .5f, 0, 1, new(l.X, y + 3, l.Z)); } } }
        }
    }
    /// <summary>Writes blocks and furniture into the column being generated, ignoring anything outside it.</summary>
    readonly struct Set2
    {
        readonly WorldGen g; readonly Column c; readonly int ox, oz; public Set2(WorldGen g, Column c, int ox, int oz) { this.g = g; this.c = c; this.ox = ox; this.oz = oz; }
        public void P(int x, int y, int z, ushort b) { x -= ox; z -= oz; if ((uint)x < 32 && (uint)z < 32 && y is > 0 and < 255) buf[y << 10 | z << 5 | x] = b; } public ushort Get(int x, int y, int z) { x -= ox; z -= oz; return (uint)x < 32 && (uint)z < 32 && y is >= 0 and < 256 ? buf[y << 10 | z << 5 | x] : (ushort)1; }
        public void F(string t, float x, float y, float z, int rot, int state = 0, Vector3I? light = null) { if (Mathf.FloorToInt(x) >> 5 == c.X && Mathf.FloorToInt(z) >> 5 == c.Z) c.Furn.Add(new FurnItem { Type = t, Pos = new(x, y, z), Rot = rot, State = state, HasLight = light != null, Lit = light ?? default }); if (light is { } l && Get(l.X, l.Y, l.Z) == 0) P(l.X, l.Y, l.Z, (ushort)(Blocks.LightAir << 4 | FurnDefs.ByKey[t].Hue)); }
    }
    public string HouseList(int x, int z) => string.Join("\n", VillagesNear(x, z, 100).SelectMany(v => v.Houses).Select(h => $"HOUSE {h.X},{h.Y},{h.Z} {h.W}x{h.D} floors {h.Floors} face {h.Face}"));
    void Well(Vector3I c, Set2 s)
    {   // a small stone ring with a pitched shingle roof on two posts
        int y = (int)MathF.Ceiling(At(c.X, c.Z).H) - 1; ushort st = B("stone_bricks"), wa = B("stone_bricks_slab"); void P(int x, int k, int z, ushort b) => s.P(c.X + x, y + k, c.Z + z, b); for (int z = -2; z <= 2; z++) for (int x = -2; x <= 2; x++) { for (int k = 1; k < 7; k++) P(x, k, z, 0); bool ring = Math.Max(Math.Abs(x), Math.Abs(z)) == 1; if (Math.Max(Math.Abs(x), Math.Abs(z)) > 1) continue; for (int k = -5; k <= 0; k++) P(x, k, z, ring || k == -5 ? st : (ushort)(Blocks.Water << 4)); if (ring) P(x, 1, z, x == 0 || z == 0 ? wa : st); }
        foreach (int q in new[] { -1, 1 }) { P(q, 1, 0, st); for (int k = 2; k < 4; k++) P(q, k, 0, B("planks_walnut_fence")); } for (int x = -1; x <= 1; x++) P(x, 4, 0, Blocks.B("planks_walnut_beam", 1)); s.F("wooden_lantern_01", c.X + .5f, y + 1.5f, c.Z + 1.5f, 0, 1, new(c.X, y + 2, c.Z + 1));
    }
    static readonly (string wall, string frame, string floor, string roof, string found, string inner, string door)[] Styles = { ("plaster", "planks_walnut", "parquet_herringbone", "roof_clay", "stacked_stone", "plaster_white", "door_oak"), ("siding", "planks_weathered", "planks_oak", "roof_shingle", "cobblestone", "veneer_oak", "door_walnut"), ("clay_plaster", "sandstone", "tile_terracotta", "sandstone", "sandstone", "plaster_yellow", "door_mahogany"), ("stucco", "planks_mahogany", "tatami", "roof_grey", "stone_bricks", "plaster_white", "door_red"), ("brick", "planks_walnut", "parquet_diagonal", "roof_grey", "stone_bricks", "stucco", "door_black"), ("white_brick", "planks_walnut", "laminate", "roof_clay", "castle_stone", "plaster_light_grey", "door_white") };
    void Raise(House h, Set2 s)
    {
        var r = new Random(h.Seed); int si = h.Style == 0 ? new[] { 0, 0, 4, 5 }[r.Next(4)] : h.Style; if (h.Show) si = 4; var st = Styles[si]; ushort wall = B(st.wall), frame = B(st.frame), floor = B(st.floor), found = B(st.found), inner = B(st.inner), glass = B("glass_pane"); ushort upper = B("storey_" + (si == 2 ? "planks_oak" : st.floor)); bool flat = si == 2; int W = h.W / 2, D = h.D / 2, H = 4, F = h.Floors;
        // local axes: +v is the front (door side), u runs along it
        var f = Blocks.Facing[h.Face]; var side = new Vector3I(f.Z, 0, -f.X); int U = W, V = D; Vector3I At3(int u, int y, int v) => new Vector3I(h.X, h.Y + y, h.Z) + side * u + f * v; void P(int u, int y, int v, ushort b) { var q = At3(u, y, v); s.P(q.X, q.Y, q.Z, b); } int Dir(int local) => (local + h.Face) & 3; // local facing 0 = front
        void Fu(string t, float u, float y, float v, int rot, int on = 0, float ly = -1) { var q = new Vector3(h.X + .5f, h.Y + y, h.Z + .5f) + (Vector3)side * u + (Vector3)f * v; int rr = ((h.Face switch { 0 => 0, 1 => 12, 2 => 8, _ => 4 }) + rot + 16) % 16; Vector3I? li = null; if (on == 1 && ly >= 0) { var w = new Vector3(q.X, h.Y + ly, q.Z); li = new(Mathf.FloorToInt(w.X), Mathf.FloorToInt(w.Y), Mathf.FloorToInt(w.Z)); } s.F(t, q.X, q.Y, q.Z, rr, on, li); }
        for (int v = -V - 1; v <= V + 1; v++) for (int u = -U - 1; u <= U + 1; u++) { bool inside = Math.Abs(u) <= U && Math.Abs(v) <= V; if (inside) for (int k = 1; k <= 9; k++) { var q = At3(u, -k, v); ushort b = s.Get(q.X, q.Y, q.Z); if (k > 1 && b != 0 && Blocks.Has(b, BF.Opaque)) break; s.P(q.X, q.Y, q.Z, found); } for (int y = inside ? 0 : 1; y < H * F + 9; y++) { var q = At3(u, y, v); ushort b = s.Get(q.X, q.Y, q.Z); if (inside || Blocks.Sh(b) is Shape.Leaves or Shape.Column) s.P(q.X, q.Y, q.Z, 0); } }
        for (int fl = 0; fl < F; fl++)
        {
            int y0 = fl * (H + 1); for (int v = -V; v <= V; v++) for (int u = -U; u <= U; u++)
                {
                    bool eu = Math.Abs(u) == U, ev = Math.Abs(v) == V; P(u, y0, v, eu || ev ? (fl == 0 ? found : frame) : fl == 0 ? floor : upper); if (!eu && !ev) continue; for (int y = 1; y <= H; y++)
                    {
                        bool post = eu && ev; bool win = !post && y is 2 or 3 && !post && ((eu ? Math.Abs(v) : Math.Abs(u)) is var m && (m == 2 || m == 3 || m == 5 && (eu ? V : U) > 6)) && !(ev && v == V && fl == 0 && Math.Abs(u) < 2); P(u, y0 + y, v, post ? frame : win ? glass : wall);
                    }
                }
        }
        // plastered walls and ceilings inside
        string curtain = "curtain_" + Blocks.Dyes[r.Next(16)].key; for (int fl = 0; fl < F; fl++) { int y0 = fl * (H + 1); for (int v = -V + 1; v < V; v++) for (int u = -U + 1; u < U; u++) { bool cu = Math.Abs(u) == U - 1, cv = Math.Abs(v) == V - 1; if (!cu && !cv) continue; if (cu && cv) { for (int y = 1; y <= H; y++) P(u, y0 + y, v, B(st.inner)); continue; } bool Win(int m, bool eu) => m == 2 || m == 3 || m == 5 && (eu ? V : U) > 6; for (int y = 1; y <= H; y++) { bool wy = y is 2 or 3; int d = -1; if (Math.Abs(u) == U - 1 && !(wy && Win(Math.Abs(v), true))) d = u > 0 ? 3 : 1; else if (Math.Abs(v) == V - 1 && !(wy && Win(Math.Abs(u), false)) && !(v > 0 && fl == 0 && u == 0 && y < 3)) d = v > 0 ? 0 : 2; if (d < 0) continue; int m = (d & 1) == 1 ? Math.Abs(v) : Math.Abs(u); bool cur = m is 1 or 4 && y < 4 && !(v > 0 && d == 0 && fl == 0 && m == 1) && !((d & 1) == 0 && u == 1) && !((d & 1) == 1 && v == -1) && !(fl == 0 && d == 3 && v > -2) && m < ((d & 1) == 1 ? V : U) - 1; P(u, y0 + y, v, Blocks.B(st.inner + "_panel", Dir(d))); if (cur && y == 2) { float w = .64f; if ((d & 1) == 1) Fu(curtain, d == 3 ? U - w : -U + w, y0 + 2.42f, v, d == 3 ? 12 : 4); else Fu(curtain, u, y0 + 2.42f, d == 0 ? V - w : -V + w, d == 0 ? 8 : 0); } } } }
        // outside: door, porch, shutters, timber framing, chimney
        P(0, 1, V, Blocks.B(st.door, Dir(2))); P(0, 2, V, Blocks.B(st.door, Dir(2) | 8)); int porch = h.Show ? 2 : r.Next(3); ushort shut = Blocks.B((r.Next(3) switch { 0 => "planks_walnut", 1 => "planks_mahogany", _ => "planks_weathered" }) + "_panel", 0); void Under(int u, int v) { for (int k = 1; k < 7; k++) { var q = At3(u, -k, v); ushort b = s.Get(q.X, q.Y, q.Z); if (b != 0 && Blocks.Has(b, BF.Opaque)) break; P(u, -k, v, found); } }
        int deep = porch == 2 ? 2 : 1, wide = porch == 2 ? 2 : 1; for (int v = V + 1; v <= V + deep; v++) for (int u = -wide; u <= wide; u++) { Under(u, v); P(u, 0, v, found); for (int y = 1; y < 6; y++) P(u, y, v, 0); }
        if (porch == 2) { foreach (int u in new[] { -2, 2 }) { for (int y = 1; y < 4; y++) P(u, y, V + 2, Blocks.B(st.frame + "_column")); P(u, 1, V + 1, B((si == 2 ? "planks_walnut" : st.frame) + "_fence")); } for (int u = -2; u <= 2; u++) { P(u, 4, V + 2, flat ? Blocks.B(st.roof + "_slab") : Blocks.B(st.roof + "_stairs", Dir(2))); P(u, 4, V + 1, B(st.frame)); P(u, 5, V + 1, flat ? (ushort)0 : Blocks.B(st.roof + "_stairs", Dir(2))); } }
        else if (porch == 1 && !flat) for (int u = -1; u <= 1; u++) P(u, 4, V + 1, Blocks.B(st.roof + "_stairs", Dir(2)));
        P(-1, 3, V + 1, Blocks.B("torch", 1 + Dir(2))); P(1, 3, V + 1, Blocks.B("torch", 1 + Dir(2))); bool chim = !flat && (h.Show || r.Next(3) > 0), timber = si is 0 or 3 && r.Next(2) == 0, shutters = !flat && !timber && r.Next(4) > 0 || h.Show;
        for (int fl = 0; fl < F; fl++) for (int d = 0; d < 4; d++) foreach (int m in new[] { -4, -1, 1, 4 })
                {
                    bool eu = (d & 1) == 1; int half = eu ? V : U, wall0 = eu ? U : V; if (Math.Abs(m) > half || fl == 0 && d == 0 && Math.Abs(m) == 1) continue; int sg = d is 0 or 3 ? 1 : -1; if (chim && d == 1 && m == -1) continue; int y0 = fl * (H + 1); if (timber) { if (Math.Abs(m) < half) for (int y = 1; y <= H; y++) { if (eu) P(sg * wall0, y0 + y, m, frame); else P(m, y0 + y, sg * wall0, frame); } continue; } if (!shutters || porch == 2 && fl == 0 && d == 0 && Math.Abs(m) < 3) continue;
                    for (int y = 2; y < 4; y++) { ushort b = (ushort)(shut | Dir((d + 2) & 3)); if (eu) P(sg * (wall0 + 1), y0 + y, m, b); else P(m, y0 + y, sg * (wall0 + 1), b); }
                }
        if (!flat && r.Next(4) > 0) for (int fl = porch == 2 ? 1 : 0; fl < F; fl++) foreach (int u in new[] { -1, 1 }) Fu("window_box", 2.5f * u, fl * (H + 1) + 1.52f, V + .66f, 0);
        // roof, with the ridge along the house or turned to face the street
        int top = F * (H + 1); bool turned = !flat && !h.Show && r.Next(2) == 0; if (flat) { for (int v = -V; v <= V; v++) for (int u = -U; u <= U; u++) { P(u, top, v, B(st.roof)); if (Math.Abs(u) == U || Math.Abs(v) == V) P(u, top + 1, v, Blocks.B(st.roof + "_slab")); } }
        else
        {
            int along = turned ? V : U, half = turned ? U : V; void R(int a, int y, int b, ushort k) { if (turned) P(b, y, a, k); else P(a, y, b, k); } int up = turned ? Dir(1) : Dir(2), dn = turned ? Dir(3) : Dir(0);
            for (int k = 0; k <= half + 1; k++) { int y = top - 1 + k; for (int a = -along - 1; a <= along + 1; a++) { int b = half + 1 - k; if (b == 0) { R(a, y, 0, Blocks.B(st.roof + "_slab")); R(a, y - 1, 0, B(st.roof)); continue; } R(a, y, b, Blocks.B(st.roof + "_stairs", up)); R(a, y, -b, Blocks.B(st.roof + "_stairs", dn)); if (Math.Abs(a) == along) for (int q = -b + 1; q < b; q++) if (y >= top) R(a, y, q, q == 0 && y is var yy && (yy == top + 1 || yy == top + 2) && half > 4 ? glass : timber && (q & 1) == 0 ? frame : wall); } }
            for (int v = -V + 1; v < V; v++) for (int u = -U + 1; u < U; u++) P(u, top, v, B(st.inner));
            if (chim) { ushort br = B(si is 4 ? "stone_bricks" : r.Next(2) == 0 ? "brick" : st.found); int ct = turned ? top + 4 : top + V + 2; for (int v = -1; v <= 0; v++) { Under(-U - 1, v); for (int y = 0; y <= ct; y++) P(-U - 1, y, v, br); P(-U - 1, ct + 1, v, B("stone_bricks_slab")); } }
        }
        if (F > 1) { for (int k = 0; k < H + 1; k++) { P(0, 1 + k, 1 - k, Blocks.B("planks_oak_stairs", Dir(2))); for (int q = 1; q < k + 1; q++) P(0, q, 1 - k, B("planks_oak")); } for (int v = -H + 2; v <= 2; v++) { P(0, H + 1, v, 0); P(-1, H + 2, v, B("planks_walnut_fence")); } }
        // rooms: a wall from front to back with a kitchen and a bathroom behind it
        ushort Half(int local) => Blocks.B(st.inner + "_slab", 2 + Dir(local)); void Across(int fl, int u0, int u1, int gap) { int y0 = fl * (H + 1); for (int u = u0; u <= u1; u++) for (int y = 1; y <= H; y++) P(u, y0 + y, -1, u == gap && y < 3 ? (ushort)0 : Math.Abs(u) == U - 1 ? inner : Half(2)); }
        for (int fl = 0; fl < F; fl++) { int y0 = fl * (H + 1); for (int v = -V + 1; v < V; v++) for (int y = 1; y <= H; y++) P(1, y0 + y, v, y < 3 && v == 3 ? (V == 4 ? Blocks.B(st.inner + "_panel", Dir(0)) : (ushort)0) : y < 3 && F == 1 && v == -2 ? (ushort)0 : Math.Abs(v) == V - 1 ? inner : Half(3)); }
        if (F == 1) { Across(0, -U + 1, 0, 0); Across(0, 2, U - 1, 99); } else Across(1, 2, U - 1, 2);
        const float b0 = 1; string Pick(params string[] a) => a[r.Next(a.Length)]; float L = -U + .64f, Rr = U - .64f, Bk = -V + .64f, Fr = V - .64f, rc = (1.5f + Rr) / 2; int hue = r.Next(16); float cy = b0 + 1 / 16f; void Lamp(string t, float u, float v, int fl) => Fu(t, u, (fl + 1) * (H + 1), v, 0, 1, fl * (H + 1) + H); void Rug(int u0, int u1, int v0, int v1, int y, int c) { for (int v = v0; v <= v1; v++) for (int u = u0; u <= u1; u++) P(u, y, v, B("carpet_" + Blocks.Dyes[c & 15].key)); }
        // living room
        Rug(-U + 2, -U + 4, 0, 2, 1, hue); Lamp(h.Show ? "Chandelier_02" : Pick("lantern_chandelier_01", "modern_ceiling_lamp_01", "chinese_chandelier"), -U + 3, 1, 0); Fu(Pick("Sofa_01", "sofa_02"), L + .45f, b0, 1.5f, 4); Fu(Pick("CoffeeTable_01", "modern_coffee_table_01", "modern_coffee_table_02"), -U + 2.9f, cy, 1.5f, 4); Fu("fancy_picture_frame_01", L, 3.05f, 1.0f, 4); Fu("potted_plant_04", L + .3f, b0, Fr - .3f, 0); Fu(chim ? "barrel_stove" : "side_table_01", L + .4f, b0, -.1f, 4, chim ? 1 : 0, chim ? 1 : -1);
        if (F == 1) { Fu("television_02", -U + 2.7f, b0 + .55f, -.62f, 0); Fu("side_table_01", -U + 2.7f, b0, -.66f, 0); if (U > 4) Fu(Pick("ArmChair_01", "GreenChair_01"), -U + 3.9f, b0, V - 1.4f, 9); }
        else
        {
            Fu("bookcase_full", L + .8f, b0, Bk + .18f, 0); if (U > 5) Fu("bookcase_full", L + 2.05f, b0, Bk + .18f, 0); Fu("vintage_grandfather_clock_01", U > 5 ? -1.6f : -2.0f, b0, Bk + .24f, 0); Fu(Pick("ArmChair_01", "GreenChair_01"), L + .65f, b0, -V + 2.3f, 5); Fu("side_table_01", L + .35f, b0, -V + 3.2f, 4); Fu("vintage_oil_lamp", L + .35f, b0 + .55f, -V + 3.2f, 0, 1, 2);
            Fu("ClassicConsole_01", -U + 2.4f, b0, Fr - .32f, 8); Fu("brass_vase_02", -U + 1.95f, b0 + .95f, Fr - .32f, 0); Fu("standing_picture_frame_01", -U + 2.8f, b0 + .95f, Fr - .32f, 8);
        }
        // kitchen along the right wall
        string kc = r.Next(2) == 0 ? "white" : "oak"; float kx = Rr - .33f; Fu("fridge", Rr - .36f, b0, -.12f, 12); Fu("counter_" + kc, kx, b0, .74f, 12); Fu("counter_sink", kx, b0, 1.74f, 12); Fu("electric_stove", kx, b0, 2.51f, 12); if (V > 4) Fu("counter_" + kc, kx, b0, 3.28f, 12); Fu("metal_trash_can", Rr - .3f, b0, V > 4 ? 4.05f : 3.05f, 12); Fu("cupboard_" + kc, Rr, b0 + 1.9f, .74f, 12); if (V > 4) Fu("cupboard_" + kc, Rr, b0 + 1.9f, 3.9f, 12); Fu("vintage_electric_kettle", kx, b0 + .9f, .75f, 13); Fu("pot_enamel_01", kx + .05f, b0 + .86f, 2.45f, 3); if (V > 4) { Fu("wooden_bowl_01", kx, b0 + .9f, 3.3f, 0); Fu("food_apple_01", kx, b0 + .94f, 3.32f, 5); } Lamp("hanging_industrial_lamp", rc, 1, 0);
        string ch = Pick("dining_chair_02", "painted_wooden_chair_01"); void Table(float u, float v) { bool big = U > 5; if (big) { Fu("dining_table", u, b0, v, 0); foreach (float q in new[] { -.6f, .6f }) { Fu(ch, u + q, b0, v - .95f, 0); Fu(ch, u + q, b0, v + .95f, 8); } } else { Fu("round_wooden_table_01", u, b0, v, 0); Fu(ch, u, b0, v - .92f, 0); Fu(ch, u, b0, v + .92f, 8); } Fu("ceramic_vase_01", u, b0 + (big ? .88f : 1.01f), v, 0); }
        if (F > 1) { Table(rc, Bk + 1.6f); Lamp("modern_ceiling_lamp_01", rc, -V + 2, 0); } else if (U > 5) { Fu("round_wooden_table_01", 2.9f, b0, .9f, 0); Fu(ch, 2.9f, b0, -.05f, 0); Fu(ch, 2.9f, b0, 1.85f, 8); }
        // bathroom, next to the bedroom
        float by = (F - 1) * (H + 1) + 1, bx = Math.Max(rc, Rr - 1.0f); for (int v = -V + 1; v < -1; v++) for (int u = 2; u < U; u++) P(u, (F - 1) * (H + 1), v, F > 1 ? B("storey_" + (si == 2 ? "planks_oak" : st.floor)) : B("tile_white")); Fu("bathtub", bx - .05f, by, Bk + .42f, 0); Fu("toilet", Rr - .36f, by, V > 4 ? -2.3f : -1.95f, 12); Fu("towel_rail", 1.52f, by + 1.4f, Bk + .5f, 4); Lamp("modern_ceiling_lamp_01", rc, -V + 2, F - 1); float su = F > 1 ? 2.95f : V > 4 ? 2.4f : 2.35f; if (U > 4 || V > 4) { Fu("basin", su, by, -1.76f, 8); Fu("ornate_mirror_01", su, by + 1.55f, -1.51f, 8); }
        // bedroom
        if (F == 1) { Fu("vintage_day_bed", L + 1.0f, b0, Bk + .45f, 0); Fu("ClassicNightstand_01", L + 2.35f, b0, Bk + .22f, 0); Fu("vintage_oil_lamp", L + 2.35f, b0 + .70f, Bk + .22f, 0, 1, 2); if (U > 4) Fu("painted_wooden_cabinet", L + 3.4f, b0, Bk + .32f, 0); if (V > 4) Fu("bookcase_full", L + .62f, b0, -1.70f, 8); return; }
        float y1 = H + 2; Rug(-U + 2, -U + 3, -V + 2, -V + 4, H + 2, hue + 5); Lamp(Pick("modern_ceiling_lamp_01", "chinese_chandelier"), -U + 2, 0, 1); Fu("GothicBed_01", L + .85f, y1 + 1 / 16f, Bk + 1.05f, 0); Fu("ClassicNightstand_01", L + 1.95f, y1, Bk + .22f, 0); Fu("vintage_oil_lamp", L + 1.95f, y1 + .70f, Bk + .22f, 0, 1, H + 3); Fu("treasure_chest", L + .85f, y1, Bk + 2.5f, 0); Fu("SchoolDesk_01", L + .3f, y1, 1.0f, 4); Fu("SchoolChair_01", L + 1.0f, y1, 1.0f, 12); Fu("GothicCommode_01", -U + 2.2f, y1, Fr - .32f, 8); Fu("ceramic_vase_03", -U + 1.9f, y1 + 1.21f, Fr - .32f, 0); Fu("standing_picture_frame_01", -U + 2.5f, y1 + 1.21f, Fr - .32f, 8);
        // study
        Lamp("modern_ceiling_lamp_01", rc, 1, 1); if (U > 5) Fu("bookcase_full", Rr - 1.52f, y1, -.80f, 0); Fu("metal_office_desk", Rr - .42f, y1, 1.6f, 12); Fu("classic_laptop", Rr - .42f, y1 + .76f, 1.6f, 12); Fu("dining_chair_02", Rr - 1.2f, y1, 1.6f, 4); Fu("Rockingchair_01", Rr - .7f, y1, Fr - .6f, 9); Rug(2, U - 2, 1, 2, H + 2, hue + 9);
        if (h.Show) { Fu("outdoor_table_chair_set_01", -5, 0, V + 5, 0); Fu("wooden_lantern_01", 1.7f, 1, V + 1.0f, 0, 1, 1); }
    }
}
