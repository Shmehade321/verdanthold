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
            var ho = new House { X = x, Z = z, Y = (int)MathF.Ceiling((lo + hi * 2) / 3), W = w, D = d, Floors = sp && v.Houses.Count == 0 ? 2 : r.Next(3) == 0 ? 2 : 1, Face = face, Style = style, Seed = r.Next(), Show = sp && v.Houses.Count == 0 }; v.Houses.Add(ho); var f = Blocks.Facing[face]; var door = new Vector3I(x, ho.Y, z) + f * ((face & 1) == 0 ? d / 2 + 2 : w / 2 + 2); v.Paths.Add((door, v.C)); v.Lamps.Add(door + new Vector3I(f.Z, 0, f.X) * 3);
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
            if (Math.Abs(v.C.X - ox - 16) > 140 || Math.Abs(v.C.Z - oz - 16) > 140) continue; ushort path = B("gravel_road"), path2 = B("stone_path");
            for (int z = 0; z < 32; z++) for (int x = 0; x < 32; x++) { float d = 99; foreach (var (a, b) in v.Paths) d = Math.Min(d, SegDist(a, b, ox + x, oz + z)); float dc = MathF.Sqrt(Dist(v.C, ox + x, oz + z)); d = Math.Min(d, dc - 4.5f); float w = 1.35f + nd.At((ox + x) / 5f, (oz + z) / 5f) * .5f; if (d > w) continue; int c = z << 5 | x, y = Top(c); if (y < SEA - 1 || buf[(y + 1) << 10 | c] >> 4 == Blocks.Water) continue; buf[y << 10 | c] = dc < 5.6f ? path2 : path; for (int k = 1; k < 3; k++) if (Blocks.Sh(buf[(y + k) << 10 | c]) is Shape.Cross or Shape.Snow) buf[(y + k) << 10 | c] = 0; }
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
    void Well(Vector3I c, Set2 s)
    {
        int y = c.Y; var h = At(c.X, c.Z); y = (int)MathF.Ceiling(h.H) - 1; ushort st = B("stone_bricks"), wa = B("stone_bricks_wall"), pi = B("planks_walnut_beam"), ro = B("roof_grey_slab"); for (int z = -2; z <= 2; z++) for (int x = -2; x <= 2; x++) { bool e = Math.Abs(x) == 2 || Math.Abs(z) == 2; for (int k = -4; k <= 0; k++) s.P(c.X + x, y + k, c.Z + z, e ? st : k == -4 ? st : (ushort)(Blocks.Water << 4)); for (int k = 1; k < 7; k++) s.P(c.X + x, y + k, c.Z + z, 0); if (e) s.P(c.X + x, y + 1, c.Z + z, wa); if (Math.Abs(x) == 2 && Math.Abs(z) == 2) for (int k = 2; k < 4; k++) s.P(c.X + x, y + k, c.Z + z, pi); s.P(c.X + x, y + 4, c.Z + z, B("roof_grey")); if (!e) s.P(c.X + x, y + 5, c.Z + z, ro); } s.F("hanging_industrial_lamp", c.X + .5f, y + 4, c.Z + .5f, 0, 1, new(c.X, y + 3, c.Z));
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
                        bool post = eu && ev; bool win = !post && y is 2 or 3 && !post && ((eu ? Math.Abs(v) : Math.Abs(u)) is var m && (m == 2 || m == 3 || m == 5 && (eu ? V : U) > 6)) && !(ev && v == V && fl == 0 && Math.Abs(u) < 2); P(u, y0 + y, v, post ? frame : win ? glass : y == H && !flat ? frame : wall);
                    }
                }
        }
        // plastered walls and ceilings inside
        string curtain = "curtain_" + Blocks.Dyes[r.Next(16)].key; for (int fl = 0; fl < F; fl++) { int y0 = fl * (H + 1); for (int v = -V + 1; v < V; v++) for (int u = -U + 1; u < U; u++) { bool cu = Math.Abs(u) == U - 1, cv = Math.Abs(v) == V - 1; if (!cu && !cv) continue; if (cu && cv) { for (int y = 1; y <= H; y++) P(u, y0 + y, v, B(st.inner)); continue; } bool Win(int m, bool eu) => m == 2 || m == 3 || m == 5 && (eu ? V : U) > 6; for (int y = 1; y <= H; y++) { bool wy = y is 2 or 3; int d = -1; if (Math.Abs(u) == U - 1 && !(wy && Win(Math.Abs(v), true))) d = u > 0 ? 3 : 1; else if (Math.Abs(v) == V - 1 && !(wy && Win(Math.Abs(u), false)) && !(v > 0 && fl == 0 && u == 0 && y < 3)) d = v > 0 ? 0 : 2; if (d < 0) continue; int m = (d & 1) == 1 ? Math.Abs(v) : Math.Abs(u); bool cur = m is 1 or 4 && y < 4 && !(v > 0 && d == 0 && fl == 0 && m == 1) && m < ((d & 1) == 1 ? V : U) - 1; P(u, y0 + y, v, Blocks.B(st.inner + "_panel", PanelDir(d))); if (cur && y == 2) { float w = .64f; if ((d & 1) == 1) Fu(curtain, d == 3 ? U - w : -U + w, y0 + 2.42f, v, d == 3 ? 12 : 4); else Fu(curtain, u, y0 + 2.42f, d == 0 ? V - w : -V + w, d == 0 ? 8 : 0); } } } }
        int PanelDir(int d) => Dir(d);
        P(0, 1, V, Blocks.B(st.door, Dir(2))); P(0, 2, V, Blocks.B(st.door, Dir(2) | 8)); int step = 0; for (int u = -1; u <= 1; u++) P(u, 0, V + 1, B(st.found)); // porch
        P(-2, 3, V + 1, Blocks.B("torch", 1 + Dir(2))); P(2, 3, V + 1, Blocks.B("torch", 1 + Dir(2)));
        int top = F * (H + 1); if (flat) { for (int v = -V; v <= V; v++) for (int u = -U; u <= U; u++) { P(u, top, v, B(st.roof)); if (Math.Abs(u) == U || Math.Abs(v) == V) P(u, top + 1, v, Blocks.B(st.roof + "_slab")); } }
        else { for (int k = 0; k <= V + 1; k++) { int y = top - 1 + k; for (int u = -U - 1; u <= U + 1; u++) { bool gable = Math.Abs(u) == U; int vv = V + 1 - k; if (vv == 0) { P(u, y, 0, Blocks.B(st.roof + "_slab")); P(u, y - 1, 0, B(st.roof)); continue; } P(u, y, vv, Blocks.B(st.roof + "_stairs", Dir(2))); P(u, y, -vv, Blocks.B(st.roof + "_stairs", Dir(0))); if (gable) for (int v = -vv + 1; v < vv; v++) if (y >= top) P(u, y, v, wall); if (k > 0) { } } } for (int v = -V; v <= V; v++) for (int u = -U + 1; u < U; u++) if (Math.Abs(v) < V) P(u, top, v, B(st.inner)); }
        if (F > 1) { int sx = U - 1; for (int k = 0; k < H + 1; k++) { P(sx, 1 + k, 1 - k, Blocks.B("planks_oak_stairs", Dir(2))); for (int q = 1; q < k + 1; q++) P(sx, q, 1 - k, B("planks_oak")); P(sx, H + 1, 1 - k, k == H ? Blocks.B("planks_oak_stairs", Dir(2)) : (ushort)0); P(sx, H + 1, 2 - k, k == 0 ? (ushort)0 : (ushort)0); } P(sx, H + 1, -H + 1, Blocks.B("planks_oak_stairs", Dir(2))); for (int k = -H + 2; k <= 2; k++) P(sx - 1, H + 2, k, B("planks_walnut_fence")); }
        // rooms, set out with the door side at +v
        float b0 = 1; string Pick(params string[] a) => a[r.Next(a.Length)]; Fu(h.Show ? "Chandelier_02" : Pick("lantern_chandelier_01", "modern_ceiling_lamp_01", "chinese_chandelier"), -1, H + 1, 0, 0, 1, H); if (F > 1) Fu(Pick("modern_ceiling_lamp_01", "chinese_chandelier"), -1, 2 * H + 2, 0, 0, 1, 2 * H + 1);
        int carpet = r.Next(16); for (int v = -1; v <= 1; v++) for (int u = -U + 2; u <= -U + 4; u++) P(u, 1, v, Blocks.B("carpet_" + Blocks.Dyes[carpet].key)); float cy = b0 + 1 / 16f;
        Fu(Pick("Sofa_01", "sofa_02", "sofa_03"), -U + 1.75f, b0 + .0f, 0, 4); Fu(Pick("CoffeeTable_01", "modern_coffee_table_01", "modern_coffee_table_02"), -U + 3.3f, cy, 0, 4); Fu(Pick("ArmChair_01", "GreenChair_01", "mid_century_lounge_chair"), -U + 3.4f, b0, -2.4f + (V > 5 ? -.6f : 0), 1); Fu("potted_plant_04", -U + 1.2f, b0, V - 2.1f, 0); Fu("wooden_bookshelf_worn", -U + 2.4f, b0, -V + 1.05f, 0);
        Fu(Pick("dining_table", "dining_table", "round_wooden_table_01"), 1.2f, b0, -V + 3.0f, 0); string ch = Pick("dining_chair_02", "dining_chair_02", "painted_wooden_chair_01"); Fu(ch, .5f, b0, -V + 1.95f, 0); Fu(ch, 1.7f, b0, -V + 1.95f, 0); Fu(ch, .5f, b0, -V + 4.1f, 8); Fu(ch, 1.7f, b0, -V + 4.1f, 8); if (U > 4) { Fu("electric_stove", U - 1.0f, b0, V - 2.05f, 12); if (F == 1) { Fu("GothicCommode_01", U - 1.0f, b0, 0, 12); Fu("mantel_clock_01", U - 1.0f, b0 + .92f, 0, 12); } }
        Fu("fancy_picture_frame_01", -U + .5f + .02f, 3.1f, 0, 4);
        if (F > 1) { float y = H + 2; Fu("GothicBed_01", -U + 2.2f, y, -V + 1.9f, 0); Fu("ClassicNightstand_01", -U + 4.0f, y, -V + 1.0f, 0); Fu("vintage_oil_lamp", -U + 4.0f, y + .62f, -V + 1.0f, 0, 1, H + 3); Fu("GothicCabinet_01", -1.0f, y, -V + 1.0f, 0); Fu("SchoolDesk_01", -U + 1.2f, y, 1.5f, 4); Fu("SchoolChair_01", -U + 2.1f, y, 1.5f, 12); Fu("vintage_grandfather_clock_01", 0, y, V - 1.0f, 8); Fu("ArmChair_01", 2f, y, V - 1.6f, 9); if (U > 5) { for (int v = -V + 2; v <= -V + 4; v++) for (int u = -U + 2; u <= -U + 5; u++) P(u, H + 2, v, Blocks.B("carpet_" + Blocks.Dyes[(carpet + 5) % 16].key)); Fu("Rockingchair_01", -2.6f, y, 2.2f, 6); Fu("side_table_01", -1.7f, y, 2.9f, 0); Fu("vintage_oil_lamp", -1.7f, y + .55f, 2.9f, 0, 1, H + 3); Fu("wooden_bookshelf_worn", 2.4f, y, -V + 1.05f, 0); Fu("treasure_chest", -U + 1.3f, y, -.6f, 4); Fu("ornate_mirror_01", -4f, y + 1.5f, V - .70f, 8); Fu("GothicCommode_01", -4f, y, V - 1.1f, 8); Fu("ceramic_vase_03", -3.7f, y + 1.21f, V - 1.1f, 0); Fu("standing_picture_frame_01", -4.4f, y + 1.21f, V - 1.1f, 8); } }
        else { Fu("vintage_day_bed", U - 2.3f, b0, -V + 1.7f + (U > 5 ? 0 : 0), U > 5 ? 0 : 0); }
        if (U > 5)
        {   // a bigger house gets a real kitchen, a hall table and more to look at
            float kv = V - 3.35f; Fu("painted_wooden_cabinet", U - 1.1f, b0, kv, 12); Fu("vintage_electric_kettle", U - 1.1f, b0 + 1.18f, kv + .25f, 13); Fu("ceramic_vase_01", U - 1.1f, b0 + 1.18f, kv - .3f, 0); Fu("worn_metal_rack", 3.6f, b0, V - 1.15f, 8); Fu("pot_enamel_01", U - 1.0f, b0 + .86f, V - 2.05f, 3);
            Fu("ClassicConsole_01", -4.0f, b0, V - 1.15f, 8); Fu("ornate_mirror_01", -4.0f, b0 + 1.35f, V - .70f, 8); Fu("brass_vase_02", -4.45f, b0 + .95f, V - 1.15f, 0); Fu("desk_lamp_arm_01", -3.5f, b0 + .95f, V - 1.15f, 8, 1, 2);
            Fu("vintage_wooden_drawer_01", -.9f, b0, -V + 1.2f, 0); Fu("television_02", -.9f, b0 + 1.09f, -V + 1.15f, 0); Fu("Ottoman_01", -U + 3.3f, cy, 1.9f, 2); Fu("mid_century_lounge_chair", -U + 3.6f, b0, 3.1f, 7);
            Fu("wooden_bowl_01", 1.3f, b0 + .88f, -V + 3.0f, 0); Fu("food_apple_01", 1.28f, b0 + .92f, -V + 3.02f, 5);
        }
        if (h.Show) { Fu("outdoor_table_chair_set_01", -5, 0 + .0f, V + 4, 0); Fu("wooden_lantern_01", 2.6f, 1, V + 1.0f, 0, 1, 1); }
    }
}
