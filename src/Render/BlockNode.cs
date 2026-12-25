using Godot; using GD2 = Godot.Collections.Dictionary;
namespace Verdanthold;

/// <summary>A single loose block drawn anywhere: falling sand, TNT, the block in hand and inventory pictures.</summary>
public sealed partial class BlockNode : Node3D
{
    readonly List<Rid> mesh = new(), inst = new(); readonly List<ShaderMaterial> keep = new(); public ushort Block { get; private set; } ushort light = 1; public bool Shadow = true;
    static readonly long FA = (long)(RenderingServer.ArrayFormat.FormatVertex | RenderingServer.ArrayFormat.FormatCustom0 | RenderingServer.ArrayFormat.FormatCustom1 | RenderingServer.ArrayFormat.FormatIndex) | (long)RenderingServer.ArrayFormat.FlagFormatCurrentVersion, FB = FA | (long)RenderingServer.ArrayFormat.FormatTexUV;
    public static Rid MakeMesh(SurfData d, Material m, bool uv) { var id = RenderingServer.MeshCreate(); using var dict = new GD2 { ["primitive"] = (int)RenderingServer.PrimitiveType.Triangles, ["format"] = uv ? FB : FA, ["vertex_data"] = d.V, ["vertex_count"] = d.Verts, ["attribute_data"] = d.A, ["index_data"] = d.I, ["index_count"] = d.Indices, ["aabb"] = new Aabb(d.Min - Vector3.One * .3f, d.Max - d.Min + Vector3.One * .6f), ["material"] = m.GetRid() }; RenderingServer.MeshAddSurface(id, dict); return id; }
    public override void _EnterTree() { SetNotifyTransform(true); if (Block != 0 && inst.Count == 0) { var b = Block; Block = 0; var l = light; light = 1; Set(b, l); } }
    public void Set(ushort b, ushort l, byte tint = 40)
    {
        if (b == Block && l == light) return; Clear(); Block = b; light = l; if (b == 0 || !IsInsideTree()) return; var r = Mesher.Inst.Single(b, l, tint); var sc = GetWorld3D().Scenario;
        void Put(SurfData d, Material m, bool uv) { if (d == null) return; var id = MakeMesh(d, m, uv); mesh.Add(id); var i = RenderingServer.InstanceCreate2(id, sc); inst.Add(i); RenderingServer.InstanceSetTransform(i, GlobalTransform); if (!Shadow) RenderingServer.InstanceGeometrySetCastShadowsSetting(i, RenderingServer.ShadowCastingSetting.Off); RenderingServer.InstanceSetVisible(i, IsVisibleInTree()); }
        Put(r.Opaque, Mats.Solid, false); Put(r.Leaves, Mats.Leaf, true); Put(r.Glass, Mats.Glass, false); Put(r.Water, Mats.Water, false);
    }
    public override void _Notification(int what) { if (what == NotificationTransformChanged) foreach (var i in inst) RenderingServer.InstanceSetTransform(i, GlobalTransform); else if (what == NotificationVisibilityChanged && IsInsideTree()) { bool v = IsVisibleInTree(); foreach (var i in inst) RenderingServer.InstanceSetVisible(i, v); } }
    void Clear() { foreach (var i in inst) RenderingServer.FreeRid(i); foreach (var i in mesh) RenderingServer.FreeRid(i); inst.Clear(); mesh.Clear(); }
    public override void _ExitTree() { Clear(); }
}
