using Godot; using Godot.Collections;
namespace Verdanthold;

/// <summary>Shows section meshes straight through the rendering server, one instance per kind of surface, and hides caves the camera cannot see into.</summary>
public sealed class ChunkView : IDisposable
{
    sealed class Sec { public readonly Rid[] Mesh = new Rid[7], Inst = new Rid[7]; public bool Cards = true; public ulong Conn = ulong.MaxValue; public bool Sky = true, Vis = true, WasSky = true, Any; public int Tris; public readonly int[] By = new int[7]; }
    readonly World w; readonly Rid scenario; readonly System.Collections.Generic.Dictionary<Column, Sec[]> secs = new(); public bool Dirty; int cool;
    static readonly RenderingServer.ArrayFormat FA = (RenderingServer.ArrayFormat)((long)(RenderingServer.ArrayFormat.FormatVertex | RenderingServer.ArrayFormat.FormatCustom0 | RenderingServer.ArrayFormat.FormatCustom1 | RenderingServer.ArrayFormat.FormatIndex) | (long)RenderingServer.ArrayFormat.FlagFormatCurrentVersion), FB = (RenderingServer.ArrayFormat)((long)FA | (long)RenderingServer.ArrayFormat.FormatTexUV);
    static readonly RenderingServer.ArrayFormat FC = (RenderingServer.ArrayFormat)((long)(RenderingServer.ArrayFormat.FormatVertex | RenderingServer.ArrayFormat.FormatIndex) | (long)RenderingServer.ArrayFormat.FlagFormatCurrentVersion);
    public float FuzzRange = 46; public bool LeafShadow = true; public long Tris;
    public ChunkView(Node3D host, World world) { w = world; scenario = host.GetWorld3D().Scenario; }
    public void Apply(MeshResult r)
    {
        if (!secs.TryGetValue(r.Col, out var a)) secs[r.Col] = a = new Sec[8]; var s = a[r.S] ??= new Sec { Cards = Near(r.Col) }; if (s.Conn != r.Conn || s.Sky != r.SkyLit) Dirty = true; s.Conn = r.Conn; s.Sky = r.SkyLit; Tris -= s.Tris; s.Tris = 0;
        Put(s, 0, r.Opaque, r, Mats.Solid); Put(s, 1, r.Leaves, r, Mats.Leaf); Put(s, 2, r.Glass, r, Mats.Glass); Put(s, 3, r.Water, r, Mats.Water); Put(s, 4, r.Fuzz, r, Mats.Fuzz); Put(s, 5, r.Shadow, r, Mats.Shadow); Put(s, 6, r.LeafShadow, r, Mats.Shadow); s.Any = r.Opaque != null || r.Leaves != null || r.Glass != null || r.Water != null; Tris += s.Tris;
    }
    void Put(Sec s, int k, SurfData d, MeshResult r, Material m)
    {
        if (d == null) { if (s.Inst[k].IsValid) { RenderingServer.FreeRid(s.Inst[k]); RenderingServer.FreeRid(s.Mesh[k]); s.Inst[k] = default; s.Mesh[k] = default; } return; }
        s.Tris += d.Indices / 3; s.By[k] = d.Indices / 3; var mesh = RenderingServer.MeshCreate(); var pad = k is 1 or 4 ? .3f : 0; using var dict = new Dictionary { ["primitive"] = (int)RenderingServer.PrimitiveType.Triangles, ["format"] = (long)(k >= 5 ? FC : k is 1 or 4 ? FB : FA), ["vertex_data"] = d.V, ["vertex_count"] = d.Verts, ["index_data"] = d.I, ["index_count"] = d.Indices, ["aabb"] = new Aabb(d.Min - Vector3.One * pad, d.Max - d.Min + Vector3.One * pad * 2), ["material"] = m.GetRid() };
        if (k < 5) dict["attribute_data"] = d.A; RenderingServer.MeshAddSurface(mesh, dict); if (s.Inst[k].IsValid) { RenderingServer.InstanceSetBase(s.Inst[k], mesh); RenderingServer.FreeRid(s.Mesh[k]); s.Mesh[k] = mesh; return; }
        var i = RenderingServer.InstanceCreate2(mesh, scenario); s.Mesh[k] = mesh; s.Inst[k] = i; RenderingServer.InstanceSetTransform(i, new Transform3D(Basis.Identity, new Vector3(r.Col.X * 32, r.S * 32, r.Col.Z * 32))); if (!Shows(s, k)) RenderingServer.InstanceSetVisible(i, false);
        if (k >= 5) RenderingServer.InstanceGeometrySetCastShadowsSetting(i, RenderingServer.ShadowCastingSetting.ShadowsOnly); else if (k != 1 || !s.Cards) RenderingServer.InstanceGeometrySetCastShadowsSetting(i, RenderingServer.ShadowCastingSetting.Off); if (k == 4) RenderingServer.InstanceGeometrySetVisibilityRange(i, 0, FuzzRange + 24, 0, 0, RenderingServer.VisibilityRangeFadeMode.Disabled);
    }
    public void Remove(Column c) { if (!secs.Remove(c, out var a)) return; foreach (var s in a) if (s != null) { Tris -= s.Tris; for (int k = 0; k < 7; k++) if (s.Inst[k].IsValid) { RenderingServer.FreeRid(s.Inst[k]); RenderingServer.FreeRid(s.Mesh[k]); } } }
    readonly System.Collections.Generic.Queue<(int x, int y, int z, int from, int dirs)> q = new(); readonly System.Collections.Generic.HashSet<(int, int, int)> seen = new(); public int Hidden;
    /// <summary>Close trees cast the shadow of every leaf card, others that of a few plain faces.</summary>
    bool Near(Column c) => LeafShadow && Math.Max(Math.Abs(c.X - last.Item1), Math.Abs(c.Z - last.Item3)) <= 1;
    static bool Shows(Sec s, int k) => k switch { 0 or 2 or 3 or 4 => s.Vis, 1 => s.Vis || s.Sky && s.Cards, 5 => s.Vis || s.Sky, _ => (s.Vis || s.Sky) && !s.Cards };
    /// <summary>Walks outward from the camera's section through open faces. The shadows of sections under the sky are always kept.</summary>
    public void Cull(Vector3 cam)
    {
        if (cool > 0) { cool--; return; } int cx = Mathf.FloorToInt(cam.X) >> 5, cy = Math.Clamp(Mathf.FloorToInt(cam.Y) >> 5, 0, 7), cz = Mathf.FloorToInt(cam.Z) >> 5; if (!Dirty && (cx, cy, cz) == last) return; last = (cx, cy, cz); Dirty = false; cool = 6;
        seen.Clear(); q.Clear(); q.Enqueue((cx, cy, cz, -1, 0)); seen.Add((cx, cy, cz)); int R = w.Radius + 1;
        while (q.Count > 0)
        {
            var (x, y, z, from, dirs) = q.Dequeue(); ulong conn = ulong.MaxValue; var c = w.Col(x, z); if (c != null && secs.TryGetValue(c, out var a) && a[y] != null) conn = a[y].Conn;
            for (int f = 0; f < 6; f++) { if ((dirs >> (f ^ 1) & 1) != 0) continue; if (from >= 0 && (conn >> (from * 6 + f) & 1) == 0) continue; var d = Blocks.Face[f]; int nx = x + d.X, ny = y + d.Y, nz = z + d.Z; if ((uint)ny > 7 || Math.Abs(nx - cx) > R || Math.Abs(nz - cz) > R || !seen.Add((nx, ny, nz))) continue; q.Enqueue((nx, ny, nz, f ^ 1, dirs | 1 << f)); }
        }
        Hidden = 0; foreach (var (c, a) in secs) for (int y = 0; y < 8; y++) { var s = a[y]; if (s == null) continue; bool v = seen.Contains((c.X, y, c.Z)), cards = Near(c); if (!v) Hidden++; if (v == s.Vis && cards == s.Cards && s.Sky == s.WasSky) continue; if (cards != s.Cards) { s.Cards = cards; if (s.Inst[1].IsValid) RenderingServer.InstanceGeometrySetCastShadowsSetting(s.Inst[1], cards ? RenderingServer.ShadowCastingSetting.On : RenderingServer.ShadowCastingSetting.Off); }
                s.Vis = v; s.WasSky = s.Sky; for (int k = 0; k < 7; k++) if (s.Inst[k].IsValid) RenderingServer.InstanceSetVisible(s.Inst[k], Shows(s, k)); }
    }
    public void ShowKind(int k, bool on) { foreach (var a in secs.Values) foreach (var s in a) if (s != null && s.Inst[k].IsValid && s.Vis) RenderingServer.InstanceSetVisible(s.Inst[k], on); }
    public long[] Count() { var t = new long[7]; foreach (var a in secs.Values) foreach (var s in a) if (s != null && s.Vis) for (int k = 0; k < 7; k++) t[k] += s.By[k]; return t; }
    public void Show(bool on) { foreach (var a in secs.Values) foreach (var s in a) if (s != null) foreach (var i in s.Inst) if (i.IsValid) RenderingServer.InstanceSetVisible(i, on); }
    (int, int, int) last;
    public void Dispose() { foreach (var c in secs.Keys.ToArray()) Remove(c); }
}
