using Godot;
namespace Verdanthold;

public struct Aim { public bool Any; public Vector3I Cell, Normal; public Vector3 Pos; public ushort Block; public FurnItem Furn; public Mob Mob; public Vehicle Veh; public float T; public Aabb Box; }
/// <summary>What the player's hands do: aiming, breaking, placing, using.</summary>
public sealed partial class Game
{
    public Aim Look; public string[] Hot = new string[9]; public int Slot; public Item Held => Items.Get(Hot[Slot]); public int Rot; public float Reach = 6.5f; double breakT, placeT; public ushort LookBlock => Look.Any && Look.Furn == null ? Look.Block : (ushort)0; public Vector3I? LookPlace => Look.Any ? Look.Cell + Look.Normal : null; static readonly Box[] rb = new Box[40]; static readonly ushort[] rn = new ushort[6]; MeshInstance3D outline, ghost, selBox; ImmediateMesh om; string ghostKey; public bool GhostOk; Vector3 ghostPos; int ghostRot;
    public static Vector3I Fl(Vector3 v) => new(Mathf.FloorToInt(v.X), Mathf.FloorToInt(v.Y), Mathf.FloorToInt(v.Z));
    /// <summary>Walks the grid along a ray and tests the real shape of each block on the way.</summary>
    public Aim Cast(Vector3 o, Vector3 d, float max, bool fluid = false, bool things = true)
    {
        var a = new Aim { T = max }; var c = Fl(o); var st = new Vector3I(Math.Sign(d.X), Math.Sign(d.Y), Math.Sign(d.Z)); Vector3 tm = default, td = default; for (int i = 0; i < 3; i++) { td[i] = d[i] == 0 ? 1e9f : MathF.Abs(1 / d[i]); tm[i] = d[i] == 0 ? 1e9f : ((d[i] > 0 ? c[i] + 1 - o[i] : o[i] - c[i]) * td[i]); } float t = 0;
        while (t <= max)
        {
            ushort b = W.Get(c); var s = Blocks.Sh(b); if (b != 0 && (s is not (Shape.Air or Shape.Light or Shape.Water or Shape.Lava) || fluid && s is Shape.Water or Shape.Lava && (b & 15) == 0))
            {
                float best = max; Vector3 nn = Vector3.Up; bool hit = false; Aabb all = default; int n; if (s is Shape.Cube or Shape.Log or Shape.Leaves or Shape.Water or Shape.Lava) { rb[0] = new Box(0, 0, 0, 16, 16, 16); n = 1; } else { for (int f = 0; f < 6; f++) rn[f] = W.Get(c + Blocks.Face[f]); n = Blocks.Boxes(b, rn, rb, false); }
                for (int i = 0; i < n; i++) { var q = rb[i]; var bx = new Aabb((Vector3)c + new Vector3(q.X0, q.Y0, q.Z0), new(q.X1 - q.X0, Math.Min(q.Y1, 1) - q.Y0, q.Z1 - q.Z0)); all = i == 0 ? bx : all.Merge(bx); if (Furniture.RayBox(bx, o, d, best, out float tt, out var nq)) { best = tt; nn = nq; hit = true; } }
                if (hit) { a = new Aim { Any = true, Cell = c, Normal = (Vector3I)nn.Round(), Pos = o + d * best, Block = b, T = best, Box = all }; break; }
            }
            int ax = tm.X < tm.Y ? (tm.X < tm.Z ? 0 : 2) : (tm.Y < tm.Z ? 1 : 2); t = tm[ax]; c[ax] += st[ax]; tm[ax] += td[ax];
        }
        if (things) { var (f, ft, fn) = Furn.Ray(o, d, a.T); if (f != null && ft < a.T - .001f) { var cell = Fl(o + d * ft + fn * .01f) - (Vector3I)fn.Round(); a = new Aim { Any = true, Cell = cell, Normal = (Vector3I)fn.Round(), Pos = o + d * ft, Furn = f, T = ft, Box = Furniture.Bounds(FurnDefs.ByKey[f.Type], f.Pos, f.Rot) }; } var m = Ents.Pick(o, d, a.T, out float mt); if (m != null) a = new Aim { Any = true, Mob = m, T = mt, Pos = o + d * mt, Cell = Fl(m.Pos), Normal = Vector3I.Up }; var v = Ents.PickVehicle(o, d, a.T, out float vt); if (v != null && v != P.Riding) a = new Aim { Any = true, Veh = v, T = vt, Pos = o + d * vt, Cell = Fl(v.Position), Normal = Vector3I.Up }; } return a;
    }
    public ushort StateFor(BlockDef d, in Aim a, out Vector3I cell)
    {
        cell = a.Cell + a.Normal; if (a.Furn == null && Blocks.Has(a.Block, BF.Replace) && a.Any && !(a.Block >> 4 == d.Id && d.Shape == Shape.Snow)) cell = a.Cell; var n = a.Normal; var h = a.Pos - (Vector3)a.Cell; int f = ((int)MathF.Round(-P.Yaw / (Mathf.Pi / 2)) + 6) & 3; /* the way the player looks */ int nf = n.Z > 0 ? 0 : n.X < 0 ? 1 : n.Z < 0 ? 2 : n.X > 0 ? 3 : -1; int ax = n.Y != 0 ? 0 : n.X != 0 ? 1 : 2; float fy = h.Y - MathF.Floor(h.Y); bool up = n.Y < 0 || n.Y == 0 && fy > .5f; int st = 0; bool sneak = P.Sneak || Keys.Down("sneak");
        switch (d.Shape)
        {
            case Shape.Log: case Shape.Column: case Shape.Beam: st = ax; break;
            case Shape.Slab: if (sneak) st = 2 + f; else st = up ? 1 : 0; ushort was = W.Get(a.Cell); if (a.Furn == null && was >> 4 == d.Id) { int o = was & 15; if (o == 0 && n.Y > 0 || o == 1 && n.Y < 0) { cell = a.Cell; return Blocks.Default(d.Base.Id); } } was = W.Get(cell); if (was >> 4 == d.Id && (was & 15) != st && (was & 15) < 2) return Blocks.Default(d.Base.Id); break;
            case Shape.Panel: st = nf >= 0 ? (nf + 2) & 3 : n.Y > 0 ? (sneak ? f : 4) : 5; break; case Shape.Stairs: st = f | (up ? 4 : 0); break; case Shape.Door: case Shape.Gate: st = d.Shape == Shape.Door ? (f + 2) & 3 : f; break; case Shape.Trapdoor: st = (nf >= 0 ? (nf + 2) & 3 : f) | (up ? 8 : 0); break;
            case Shape.Ladder: case Shape.Vine: st = nf >= 0 ? (nf + 2) & 3 : f; break; case Shape.Torch: st = nf >= 0 ? ((nf + 2) & 3) + 1 : 0; break; case Shape.Lever: case Shape.Button: st = nf >= 0 ? ((nf + 2) & 3) + 1 : n.Y < 0 ? 5 : 0; break; case Shape.Repeater: st = f; break; case Shape.Rail: st = f & 1; break;
            case Shape.Piston: { var l = P.Look; st = MathF.Abs(l.Y) > .7f ? (l.Y > 0 ? 3 : 2) : new[] { 5, 0, 4, 1 }[f]; break; } case Shape.Snow: { ushort q = W.Get(a.Cell); if (q >> 4 == d.Id && (q & 7) < 7) { cell = a.Cell; return (ushort)(q + 1); } break; }
        }
        return (ushort)(d.Id << 4 | st);
    }
    bool Blocked(Vector3I c, ushort b) { if (!Blocks.Has(b, BF.Solid)) return false; for (int f = 0; f < 6; f++) rn[f] = W.Get(c + Blocks.Face[f]); int n = Blocks.Boxes(b, rn, rb, false); for (int i = 0; i < n; i++) { var q = rb[i]; if (P.Overlaps(new Aabb((Vector3)c + new Vector3(q.X0, q.Y0, q.Z0), new(q.X1 - q.X0, q.Y1 - q.Y0, q.Z1 - q.Z0)))) return true; } return false; }
    public bool PlaceBlock(BlockDef d, in Aim a)
    {
        ushort b = StateFor(d, a, out var c); if (c.Y is < 1 or > 254) { Hud.Toast("The world ends here"); return false; } ushort was = W.Get(c); if (was != 0 && !Blocks.Has(was, BF.Replace) && b >> 4 != was >> 4 && !(d.Shape == Shape.Slab && Blocks.Sh(was) == Shape.Slab)) return false; if (Blocked(c, b)) return false;
        if (d.Shape == Shape.Lily) { if (W.Get(c + Vector3I.Down) >> 4 != Blocks.Water) return false; } else if (d.Shape == Shape.Crop && W.Get(c + Vector3I.Down) >> 4 != Blocks.Farmland) { Hud.Toast("Wheat needs farmland. Use the garden hoe on grass."); return false; }
        Edit.Begin(); try { if (d.Shape == Shape.Door) { if (!Blocks.Has(W.Get(c + Vector3I.Up), BF.Replace) || !W.Supported(c, Blocks.Default(Blocks.Stone))) return false; if (!Blocks.Has(W.Get(c + Vector3I.Down), BF.Solid)) return false; Edit.Set(c, b, false); Edit.Set(c + Vector3I.Up, (ushort)(b | 8)); } else { if (d.Shape != Shape.Door && !W.Supported(c, b)) return false; if (!Edit.Set(c, b)) return false; } } finally { Edit.End(); }
        W.Save.Info.Placed++; Audio.PlayBlock(b, (Vector3)c, .8f); P.Swing = 1; return true;
    }
    public void BreakBlock(Vector3I c)
    {
        ushort b = W.Get(c); if (b == 0) return; if (c.Y == 0) { Hud.Toast("Bedrock stays, so nothing falls out of the world"); return; } Edit.Begin(); var s = Blocks.Sh(b); if (s == Shape.Door) { var o = (b & 8) != 0 ? c + Vector3I.Down : c + Vector3I.Up; if (W.Get(o) >> 4 == b >> 4) Edit.Set(o, 0, false); } else if (s == Shape.PistonHead) { var o = c - Blocks.Face[b & 7]; if (Blocks.Sh(W.Get(o)) == Shape.Piston) Edit.Set(o, 0, false); } else if (s == Shape.Piston && (b & 8) != 0) Edit.Set(c + Blocks.Face[b & 7], 0, false);
        Fx.Break(c, b, W); Edit.Set(c, 0); Edit.End(); Audio.PlayBlock(b, (Vector3)c, .8f, true); W.Save.Info.Broken++;
    }
    static readonly HashSet<Shape> usable = new() { Shape.Door, Shape.Trapdoor, Shape.Gate, Shape.Lever, Shape.Button, Shape.Repeater };
    bool UseBlock(Vector3I c, ushort b)
    {
        int id = b >> 4; var s = Blocks.Shapes[id]; if (s is Shape.Door or Shape.Trapdoor or Shape.Gate) { if (Blocks.All[id].Key == "door_iron") { Hud.Toast("The steel door opens with a signal"); return true; } W.Toggle(c); return true; } if (s == Shape.Lever) { W.Set(c, (ushort)(b ^ 8)); W.Ripple(c); Audio.Play("click", c, .6f); return true; } if (s == Shape.Button) { if ((b & 8) == 0) { W.Set(c, (ushort)(b | 8)); W.Ripple(c); Audio.Play("click", c, .5f); } return true; } if (s == Shape.Repeater) { W.Set(c, (ushort)(b ^ 8)); Audio.Play("click", c, .4f); Hud.Toast((b & 8) == 0 ? "Long delay" : "Short delay"); return true; } return false;
    }
    internal void Press(bool left)
    {
        var a = Look; if (Edit.Mode) { if (!a.Any) return; var c = left ? a.Cell : P.Sneak ? a.Cell + a.Normal : a.Cell; if (left) Edit.A = c; else Edit.B = c; Audio.Ui("click", .5f); if (Edit.Volume > 0) Hud.Toast($"Selection: {Edit.Volume:N0} blocks. Press {Keys.Name("tool")} for actions."); return; }
        P.Swing = 1; if (left) { breakT = .26; if (a.Mob != null) { if (P.Sneak) { Fx.Sparkle(a.Mob.Pos + Vector3.Up * .5f); Ents.Remove(a.Mob); Audio.Play("pop", a.Pos, .5f); } else Ents.Scare(a.Mob, P.Position); } else if (a.Veh != null) { Ents.Vehicles.Remove(a.Veh); a.Veh.QueueFree(); Audio.Play("break_wood", a.Pos, .7f); } else if (a.Furn != null) { Edit.Begin(); Edit.Removed(a.Furn); Furn.Remove(a.Furn); Edit.End(); Audio.Play("break_wood", a.Pos, .6f); } else if (a.Any) BreakBlock(a.Cell); return; }
        placeT = .28; var it = Held; if (a.Any && !P.Sneak) { if (a.Mob != null && UseMob(a.Mob, it)) return; if (a.Veh != null) { P.Riding = a.Veh; a.Veh.Rider = P; Hud.Toast($"Riding. {Keys.Name("sneak")} to get off."); return; } if (a.Furn != null && it?.Kind != Kind.Furniture && Furn.Use(a.Furn, P)) return; if (a.Furn != null && it?.Kind == Kind.Furniture && (FurnDefs.ByKey[a.Furn.Type].Act & (FA.Lamp | FA.Screen | FA.Fire | FA.Music)) != 0 && Furn.Use(a.Furn, P)) return; if (a.Furn == null && UseBlock(a.Cell, a.Block)) return; }
        if (it == null) { if (a.Furn != null) Furn.Use(a.Furn, P); return; } if (it.Kind == Kind.Block) { if (a.Any && a.Mob == null && a.Veh == null) { if (a.Furn == null || true) PlaceBlock(it.Block, a); } } else if (it.Kind == Kind.Furniture) PlaceFurniture(it.Furn); else UseTool(it, a);
    }
    void PlaceFurniture(FurnDef d) { if (ghost == null || !ghost.Visible) return; if (!GhostOk) { Hud.Toast("Not enough room there"); return; } var b = Furniture.Bounds(d, ghostPos, ghostRot); if ((d.Act & FA.NoHit) == 0 && P.Overlaps(b.Grow(-.05f)) && d.Size.Y > .4f) { Hud.Toast("You are standing in the way"); return; } var f = Furn.Place(d.Key, ghostPos, ghostRot); if (f == null) return; Edit.Begin(); Edit.Added(f); Edit.End(); W.Save.Info.Placed++; Audio.Play("place_wood", ghostPos, .8f); Fx.Land(ghostPos, W); }
    bool UseMob(Mob m, Item it) { if (m.Kind is "horse" or "cow" or "pig") { var r = new RideMob { M = m, W = W, G = G2 }; AddChild(r); P.Riding = r; r.Rider = P; m.Placed = true; Hud.Toast($"Riding. {Keys.Name("sneak")} to get off, {Keys.Name("sprint")} to run."); return true; } if (m.Kind == "sheep") { var c = Blocks.Dyes[Random.Shared.Next(16)]; var it2 = Held; if (it2?.Block != null) foreach (var q in Blocks.Dyes) if (it2.Key.EndsWith("_" + q.key)) c = q; m.Node.Dye(c.c * 1.4f); Fx.Sparkle(m.Pos + Vector3.Up); Audio.Play("pop", m.Pos, .5f); Hud.Toast($"{c.name} sheep"); return true; } if (m.R?.Human == true) { Hud.Toast(Talk[Random.Shared.Next(Talk.Length)]); m.Node.Wave = 1; Audio.Play("villager", m.Pos + Vector3.Up, .6f); return true; } return false; }
    static readonly string[] Talk = { "\"Lovely day to build something.\"", "\"Mind the well, it is deeper than it looks.\"", "\"The herringbone floor was my idea.\"", "\"You can ride the horses, you know.\"", "\"Sleep in any bed and the night is gone.\"", "\"Press B with a selection and whole walls go up.\"", "\"I would put a chandelier in there.\"", "\"There are caves under these hills. Bring torches.\"" }; Game G2 => this;
    void UseTool(Item it, in Aim a)
    {
        var k = it.Key[2..]; if (k is "bucket") { var f = Cast(P.Eye, P.Look, Reach, true, false); if (f.Any && Blocks.Sh(f.Block) is Shape.Water or Shape.Lava) { Edit.Begin(); Edit.Set(f.Cell, 0); Edit.End(); Audio.Play("splash", f.Pos, .5f); } return; }
        if (k == "boat") { var f = Cast(P.Eye, P.Look, Reach + 2, true, false); if (!f.Any) return; AddVehicle(new Boat { Position = f.Pos + Vector3.Up * .1f, Yaw = P.Yaw }); Audio.Play("place_wood", f.Pos, .8f); return; } if (!a.Any) return; var c = a.Cell + a.Normal;
        if (k is "bucket_water" or "bucket_lava") { if (Blocks.Has(a.Block, BF.Replace) && a.Furn == null) c = a.Cell; if (!Blocks.Has(W.Get(c), BF.Replace)) return; Edit.Begin(); Edit.Set(c, Blocks.Default(k == "bucket_water" ? Blocks.Water : Blocks.Lava)); Edit.End(); Audio.Play("splash", c, .6f); }
        else if (k == "minecart") { if (Blocks.Sh(a.Block) != Shape.Rail) { Hud.Toast("Place minecarts on rails"); return; } AddVehicle(new Cart { Position = (Vector3)a.Cell + new Vector3(.5f, .1f, .5f) }); Audio.Play("place_metal", a.Pos, .8f); }
        else if (k == "lighter") { if (a.Block >> 4 == Blocks.Tnt) W.Ignite(a.Cell); else { Audio.Play("click", a.Pos, .5f); for (int i = 0; i < 6; i++) Fx.Flame(a.Pos, .08f); } }
        else if (k == "growth") { ushort b = a.Block; var key = Blocks.All[b >> 4].Key; Fx.Sparkle((Vector3)a.Cell + new Vector3(.5f, 1, .5f)); Audio.Play("pop", a.Pos, .5f); if (b >> 4 == Blocks.Wheat) W.Set(a.Cell, (ushort)(b & ~15 | 7)); else if (key == "fir_sapling") W.GrowTree("spruce", a.Cell); else if (b >> 4 == Blocks.Grass || key == "forest_grass") { string[] fl = { "grass_short", "grass_tall", "grass_seed", "flower_ursinia", "dandelion_01", "flower_heliophila", "periwinkle_plant" }; Edit.Begin(); for (int i = 0; i < 26; i++) { var q = a.Cell + new Vector3I(Random.Shared.Next(-3, 4), 0, Random.Shared.Next(-3, 4)); for (int y = 2; y > -3; y--) if (W.Get(q + Vector3I.Up * y) >> 4 == Blocks.Grass && W.Get(q + Vector3I.Up * (y + 1)) == 0) { Edit.Set(q + Vector3I.Up * (y + 1), Blocks.B(fl[Math.Min(6, Random.Shared.Next(12) switch { < 7 => 0, < 8 => 1, var z => z - 6 })])); break; } } Edit.End(); } else if (Blocks.Sh(b) == Shape.Cross || Blocks.Sh(b) == Shape.Leaves) Hud.Toast("This one is fully grown"); }
        else if (k == "hoe") { if (Blocks.All[a.Block >> 4].Key is "grass" or "dirt" or "forest_grass") { Edit.Begin(); Edit.Set(a.Cell, Blocks.Default(Blocks.Farmland)); Edit.End(); Audio.Play("break_dirt", a.Pos, .8f); } } else if (k == "wand") Hud.OpenTools();
        else if (k.StartsWith("spawn_")) { if (Ents.Mobs.Count > 90) { Hud.Toast("There are plenty of creatures already"); return; } var p = a.Pos + (Vector3)a.Normal * .3f; if (k == "spawn_fish") { var f = Cast(P.Eye, P.Look, Reach, true, false); if (!f.Any || Blocks.Sh(f.Block) != Shape.Water) { Hud.Toast("Fish need water"); return; } p = f.Pos + P.Look * .6f; } Ents.Spawn(k[6..], p, true); Fx.Sparkle(p); Audio.Play("pop", p, .5f); }
    }
    public void AddVehicle(Vehicle v) { v.W = W; v.G = this; AddChild(v); Ents.Vehicles.Add(v); }
    void PickLook() { var a = Look; if (!a.Any) return; string k = a.Furn != null ? "f:" + a.Furn.Type : a.Mob != null ? "t:spawn_" + (a.Mob.R?.Human == true ? "villager" : a.Mob.Kind) : a.Veh != null ? "t:" + a.Veh.Kind : Blocks.Sh(a.Block) == Shape.PistonHead ? "piston" : Blocks.All[a.Block >> 4].Key; if (!Items.ByKey.ContainsKey(k)) return; if (a.Furn != null) Rot = a.Furn.Rot; Give(k); }
    public void Give(string k) { int i = Array.IndexOf(Hot, k); if (i >= 0) { Slot = i; Hud.Refresh(); return; } if (Hot[Slot] != null) { int e = Array.IndexOf(Hot, null); if (e >= 0) Slot = e; } Hot[Slot] = k; Hud.Refresh(); }
    void Hands(double dt, bool active)
    {
        Look = Cast(P.Eye, P.Look, Reach); if (active && !Edit.Mode) { if (Keys.Down("break")) { breakT -= dt; if (breakT < 0) { breakT = .13; if (Look.Any && Look.Furn == null && Look.Mob == null && Look.Veh == null) { BreakBlock(Look.Cell); P.Swing = 1; } } } if (Keys.Down("place") && Held?.Kind == Kind.Block) { placeT -= dt; if (placeT < 0) { placeT = .15; if (Look.Any && Look.Mob == null && Look.Veh == null && !usable.Contains(Blocks.Sh(Look.Block))) PlaceBlock(Held.Block, Look); } } }
        DrawAim();
    }
    void MakeAim()
    {
        om = new ImmediateMesh(); var m = new StandardMaterial3D { ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded, AlbedoColor = new(.02f, .02f, .02f, .55f), Transparency = BaseMaterial3D.TransparencyEnum.Alpha, NoDepthTest = false }; outline = new MeshInstance3D { Mesh = om, MaterialOverride = m, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off, CustomAabb = new(new(-1e4f, -1e4f, -1e4f), new(2e4f, 2e4f, 2e4f)) }; AddChild(outline); ghost = new MeshInstance3D { Visible = false, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off }; AddChild(ghost);
        selBox = new MeshInstance3D { Mesh = new ImmediateMesh(), MaterialOverride = new StandardMaterial3D { ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded, AlbedoColor = new(1, .72f, .2f), NoDepthTest = true }, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off, CustomAabb = outline.CustomAabb }; AddChild(selBox);
    }
    static void Lines(ImmediateMesh m, Aabb b, Vector3 o) { var p = b.Position - o; var e = b.End - o; Vector3 C(int i) => new((i & 1) != 0 ? e.X : p.X, (i & 2) != 0 ? e.Y : p.Y, (i & 4) != 0 ? e.Z : p.Z); m.SurfaceBegin(Mesh.PrimitiveType.Lines); foreach (var (a, c) in new[] { (0, 1), (2, 3), (4, 5), (6, 7), (0, 2), (1, 3), (4, 6), (5, 7), (0, 4), (1, 5), (2, 6), (3, 7) }) { m.SurfaceAddVertex(C(a)); m.SurfaceAddVertex(C(c)); } m.SurfaceEnd(); }
    void DrawAim()
    {
        om.ClearSurfaces(); bool show = Hud.Visible && !Hud.Clean; if (show && Look.Any && Look.Mob == null && Look.Veh == null && P.Riding == null) { outline.Position = Look.Box.Position; Lines(om, Look.Box.Grow(.003f), Look.Box.Position); }
        var sm = (ImmediateMesh)selBox.Mesh; sm.ClearSurfaces(); if (Edit.Mode && show && (Edit.A ?? Edit.B) is { } q) { var a = Edit.A ?? q; var b = Edit.B ?? q; var lo = new Vector3(Math.Min(a.X, b.X), Math.Min(a.Y, b.Y), Math.Min(a.Z, b.Z)); var hi = new Vector3(Math.Max(a.X, b.X) + 1, Math.Max(a.Y, b.Y) + 1, Math.Max(a.Z, b.Z) + 1); selBox.Position = lo; Lines(sm, new Aabb(lo, hi - lo).Grow(.02f), lo); }
        var it = Held; if (it?.Kind != Kind.Furniture || !show || Edit.Mode) { ghost.Visible = false; return; } var d = it.Furn; if (ghostKey != d.Key) { var m = Furn.Get(d.Key, false); if (m == null) { ghost.Visible = false; return; } ghost.Mesh = m; ghostKey = d.Key; } var hit = Look; if (!hit.Any || hit.Mob != null) { ghost.Visible = false; return; } if (hit.Furn == null && Blocks.Has(hit.Block, BF.Replace)) { hit.Pos = new(hit.Pos.X, hit.Cell.Y, hit.Pos.Z); hit.Normal = Vector3I.Up; }
        ghostRot = Rot; GhostOk = Furn.Fit(d, hit.Pos, hit.Normal, ref ghostRot, out ghostPos, Keys.Down("sprint")); ghost.Visible = true; ghost.Transform = Furniture.Xf(d, ghostPos + (Vector3)hit.Normal * .002f, ghostRot); ghost.SetInstanceShaderParameter("ghost", GhostOk ? 1f : 2f); ghost.SetInstanceShaderParameter("lit", new Vector4(1, .3f, .3f, .3f));
    }
}
