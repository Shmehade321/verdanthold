using System.Runtime.CompilerServices;
using Godot;
namespace Verdanthold;

public enum Biome : byte { Ocean, Beach, Plains, Meadow, Forest, Birch, Maple, Taiga, SnowTaiga, Tundra, Desert, Savanna, Jungle, Swamp, Cherry, Badlands, Mountain }
public struct Site { public float H, Temp, Hum, Mount, River; public Biome B; }

/// <summary>Everything about the land is a pure function of the seed and position, so columns can be made in any order on any thread.</summary>
public sealed partial class WorldGen
{
    public readonly int Seed; public readonly bool Flat; readonly Noise nc, nt, nh, nm, nr, nd, n3, na, nb, nv;
    const int S = 32, SEA = Column.SEA;
    public WorldGen(int seed, bool flat = false) { Seed = seed; Flat = flat; var r = new Random(seed); nc = new(r.Next()); nt = new(r.Next()); nh = new(r.Next()); nm = new(r.Next()); nr = new(r.Next()); nd = new(r.Next()); n3 = new(r.Next()); na = new(r.Next()); nb = new(r.Next()); nv = new(r.Next()); FindSpawn(); }
    static float SS(float a, float b, float x) { x = Math.Clamp((x - a) / (b - a), 0, 1); return x * x * (3 - 2 * x); }
    public Vector3I Spawn; float landBias;
    public static readonly string[] BiomeNames = { "Ocean", "Beach", "Plains", "Meadow", "Oak forest", "Birch grove", "Maple forest", "Pine taiga", "Snowy taiga", "Snowfields", "Desert", "Savanna", "Jungle", "Swamp", "Cherry grove", "Badlands", "Mountains" };

    public Site At(int xi, int zi, bool detail = true)
    {
        var s = new Site(); float x = xi, z = zi; if (Flat) { s.H = 68; s.Temp = .1f; s.Hum = .1f; s.B = Biome.Plains; return s; }
        float wx = x + 60 * nd.At(x / 310, z / 310), wz = z + 60 * nd.At(x / 310 + 40, z / 310 - 70);
        float c = nc.Fbm(wx / 1500, wz / 1500, 5) * 1.5f + .16f + landBias * MathF.Exp(-(x * x + z * z) / (420f * 420f));
        s.Temp = nt.Fbm(wx / 1100, wz / 1100, 3) * 1.55f; s.Hum = nh.Fbm(wx / 900, wz / 900, 3) * 1.55f;
        float land = SS(-.06f, .06f, c), inland = SS(.02f, .32f, c);
        float mz = nm.Fbm(wx / 1050, wz / 1050, 3) * 1.6f; float m = SS(.10f, .52f, mz) * inland; float near = MathF.Exp(-(x * x + z * z) / (150f * 150f)); m *= 1 - near; s.Mount = m;
        float hills = nd.Fbm(x / 190, z / 190, detail ? 4 : 3) ; float hilly = .35f + .65f * SS(-.4f, .5f, nm.At(wx / 480 + 9, wz / 480)); hills *= 1 - .75f * near;
        float h = c < 0 ? Mathf.Lerp(58, 34, SS(0, -.42f, c)) : 0; float landH = 66 + 7 * inland + hills * 11 * hilly * (0.35f + .65f * inland);
        if (s.Temp > .42f && s.Hum < -.1f && m < .4f) { float mesa = nb.Fbm(wx / 160, wz / 160, 3); if (s.Hum < -.42f) { float t = SS(.02f, .10f, mesa) * 17 + SS(.22f, .30f, mesa) * 15 + SS(.4f, .46f, mesa) * 12; landH += t * SS(-.42f, -.52f, s.Hum) * (1 - near); } else landH += 3.2f * MathF.Abs(MathF.Sin(x * .055f + mesa * 4)) * SS(-.1f, -.2f, s.Hum); }
        if (m > 0) { float r = nr.Ridge(wx / 430, wz / 430, detail ? 6 : 5); float peak = MathF.Pow(Math.Clamp(r, 0, 1), 1.55f); landH += m * (12 + 158 * peak * (.45f + .55f * m)); }
        h = Mathf.Lerp(h == 0 ? 62 : h, landH, land);
        // rivers follow the zero line of a slow noise, widening their valley into plains
        float rv = MathF.Abs(nr.Fbm(wx / 820 + 200, wz / 820, 3)); rv += near * .3f; float width = .016f; if (c > -.02f && m < .75f) { float valley = 1 - SS(width, width * 5.5f, rv); float bed = 1 - SS(width * .35f, width * 1.25f, rv); if (h > 62) h = Mathf.Lerp(h, 64.6f, valley * .92f * (1 - m)); h = Mathf.Lerp(h, 57.5f, bed * (1 - SS(.45f, .75f, m))); s.River = bed; }
        s.H = Math.Clamp(h, 6, 236); s.B = Pick(ref s, c, xi, zi); return s;
    }
    Biome Pick(ref Site s, float c, int x, int z)
    {
        float t = s.Temp, h = s.Hum; if (s.H < SEA - 1.5f) return Biome.Ocean; if (s.H < SEA + 2.2f && c < .10f && t > -.30f) return Biome.Beach; if (s.H > 118 && s.Mount > .25f) return Biome.Mountain;
        if (t < -.42f) return h > .02f ? Biome.SnowTaiga : Biome.Tundra; if (t < -.14f) return h > -.30f || t < -.28f ? Biome.Taiga : Biome.Maple;
        if (t > .42f) return h < -.42f ? Biome.Badlands : h < -.1f ? Biome.Desert : h < .16f ? Biome.Savanna : Biome.Jungle;
        if (h > .42f && s.H < 74) return Biome.Swamp; if (h > .10f) return t > .18f ? Biome.Forest : t > -.02f ? Biome.Birch : Biome.Maple; if (h > -.08f) return t > .12f ? Biome.Meadow : Biome.Forest; if (h < -.36f && t is < .24f and > .0f) return Biome.Cherry; return Biome.Plains;
    }
    void FindSpawn()
    {
        if (Flat) { Spawn = new(8, 69, 8); return; }
        if (nc.Fbm(0, 0, 5) * 1.5f + .16f < .2f) landBias = .45f; var a = At(0, 0); Spawn = new(0, (int)a.H + 1, 0);
    }
    /// <summary>Where the grass colour sits between cold and lush (0..63).</summary>
    /// <summary>Leaf and grass colour by climate. Below 12 it snows, and the leaf shader lays snow on the branches.</summary>
    public static byte TintOf(in Site s) { float t = 32 + s.Temp * 26 - s.Hum * 14; return (byte)(s.Temp < -.42f ? Math.Clamp(t - 6, 0, 11) : Math.Clamp(t, 13, 63)); }

