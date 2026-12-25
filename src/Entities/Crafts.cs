using Godot;
namespace Verdanthold;

/// <summary>Things made in code rather than scanned: signs you can write on, item frames, picture frames for your own photos, and banners.</summary>
public static class Crafts
{
    static readonly Dictionary<string, (Vector3 size, Func<Mesh> make)> all = new(); static ShaderMaterial mat;
    static readonly Color Oak = new(.52f, .33f, .17f, .8f), Dark = new(.17f, .095f, .05f, .8f), White = new(.74f, .72f, .67f, .8f), Iron = new(.075f, .075f, .085f, .8f), Slate = new(.055f, .07f, .065f, .8f), Gold = new(.62f, .43f, .16f, .8f), Linen = new(.80f, .76f, .67f, .8f);
    public static bool Has(string k) => all.ContainsKey(k); public static Mesh Make(string k) => all[k].make();
    static Crafts()
    {
        foreach (var (k, a, b) in new[] { ("oak", Oak, Dark), ("dark", Dark, Oak * .8f), ("white", White, White * .8f) })
        {
            all["sign_wall_" + k] = (new(1, .5f, .06f), () => new Kit().Board(-.5f, -.25f, 0, .5f, .25f, .045f, a, 3).Rim(-.5f, -.25f, .5f, .25f, .035f, .045f, .06f, b).Done());
            all["sign_post_" + k] = (new(1, 1.35f, .12f), () => new Kit().Box(-.05f, 0, -.05f, .05f, 1.35f, .05f, b).Box(-.06f, 1.33f, -.06f, .06f, 1.36f, .06f, a).Board(-.5f, .72f, -.075f, .5f, 1.24f, .075f, a, 3).Rim(-.5f, .72f, .5f, 1.24f, .035f, .07f, .085f, b).Rim(-.5f, .72f, .5f, 1.24f, .035f, -.085f, -.07f, b).Done());
            all["sign_hang_" + k] = (new(1, .75f, .06f), () => new Kit().Board(-.5f, -.75f, -.025f, .5f, -.25f, .025f, a, 3).Rim(-.5f, -.75f, .5f, -.25f, .035f, .022f, .035f, b).Rim(-.5f, -.75f, .5f, -.25f, .035f, -.035f, -.022f, b).Chain(-.4f, -.25f, 0).Chain(.4f, -.25f, 0).Done());
        }
        all["sign_slate"] = (new(1.5f, 1, .06f), () => new Kit().Box(-.75f, -.5f, 0, .75f, .5f, .03f, Slate).Rim(-.75f, -.5f, .75f, .5f, .05f, .02f, .055f, Oak).Box(-.5f, -.5f, .03f, .5f, -.47f, .1f, Oak).Box(-.2f, -.47f, .06f, -.12f, -.455f, .075f, White).Done());
        all["frame_item"] = (new(.8f, .8f, .05f), () => new Kit().Box(-.36f, -.36f, 0, .36f, .36f, .015f, Linen).Rim(-.4f, -.4f, .4f, .4f, .06f, 0, .05f, Oak).Done()); all["frame_item_gold"] = (new(.8f, .8f, .06f), () => new Kit().Box(-.36f, -.36f, 0, .36f, .36f, .015f, Slate).Rim(-.4f, -.4f, .4f, .4f, .035f, 0, .06f, Gold).Rim(-.365f, -.365f, .365f, .365f, .025f, 0, .035f, Gold * .7f).Done());
        foreach (var (k, w, h, c) in new[] { ("photo_small", 1f, .625f, Dark), ("photo_large", 2f, 1.25f, Dark), ("photo_gold", 2f, 1.25f, Gold) }) all[k] = (new(w, h, .06f), () => new Kit().Box(-w / 2 + .03f, -h / 2 + .03f, 0, w / 2 - .03f, h / 2 - .03f, .015f, Linen).Rim(-w / 2, -h / 2, w / 2, h / 2, .05f, 0, .055f, c).Done());
        foreach (var (k, _, c) in Blocks.Dyes) { var cc = new Color(c.R * .72f, c.G * .72f, c.B * .72f, .8f); all["banner_" + k] = (new(.9f, 1.9f, .1f), () => new Kit().Cloth(cc).Done()); all["curtain_" + k] = (new(1.04f, 2.8f, .16f), () => new Kit().Curtain(cc).Done()); }
    }
    public static void Define(Action<string, FA, Mount, string> A)
    {
        string S(string pre, string name) => string.Join('|', new[] { ("oak", "Oak"), ("dark", "Walnut"), ("white", "White") }.Select(q => $"{pre}_{q.Item1}:{q.Item2} {name}")); A("Decoration", FA.Text | FA.NoHit, Mount.Wall, S("sign_wall", "wall sign") + "|sign_slate:Blackboard"); A("Decoration", FA.Text, Mount.Floor, S("sign_post", "signpost")); A("Decoration", FA.Text | FA.NoHit, Mount.Ceiling, S("sign_hang", "hanging sign"));
        A("Decoration", FA.Item | FA.NoHit, Mount.Wall, "frame_item:Item frame|frame_item_gold:Gilded item frame"); A("Decoration", FA.Photo | FA.NoHit, Mount.Wall, "photo_small:Small photo frame|photo_large:Large photo frame|photo_gold:Gilded photo frame"); A("Colour", FA.NoHit, Mount.Wall, string.Join('|', Blocks.Dyes.Select(d => $"banner_{d.key}:{d.name} banner"))); A("Colour", FA.NoHit, Mount.Wall, string.Join('|', Blocks.Dyes.Select(d => $"curtain_{d.key}:{d.name} curtain")));
    }
    public static void Sizes() { foreach (var (k, v) in all) if (FurnDefs.ByKey.TryGetValue(k, out var d)) { d.Size = v.size; d.Boxes.Add(d.Mount switch { Mount.Floor => new Aabb(new(-.5f, 0, -.08f), v.size with { Z = .16f }), Mount.Ceiling => new Aabb(new(-v.size.X / 2, -v.size.Y, -.05f), v.size with { Z = .1f }), _ => new Aabb(new(-v.size.X / 2, -v.size.Y / 2, 0), v.size) }); } }
    // ---- what is written or shown on them ----
    public static void Dress(MeshInstance3D m, FurnItem f, FurnDef d)
    {
        if (string.IsNullOrEmpty(f.Data) && (d.Act & FA.Photo) == 0) return;
        if ((d.Act & FA.Text) != 0)
        {
            bool slate = f.Type == "sign_slate", pale = slate || f.Type.EndsWith("_dark"); void L(float y, float z, bool back) { var l = new Label3D { Name = "ink", Text = f.Data, Font = Ui.Head, FontSize = 64, OutlineSize = 0, PixelSize = slate ? .0022f : .00165f, Width = slate ? 600 : 550, AutowrapMode = TextServer.AutowrapMode.WordSmart, LineSpacing = -14, DoubleSided = false, Shaded = false, AlphaCut = Label3D.AlphaCutMode.OpaquePrepass, TextureFilter = BaseMaterial3D.TextureFilterEnum.LinearWithMipmapsAnisotropic, Position = new(0, y, z), CastShadow = GeometryInstance3D.ShadowCastingSetting.Off }; l.SetMeta("ink", pale ? new Color(.90f, .87f, .78f) : new Color(.10f, .065f, .04f)); if (back) l.Rotation = new(0, Mathf.Pi, 0); m.AddChild(l); }
            if (d.Mount == Mount.Wall) L(0, slate ? .034f : .049f, false); else { float y = d.Mount == Mount.Floor ? .98f : -.5f, z = d.Mount == Mount.Floor ? .079f : .029f; L(y, z, false); L(y, -z, true); } return;
        }
        if ((d.Act & FA.Item) != 0 && Items.Get(f.Data) is { } it && Icons.Atlas != null) { var s = new Sprite3D { Texture = Icons.Atlas, RegionEnabled = true, RegionRect = Icons.Region(it), PixelSize = .62f / Icons.S, Position = new(0, 0, .022f), Rotation = new(0, 0, -f.State * Mathf.Pi / 4), Shaded = false, DoubleSided = false, AlphaCut = SpriteBase3D.AlphaCutMode.OpaquePrepass, TextureFilter = BaseMaterial3D.TextureFilterEnum.LinearWithMipmaps, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off }; s.SetMeta("ink", Colors.White); m.AddChild(s); return; }
        if ((d.Act & FA.Photo) != 0) _ = Photo(m, f, d);
    }
    public static string[] Photos() { var dir = OS.GetSystemDir(OS.SystemDir.Pictures) + "/Verdanthold"; try { return System.IO.Directory.Exists(dir) ? System.IO.Directory.GetFiles(dir, "*.png").OrderByDescending(x => x).ToArray() : Array.Empty<string>(); } catch { return Array.Empty<string>(); } }
    static Task<Image> Later(Func<Image> f) { var t = new TaskCompletionSource<Image>(TaskCreationOptions.RunContinuationsAsynchronously); Rig.Work(() => t.SetResult(f())); return t.Task; }
    static async Task Photo(MeshInstance3D m, FurnItem f, FurnDef d)
    {
        var im = await Later(() => { try { var all = Photos(); var p = all.FirstOrDefault(x => System.IO.Path.GetFileName(x) == f.Data) ?? all.FirstOrDefault(); if (p == null) return null; var i = Image.LoadFromFile(p); if (i == null || i.IsEmpty()) return null; float want = (d.Size.X - .1f) / (d.Size.Y - .1f); int w = i.GetWidth(), h = i.GetHeight(), cw = Math.Min(w, (int)(h * want)), ch = Math.Min(h, (int)(w / want)); i = i.GetRegion(new Rect2I((w - cw) / 2, (h - ch) / 2, cw, ch)); i.Resize(d.Size.X > 1.5f ? 1024 : 512, (int)((d.Size.X > 1.5f ? 1024 : 512) / want), Image.Interpolation.Bilinear); i.Convert(Image.Format.Rgb8); i.GenerateMipmaps(); return i; } catch (Exception e) { GD.PrintErr("photo: ", e.Message); return null; } });
        if (im == null || !GodotObject.IsInstanceValid(m) || !m.IsInsideTree()) return; var s = new Sprite3D { Texture = ImageTexture.CreateFromImage(im), PixelSize = (d.Size.X - .1f) / im.GetWidth(), Position = new(0, 0, .02f), Shaded = false, DoubleSided = false, Transparent = false, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off, TextureFilter = BaseMaterial3D.TextureFilterEnum.LinearWithMipmapsAnisotropic }; s.SetMeta("ink", Colors.White); m.AddChild(s);
    }
    /// <summary>Words and pictures have no lighting of their own, so they follow the light of their cell.</summary>
    public static void Shade(MeshInstance3D m, Vector4 l, float day) { foreach (var c in m.GetChildren()) if (c.HasMeta("ink")) { var k = c.GetMeta("ink").AsColor(); float s = l.X * l.X * day; var q = new Color(k.R * Math.Clamp(s + l.Y * .8f, .03f, 1), k.G * Math.Clamp(s + l.Z * .8f, .03f, 1), k.B * Math.Clamp(s + l.W * .8f, .035f, 1)); if (c is Label3D a) a.Modulate = q; else if (c is Sprite3D b) b.Modulate = q; } }
    /// <summary>Puts plain boxes and cloth together into one coloured mesh.</summary>
    sealed class Kit
    {
        readonly SurfaceTool st = new(); public Kit() => st.Begin(Mesh.PrimitiveType.Triangles);
        void Quad(Vector3 a, Vector3 b, Vector3 c, Vector3 d, Color k) { var n = (d - a).Cross(b - a).Normalized(); foreach (var v in new[] { a, b, c, a, c, d }) { st.SetColor(k); st.SetNormal(n); st.AddVertex(v); } }
        public Kit Box(float x0, float y0, float z0, float x1, float y1, float z1, Color c) { Vector3 P(int i) => new((i & 1) != 0 ? x1 : x0, (i & 2) != 0 ? y1 : y0, (i & 4) != 0 ? z1 : z0); c.A = .8f; Quad(P(4), P(6), P(7), P(5), c); Quad(P(1), P(3), P(2), P(0), c); Quad(P(0), P(2), P(6), P(4), c); Quad(P(5), P(7), P(3), P(1), c); Quad(P(6), P(2), P(3), P(7), c); Quad(P(0), P(4), P(5), P(1), c); return this; }
        public Kit Board(float x0, float y0, float z0, float x1, float y1, float z1, Color c, int planks) { float h = (y1 - y0) / planks; for (int i = 0; i < planks; i++) Box(x0, y0 + i * h + .004f, z0, x1, y0 + (i + 1) * h - .004f, z1, c * (.90f + (i * 7 % 3) * .08f)); return Box(x0 + .01f, y0 + .01f, z0 + .008f, x1 - .01f, y1 - .01f, z1 - .008f, c * .35f); }
        public Kit Rim(float x0, float y0, float x1, float y1, float w, float z0, float z1, Color c) => Box(x0, y0, z0, x0 + w, y1, z1, c).Box(x1 - w, y0, z0, x1, y1, z1, c).Box(x0 + w, y0, z0, x1 - w, y0 + w, z1, c).Box(x0 + w, y1 - w, z0, x1 - w, y1, z1, c);
        public Kit Chain(float x, float y0, float y1) { int n = (int)((y1 - y0) / .05f); for (int i = 0; i < n; i++) { float y = y0 + i * .05f; if ((i & 1) == 0) Box(x - .014f, y, -.004f, x + .014f, y + .05f, .004f, Iron); else Box(x - .004f, y, -.014f, x + .004f, y + .05f, .014f, Iron); } return this; }
        public Kit Cloth(Color c)
        {
            Box(-.48f, .90f, .03f, .48f, .94f, .07f, Dark).Box(-.52f, .885f, .015f, -.47f, .955f, .085f, Gold).Box(.47f, .885f, .015f, .52f, .955f, .085f, Gold); Vector3 P(int i, int j) { float x = -.43f + i * .86f / 16, t = j / 24f, y = .92f - t * 1.75f; if (t > .85f) y += (1 - MathF.Abs(x) / .43f) * 0 - (t - .85f) / .15f * .11f * (1 - MathF.Abs(MathF.Abs(x) / .43f * 2 - 1)); return new(x, y, .05f + MathF.Sin(x * 11 + t * 2) * .022f * t + .01f); }
            for (int j = 0; j < 24; j++) for (int i = 0; i < 16; i++) { bool hem = i is 1 or 14 && j < 22 || j is 2 or 21 && i is > 0 and < 15; var k = hem ? Linen.Lerp(Gold, .5f) : c * (.92f + .08f * MathF.Sin(i * 1.4f)); k.A = .8f; Quad(P(i, j + 1), P(i, j), P(i + 1, j), P(i + 1, j + 1), k); Quad(P(i + 1, j + 1), P(i + 1, j), P(i, j), P(i, j + 1), new(k.R * .8f, k.G * .8f, k.B * .8f, .8f)); } return this;
        }
        public Kit Curtain(Color c)
        {   // gathered cloth on a brass pole, with smooth folds that relax towards the hem
            Box(-.52f, 1.33f, .065f, .52f, 1.36f, .095f, Gold); const int X = 40, Y = 5; float Z(float x, float t) => .08f + MathF.Sin(x * 44 + MathF.Sin(x * 9) * 1.4f + t * .5f) * (.030f + .018f * t) + MathF.Sin(x * 13 + 1) * .008f; Vector3 P(int i, int j) { float x = -.46f + i * .92f / X, t = (float)j / Y; return new(x * (1 + .05f * t), 1.36f - t * 2.74f, Z(x, t)); } Vector3 N(int i, int j) { float x = -.46f + i * .92f / X, t = (float)j / Y; return new Vector3(-(Z(x + .004f, t) - Z(x - .004f, t)) / .008f, 0, 1).Normalized(); }
            void V(int i, int j, float s) { float x = -.46f + i * .92f / X, z = Z(x, (float)j / Y); var k = c * (.62f + .42f * Mathf.Clamp((z - .035f) / .09f, 0, 1)) * (s < 0 ? .8f : 1); k.A = .8f; st.SetColor(k); st.SetNormal(N(i, j) * s); st.AddVertex(P(i, j)); }
            for (int j = 0; j < Y; j++) for (int i = 0; i < X; i++) { V(i, j + 1, 1); V(i, j, 1); V(i + 1, j, 1); V(i, j + 1, 1); V(i + 1, j, 1); V(i + 1, j + 1, 1); V(i + 1, j, -1); V(i, j, -1); V(i, j + 1, -1); V(i + 1, j + 1, -1); V(i + 1, j, -1); V(i, j + 1, -1); } return this;
        }
        public ArrayMesh Done() { var m = st.Commit(); if (mat == null) { mat = new ShaderMaterial { Shader = Mats.Sh("creature") }; mat.SetShaderParameter("fur", .32f); } m.SurfaceSetMaterial(0, mat); return m; }
    }
}
