using Godot;
namespace Verdanthold;

/// <summary>Loads the packed texture arrays and builds the shared materials.</summary>
public static class Mats
{
    public static ShaderMaterial Solid, Leaf, Fuzz, Glass, Water; public static readonly StandardMaterial3D Shadow = new() { ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded }; public static readonly Dictionary<string, int> Layer = new(); public static readonly List<Color> LayerAvg = new(); public static ImageTexture Table; public static NoiseTexture2D dummy; public static Texture2DArray TexA, TexN, TexLeaf; public static Texture2D NoiseTex, WaveTex; static int loadedSkip = -1; public static int Plants = 2;
    public static Shader Sh(string n) => GD.Load<Shader>($"res://shaders/{n}.gdshader");
    static Texture2DArray LoadPack(string path, int skip, Dictionary<string, int> names, List<Color> avg, string[] order = null)
    {
        using var f = FileAccess.Open(path, FileAccess.ModeFlags.Read); if (f == null) throw new Exception("Missing asset pack " + path + ". Run tools/build.ps1."); int n = (int)f.Get32(), size = (int)f.Get32(), fmt = (int)f.Get32(); var bytes = new int[n]; for (int i = 0; i < n; i++) { var k = f.GetPascalString(); if (names != null) names[k] = i; float r = f.GetFloat(), g = f.GetFloat(), b = f.GetFloat(); avg?.Add(new Color(r, g, b)); }
        long total = 0; for (int s = size; s > 0; s >>= 1) total += Math.Max(1, (s + 3) / 4) * Math.Max(1, (s + 3) / 4) * 16L; long drop = 0; int sz = size; for (int i = 0; i < skip; i++) { drop += (sz / 4) * (sz / 4) * 16L; sz >>= 1; }
        // One layer is read at a time and sent on, so loading never holds the whole pack in memory.
        ulong start = f.GetPosition(); int cnt = order?.Length ?? n; Image Read(int i) { if (order != null && !names.TryGetValue(order[i], out i)) { GD.PrintErr("No leaf texture ", i); i = 0; } f.Seek(start + (ulong)(i * total + drop)); return Image.CreateFromData(sz, sz, true, (Image.Format)fmt, f.GetBuffer(total - drop)); }
        var imgs = new Godot.Collections.Array<Image>(); using (var one = Read(0)) { for (int i = 0; i < cnt; i++) imgs.Add(one); var t = new Texture2DArray(); t.CreateFromImages(imgs); imgs.Clear(); for (int i = 1; i < cnt; i++) { using var im = Read(i); t.UpdateLayer(im, i); } return t; }
    }
    public static void Init(int skip)
    {
        if (Solid == null)
        {
            NoiseTex = MakeNoise(); WaveTex = MakeWaves(); RenderingServer.GlobalShaderParameterSet("noise_tex", NoiseTex); Solid = new() { Shader = Sh("solid") }; Leaf = new() { Shader = Sh("leaf") }; Fuzz = new() { Shader = Sh("leaf") }; Glass = new() { Shader = Sh("glass") }; Water = new() { Shader = Sh("water") }; Water.SetShaderParameter("wave_n", WaveTex); Fuzz.SetShaderParameter("fade_end", 46f); Fuzz.SetShaderParameter("cut", .5f);
        }
        if (skip == loadedSkip) return; loadedSkip = skip; Layer.Clear(); LayerAvg.Clear(); LeafLayer.Clear(); LeafAvg.Clear();
        TexA = LoadPack("res://assets/packs/block_a.bin", skip, Layer, LayerAvg); TexN = LoadPack("res://assets/packs/block_n.bin", skip, null, null); TexLeaf = LoadPack("res://assets/packs/leaf.bin", Math.Max(0, skip - 1), LeafLayer, LeafAvg, Blocks.LeafTex.ToArray()); Leaf.SetShaderParameter("tex", TexLeaf); Fuzz.SetShaderParameter("tex", TexLeaf);
        int H = 512; var img = Image.CreateEmpty(3, H, false, Image.Format.Rgbaf); int L(string t) => Layer.TryGetValue(t, out var i) ? i : throw new Exception("No texture " + t);
        string[] natural = { "stone", "dirt", "grass", "turf", "sand", "red_sand", "snow", "snow_packed", "gravel", "forest_floor", "podzol", "mud", "moss", "deepslate", "basalt", "dry_ground", "autumn_floor", "clay", "sandstone", "farmland", "ice" };
        foreach (var m in Blocks.Mats) { int l = L(m.Tex); img.SetPixel(0, m.Id, new(l, m.Scale, m.Metal, m.Emit)); img.SetPixel(1, m.Id, new(m.Tint.R, m.Tint.G, m.Tint.B, m.Biome ? 1 : 0)); img.SetPixel(2, m.Id, new(m.Overlay == null ? -1 : L(m.Overlay), m.Rough, m.Normal, natural.Contains(m.Tex) ? 1 : 0)); }
        Table = ImageTexture.CreateFromImage(img); foreach (var m in new[] { Solid, Glass }) m.SetShaderParameter("table", Table); Solid.SetShaderParameter("tex_a", TexA); Solid.SetShaderParameter("tex_n", TexN);
    }
    static readonly Dictionary<string, int> LeafLayer = new(); static readonly List<Color> LeafAvg = new();
    public static Color AvgOf(int mat) { var m = Blocks.Mats[mat]; var c = LayerAvg[Layer[m.Tex]]; return new(c.R * m.Tint.R, c.G * m.Tint.G, c.B * m.Tint.B); }
    public static Color LeafAvgOf(int leaf) => LeafAvg[LeafLayer.GetValueOrDefault(Blocks.LeafTex[leaf])];
    public static Color AvgOf(BlockDef d) => d.Leaf >= 0 ? LeafAvgOf(d.Leaf) : d.Id == Blocks.Water ? new(.1f, .3f, .35f) : AvgOf(d.Shape == Shape.Cube && d.Tab == "Nature" ? d.Top : d.Side);
    static ImageTexture MakeNoise()
    {   // tiling noise: R broad, G finer, B finest
        const int N = 256; var d = new byte[N * N * 3]; for (int c = 0; c < 3; c++) { int f = c == 0 ? 4 : c == 1 ? 8 : 16; var v = new float[N * N]; float amp = 1; for (int o = 0; o < 5; o++) { var g = new float[f * f]; var r = new Random(c * 77 + o); for (int i = 0; i < g.Length; i++) g[i] = r.NextSingle() * 2 - 1; for (int y = 0; y < N; y++) for (int x = 0; x < N; x++) { float X = (float)x * f / N, Y = (float)y * f / N; int xi = (int)X, yi = (int)Y; X -= xi; Y -= yi; X = X * X * (3 - 2 * X); Y = Y * Y * (3 - 2 * Y); float G(int a, int b) => g[(b % f) * f + a % f]; v[y * N + x] += amp * Mathf.Lerp(Mathf.Lerp(G(xi, yi), G(xi + 1, yi), X), Mathf.Lerp(G(xi, yi + 1), G(xi + 1, yi + 1), X), Y); } amp *= .52f; f *= 2; if (f > N) break; } var s = v.ToArray(); Array.Sort(s); float lo = s[s.Length / 100], hi = s[s.Length * 99 / 100]; for (int i = 0; i < v.Length; i++) d[i * 3 + c] = (byte)(Math.Clamp((v[i] - lo) / (hi - lo), 0, 1) * 255); }
        var im = Image.CreateFromData(N, N, false, Image.Format.Rgb8, d); im.GenerateMipmaps(); return ImageTexture.CreateFromImage(im);
    }
    /// <summary>Tiling 3D billow noise for the clouds: R broad billows, G fine ones.</summary>
    public static ImageTexture3D MakeBillows()
    {
        const int N = 64; var a = new float[N * N * N]; var b = new float[N * N * N]; void Add(float[] o, int f, float amp, int seed)
        {
            var r = new Random(seed); var p = new Vector3[f * f * f]; for (int i = 0; i < p.Length; i++) p[i] = new(r.NextSingle(), r.NextSingle(), r.NextSingle());
            Parallel.For(0, N, z => { for (int y = 0; y < N; y++) for (int x = 0; x < N; x++) { var q = new Vector3(x, y, z) * f / N; int X = (int)q.X, Y = (int)q.Y, Z = (int)q.Z; float m = 9; for (int k = -1; k < 2; k++) for (int j = -1; j < 2; j++) for (int i = -1; i < 2; i++) { var c = new Vector3(X + i, Y + j, Z + k) + p[((Z + k + f) % f * f + (Y + j + f) % f) * f + (X + i + f) % f]; m = Math.Min(m, c.DistanceSquaredTo(q)); } o[(z * N + y) * N + x] += amp * (1 - Math.Min(1, MathF.Sqrt(m))); } });
        }
        Add(a, 3, .55f, 1); Add(a, 6, .30f, 2); Add(a, 11, .15f, 3); Add(b, 5, .6f, 4); Add(b, 10, .4f, 5); void Norm(float[] v) { float lo = v.Min(), hi = v.Max(); for (int i = 0; i < v.Length; i++) v[i] = (v[i] - lo) / (hi - lo); } Norm(a); Norm(b);
        var im = new Godot.Collections.Array<Image>(); for (int z = 0; z < N; z++) { var d = new byte[N * N * 2]; for (int i = 0; i < N * N; i++) { d[i * 2] = (byte)(a[z * N * N + i] * 255); d[i * 2 + 1] = (byte)(b[z * N * N + i] * 255); } im.Add(Image.CreateFromData(N, N, false, Image.Format.Rg8, d)); } var t = new ImageTexture3D(); t.Create(Image.Format.Rg8, N, N, N, false, im); return t;
    }
    static ImageTexture MakeWaves()
    {
        const int N = 256; var h = new float[N * N]; var r = new Random(5); for (int k = 0; k < 70; k++) { float len = 2 + 17 * r.NextSingle(); double a = r.NextDouble() * 6.28; int kx = (int)Math.Round(Math.Cos(a) * len), ky = (int)Math.Round(Math.Sin(a) * len); float amp = 1 / (1 + MathF.Sqrt(kx * kx + ky * ky)), ph = r.NextSingle() * 6.28f; for (int y = 0; y < N; y++) for (int x = 0; x < N; x++) { float s = MathF.Sin((kx * x + ky * y) * 6.2831f / N + ph); h[y * N + x] += amp * (1 - MathF.Abs(s)) * 1.6f + amp * s * .5f; } }
        var im = Image.CreateEmpty(N, N, false, Image.Format.Rgb8); for (int y = 0; y < N; y++) for (int x = 0; x < N; x++) { float dx = h[y * N + (x + 1) % N] - h[y * N + (x + N - 1) % N], dy = h[(y + 1) % N * N + x] - h[(y + N - 1) % N * N + x]; var n = new Vector3(-dx * 2.4f, -dy * 2.4f, 1).Normalized(); im.SetPixel(x, y, new(n.X * .5f + .5f, n.Y * .5f + .5f, n.Z * .5f + .5f)); } im.GenerateMipmaps(true); return ImageTexture.CreateFromImage(im);
    }
}