    [ThreadStatic] static ushort[] buf; [ThreadStatic] static Site[] sites; [ThreadStatic] static float[] lat;
    public void Generate(Column col)
    {
        buf ??= new ushort[32768 * 8]; sites ??= new Site[34 * 34]; lat ??= new float[9 * 9 * 66 * 4]; Array.Clear(buf); int ox = col.X * S, oz = col.Z * S;
        float maxH = 0; for (int z = -1; z <= S; z++) for (int x = -1; x <= S; x++) { var s = At(ox + x, oz + z); sites[(z + 1) * 34 + x + 1] = s; maxH = Math.Max(maxH, s.H); }
        col.Tint = new byte[S * S]; col.Biome = new byte[S * S];
        ushort stone = B("stone"), deep = B("deepslate"), dirt = B("dirt"), water = (ushort)(Blocks.Water << 4), bed = B("bedrock"), basalt = B("basalt"), granite = B("granite"), lava = (ushort)(Blocks.Lava << 4), air = 0;
        int topY = Math.Min(250, (int)maxH + 18); int LY = topY / 4 + 2; // coarse lattice for caves and overhangs
        if (!Flat) for (int j = 0; j < LY; j++) for (int k = 0; k < 9; k++) for (int i = 0; i < 9; i++)
                    {
                        float wx = ox + i * 4, wy = j * 4, wz = oz + k * 4; int o = (j * 81 + k * 9 + i) * 4;
                        lat[o] = n3.At(wx / 58, wy / 36, wz / 58) + .5f * n3.At(wx / 27, wy / 19, wz / 27); lat[o + 1] = na.At(wx / 74, wy / 46, wz / 74); lat[o + 2] = nb.At(wx / 74, wy / 46, wz / 74); lat[o + 3] = nv.At(wx / 96, wy / 52, wz / 96) + .35f * nv.At(wx / 34, wy / 24, wz / 34);
                    }
        for (int z = 0; z < S; z++) for (int x = 0; x < S; x++)
            {
                ref var s = ref sites[(z + 1) * 34 + x + 1]; int wx = ox + x, wz = oz + z; col.Tint[z * S + x] = TintOf(s); col.Biome[z * S + x] = (byte)s.B; int c = z << 5 | x;
                if (Flat) { for (int y = 0; y < 68; y++) buf[y << 10 | c] = y == 0 ? bed : y < 64 ? stone : y < 67 ? dirt : B("grass"); continue; }
                float slope = Math.Max(Math.Abs(sites[(z + 1) * 34 + x + 2].H - sites[(z + 1) * 34 + x].H), Math.Abs(sites[(z + 2) * 34 + x + 1].H - sites[z * 34 + x + 1].H)) * .5f;
                float rough = s.Mount * 8 * SS(76, 100, s.H); int hi = Math.Min(topY, (int)(s.H + rough + 2)); int depth = -1; bool wet = false; int cx = x >> 2, cz = z >> 2; float fx = (x & 3) * .25f, fz = (z & 3) * .25f;
                if (hi < SEA) { for (int y = hi; y < SEA; y++) buf[y << 10 | c] = water; wet = true; }
                float entr = SS(.30f, .42f, nv.At(wx / 120f, wz / 120f + 50));
                for (int y = hi; y >= 0; y--)
                {
                    _j = y >> 2; _fy = (y & 3) * .25f; float d = s.H - y; if (rough > .5f && d < rough + 3 && d > -rough - 3) d += Tri(0) * rough;
                    bool solid = d > 0; if (solid && y < s.H - 0f)
                    {   // tunnels where two noises are both near zero, plus wide caverns deeper down
                        float t1 = Tri(1), t2 = Tri(2); float under = s.H - y; float th = .0052f + .006f * SS(60, 10, y); th *= Mathf.Lerp(SS(5, 16, under), 1, s.H > SEA + 4 && s.River < .01f ? entr : 0); float cav = Tri(3); if (t1 * t1 + t2 * t2 < th || (under > 12 && cav > .62f - .16f * SS(55, 15, y))) if (!(s.H < SEA + 1 && under < 9)) solid = false;
                    }
                    if (y == 0) { buf[c] = bed; break; }
                    if (!solid) { depth = -1; if (y < SEA && s.H <= y) buf[y << 10 | c] = water; else if (y <= 9) buf[y << 10 | c] = lava; continue; }
                    depth++; ushort b; if (y <= 2 && Hash.F(wx, y, wz) < .5f) b = bed; else if (depth <= 4 && d < rough + 9) b = Surface(s, slope, y, depth, wx, wz); else { float v = Hash.F(wx >> 1, y >> 1, wz >> 1, 5); b = y < 26 + 5 * Tri(0) ? deep : Tri(3) < -.52f ? granite : stone; }
                    buf[y << 10 | c] = b;
                }
                float Tri(int ch) { float L(int jj) { int o = (jj * 81 + cz * 9 + cx) * 4 + ch; float a = lat[o] + (lat[o + 4] - lat[o]) * fx, b = lat[o + 36] + (lat[o + 40] - lat[o + 36]) * fx; return a + (b - a) * fz; } return L(_j) + (L(_j + 1) - L(_j)) * _fy; }
            }
        if (!Flat) { Ores(ox, oz); }
        Decorate(col, ox, oz); if (Structures) Build(col, ox, oz); col.Load(buf);
    }
    public bool Structures = true;
    [ThreadStatic] static int _j; [ThreadStatic] static float _fy;
    static ushort B(string k) => Blocks.B(k);
    static readonly string[] Bands = { "red_sandstone", "concrete_orange", "red_sandstone", "sandstone", "plaster_brown", "red_sandstone", "white_sandstone", "red_sandstone", "concrete_red", "sandstone" };
    static readonly ushort[] Slope = new ushort[4096]; static ushort bGrass, bForest, bPodzol, bAutumn, bSnowG, bSand, bRedSand, bGravel, bSnow, bStone, bDirt, bMud, bMoss, bDry, bSandst, bClay, bPSnow, bLichen; static ushort[] bBands;
    static WorldGen() { bGrass = B("grass"); foreach (var k in new[] { "grass", "forest_grass", "podzol", "autumn_floor", "snowy_grass", "sand", "red_sand", "moss", "snow", "gravel" }) Slope[B(k) >> 4] = B(k + "_slope"); Slope[B("stone") >> 4] = B("stone_slab"); bForest = B("forest_grass"); bPodzol = B("podzol"); bAutumn = B("autumn_floor"); bSnowG = B("snowy_grass"); bSand = B("sand"); bRedSand = B("red_sand"); bGravel = B("gravel"); bSnow = B("snow"); bStone = B("stone"); bDirt = B("dirt"); bMud = B("mud"); bMoss = B("moss"); bDry = B("dry_ground"); bSandst = B("sandstone"); bClay = B("clay"); bPSnow = B("packed_snow"); bLichen = B("lichen_rock"); bBands = Bands.Select(B).ToArray(); }
    ushort Surface(in Site s, float slope, int y, int depth, int x, int z)
    {
        float j = nd.At(x / 13f, z / 13f), k = nd.At(x / 41f + 5, z / 41f); if (y < SEA - 1 && s.H < SEA) { if (depth > 2) return bStone; return s.H < 48 ? (k > .1f ? bGravel : bSand) : k > .45f ? bClay : s.B == Biome.Swamp ? bMud : bSand; }
        if (s.B == Biome.Badlands) { if (depth == 0 && slope < .7f && y < 72) return bRedSand; return bBands[(y + (int)(k * 2.5f) + 100) % bBands.Length]; }
        float line = 148 + j * 9 + k * 16 + s.Temp * 45; if (y > line && slope < 2.6f + j) return depth < 3 ? bSnow : bStone;
        if (slope > 1.55f + j * .35f || (s.B == Biome.Mountain && slope > 1.0f + j * .3f)) return bStone; if (y > 126 + k * 14 && s.Mount > .3f) return j > .35f ? bGravel : bStone;
        switch (s.B)
        {
            case Biome.Beach: return depth < 3 ? bSand : bSandst; case Biome.Desert: return depth < 4 ? bSand : bSandst; case Biome.Ocean: return bSand;
            case Biome.Swamp: return depth == 0 ? (k > .2f ? bMud : bForest) : bDirt; case Biome.Taiga: return depth == 0 ? (k > .05f ? bPodzol : bForest) : bDirt; case Biome.SnowTaiga: case Biome.Tundra: return depth == 0 ? bSnowG : bDirt;
            case Biome.Maple: return depth == 0 ? (k > -.15f ? bAutumn : bGrass) : bDirt; case Biome.Forest: case Biome.Birch: return depth == 0 ? (k > .18f ? bForest : bGrass) : bDirt; case Biome.Jungle: return depth == 0 ? (k > .3f ? bMoss : bForest) : bDirt;
            case Biome.Savanna: return depth == 0 ? (k > .5f ? bDry : bGrass) : bDirt; default: return depth == 0 ? bGrass : bDirt;
        }
    }
    static readonly (string k, int n, int lo, int hi, int r)[] OreSet = { ("ore_coal", 26, 20, 200, 3), ("ore_iron", 22, 8, 150, 2), ("ore_copper", 16, 20, 110, 3), ("ore_gold", 7, 4, 44, 2), ("ore_lapis", 5, 4, 50, 2), ("ore_ruby", 6, 4, 34, 2), ("ore_emerald", 4, 40, 200, 1), ("ore_diamond", 5, 4, 24, 2) };
    void Ores(int ox, int oz)
    {
        var r = new Random((int)Hash.U(ox, oz, Seed, 91)); foreach (var (k, n, lo, hi, rad) in OreSet) { ushort b = B(k); for (int i = 0; i < n; i++) { int cx = r.Next(32), cy = r.Next(lo, hi), cz = r.Next(32); int m = 3 + r.Next(rad * 4); for (int q = 0; q < m; q++) { if (cx is >= 0 and < 32 && cz is >= 0 and < 32) { int o = cy << 10 | cz << 5 | cx; if (buf[o] == bStone || buf[o] == Blocks.B("deepslate")) buf[o] = b; } switch (r.Next(6)) { case 0: cx++; break; case 1: cx--; break; case 2: cz++; break; case 3: cz--; break; case 4: if (cy < 240) cy++; break; default: if (cy > 3) cy--; break; } } } }
    }
}
