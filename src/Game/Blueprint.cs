using System.IO.Compression; using Godot;
namespace Verdanthold;

/// <summary>The larger builder tools: round shapes, lines, stacking and moving, mirrored copies, a preview that follows the crosshair, and copies saved to disk by name.</summary>
public sealed partial class Edit
{
    public int Count = 5; public bool Preview { get; private set; } MeshInstance3D ghost; bool ghostStale = true;
    static readonly HashSet<string> shapes = new() { "line", "ball", "shell", "cylinder", "tube", "pyramid" };
    bool Shape3(string op, Vector3I lo, Vector3I hi)
    {
        if (!shapes.Contains(op)) return false; if (g.Held is not { Kind: Kind.Block } it) { g.Hud.Toast("Hold the block to build with"); return true; } if (it.Block.Shape == Shape.Door) { g.Hud.Toast("Doors cannot be used to fill"); return true; }
        ushort put = Blocks.Default(it.Block.Id); int n = 0; Begin();
        if (op == "line") { var a = (Vector3)A.Value; var d = (Vector3)(B.Value - A.Value); int s = (int)Math.Max(MathF.Abs(d.X), Math.Max(MathF.Abs(d.Y), MathF.Abs(d.Z))); for (int i = 0; i <= s; i++) if (Set((Vector3I)(a + d * (s == 0 ? 0 : i / (float)s)).Round(), put, false)) n++; }
        else
        {
            var c = ((Vector3)lo + (Vector3)hi) / 2; var r = ((Vector3)(hi - lo) + Vector3.One) / 2; int h = hi.Y - lo.Y + 1;
            bool In(int x, int y, int z) { var q = (new Vector3(x, y, z) - c) / r; if (x < lo.X || y < lo.Y || z < lo.Z || x > hi.X || y > hi.Y || z > hi.Z) return false; return op switch { "ball" or "shell" => q.LengthSquared() <= 1.002f, "pyramid" => Math.Max(MathF.Abs(x - c.X) / r.X, MathF.Abs(z - c.Z) / r.Z) <= 1.0001f - (y - lo.Y) / (float)h, _ => q.X * q.X + q.Z * q.Z <= 1.002f }; }
            bool hollow = op is "shell" or "tube"; for (int y = lo.Y; y <= hi.Y; y++) for (int z = lo.Z; z <= hi.Z; z++) for (int x = lo.X; x <= hi.X; x++) { if (!In(x, y, z)) continue; if (hollow && In(x - 1, y, z) && In(x + 1, y, z) && In(x, y, z - 1) && In(x, y, z + 1) && (op == "tube" || In(x, y - 1, z) && In(x, y + 1, z))) continue; if (Set(new(x, y, z), put, false)) n++; }
        }
        Finish(lo, hi, n); return true;
    }
    void Finish(Vector3I lo, Vector3I hi, int n) { End(); WakeAround(lo, hi); g.Hud.Toast($"{n:N0} blocks changed"); g.Audio.Play("place", g.P.Eye, .6f); g.P.FreeStuck(); }
    void WakeAround(Vector3I lo, Vector3I hi) { for (int y = lo.Y - 1; y <= hi.Y + 1; y++) for (int z = lo.Z - 1; z <= hi.Z + 1; z++) for (int x = lo.X - 1; x <= hi.X + 1; x++) if (x < lo.X || y < lo.Y || z < lo.Z || x > hi.X || y > hi.Y || z > hi.Z) g.W.Wake(new(x, y, z)); }
    /// <summary>The axis the player faces, for stacking and moving.</summary>
    Vector3I Toward() { var l = g.P.Look; int i = MathF.Abs(l.Y) > .75f ? 1 : MathF.Abs(l.X) > MathF.Abs(l.Z) ? 0 : 2; var v = Vector3I.Zero; v[i] = Math.Sign(l[i]); return v; }
    bool Shift(string op, Vector3I lo, Vector3I hi)
    {
        if (op is not ("stack" or "move")) return false; var d = Toward(); var size = hi - lo + Vector3I.One; if (op == "stack" && Volume * Count > Max) { g.Hud.Toast($"That is {Volume * Count:N0} blocks. The limit is {Max:N0}."); return true; }
        var a = new List<(Vector3I p, ushort b)>(); for (int y = lo.Y; y <= hi.Y; y++) for (int z = lo.Z; z <= hi.Z; z++) for (int x = lo.X; x <= hi.X; x++) a.Add((new(x, y, z), g.W.Get(new Vector3I(x, y, z)))); var bb = new Aabb(lo, size); var fu = g.Furn.Live.Where(f => bb.Grow(.01f).HasPoint(f.Pos)).ToArray(); int n = 0; Begin();
        if (op == "move") { foreach (var f in fu) { g.Furn.Remove(f); Removed(f); } foreach (var (p, b) in a) if (b != 0) Set(p, 0, false); foreach (var (p, b) in a) if (b != 0 && b >> 4 != Blocks.LightAir && Set(p + d * Count, b, false)) n++; foreach (var f in fu) if (g.Furn.Place(f.Type, f.Pos + (Vector3)(d * Count), f.Rot, f.State, f.Data) is { } q) Added(q); A += d * Count; B += d * Count; }
        else for (int k = 1; k <= Count; k++) { var o = d * size * k; foreach (var (p, b) in a) if (b >> 4 != Blocks.LightAir && Set(p + o, b, false)) n++; foreach (var f in fu) if (g.Furn.Place(f.Type, f.Pos + (Vector3)o, f.Rot, f.State, f.Data) is { } q) Added(q); }
        var far = op == "move" ? d * Count : d * size * Count; Finish(lo.Min(lo + far), hi.Max(hi + far), n); return true;
    }
    static ushort Flip(ushort b) { var s = Blocks.Sh(b); int st = b & 15; int F(int v) => (v & 1) == 1 ? v ^ 2 : v; switch (s) { case Shape.Stairs: case Shape.Door: case Shape.Gate: case Shape.Trapdoor: case Shape.Ladder: case Shape.Vine: case Shape.Repeater: return (ushort)(b & ~3 | F(st & 3)); case Shape.Panel: return st < 4 ? (ushort)(b & ~3 | F(st)) : b; case Shape.Slab: return st < 2 ? b : (ushort)(b & ~15 | 2 + F(st - 2)); case Shape.Torch: case Shape.Lever: case Shape.Button: { int m = st & 7; return m is > 0 and < 5 ? (ushort)(b & ~7 | F(m - 1) + 1) : b; } case Shape.Piston: case Shape.PistonHead: case Shape.Machine: return (st & 7) < 2 ? (ushort)(b ^ 1) : b; } return b; }
    void MirrorClip() { if (clip is not { } c) { g.Hud.Toast("Copy something first"); return; } var o = new ushort[c.b.Length]; for (int y = 0; y < c.y; y++) for (int z = 0; z < c.z; z++) for (int x = 0; x < c.x; x++) o[(y * c.z + z) * c.x + c.x - 1 - x] = Flip(c.b[(y * c.z + z) * c.x + x]); for (int i = 0; i < clipF.Count; i++) { var f = clipF[i]; f.p.X = c.x - f.p.X; f.r = (16 - f.r) % 16; clipF[i] = f; } clip = (c.x, c.y, c.z, o); ghostStale = true; g.Hud.Toast("Copy mirrored"); }
    // ---- preview ----
    public void StartPreview() { if (clip == null) { g.Hud.Toast("Copy something first, or open a blueprint"); return; } Preview = true; Mode = true; g.Hud.Toast($"Left click builds it, right click turns it, {Keys.Name("rotate")} mirrors it, Esc stops"); }
    /// <summary>The first copied block, for the checks.</summary>
    public ushort First => clip?.Item4[0] ?? 0;
    public void StopPreview() { Preview = false; if (ghost != null) ghost.Visible = false; }
    public void PreviewPress(bool left) { if (left) Paste(); else Rotate(); }
    public void PreviewMirror() => MirrorClip();
    /// <summary>Where the copy will stand: centred on the crosshair, resting on what is looked at.</summary>
    public Vector3I? PasteAt { get { if (clip is not { } c || !g.Look.Any) return null; var at = g.Look.Cell + g.Look.Normal; if (Blocks.Has(g.Look.Block, BF.Replace) && g.Look.Furn == null) at = g.Look.Cell; return at - new Vector3I(c.x / 2, 0, c.z / 2); } }
    public void DrawPreview(Node3D host)
    {
        if (!Preview || clip is not { } c) { if (ghost != null) ghost.Visible = false; return; }
        if (ghost == null) { ghost = new MeshInstance3D { CastShadow = GeometryInstance3D.ShadowCastingSetting.Off, MaterialOverride = new StandardMaterial3D { ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded, VertexColorUseAsAlbedo = true, Transparency = BaseMaterial3D.TransparencyEnum.Alpha, AlbedoColor = new(1, 1, 1, .62f) } }; host.AddChild(ghost); }
        if (ghostStale) { ghost.Mesh = Build(c); ghostStale = false; } ghost.Visible = PasteAt != null; if (PasteAt is { } p) ghost.Position = p;
    }
    static ArrayMesh Build((int x, int y, int z, ushort[] b) c)
    {
        var v = new List<Vector3>(); var col = new List<Color>(); var ix = new List<int>(); var box = new Box[40]; var nb = new ushort[6]; ushort G(int x, int y, int z) => x < 0 || y < 0 || z < 0 || x >= c.x || y >= c.y || z >= c.z ? (ushort)0 : c.b[(y * c.z + z) * c.x + x]; float[] sh = { .82f, .82f, 1, .55f, .9f, .9f };
        for (int y = 0; y < c.y; y++) for (int z = 0; z < c.z; z++) for (int x = 0; x < c.x; x++)
                {
                    ushort b = G(x, y, z); if (b == 0 || Blocks.Sh(b) is Shape.Air or Shape.Light) continue; for (int f = 0; f < 6; f++) { var d = Blocks.Face[f]; nb[f] = G(x + d.X, y + d.Y, z + d.Z); } int n; if (Blocks.Sh(b) is Shape.Cube or Shape.Log or Shape.Leaves or Shape.Water or Shape.Lava) { box[0] = new Box(0, 0, 0, 16, 16, 16); n = 1; } else n = Blocks.Boxes(b, nb, box, false); var k = Mats.AvgOf(Blocks.All[b >> 4]).LinearToSrgb(); bool full = n == 1 && Blocks.Opaque(b);
                    for (int i = 0; i < n; i++) for (int f = 0; f < 6; f++)
                        {
                            if (full && Blocks.Opaque(nb[f])) continue; var q = box[i]; var lo = new Vector3(x + q.X0, y + q.Y0, z + q.Z0); var hi = new Vector3(x + q.X1, y + q.Y1, z + q.Z1); int ax = f >> 1, u = (ax + 1) % 3, w = (ax + 2) % 3; var p = lo; p[ax] = (f & 1) == 0 ? hi[ax] + .002f : lo[ax] - .002f; int o = v.Count; for (int e = 0; e < 4; e++) { var r = p; if (e is 1 or 2) r[u] = hi[u]; if (e > 1) r[w] = hi[w]; v.Add(r); col.Add(new(k.R * sh[f], k.G * sh[f], k.B * sh[f])); } foreach (int e in (f & 1) == 0 ? new[] { 0, 2, 1, 0, 3, 2 } : new[] { 0, 1, 2, 0, 2, 3 }) ix.Add(o + e);
                        }
                }
        var m = new ArrayMesh(); if (v.Count == 0) return m; var a = new Godot.Collections.Array(); a.Resize((int)Mesh.ArrayType.Max); a[(int)Mesh.ArrayType.Vertex] = v.ToArray(); a[(int)Mesh.ArrayType.Color] = col.ToArray(); a[(int)Mesh.ArrayType.Index] = ix.ToArray(); m.AddSurfaceFromArrays(Mesh.PrimitiveType.Triangles, a); return m;
    }
    public Aabb? PreviewBox => Preview && clip is { } c && PasteAt is { } p ? new Aabb(p, new(c.x, c.y, c.z)) : null;
    // ---- blueprints on disk ----
    public static string Folder => ProjectSettings.GlobalizePath("user://blueprints"); static string Clean(string s) => new string(s.Trim().Select(ch => char.IsLetterOrDigit(ch) || ch is ' ' or '-' or '_' ? ch : '_').Take(48).ToArray()).Trim();
    public static List<string> Saved() { System.IO.Directory.CreateDirectory(Folder); return System.IO.Directory.GetFiles(Folder, "*.vbp").Select(System.IO.Path.GetFileNameWithoutExtension).OrderBy(s => s, StringComparer.OrdinalIgnoreCase).ToList(); }
    public bool SaveAs(string name)
    {
        name = Clean(name); if (name == "") { g.Hud.Toast("Give the blueprint a name"); return false; } if (clip is not { } c) { g.Hud.Toast("Copy something first"); return false; } System.IO.Directory.CreateDirectory(Folder); var p = $"{Folder}/{name}.vbp"; using (var w = new BinaryWriter(new BrotliStream(System.IO.File.Create(p + ".tmp"), CompressionLevel.Fastest)))
        { w.Write("VBP1"); w.Write(c.x); w.Write(c.y); w.Write(c.z); var ids = c.b.Select(b => b >> 4).Distinct().ToList(); w.Write(ids.Count); foreach (int i in ids) w.Write(Blocks.All[i].Key); foreach (var b in c.b) { w.Write((ushort)ids.IndexOf(b >> 4)); w.Write((byte)(b & 15)); } w.Write(clipF.Count); foreach (var f in clipF) { w.Write(f.t); w.Write(f.p.X); w.Write(f.p.Y); w.Write(f.p.Z); w.Write(f.r); w.Write(f.s); w.Write(f.d ?? ""); } }
        System.IO.File.Move(p + ".tmp", p, true); g.Hud.Toast($"Saved the blueprint \"{name}\""); return true;
    }
    public bool Open(string name)
    {
        try
        {
            using var r = new BinaryReader(new BrotliStream(System.IO.File.OpenRead($"{Folder}/{Clean(name)}.vbp"), CompressionMode.Decompress)); if (r.ReadString() != "VBP1") throw new InvalidDataException("not a blueprint"); int x = r.ReadInt32(), y = r.ReadInt32(), z = r.ReadInt32(); if (x < 1 || y < 1 || z < 1 || (long)x * y * z > Max) throw new InvalidDataException("wrong size"); var ids = new int[Math.Clamp(r.ReadInt32(), 0, Blocks.MaxTypes)]; for (int i = 0; i < ids.Length; i++) ids[i] = Blocks.ByKey.TryGetValue(r.ReadString(), out var d) ? d.Id : 0;
            var b = new ushort[x * y * z]; for (int i = 0; i < b.Length; i++) { int id = ids[r.ReadUInt16()]; int st = r.ReadByte() & 15; b[i] = (ushort)(id == 0 ? 0 : id << 4 | st); } int n = Math.Clamp(r.ReadInt32(), 0, 5000); clipF.Clear(); for (int i = 0; i < n; i++) { var f = (t: r.ReadString(), p: new Vector3(r.ReadSingle(), r.ReadSingle(), r.ReadSingle()), r: r.ReadInt32() & 15, s: r.ReadInt32(), d: r.ReadString()); if (FurnDefs.ByKey.ContainsKey(f.t)) clipF.Add(f); } clip = (x, y, z, b); ghostStale = true; return true;
        }
        catch (Exception e) { g.Hud.Toast("That blueprint could not be opened: " + e.Message); return false; }
    }
    public static void Delete(string name) { var p = $"{Folder}/{Clean(name)}.vbp"; if (System.IO.File.Exists(p)) SaveGame.Trash(p); }
}
