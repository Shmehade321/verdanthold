using Godot;
namespace Verdanthold;

public delegate void Put(int x, int y, int z, ushort b, bool force);
public static class Trees
{
    static ushort T(string k, int s = 0) => Blocks.B("trunk_" + k, s); static ushort L(string k) => Blocks.B("leaves_" + k);
    static void Blob(Put p, Random r, int cx, int cy, int cz, float rx, float ry, ushort leaf, float ragged = .28f)
    {
        int R = (int)MathF.Ceiling(rx); for (int y = -(int)ry; y <= ry; y++) for (int z = -R; z <= R; z++) for (int x = -R; x <= R; x++) { float d = (x * x + z * z) / (rx * rx) + y * y / (ry * ry); if (d < 1 - ragged * (float)r.NextDouble()) p(cx + x, cy + y, cz + z, leaf, false); }
    }
    static (int, int, int) Limb(Put p, int x, int y, int z, float ax, float ay, float az, int len, string wood) { float fx = x, fy = y, fz = z; for (int i = 0; i < len; i++) { fx += ax; fy += ay; fz += az; p((int)MathF.Round(fx), (int)MathF.Round(fy), (int)MathF.Round(fz), T(wood, 3), true); } return ((int)MathF.Round(fx), (int)MathF.Round(fy), (int)MathF.Round(fz)); }
    /// <summary>Grows a tree whose trunk stands on (x, y-1, z). Always places the same blocks for the same seed.</summary>
    public static void Grow(string kind, int seed, int x, int y, int z, Put p)
    {
        var r = new Random(seed); int h;
        void Trunk(string w, int n) { for (int i = 0; i < n; i++) p(x, y + i, z, T(w), true); }
        switch (kind)
        {
            case "oak": case "beech": case "maple": case "autumn": case "golden":
                {
                    // four habits: round, spreading, tall in tiers, and an old giant with a split trunk and roots
                    int habit = r.Next(9) switch { < 3 => 0, < 6 => 1, < 8 => 2, _ => 3 }; string wood = kind == "oak" ? "oak" : kind == "beech" ? "jungle" : "willow"; var lf = L(kind); double a = r.NextDouble() * 6.28; h = habit switch { 0 => 5 + r.Next(3), 1 => 5 + r.Next(2), 2 => 9 + r.Next(3), _ => 9 + r.Next(3) }; Trunk(wood, h);
                    void Bough(int at, double an, float rise, int n, float rx, float ry) { var (bx, by, bz) = Limb(p, x, y + at, z, (float)Math.Cos(an), rise, (float)Math.Sin(an), n, wood); Blob(p, r, bx, by + 1, bz, rx, ry, lf, .32f); }
                    if (habit == 0) { Blob(p, r, x, y + h + 1, z, 2.8f, 2.8f, lf, .34f); int k = 3 + r.Next(2); for (int i = 0; i < k; i++) { a += 6.28 / k + r.NextDouble() * .6; Bough(h - 2 - r.Next(2), a, .5f, 2 + r.Next(2), 2.1f + (float)r.NextDouble(), 1.9f); } }
                    else if (habit == 1) { for (int i = 0; i < 5; i++) { a += 1.256 + r.NextDouble() * .5; Bough(h - 2 - (i & 1), a, .34f + (float)r.NextDouble() * .3f, 3 + r.Next(3), 2.3f + (float)r.NextDouble() * .8f, 1.6f); } Blob(p, r, x, y + h + 1, z, 2.5f, 2.0f, lf, .3f); }
                    else if (habit == 2) { for (int i = 0; i < 6; i++) { a += 2.2 + r.NextDouble() * .5; Bough(h - 6 + i, a, .3f, 2 + (i < 3 ? 1 : 0), 2.3f - i * .12f, 1.5f); } Blob(p, r, x, y + h + 1, z, 2.1f, 2.7f, lf, .3f); }
                    else { for (int i = 0; i < 4; i++) { int dx = i == 0 ? 1 : i == 1 ? -1 : 0, dz = i == 2 ? 1 : i == 3 ? -1 : 0, n = r.Next(3); for (int q = -2; q < n; q++) p(x + dx, y + q, z + dz, T(wood), true); } for (int i = 0; i < 6; i++) { a += 1.05 + r.NextDouble() * .4; Bough(h - 4 + r.Next(3), a, .45f, 4 + r.Next(3), 2.8f + (float)r.NextDouble(), 2.1f); } Blob(p, r, x, y + h + 2, z, 3.4f, 2.8f, lf, .3f); }
                    break;
                }
            case "birch": h = 8 + r.Next(5); Trunk("birch", h); for (int i = 3; i <= h + 1; i++) { float t = (i - 3f) / (h - 2); float rad = 2.3f * MathF.Sin(MathF.PI * Math.Clamp(.18f + t * .78f, 0, 1)) + .4f; Blob(p, r, x, y + i, z, rad, .9f, L("birch"), .5f); } break;
            case "spruce": case "pine":
                {
                    bool pine = kind == "pine"; h = (pine ? 14 : 11) + r.Next(9); for (int i = 0; i < h; i++) p(x, y + i, z, T(kind, i > h * (pine ? .5f : .38f) ? 3 : 0), true); int start = pine ? h / 2 : 3 + r.Next(3); float w = pine ? 2.6f : 2.2f + h * .11f; ushort lf = L(kind);
                    for (int i = start; i < h + 2; i++) { float t = (float)(i - start) / (h + 1 - start); float rad = w * (1 - t) * ((i - start) % 3 == 0 ? 1.12f : (i - start) % 3 == 1 ? .82f : .55f) + .3f; if (i < h) rad = Math.Max(rad, 1.15f); int R = (int)rad + 1; for (int dz = -R; dz <= R; dz++) for (int dx = -R; dx <= R; dx++) if (dx * dx + dz * dz <= rad * rad + .4f * r.NextDouble()) p(x + dx, y + i, z + dz, lf, false); }
                    p(x, y + h + 1, z, lf, false); break;
                }
            case "jungle": h = 14 + r.Next(10); Trunk("jungle", h); Blob(p, r, x, y + h, z, 4.6f, 3.1f, L("jungle")); for (int i = 0; i < 4; i++) { double a = r.NextDouble() * 6.28; int at = h - 3 - r.Next(h / 2); var (bx, by, bz) = Limb(p, x, y + at, z, (float)Math.Cos(a), .4f, (float)Math.Sin(a), 3, "jungle"); Blob(p, r, bx, by, bz, 2.8f, 2.2f, L("jungle"), .15f); } break;
            case "willow": h = 6 + r.Next(3); Trunk("willow", h); Blob(p, r, x, y + h, z, 4.2f, 2.2f, L("willow")); for (int i = 0; i < 26; i++) { double a = r.NextDouble() * 6.28; float d = 3 + (float)r.NextDouble() * 1.3f; int lx = x + (int)MathF.Round((float)Math.Cos(a) * d), lz = z + (int)MathF.Round((float)Math.Sin(a) * d), n = 2 + r.Next(4); for (int k = 0; k < n; k++) p(lx, y + h - 1 - k, lz, L("willow"), false); } break;
            case "palm": { h = 7 + r.Next(5); int dx = r.Next(3) - 1, dz = dx == 0 ? r.Next(2) * 2 - 1 : 0, b1 = 2 + r.Next(2), b2 = b1 + 2 + r.Next(2); for (int i = 0; i < h; i++) { if (i == b1 || i == b2) { x += dx; z += dz; } p(x, y + i, z, T("palm", 3), true); } } p(x, y + h, z, L("palm"), false); break;
            case "cherry": { h = 4 + r.Next(2); Trunk("cherry", h); var lf = L("cherry"); double a = r.NextDouble() * 6.28; for (int i = 0; i < 4; i++) { a += 1.57 + r.NextDouble() * .4; var (bx, by, bz) = Limb(p, x, y + h - 2, z, (float)Math.Cos(a), .55f, (float)Math.Sin(a), 3 + r.Next(2), "cherry"); Blob(p, r, bx, by, bz, 2.9f + (float)r.NextDouble() * .6f, 2.3f, lf, .15f); } Blob(p, r, x, y + h + 2, z, 3.2f, 2.8f, lf); break; }
            case "acacia": { h = 5 + r.Next(3); double a = r.NextDouble() * 6.28; Trunk("oak", h - 2); var (bx, by, bz) = Limb(p, x, y + h - 3, z, (float)Math.Cos(a) * .8f, .8f, (float)Math.Sin(a) * .8f, 4, "oak"); Blob(p, r, bx, by + 1, bz, 4.4f, 1.1f, L("acacia")); var (cx, cy, cz) = Limb(p, x, y + h - 3, z, -(float)Math.Cos(a) * .9f, .5f, -(float)Math.Sin(a) * .9f, 3, "oak"); Blob(p, r, cx, cy + 1, cz, 2.9f, 1.0f, L("acacia")); break; }
            case "bush": Blob(p, r, x, y, z, 1.7f + (float)r.NextDouble() * .8f, 1.4f, L(r.Next(2) == 0 ? "oak" : "beech")); p(x, y, z, T("oak"), true); break;
        }
    }
}
public sealed partial class WorldGen
{
    static readonly (string, float)[][] TreeMix = new (string, float)[17][]; static readonly float[] TreeDen = new float[17];
    static void Mix(Biome b, float den, params (string, float)[] m) { TreeMix[(int)b] = m; TreeDen[(int)b] = den; }
    static void InitTrees()
    {
        Mix(Biome.Plains, .035f, ("oak", 1)); Mix(Biome.Meadow, .05f, ("oak", .6f), ("birch", .4f)); Mix(Biome.Forest, .72f, ("oak", .62f), ("beech", .25f), ("bush", .13f)); Mix(Biome.Birch, .68f, ("birch", .85f), ("beech", .15f)); Mix(Biome.Maple, .62f, ("autumn", .45f), ("golden", .25f), ("maple", .3f)); Mix(Biome.Taiga, .72f, ("spruce", .7f), ("pine", .3f));
        Mix(Biome.SnowTaiga, .6f, ("spruce", 1)); Mix(Biome.Tundra, .02f, ("spruce", 1)); Mix(Biome.Savanna, .07f, ("acacia", 1)); Mix(Biome.Jungle, .92f, ("jungle", .5f), ("beech", .2f), ("bush", .3f)); Mix(Biome.Swamp, .33f, ("willow", .8f), ("bush", .2f)); Mix(Biome.Cherry, .34f, ("cherry", 1)); Mix(Biome.Beach, .055f, ("palm", 1)); Mix(Biome.Mountain, .05f, ("spruce", 1));
    }
    static bool treesReady; static readonly object lk = new();
    /// <summary>The tree rooted in a 5 x 5 cell of ground, if there is one.</summary>
    public bool TreeAt(int gx, int gz, out string kind, out int x, out int z, out Site s)
    {
        if (!treesReady) lock (lk) if (!treesReady) { InitTrees(); treesReady = true; }
        const int G = 5; kind = null; s = default; uint u = Hash.U(gx, gz, Seed, 3); x = gx * G + (int)(u % 4); z = gz * G + (int)(u >> 8 & 3); float p = Hash.F(gx, gz, Seed, 4); if (Flat || p > .95f) return false; s = At(x, z); float den = TreeDen[(int)s.B]; if (den == 0) return false;
        float clump = nd.At(x / 60f + 100, z / 60f) * .9f + 1; if (p > den * clump) return false; if (s.H < SEA + (s.B == Biome.Beach ? .5f : 1f) || s.River > .02f || s.H > 146) return false; if (Math.Abs(x - Spawn.X) < 22 && Math.Abs(z - Spawn.Z) < 22) return false;
        if (Structures && InVillage(x, z)) return false; if (s.Mount > .1f && s.H > 78 && MathF.Abs(At(x + 2, z).H - At(x - 2, z).H) + MathF.Abs(At(x, z + 2).H - At(x, z - 2).H) > 7) return false;
        float t = Hash.F(gx, gz, Seed, 6); foreach (var (k, w) in TreeMix[(int)s.B]) { t -= w; if (t <= 0) { kind = k; break; } } return kind != null;
    }
    void Decorate(Column col, int ox, int oz)
    {
        if (Flat) return; int cur = 0; void P(int x, int y, int z, ushort b, bool force) { x -= ox; z -= oz; if ((uint)x >= 32 || (uint)z >= 32 || (uint)y >= 255) return; int o = y << 10 | z << 5 | x; ushort was = buf[o]; if (was == 0 || Blocks.Has(was, BF.Replace) && was >> 4 != Blocks.Water || force && Blocks.Sh(was) is Shape.Leaves or Shape.Slab) buf[o] = b; }
        // where the ground climbs, a half step on every second riser turns stairs into a slope
        for (int z = 0; z < 32; z++) for (int x = 0; x < 32; x++)
            {
                ref var s = ref sites[(z + 1) * 34 + x + 1]; if (s.H < SEA + 1.5f || s.Mount * SS(76, 100, s.H) > .55f) continue; float hx = sites[(z + 1) * 34 + x + 2].H - sites[(z + 1) * 34 + x].H, hz = sites[(z + 2) * 34 + x + 1].H - sites[z * 34 + x + 1].H; if (hx * hx + hz * hz < .12f) continue; int y = (int)MathF.Ceiling(s.H); float f = s.H - (y - 1); if (f < .5f) continue; int c = z << 5 | x; ushort g = buf[(y - 1) << 10 | c]; if (buf[y << 10 | c] != 0) continue;
                ushort b = Slope[g >> 4]; if (b != 0) buf[y << 10 | c] = b;
            }
        for (int gz = Mathf.FloorToInt((oz - 9) / 5f); gz <= (oz + 40) / 5; gz++) for (int gx = Mathf.FloorToInt((ox - 9) / 5f); gx <= (ox + 40) / 5; gx++)
                if (TreeAt(gx, gz, out var kind, out int x, out int z, out var s))
                {
                    int y = (int)MathF.Ceiling(s.H); if (s.Mount > .15f) { int lx = x - ox, lz = z - oz; if ((uint)lx < 32 && (uint)lz < 32) { } } // overhang noise is mild where trees grow
                    Trees.Grow(kind, (int)Hash.U(gx, gz, Seed, 8), x, y, z, P); if ((uint)(x - ox) < 32 && (uint)(z - oz) < 32) for (int k = 1; k < 5; k++) { int o = (y - k) << 10 | (z - oz) << 5 | (x - ox); if (buf[o] == 0) buf[o] = Blocks.B("trunk_oak"); else break; }
                }
        // dripstone and crystals in the caves
        for (int z = 0; z < 32; z++) for (int x = 0; x < 32; x++)
            {
                uint h = Hash.U(ox + x, oz + z, Seed, 31); int c = z << 5 | x; float zone = nd.At((ox + x) / 19f + 70, (oz + z) / 19f); if ((h & 255) > (zone > .25f ? 90 : 14)) continue; int top = Math.Min(200, (int)sites[(z + 1) * 34 + x + 1].H - 6);
                for (int y = 11; y < top; y++) { if (buf[y << 10 | c] != 0) continue; ushort dn = buf[(y - 1) << 10 | c], hi = buf[(y + 1) << 10 | c]; bool fl = dn != 0 && Blocks.Has(dn, BF.Opaque), ro = hi != 0 && Blocks.Has(hi, BF.Opaque); if (fl == ro) continue; uint g = Hash.U(ox + x, y, oz + z, 5); int kind = (int)(nd.At((ox + x) / 41f, (oz + z) / 41f + y * .05f) * 3 + 3) % 3; bool gem = zone > .38f ? (g & 7) == 0 : (g & 63) == 0; buf[y << 10 | c] = (ushort)(B(gem ? kind == 0 ? "crystal_blue" : kind == 1 ? "crystal_violet" : "crystal_amber" : "dripstone") | (ro ? 1 : 0)); y++; }
            }
        for (int z = 0; z < 32; z++) for (int x = 0; x < 32; x++)
            {
                ref var s = ref sites[(z + 1) * 34 + x + 1]; int y = Math.Min(250, (int)s.H + 17); int c = z << 5 | x; while (y > 40 && (buf[y << 10 | c] == 0 || Blocks.Sh(buf[y << 10 | c]) is Shape.Leaves or Shape.Column)) y--; ushort g = buf[y << 10 | c], up = buf[(y + 1) << 10 | c]; if (up != 0 || Blocks.Sh(g) == Shape.Slab) continue; float f = Hash.F(ox + x, oz + z, Seed, 11); int wx = ox + x, wz = oz + z; float k = nd.At(wx / 23f + 7, wz / 23f), k2 = nd.At(wx / 9f, wz / 9f + 30);
                if (g >> 4 == Blocks.Water) { if (s.B == Biome.Swamp && f < .06f || s.River > 0 && f < .006f) buf[(y + 1) << 10 | c] = B("lily"); if (s.Temp < -.45f) { buf[y << 10 | c] = (ushort)(Blocks.Ice << 4); if (nd.At(wx / 17f + 30, wz / 11f) + .4f * nd.At(wx / 4f, wz / 4f + 9) > .16f) buf[(y + 1) << 10 | c] = (ushort)(Blocks.SnowLayer << 4); }
                    int fy = y; while (fy > 20 && buf[fy << 10 | c] >> 4 == Blocks.Water) fy--; int dp = y - fy; if (dp >= 4 && Blocks.Seabed(buf[fy << 10 | c] >> 4))
                    {   // reefs in warm water, boulders anywhere
                        float reef = nd.At(wx / 37f + 90, wz / 37f), lump = nd.At(wx / 5.5f, wz / 5.5f + 60); if (s.Temp > -.12f && dp < 22 && reef > .12f && lump > .18f) { int n = 1 + (lump > .42f ? 1 : 0) + (lump > .62f ? 1 : 0); for (int i = 0; i < n && i < dp - 2; i++) buf[(fy + 1 + i) << 10 | c] = (ushort)(Blocks.Coral0 + (int)(Hash.U(wx >> 2, wz >> 2, 3) % 3) << 4); }
                        else if (reef < -.1f && lump > .46f) { int n = 1 + (int)((lump - .46f) * 9); for (int i = 0; i < n && i < dp - 1; i++) buf[(fy + 1 + i) << 10 | c] = B(lump > .6f ? "stone" : "lichen_rock"); }
                    }
                    continue; }
                ushort p = 0; float d = .5f + k * .6f;
                if (g == bGrass || g == bForest || g == bPodzol || g == bMoss || g == bMud || g == bAutumn) switch (s.B)
                    {
                        case Biome.Meadow: if (f < .34f * d + .2f) p = Pl(f * 97 % 1, k2, .42f); break; case Biome.Plains: if (f < .22f * d + .06f) p = Pl(f * 97 % 1, k2, .10f); break; case Biome.Cherry: if (f < .2f * d) p = f * 77 % 1 < .3f ? B("periwinkle_plant") : B("grass_short"); break;
                        case Biome.Forest: case Biome.Birch: if (f < .24f * d) p = (f * 97 % 1) switch { < .30f => B("fern_02"), < .55f => B("grass_short"), < .7f => B("weed_plant_02"), < .8f => B("shrub_sorrel_01"), < .9f => B("grass_seed"), _ => B("flower_heliophila") }; break;
                        case Biome.Maple: if (f < .12f * d) p = f * 97 % 1 < .5f ? B("fern_02") : B("grass_dry"); break; case Biome.Taiga: if (f < .2f * d) p = f * 97 % 1 < .75f ? B("fern_02") : B("shrub_04"); break; case Biome.Jungle: if (f < .5f) p = (f * 97 % 1) switch { < .45f => B("fern_02"), < .7f => B("weed_plant_02"), < .85f => B("grass_tall"), _ => B("shrub_03") }; break;
                        case Biome.Savanna: if (f < .5f * d) p = f * 97 % 1 < .8f ? B("grass_dry") : B("grass_tall"); break; case Biome.Swamp: if (f < .25f) p = f * 97 % 1 < .5f ? B("reeds") : B("nettle_plant"); break; default: if (f < .1f) p = B("grass_short"); break;
                    }
                else if (g == bSand && s.B == Biome.Desert) { if (f < .004f) { int n = 1 + (int)(f * 1000 % 3); for (int i = 1; i <= n; i++) buf[(y + i) << 10 | c] = B("cactus"); if (n > 1 && x is > 1 and < 30) { int sd = Hash.F(wx, wz, 9) < .5f ? 1 : -1; if (buf[(y + n) << 10 | c + sd] == 0) { buf[(y + n) << 10 | c + sd] = (ushort)(B("cactus") | 3); buf[(y + n + 1) << 10 | c + sd] = B("cactus"); } } continue; } if (f < .012f) p = f * 997 % 1 < .5f ? B("cheiridopsis_succulent") : B("grass_dry"); }
                else if (g == bSand && s.B == Biome.Beach) { if (y > SEA + 1 && k > .05f && f < .22f) p = B("grass_dry"); else if (f < .02f) p = B(f < .012f ? "crystalline_iceplant" : "shrub_02"); } else if (g == bRedSand || g == bDry) { if (k > .2f && f < .14f) p = B("grass_dry"); else if (f < .02f) p = B(f < .008f ? "shrub_02" : f < .013f ? "cheiridopsis_succulent" : "grass_dry"); } else if (g == bStone && f < .006f && y < 140) p = B("shrub_02");
                if ((g == bGrass || g == bForest || g == bMud) && s.H < SEA + 1.4f && s.H >= SEA && f < .3f && k2 > -.1f) p = B("reeds");
                if (g == bSnowG || g == bPodzol && s.B == Biome.SnowTaiga) p = (ushort)(Blocks.SnowLayer << 4 | (k2 > .25f ? 1 : 0)); if (p != 0) buf[(y + 1) << 10 | c] = p;
            }
        ushort Pl(float q, float k2, float fl) { if (q < fl) return B(k2 switch { < -.45f => "flower_empodium", < -.15f => "flower_ursinia", < .1f => "dandelion_01", < .35f => "flower_stinkkruid", < .6f => "flower_heliophila", _ => "flower_gazania" }); return q < fl + (1 - fl) * .55f ? B("grass_short") : q < .88f ? B("grass_seed") : B("grass_tall"); }
    }
}
