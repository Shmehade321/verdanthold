using Godot;
namespace Verdanthold;

/// <summary>Real furniture placed freely in the world. Items belong to a column, so they load and save with it.</summary>
public sealed partial class Furniture : Node3D
{
    public static Furniture Inst; public World W; public Game G; readonly Dictionary<string, Mesh> meshes = new(); readonly HashSet<string> loading = new(); readonly List<FurnItem> live = new(); int cursor; static QuadMesh halo; public static readonly Color[] Hue = { default, new(1, .72f, .42f), new(1, .82f, .62f), new(1, 1, 1), new(1, .55f, .22f), new(1, .5f, .2f), new(1, .5f, .3f), new(.6f, .75f, 1f), new(1, .4f, .1f), new(1, .7f, .5f) };
    public override void _EnterTree() => Inst = this; public override void _ExitTree() { if (Inst == this) Inst = null; }
    public Mesh Get(string key, bool wait) { if (meshes.TryGetValue(key, out var m)) return m; if (Crafts.Has(key)) return meshes[key] = Crafts.Make(key); var p = $"res://assets/models/{key}.res"; if (wait) { m = ResourceLoader.Load<Mesh>(p); meshes[key] = m; loading.Remove(key); return m; } if (loading.Add(key)) ResourceLoader.LoadThreadedRequest(p); else if (ResourceLoader.LoadThreadedGetStatus(p) == ResourceLoader.ThreadLoadStatus.Loaded) { m = (Mesh)ResourceLoader.LoadThreadedGet(p); meshes[key] = m; loading.Remove(key); return m; } return null; }
    public static Transform3D Xf(FurnDef d, Vector3 pos, int rot) => new(new Basis(Vector3.Up, rot * Mathf.Pi / 8 + Mathf.DegToRad(d.Turn)).Scaled(Vector3.One * d.Scale), pos);
    public static Aabb RotBox(FurnDef d, in Aabb b, Vector3 pos, int rot) => Xf(d, pos, rot) * b;
    public static Aabb Bounds(FurnDef d, Vector3 pos, int rot) { var o = d.Mount switch { Mount.Floor => new Vector3(-d.Size.X / 2, 0, -d.Size.Z / 2), Mount.Ceiling => new(-d.Size.X / 2, -d.Size.Y, -d.Size.Z / 2), _ => new(-d.Size.X / 2, -d.Size.Y / 2, 0) }; return Xf(d, pos, rot) * new Aabb(o, d.Size); }
    IEnumerable<FurnItem> Near(Vector3 p, float r) { int x0 = Mathf.FloorToInt(p.X - r) >> 5, x1 = Mathf.FloorToInt(p.X + r) >> 5, z0 = Mathf.FloorToInt(p.Z - r) >> 5, z1 = Mathf.FloorToInt(p.Z + r) >> 5; for (int z = z0; z <= z1; z++) for (int x = x0; x <= x1; x++) { var c = W.Col(x, z); if (c == null || !c.FurnShown) continue; foreach (var f in c.Furn) yield return f; } }
    public void GatherBoxes(Aabb a, List<Aabb> o)
    {
        int x0 = Mathf.FloorToInt(a.Position.X - 3) >> 5, x1 = Mathf.FloorToInt(a.End.X + 3) >> 5, z0 = Mathf.FloorToInt(a.Position.Z - 3) >> 5, z1 = Mathf.FloorToInt(a.End.Z + 3) >> 5; for (int z = z0; z <= z1; z++) for (int x = x0; x <= x1; x++) { var c = W.Col(x, z); if (c == null || c.State < 2) continue; foreach (var f in c.Furn) { if (!FurnDefs.ByKey.TryGetValue(f.Type, out var d) || (d.Act & FA.NoHit) != 0 || (f.Pos - a.GetCenter()).LengthSquared() > 60 || d.Size.Y < .16f) continue; if (!Bounds(d, f.Pos, f.Rot).Intersects(a)) continue; foreach (var b in d.Boxes) o.Add(RotBox(d, b, f.Pos, f.Rot)); } }
    }
    public void Show(Column c) { if (c.FurnShown) return; c.FurnShown = true; foreach (var f in c.Furn) Spawn(f); }
    public void Hide(Column c) { c.FurnShown = false; foreach (var f in c.Furn) Free(f); }
    void Spawn(FurnItem f) { if (!FurnDefs.ByKey.ContainsKey(f.Type) || f.Node != null) return; live.Add(f); f.Node = null; if (f.HasLight && f.Lit == default) { } }
    void Free(FurnItem f) { live.Remove(f); if (f.Node is Node n) { n.QueueFree(); f.Node = null; } }
    static Vector3I Fl(Vector3 v) => new(Mathf.FloorToInt(v.X), Mathf.FloorToInt(v.Y), Mathf.FloorToInt(v.Z));
    public static Vector4 LightAt(World w, Vector3 p) { var c = Fl(p); ushort l = 0; int best = -1; for (int k = 0; k < 7; k++) { var q = k == 0 ? c : c + Blocks.Face[k - 1]; if (Blocks.Opaque(w.Get(q))) continue; ushort v = w.Light(q.X, q.Y, q.Z); int s = Math.Max(v >> 12, Math.Max(v >> 8 & 15, Math.Max(v >> 4 & 15, v & 15))) * 2 - (k == 0 ? 0 : 1); if (s > best) { best = s; l = v; } } float sk = (l >> 12) / 15f; if (w.G != null && w.G.Sky.Under && c.Y < 64) sk = MathF.Pow(sk, .7f); return new(sk, (l >> 8 & 15) / 15f, (l >> 4 & 15) / 15f, (l & 15) / 15f); }
    public void Tick(Vector3 cam)
    {
        int n = Math.Min(24, live.Count); for (int i = 0; i < n; i++)
        {
            cursor = (cursor + 1) % live.Count; var f = live[cursor]; var d = FurnDefs.ByKey[f.Type]; float dist = f.Pos.DistanceTo(cam), size = d.Size.Length(); bool want = dist < 26 + size * 42; if (!want) { if (f.Node is Node q) { q.QueueFree(); f.Node = null; } continue; }
            if (f.Node == null) { var m = Get(f.Type, false); if (m == null) continue; var mi = new MeshInstance3D { Mesh = m, Transform = Xf(d, f.Pos, f.Rot), LodBias = 1.2f, CastShadow = size > .5f ? GeometryInstance3D.ShadowCastingSetting.On : GeometryInstance3D.ShadowCastingSetting.Off }; AddChild(mi); f.Node = mi; f.SentLit = -Vector4.One; f.SentGlow = -Vector3.One; if ((d.Act & (FA.Text | FA.Item | FA.Photo)) != 0) Crafts.Dress(mi, f, d); if ((d.Act & (FA.Lamp | FA.Fire)) != 0 && d.Hue > 0) f.State |= 0; }
            var g = (MeshInstance3D)f.Node; var c = Bounds(d, f.Pos, f.Rot).GetCenter(); var li = LightAt(W, c); bool inside = li.X < .9f, cast = size > .5f && dist < (inside ? 14 : 14 + size * 14); if (cast != (g.CastShadow == GeometryInstance3D.ShadowCastingSetting.On)) g.CastShadow = cast ? GeometryInstance3D.ShadowCastingSetting.On : GeometryInstance3D.ShadowCastingSetting.Off; if (li != f.SentLit) { f.SentLit = li; g.SetInstanceShaderParameter("lit", li); } if ((d.Act & (FA.Text | FA.Item | FA.Photo)) != 0) Crafts.Shade(g, li, G == null ? 1 : Math.Clamp(G.Sky.SunDir.Y * 4 + .25f, .05f, .95f)); bool on = f.State == 1 && d.Hue > 0; var h = Hue[d.Hue]; float s = (d.Act & FA.Screen) != 0 ? .9f : (d.Act & FA.Fire) != 0 ? .35f : 1.3f; if (d.Mount == Mount.Floor ? d.Light.Y > 2 : f.Type.StartsWith("street")) { var hb = g.GetNodeOrNull<MeshInstance3D>("halo"); if (hb == null && on) { hb = new MeshInstance3D { Name = "halo", Mesh = halo ??= new QuadMesh { Size = new(1.7f, 1.7f), Material = new ShaderMaterial { Shader = Mats.Sh("halo") } }, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off, ExtraCullMargin = 2 }; g.AddChild(hb); hb.GlobalPosition = f.Type == "street_lamp_01" ? f.Pos + new Vector3(0, d.Size.Y * .86f, 0) : c; } if (hb != null) { hb.Visible = on; hb.SetInstanceShaderParameter("glow", new Vector3(h.R, h.G * .9f, h.B * .75f)); } } var gw = on ? new Vector3(h.R, h.G, h.B) * s : Vector3.Zero; if (gw != f.SentGlow) { f.SentGlow = gw; g.SetInstanceShaderParameter("glow", gw); }
        }
    }
    public (FurnItem f, float t, Vector3 n) Ray(Vector3 o, Vector3 dir, float max)
    {
        FurnItem hit = null; float best = max; Vector3 nn = Vector3.Up; foreach (var f in Near(o + dir * max * .5f, max * .5f + 3)) { if (!FurnDefs.ByKey.TryGetValue(f.Type, out var d)) continue; if (!RayBox(Bounds(d, f.Pos, f.Rot), o, dir, best, out _, out _)) continue; if (d.Boxes.Count == 0) { if (RayBox(Bounds(d, f.Pos, f.Rot), o, dir, best, out float t0, out var n0)) { best = t0; nn = n0; hit = f; } continue; } foreach (var b in d.Boxes) if (RayBox(RotBox(d, b, f.Pos, f.Rot).Grow(d.Size.Length() < .4f ? .03f : 0), o, dir, best, out float t, out var n)) { best = t; nn = n; hit = f; } }
        return (hit, best, nn);
    }
    public static bool RayBox(Aabb b, Vector3 o, Vector3 d, float max, out float t, out Vector3 n) { float t0 = 0, t1 = max; n = Vector3.Up; t = 0; var e = b.End; for (int i = 0; i < 3; i++) { if (MathF.Abs(d[i]) < 1e-7f) { if (o[i] < b.Position[i] || o[i] > e[i]) return false; continue; } float a = (b.Position[i] - o[i]) / d[i], c = (e[i] - o[i]) / d[i]; float sg = -MathF.Sign(d[i]); if (a > c) (a, c) = (c, a); if (a > t0) { t0 = a; n = Vector3.Zero; n[i] = sg; } t1 = Math.Min(t1, c); if (t0 > t1) return false; } t = t0; return t0 < max; }
    readonly List<Aabb> tmp = new();
    /// <summary>Works out where an item would stand for the surface being looked at, sliding it clear of walls.</summary>
    public bool Fit(FurnDef d, Vector3 hit, Vector3 n, ref int rot, out Vector3 pos, bool fine)
    {
        float g = fine ? 16 : 4; pos = hit; if (d.Mount == Mount.Wall) { if (MathF.Abs(n.Y) > .5f) return false; rot = (int)MathF.Round(MathF.Atan2(n.X, n.Z) / (Mathf.Pi / 8)); rot = (rot + 16) % 16; pos = new(n.X != 0 ? hit.X + n.X * .004f : MathF.Round(hit.X * g) / g, MathF.Round(hit.Y * g) / g, n.Z != 0 ? hit.Z + n.Z * .004f : MathF.Round(hit.Z * g) / g); return Clear(d, pos, rot); }
        if (d.Mount == Mount.Ceiling) { if (n.Y > -.5f) { var p = hit + n * .05f; int y = Mathf.FloorToInt(p.Y), k = 0; while (k < 14 && !Blocks.Has(W.Get(Mathf.FloorToInt(p.X), y + k, Mathf.FloorToInt(p.Z)), BF.Solid)) k++; if (k == 14) return false; pos.Y = y + k; } pos = new(MathF.Round(pos.X * 2) / 2, pos.Y, MathF.Round(pos.Z * 2) / 2); return true; }
        pos = new(MathF.Round(hit.X * g) / g, hit.Y, MathF.Round(hit.Z * g) / g); if (n.Y < .5f) { var b0 = Bounds(d, Vector3.Zero, rot); pos = new(hit.X + (n.X > 0 ? -b0.Position.X : n.X < 0 ? -b0.End.X : 0) + n.X * .002f, hit.Y, hit.Z + (n.Z > 0 ? -b0.Position.Z : n.Z < 0 ? -b0.End.Z : 0) + n.Z * .002f); float y = pos.Y; for (int i = 0; i < 5; i++) { float fl = MathF.Floor(y - i + .001f); if (Blocks.Has(W.Get(Fl(new Vector3(pos.X, fl - .5f, pos.Z))), BF.Solid)) { pos.Y = fl; break; } if (i == 4) return false; } if (n.X == 0) pos.X = MathF.Round(pos.X * g) / g; else pos.Z = MathF.Round(pos.Z * g) / g; }
        for (int it = 0; it < 8; it++) { var b = Bounds(d, pos, rot).Grow(-.012f); tmp.Clear(); Player.Gather(W, b, tmp); Vector3 push = Vector3.Zero; float amt = 0; foreach (var c in tmp) { if (!c.Intersects(b)) continue; if (c.End.Y <= pos.Y + .02f) continue; float px = c.GetCenter().X < pos.X ? c.End.X - b.Position.X : c.Position.X - b.End.X, pz = c.GetCenter().Z < pos.Z ? c.End.Z - b.Position.Z : c.Position.Z - b.End.Z; var v = MathF.Abs(px) < MathF.Abs(pz) ? new Vector3(px, 0, 0) : new Vector3(0, 0, pz); if (v.Length() > amt) { amt = v.Length(); push = v; } } if (amt == 0) return true; if (amt > 1.2f) return false; pos += push * 1.002f; } return Clear(d, pos, rot);
    }
    /// <summary>The turn that faces away from the wall a floor piece touches, the one most behind it if there are several, or null when it stands free.</summary>
    public int? WallBehind(FurnItem f)
    {
        var d = FurnDefs.ByKey[f.Type]; if (d.Mount != Mount.Floor) return null; var b = Bounds(d, f.Pos, f.Rot); int? best = null; int off = 9;
        for (int r = 0; r < 16; r += 4)
        {
            var n = (new Basis(Vector3.Up, r * Mathf.Pi / 8) * Vector3.Back).Round(); Vector3 lo = b.Position + b.Size * .2f, sz = b.Size * .6f; if (n.X != 0) { lo.X = n.X > 0 ? b.Position.X - .05f : b.End.X; sz.X = .05f; } else { lo.Z = n.Z > 0 ? b.Position.Z - .05f : b.End.Z; sz.Z = .05f; } var strip = new Aabb(lo, sz);
            tmp.Clear(); Player.Gather(W, strip, tmp); if (!tmp.Exists(c => c.Intersects(strip))) continue; int t = f.Rot - d.Front - r & 15; t = Math.Min(t, 16 - t); if (t < off) { off = t; best = r; }
        }
        return best;
    }
    bool Clear(FurnDef d, Vector3 pos, int rot) { var b = Bounds(d, pos, rot).Grow(-.03f); if (b.Size.X < 0 || b.Size.Z < 0 || b.Size.Y < 0) return true; tmp.Clear(); Player.Gather(W, b, tmp); foreach (var c in tmp) if (c.Intersects(b)) return false; return true; }
    public FurnItem Place(string type, Vector3 pos, int rot, int state = -1, string data = null)
    {
        var c = W.Col(Mathf.FloorToInt(pos.X) >> 5, Mathf.FloorToInt(pos.Z) >> 5); if (c == null || c.State < 4) return null; var d = FurnDefs.ByKey[type]; var f = new FurnItem { Type = type, Pos = pos, Rot = rot, Data = data, State = state >= 0 ? state : (d.Act & (FA.Lamp | FA.Fire)) != 0 && d.Hue > 0 ? 1 : 0 }; lock (c.Furn) c.Furn.Add(f); c.Modified = true; if (c.FurnShown) Spawn(f); ApplyLight(f, d); cursor = live.Count - 2; return f;
    }
    public Column ColOf(FurnItem f) => W.Col(Mathf.FloorToInt(f.Pos.X) >> 5, Mathf.FloorToInt(f.Pos.Z) >> 5);
    public void Remove(FurnItem f) { var c = ColOf(f); if (c == null) return; f.State = 0; ApplyLight(f, FurnDefs.ByKey[f.Type]); lock (c.Furn) c.Furn.Remove(f); c.Modified = true; Free(f); }
    /// <summary>Lamps light the world through a hidden light block beside the bulb.</summary>
    public void ApplyLight(FurnItem f, FurnDef d)
    {
        if (d.Hue == 0) return; if (f.HasLight) { if (W.Get(f.Lit) >> 4 == Blocks.LightAir) W.Set(f.Lit, 0, false); f.HasLight = false; } if (f.State != 1) return; var p = Xf(d, f.Pos, f.Rot) * new Vector3(0, d.Light.Y, d.Mount == Mount.Wall ? .4f : 0); var c = Fl(p); foreach (var o in new[] { Vector3I.Zero, Vector3I.Up, Vector3I.Down, Vector3I.Right, Vector3I.Left, Vector3I.Back, Vector3I.Forward }) if (W.Get(c + o) == 0) { W.Set(c + o, (ushort)(Blocks.LightAir << 4 | d.Hue), false); f.Lit = c + o; f.HasLight = true; break; }
    }
    /// <summary>Draws an item again after its words or picture changed.</summary>
    public void Refresh(FurnItem f) { if (f.Node is Node n) { n.QueueFree(); f.Node = null; } ColOf(f).Modified = true; cursor = Math.Max(0, live.IndexOf(f) - 1); W.Ripple(Fl(f.Pos)); }
    /// <summary>Uses an item. Returns true when something happened.</summary>
    public bool Use(FurnItem f, Player p)
    {
        var d = FurnDefs.ByKey[f.Type]; if ((d.Act & FA.Sit) != 0) { p.Seat = f.Pos + new Vector3(0, d.SeatY - .45f, 0) + new Basis(Vector3.Up, f.Rot * Mathf.Pi / 8) * new Vector3(0, 0, .05f); G.Audio.Play("cloth", f.Pos, .5f); G.Hud.Toast("Sitting. Move to stand up."); return true; }
        if ((d.Act & FA.Text) != 0) { G.Hud.OpenSign(f); return true; }
        if ((d.Act & FA.Item) != 0) { if (string.IsNullOrEmpty(f.Data)) { if (G.Held == null) { G.Hud.Toast("Hold something to put in the frame"); return true; } f.Data = G.Held.Key; f.State = 0; } else f.State = (f.State + 1) & 7; G.Audio.Play("place_wood", f.Pos, .5f); Refresh(f); return true; }
        if ((d.Act & FA.Photo) != 0) { var all = Crafts.Photos(); if (all.Length == 0) { G.Hud.Toast($"Take a picture with {Keys.Name("shot")} and it will hang here"); return true; } int i = Array.FindIndex(all, x => System.IO.Path.GetFileName(x) == f.Data); f.Data = System.IO.Path.GetFileName(all[(i + 1) % all.Length]); G.Audio.Play("click", f.Pos, .4f); Refresh(f); return true; }
        if ((d.Act & FA.Sleep) != 0) { G.Sleep(f); return true; } if ((d.Act & FA.Store) != 0) { G.Audio.Play("open", f.Pos, .5f); G.Hud.OpenStorage(f, d); return true; }
        if ((d.Act & (FA.Lamp | FA.Fire | FA.Screen)) != 0) { f.State ^= 1; ApplyLight(f, d); ColOf(f).Modified = true; G.Audio.Play("click", f.Pos, .6f); cursor = Math.Max(0, live.IndexOf(f) - 1); return true; } if ((d.Act & FA.Music) != 0) { f.State ^= 1; G.Audio.Radio(f, f.State == 1); return true; } if ((d.Act & FA.Clock) != 0) { int m = (int)(G.Sky.Hour * 60); G.Hud.Toast($"It is {m / 60:00}:{m % 60:00}"); return true; } return false;
    }
    public IEnumerable<FurnItem> Live => live;
}
