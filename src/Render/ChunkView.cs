using Godot; using Godot.Collections;
namespace Verdanthold;

/// <summary>Shows section meshes straight through the rendering server, one instance per kind of surface, and hides caves the camera cannot see into.</summary>
public sealed class ChunkView : IDisposable
{
    sealed class Sec { public readonly Rid[] Mesh = new Rid[5], Inst = new Rid[5]; public ulong Conn = ulong.MaxValue; public bool Sky = true, Vis = true, Any; public int Tris; }
    readonly World w; readonly Rid scenario; readonly System.Collections.Generic.Dictionary<Column, Sec[]> secs = new(); public bool Dirty; int cool;
    static readonly RenderingServer.ArrayFormat FA = (RenderingServer.ArrayFormat)((long)(RenderingServer.ArrayFormat.FormatVertex | RenderingServer.ArrayFormat.FormatCustom0 | RenderingServer.ArrayFormat.FormatCustom1 | RenderingServer.ArrayFormat.FormatIndex) | (long)RenderingServer.ArrayFormat.FlagFormatCurrentVersion), FB = (RenderingServer.ArrayFormat)((long)FA | (long)RenderingServer.ArrayFormat.FormatTexUV);
    public float FuzzRange = 46; public bool LeafShadow = true; public long Tris;
    public ChunkView(Node3D host, World world) { w = world; scenario = host.GetWorld3D().Scenario; }
    public void Apply(MeshResult r)
    {
        if (!secs.TryGetValue(r.Col, out var a)) secs[r.Col] = a = new Sec[8]; var s = a[r.S] ??= new Sec(); if (s.Conn != r.Conn || s.Sky != r.SkyLit) Dirty = true; s.Conn = r.Conn; s.Sky = r.SkyLit; Tris -= s.Tris; s.Tris = 0;
        Put(s, 0, r.Opaque, r, Mats.Solid); Put(s, 1, r.Leaves, r, Mats.Leaf); Put(s, 2, r.Glass, r, Mats.Glass); Put(s, 3, r.Water, r, Mats.Water); Put(s, 4, r.Fuzz, r, Mats.Fuzz); s.Any = r.Opaque != null || r.Leaves != null || r.Glass != null || r.Water != null; Tris += s.Tris;
    }
    void Put(Sec s, int k, SurfData d, MeshResult r, Material m)
    {
        if (d == null) { if (s.Inst[k].IsValid) { RenderingServer.FreeRid(s.Inst[k]); RenderingServer.FreeRid(s.Mesh[k]); s.Inst[k] = default; s.Mesh[k] = default; } return; }
        s.Tris += d.Indices / 3; var mesh = RenderingServer.MeshCreate(); var pad = k is 1 or 4 ? .3f : 0; using var dict = new Dictionary { ["primitive"] = (int)RenderingServer.PrimitiveType.Triangles, ["format"] = (long)(k is 1 or 4 ? FB : FA), ["vertex_data"] = d.V, ["vertex_count"] = d.Verts, ["attribute_data"] = d.A, ["index_data"] = d.I, ["index_count"] = d.Indices, ["aabb"] = new Aabb(d.Min - Vector3.One * pad, d.Max - d.Min + Vector3.One * pad * 2), ["material"] = m.GetRid() };
        RenderingServer.MeshAddSurface(mesh, dict); if (s.Inst[k].IsValid) { RenderingServer.InstanceSetBase(s.Inst[k], mesh); RenderingServer.FreeRid(s.Mesh[k]); s.Mesh[k] = mesh; return; }
        var i = RenderingServer.InstanceCreate2(mesh, scenario); s.Mesh[k] = mesh; s.Inst[k] = i; RenderingServer.InstanceSetTransform(i, new Transform3D(Basis.Identity, new Vector3(r.Col.X * 32, r.S * 32, r.Col.Z * 32))); if (!s.Vis) RenderingServer.InstanceSetVisible(i, false);
        if (k >= 2 || k == 1 && !LeafShadow) RenderingServer.InstanceGeometrySetCastShadowsSetting(i, RenderingServer.ShadowCastingSetting.Off); if (k == 4) RenderingServer.InstanceGeometrySetVisibilityRange(i, 0, FuzzRange + 24, 0, 0, RenderingServer.VisibilityRangeFadeMode.Disabled);
    }
    public void Remove(Column c) { if (!secs.Remove(c, out var a)) return; foreach (var s in a) if (s != null) { Tris -= s.Tris; for (int k = 0; k < 5; k++) if (s.Inst[k].IsValid) { RenderingServer.FreeRid(s.Inst[k]); RenderingServer.FreeRid(s.Mesh[k]); } } }
    readonly System.Collections.Generic.Queue<(int x, int y, int z, int from, int dirs)> q = new(); readonly System.Collections.Generic.HashSet<(int, int, int)> seen = new(); public int Hidden;
    /// <summary>Walks outward from the camera's section through open faces. Sections that see the sky are always kept, because they also cast shadows.</summary>
    public void Cull(Vector3 cam)
    {
        if (cool > 0) { cool--; return; } int cx = Mathf.FloorToInt(cam.X) >> 5, cy = Math.Clamp(Mathf.FloorToInt(cam.Y) >> 5, 0, 7), cz = Mathf.FloorToInt(cam.Z) >> 5; if (!Dirty && (cx, cy, cz) == last) return; last = (cx, cy, cz); Dirty = false; cool = 6;
        seen.Clear(); q.Clear(); q.Enqueue((cx, cy, cz, -1, 0)); seen.Add((cx, cy, cz)); int R = w.Radius + 1;
        while (q.Count > 0)
        {
            var (x, y, z, from, dirs) = q.Dequeue(); ulong conn = ulong.MaxValue; var c = w.Col(x, z); if (c != null && secs.TryGetValue(c, out var a) && a[y] != null) conn = a[y].Conn;
            for (int f = 0; f < 6; f++) { if ((dirs >> (f ^ 1) & 1) != 0) continue; if (from >= 0 && (conn >> (from * 6 + f) & 1) == 0) continue; var d = Blocks.Face[f]; int nx = x + d.X, ny = y + d.Y, nz = z + d.Z; if ((uint)ny > 7 || Math.Abs(nx - cx) > R || Math.Abs(nz - cz) > R || !seen.Add((nx, ny, nz))) continue; q.Enqueue((nx, ny, nz, f ^ 1, dirs | 1 << f)); }
        }
        Hidden = 0; foreach (var (c, a) in secs) for (int y = 0; y < 8; y++) { var s = a[y]; if (s == null) continue; bool v = s.Sky || seen.Contains((c.X, y, c.Z)); if (!v) Hidden++; if (v == s.Vis) continue; s.Vis = v; foreach (var i in s.Inst) if (i.IsValid) RenderingServer.InstanceSetVisible(i, v); }
    }
    (int, int, int) last;
    public void Dispose() { foreach (var c in secs.Keys.ToArray()) Remove(c); }
}
