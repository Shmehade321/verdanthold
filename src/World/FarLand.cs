using Godot;
namespace Verdanthold;

/// <summary>A light mesh of the land and sea past the loaded columns, so the world runs on to the horizon.</summary>
public sealed partial class FarLand : Node3D
{
    const int N = 84; World w; MeshInstance3D land, sea; ShaderMaterial ml, ms; readonly byte[] mask = new byte[64 * 64]; Image img; ImageTexture tex; Vector2 at = new(1e9f, 0); Vector2I cell; volatile bool busy; volatile Made done; double t; sealed record Made(Vector3[] V, Vector3[] N, Color[] C, int[] I, Vector2 At);
    static float Off(int i) { int a = Math.Abs(i); return Math.Sign(i) * (5.5f * a + .165f * a * a); }
    public FarLand(World w) => this.w = w; public FarLand() { }
    public override void _Ready()
    {
        img = Image.CreateFromData(64, 64, false, Image.Format.R8, mask); tex = ImageTexture.CreateFromImage(img); ShaderMaterial M(bool s) { var m = new ShaderMaterial { Shader = Mats.Sh("far") }; m.SetShaderParameter("mask", tex); m.SetShaderParameter("sea", s); return m; } ml = M(false); ms = M(true); var big = new Aabb(new(-2000, -100, -2000), new(4000, 500, 4000));
        land = new MeshInstance3D { MaterialOverride = ml, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off, CustomAabb = big }; sea = new MeshInstance3D { Mesh = new PlaneMesh { Size = new(3300, 3300), SubdivideDepth = 16, SubdivideWidth = 16 }, MaterialOverride = ms, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off, CustomAabb = big }; AddChild(land); AddChild(sea);
    }
    public void Tick(double dt, Vector3 cam, bool under)
    {
        Visible = !under; if (done is { } d) { done = null; var a = new Godot.Collections.Array(); a.Resize((int)Mesh.ArrayType.Max); a[(int)Mesh.ArrayType.Vertex] = d.V; a[(int)Mesh.ArrayType.Normal] = d.N; a[(int)Mesh.ArrayType.Color] = d.C; a[(int)Mesh.ArrayType.Index] = d.I; var m = new ArrayMesh(); m.AddSurfaceFromArrays(Mesh.PrimitiveType.Triangles, a); land.Mesh = m; land.Position = new(d.At.X, 0, d.At.Y); busy = false; }
        var p = new Vector2(cam.X, cam.Z); sea.Position = new(MathF.Round(cam.X / 64) * 64, 63.62f, MathF.Round(cam.Z / 64) * 64); if (!busy && at.DistanceTo(p) > 96) { busy = true; at = new(MathF.Round(p.X / 32) * 32, MathF.Round(p.Y / 32) * 32); var c = at; var g = w.Gen; Rig.Work(() => done = Make(g, c)); }
        var now = new Vector2I(Mathf.FloorToInt(cam.X / 32), Mathf.FloorToInt(cam.Z / 32)); if ((t -= dt) > 0 && now == cell) return; t = .2; cell = now; bool ch = false; for (int z = -31; z < 32; z++) for (int x = -31; x < 32; x++) { int cx = now.X + x, cz = now.Y + z, i = (cz & 63) * 64 + (cx & 63); byte v = w.Col(cx, cz) is { State: >= 5 } ? (byte)255 : (byte)0; if (mask[i] != v) { mask[i] = v; ch = true; } }
        if (ch) { img.SetData(64, 64, false, Image.Format.R8, mask); tex.Update(img); } var ce = new Vector2(now.X, now.Y); ml.SetShaderParameter("centre", ce); ms.SetShaderParameter("centre", ce);
    }
    static Made Make(WorldGen g, Vector2 c)
    {
        const int S = N * 2 + 1; var s = new Site[S * S]; for (int j = 0; j < S; j++) for (int i = 0; i < S; i++) s[j * S + i] = g.At((int)(c.X + Off(i - N)), (int)(c.Y + Off(j - N)), false);
        var v = new Vector3[S * S]; var n = new Vector3[S * S]; var k = new Color[S * S]; for (int j = 0; j < S; j++) for (int i = 0; i < S; i++)
            {
                int o = j * S + i; float x = Off(i - N), z = Off(j - N); int i0 = Math.Max(i - 1, 0), i1 = Math.Min(i + 1, S - 1), j0 = Math.Max(j - 1, 0), j1 = Math.Min(j + 1, S - 1); float gx = (s[j * S + i1].H - s[j * S + i0].H) / (Off(i1 - N) - Off(i0 - N)), gz = (s[j1 * S + i].H - s[j0 * S + i].H) / (Off(j1 - N) - Off(j0 - N)); int wx = (int)(c.X + x), wz = (int)(c.Y + z); k[o] = g.FarLook(s[o], MathF.Sqrt(gx * gx + gz * gz), wx, wz, out float up); v[o] = new(x, s[o].H - .4f + up, z);
            }
        for (int j = 0; j < S; j++) for (int i = 0; i < S; i++) { int i0 = Math.Max(i - 1, 0), i1 = Math.Min(i + 1, S - 1), j0 = Math.Max(j - 1, 0), j1 = Math.Min(j + 1, S - 1); n[j * S + i] = new Vector3(-(v[j * S + i1].Y - v[j * S + i0].Y) / (Off(i1 - N) - Off(i0 - N)), 1, -(v[j1 * S + i].Y - v[j0 * S + i].Y) / (Off(j1 - N) - Off(j0 - N))).Normalized(); }
        var ix = new int[(S - 1) * (S - 1) * 6]; int q = 0; for (int j = 0; j < S - 1; j++) for (int i = 0; i < S - 1; i++) { int o = j * S + i; ix[q++] = o; ix[q++] = o + 1; ix[q++] = o + S; ix[q++] = o + 1; ix[q++] = o + S + 1; ix[q++] = o + S; }
        return new(v, n, k, ix, c);
    }
}
public sealed partial class WorldGen
{
    static readonly (string leaf, float cover, float h)[] farTrees = { ("", 0, 0), ("palm", .03f, 5), ("oak", .05f, 6), ("oak", .06f, 6), ("oak", .72f, 8), ("birch", .62f, 9), ("maple", .70f, 8), ("spruce", .62f, 11), ("spruce", .50f, 11), ("spruce", .03f, 7), ("", 0, 0), ("acacia", .14f, 6), ("jungle", .95f, 13), ("willow", .45f, 7), ("cherry", .60f, 7), ("", 0, 0), ("spruce", .10f, 8) };
    /// <summary>The colour and extra height a spot has from far away: its ground, or the tops of its trees.</summary>
    public Color FarLook(in Site s, float slope, int x, int z, out float up)
    {
        up = 0; ushort b = Surface(s, slope, (int)s.H, 0, x, z); var d = Blocks.All[b >> 4]; var c = Mats.AvgOf(d); float t = TintOf(s) / 63f; Color T(Color q) { var m = t < .5f ? new Color(.80f, .96f, .92f).Lerp(new(1, 1, .92f), t * 2) : new Color(1, 1, .92f).Lerp(new(1.42f, 1.13f, .62f), t * 2 - 1); return new(q.R * m.R, q.G * m.G, q.B * m.B); }
        if (Blocks.Has(b, BF.Biome)) c = T(c); if (Flat) return c; var (leaf, cover, h) = farTrees[(int)s.B]; if (cover == 0 || slope > 1.3f || s.H < SEA + 1 || s.H > 138) return c; float n = Hash.F(x, z, 77); float k = Math.Clamp((cover - n) * 3 + .4f, 0, 1); if (n > cover) { k *= .3f; } var l = Mats.LeafAvgOf(Blocks.ByKey["leaves_" + leaf].Leaf); if (s.B == Biome.Maple && n < .35f) l = Mats.LeafAvgOf(Blocks.ByKey["leaves_autumn"].Leaf); up = k * h * (.7f + .6f * Hash.F(x, z, 78)); if (s.Temp < -.42f) l = l.Lerp(new(.60f, .64f, .70f), .55f); l = new(l.R * .8f, l.G * .8f, l.B * .8f); c = c.Lerp(l, k); c.A = 1 - k; return c;
    }
}
