using Godot;
namespace Verdanthold;

/// <summary>First and third person movement with block collision: walk, sprint, sneak, jump, swim, climb, fly, sit. Nothing hurts the player.</summary>
public sealed partial class Player : Node3D
{
    public World W; public Game G; public Camera3D Cam; public Vector3 Vel; public float Yaw, Pitch; public bool Glide, Ghost; Node3D wing; float wingOpen; public bool Fly, Ground, InWater, HeadWater, HeadLava, Sneak, Sprint, Climb; public const float HW = .3f; public float Height => Sneak && !Fly ? 1.55f : 1.8f; float eye = 1.62f, stepOff, bob, bobAmt, fov = 75, land; double lastSpace, lastW, now; public int View; public float BaseFov = 75, Sens = 1; public bool Bob = true; public Vector3? Seat; float seatYaw; public Vehicle Riding; public float Swing, FallFrom; double stepSnd; public Vector3 Eye => Position + new Vector3(0, eye - stepOff, 0); public Avatar Body; public bool Locked; public Vector3 Look => new Basis(Vector3.Up, Yaw) * new Basis(Vector3.Right, Pitch) * Vector3.Forward;
    public override void _Ready() { Cam = new Camera3D { Near = .05f, Far = 4000, TopLevel = true, Fov = 75 }; AddChild(Cam); Cam.Current = true; Body = new Avatar { P = this, Visible = false }; AddChild(Body); }
    static readonly Box[] bx = new Box[40]; static readonly ushort[] nb = new ushort[6];
    /// <summary>Collects solid boxes that touch the given volume.</summary>
    public static void Gather(World w, Aabb a, List<Aabb> o, bool furniture = true)
    {
        o.Clear(); var p0 = a.Position; var p1 = a.End; int x0 = Mathf.FloorToInt(p0.X - .5f), y0 = Mathf.FloorToInt(p0.Y - 1f), z0 = Mathf.FloorToInt(p0.Z - .5f), x1 = Mathf.FloorToInt(p1.X + .5f), y1 = Mathf.FloorToInt(p1.Y), z1 = Mathf.FloorToInt(p1.Z + .5f);
        for (int y = y0; y <= y1; y++) for (int z = z0; z <= z1; z++) for (int x = x0; x <= x1; x++)
                {
                    ushort b = w.Get(x, y, z); if (!Blocks.Has(b, BF.Solid)) { if (!w.Loaded(x, z)) o.Add(new Aabb(new(x, y, z), Vector3.One)); continue; } var s = Blocks.Sh(b); if (s == Shape.Leaves) continue; if (s is Shape.Cube or Shape.Log) { o.Add(new Aabb(new(x, y, z), Vector3.One)); continue; }
                    for (int f = 0; f < 6; f++) { var d = Blocks.Face[f]; nb[f] = w.Get(x + d.X, y + d.Y, z + d.Z); } int n = Blocks.Boxes(b, nb, bx, false); for (int i = 0; i < n; i++) { ref var q = ref bx[i]; o.Add(new Aabb(new(x + q.X0, y + q.Y0, z + q.Z0), new(q.X1 - q.X0, q.Y1 - q.Y0, q.Z1 - q.Z0))); }
                }
        if (furniture) Furniture.Inst?.GatherBoxes(a, o);
    }
    readonly List<Aabb> cols = new(); const float E = .0008f;
    static bool Hit(in Aabb a, Vector3 lo, Vector3 hi) => a.Position.X < hi.X && a.End.X > lo.X && a.Position.Y < hi.Y && a.End.Y > lo.Y && a.Position.Z < hi.Z && a.End.Z > lo.Z;
    static float Slide(List<Aabb> l, Vector3 lo, Vector3 hi, int ax, float d)
    {
        foreach (var c in l) { var e = c.End; var p = c.Position; int u = (ax + 1) % 3, v = (ax + 2) % 3; if (p[u] >= hi[u] - E || e[u] <= lo[u] + E || p[v] >= hi[v] - E || e[v] <= lo[v] + E) continue; if (d > 0 && p[ax] >= hi[ax] - E * 4) d = Math.Min(d, p[ax] - hi[ax]); else if (d < 0 && e[ax] <= lo[ax] + E * 4) d = Math.Max(d, e[ax] - lo[ax]); }
        return MathF.Abs(d) < 1e-6f ? 0 : d;
    }
    /// <summary>Moves a box through the world. Returns which axes were blocked.</summary>
    public static (Vector3 pos, bool bx, bool by, bool bz) Sweep(World w, List<Aabb> l, Vector3 p, float hw, float h, Vector3 d, float step)
    {
        var lo = new Vector3(p.X - hw, p.Y, p.Z - hw); var hi = new Vector3(p.X + hw, p.Y + h, p.Z + hw); var area = new Aabb(lo, hi - lo).Expand(lo + d).Expand(hi + d).Expand(hi + new Vector3(0, step, 0)); Gather(w, area, l); (Vector3, Vector3) Mv(Vector3 a, Vector3 b, int ax, float v) { a[ax] += v; b[ax] += v; return (a, b); }
        float dy = Slide(l, lo, hi, 1, d.Y); (lo, hi) = Mv(lo, hi, 1, dy); bool by = dy != d.Y; var lo0 = lo; var hi0 = hi; int f = MathF.Abs(d.X) > MathF.Abs(d.Z) ? 0 : 2; int g = 2 - f; float m1 = Slide(l, lo, hi, f, d[f]); (lo, hi) = Mv(lo, hi, f, m1); float m2 = Slide(l, lo, hi, g, d[g]); (lo, hi) = Mv(lo, hi, g, m2); bool b1 = m1 != d[f], b2 = m2 != d[g];
        if ((b1 || b2) && step > 0) { var a = lo0; var b = hi0; float up = Slide(l, a, b, 1, step); (a, b) = Mv(a, b, 1, up); float s1 = Slide(l, a, b, f, d[f]); (a, b) = Mv(a, b, f, s1); float s2 = Slide(l, a, b, g, d[g]); (a, b) = Mv(a, b, g, s2); float dn = Slide(l, a, b, 1, -up); (a, b) = Mv(a, b, 1, dn); if (s1 * s1 + s2 * s2 > m1 * m1 + m2 * m2 + 1e-7f) { lo = a; hi = b; b1 = s1 != d[f]; b2 = s2 != d[g]; } }
        return (new((lo.X + hi.X) / 2, lo.Y, (lo.Z + hi.Z) / 2), f == 0 ? b1 : b2, by, f == 0 ? b2 : b1);
    }
    public bool Overlaps(Aabb c) { float h = Height; return Hit(c, Position - new Vector3(HW - .001f, -.001f, HW - .001f), Position + new Vector3(HW - .001f, h - .001f, HW - .001f)); }
    public void Turn(Vector2 rel) { Yaw = Mathf.Wrap(Yaw - rel.X * .0022f * Sens, -Mathf.Pi, Mathf.Pi); Pitch = Math.Clamp(Pitch - rel.Y * .0022f * Sens, -1.555f, 1.555f); }
    bool HasGlider => G != null && G.Hot.Contains("t:glider");
    public void TapJump() { if (Glide) { Glide = false; lastSpace = now; return; } if (!Fly && !Ground && !InWater && !Climb && Vel.Y < 1.5f && Seat == null && Riding == null && HasGlider) { Glide = true; lastSpace = 0; Vel = new(Vel.X, Math.Max(Vel.Y, -14), Vel.Z); Vel += Look with { Y = 0 } * 4; G.Audio.Play("cloth", Position, .8f); return; } if (now - lastSpace < .32 && Seat == null && Riding == null) { if (Ghost) { Ghost = false; FreeStuck(); } Fly = !Fly; if (Fly) Vel.Y = 0; lastSpace = 0; G?.Hud.Toast(Fly ? "Flying" : "Walking"); } else lastSpace = now; }
    public void TapForward() { if (now - lastW < .28) Sprint = true; lastW = now; }
    public void Tick(float dt, bool control)
    {
        now += dt; Vector2 mv = control ? new Vector2(Keys.Axis("right", "left"), Keys.Axis("forward", "back")) + Touch.Stick : Vector2.Zero; if (mv.LengthSquared() > 1) mv = mv.Normalized(); bool jump = control && Keys.Down("jump"), sneak = control && Keys.Down("sneak");
        if (Seat is { } st) { Position = st; Vel = Vector3.Zero; eye = Mathf.Lerp(eye, 1.05f, dt * 8); if (jump || sneak || mv != Vector2.Zero) { Seat = null; Position = st + new Vector3(0, .45f, 0); FreeStuck(); } UpdateCam(dt, 0); return; }
        if (Riding != null) { Riding.Control(mv, jump, Yaw, dt); Position = Riding.SeatPos; Vel = Riding.Vel; eye = Mathf.Lerp(eye, 1.1f, dt * 8); if (sneak) { var r = Riding; Riding = null; r.Rider = null; Position = r.Position + new Vector3(0, .8f, 0); FreeStuck(); } UpdateCam(dt, 0); return; }
        if (!Locked && !W.Loaded(Mathf.FloorToInt(Position.X), Mathf.FloorToInt(Position.Z))) { UpdateCam(dt, 0); return; }
        Sneak = sneak; if (control && Keys.Down("sprint") && mv.Y > 0) Sprint = true; if (mv.Y <= 0 || sneak) Sprint = false;
        ushort feet = W.Get(Fl(Position + new Vector3(0, .25f, 0))), mid = W.Get(Fl(Position + new Vector3(0, .9f, 0))), head = W.Get(Fl(Eye)); bool was = InWater; InWater = feet >> 4 == Blocks.Water || mid >> 4 == Blocks.Water; HeadWater = head >> 4 == Blocks.Water; HeadLava = head >> 4 == Blocks.Lava; bool lava = mid >> 4 == Blocks.Lava; Climb = Blocks.Has(feet, BF.Climb) || Blocks.Has(mid, BF.Climb); if (InWater && !was && Vel.Y < -4) { G?.Audio.Play("splash", Position, .9f); G?.Fx.Splash(Position, 26); }
        var dir = new Basis(Vector3.Up, Yaw) * new Vector3(mv.X, 0, -mv.Y); float sp, acc;
        if (Fly) { sp = Sprint ? 24 : 11; acc = 9; float up = (jump ? 1 : 0) - (sneak ? 1 : 0); Vel = Vel.Lerp(dir * sp + new Vector3(0, up * (Sprint ? 15 : 8.5f), 0), 1 - MathF.Exp(-acc * dt)); }
        else if (Glide && !InWater && !lava)
        {   // height turns into speed and speed into lift; too slow and it sinks
            float s = Math.Max(Vel.Length(), .5f); var nd = (Vel / s).Lerp(Look, 1 - MathF.Exp(-3.2f * dt)); nd = nd.LengthSquared() < .01f ? Look : nd.Normalized(); s += (-nd.Y * 19 - .0052f * s * s - .35f) * dt; s = Math.Clamp(s, 2, 46); Vel = nd * s; Vel.Y -= Math.Clamp((11 - s) / 7, 0, 1) * 20 * dt; if (sneak) Vel *= MathF.Exp(-1.2f * dt);
        }
        else if (InWater || lava) { sp = Sprint ? 5.2f : 3.1f; var want = dir * sp; if (Sprint && mv.Y > 0) want.Y = Look.Y * sp; Vel = Vel.Lerp(new Vector3(want.X, jump ? 3.6f : sneak ? -3.2f : Sprint ? want.Y : -.7f, want.Z), 1 - MathF.Exp(-(lava ? 2.5f : 5) * dt)); }
        else
        {
            sp = sneak ? 1.6f : Sprint ? 6.4f : 4.4f; acc = Ground ? 14 : 2.6f; var h = new Vector3(Vel.X, 0, Vel.Z).Lerp(dir * sp, 1 - MathF.Exp(-acc * dt)); Vel = new(h.X, Vel.Y, h.Z);
            if (Climb) { Vel.Y = Math.Clamp(Vel.Y, -3, 3); if (mv.Y > 0 || jump) Vel.Y = 3.2f; else if (sneak) Vel.Y = 0; else Vel.Y = -2.2f; } else Vel.Y = Math.Max(-58, Vel.Y - 27 * dt); if (jump && Ground) { Vel.Y = 8.75f; Ground = false; G?.Audio.Step(Position, W, .5f); }
        }
        var d = Vel * dt; if (sneak && Ground && !Fly && !InWater) for (int ax = 0; ax < 3; ax += 2) { float v = d[ax]; int n = 0; while (v != 0 && !Support(ax == 0 ? new(v, 0, 0) : new(d.X, 0, v))) { v = MathF.Abs(v) < .02f ? 0 : v - MathF.Sign(v) * .02f; if (++n > 60) { v = 0; break; } } d[ax] = v; }
        if (Ghost) Fly = true; float y0 = Position.Y, fall = Vel.Y; bool wasG = Ground; var (np, bx, by, bz) = Ghost ? (Position + d, false, false, false) : Sweep(W, cols, Position, HW, Height, d, Ground || Fly == false && InWater ? .6f : 0); if (bx) Vel.X = 0; if (bz) Vel.Z = 0; Ground = by && d.Y < 0; if (by) Vel.Y = 0; if (Ground && !wasG && fall < -7) { land = Math.Min(.16f, -fall * .008f); G?.Audio.Step(Position, W, 1); G?.Fx.Land(np, W); }
        if (Ground && Fly && !jump) Fly = false; float rise = np.Y - y0 - Math.Max(0, d.Y); if (wasG && rise > .02f && rise < .7f) stepOff += rise; else if (wasG && Ground && y0 - np.Y > .02f) stepOff -= y0 - np.Y; stepOff = Math.Clamp(stepOff, -.6f, .6f); if ((bx || bz) && InWater && jump) Vel.Y = 5.5f; Position = np; if (Position.Y < -30) { Position = new(Position.X, 120, Position.Z); Vel = Vector3.Zero; Fly = true; }
        if (Glide && (Ground || InWater || Fly || Climb || !HasGlider)) { Glide = false; G?.Audio.Play("cloth", Position, .5f); }
        float hs = new Vector2(Vel.X, Vel.Z).Length(); if (Ground && hs > .6f) { bob += hs * dt * 1.55f; stepSnd += hs * dt; if (stepSnd > (Sprint ? 2.5 : 2.0)) { stepSnd = 0; if (!sneak) G?.Audio.Step(Position, W, Sprint ? .75f : .5f); } } else if (InWater && hs > 1) { stepSnd += hs * dt; if (stepSnd > 3.4) { stepSnd = 0; G?.Audio.Play("swim", Position, .35f); } }
        bobAmt = Mathf.Lerp(bobAmt, Ground ? Math.Min(hs / 5, 1) : 0, dt * 9); eye = Mathf.Lerp(eye, Sneak && !Fly ? 1.32f : 1.62f, 1 - MathF.Exp(-14 * dt)); UpdateCam(dt, hs);
    }
    static Vector3I Fl(Vector3 v) => new(Mathf.FloorToInt(v.X), Mathf.FloorToInt(v.Y), Mathf.FloorToInt(v.Z));
    bool Support(Vector3 o) { var p = Position + o; var a = new Aabb(p - new Vector3(HW - .04f, .62f, HW - .04f), new Vector3(HW * 2 - .08f, .6f, HW * 2 - .08f)); Gather(W, a, cols); foreach (var c in cols) if (Hit(c, a.Position, a.End)) return true; return false; }
    /// <summary>Lifts the player out of anything solid they ended up inside.</summary>
    public void FreeStuck() { for (int i = 0; i < 40; i++) { var a = new Aabb(Position - new Vector3(HW - .01f, -.01f, HW - .01f), new(HW * 2 - .02f, Height - .02f, HW * 2 - .02f)); Gather(W, a, cols); bool hit = false; foreach (var c in cols) if (Hit(c, a.Position, a.End)) { hit = true; break; } if (!hit) return; Position += new Vector3(0, .25f, 0); } }
    /// <summary>The glider hangs over the player and leans with the turn.</summary>
    void Wings(float dt)
    {
        wingOpen = Mathf.MoveToward(wingOpen, Glide && Riding == null && Seat == null ? 1 : 0, dt * 5); if (wingOpen <= 0) { if (wing != null) wing.Visible = false; return; } if (wing == null) { wing = new Node3D { TopLevel = true }; AddChild(wing); wing.AddChild(new MeshInstance3D { Mesh = Crafts.Glider() }); }
        wing.Visible = true; var c = (MeshInstance3D)wing.GetChild(0); c.SetInstanceShaderParameter("lit", Furniture.LightAt(W, Position + Vector3.Up * 2)); float o = .25f + .75f * wingOpen; wing.GlobalTransform = new Transform3D(new Basis(Vector3.Up, Yaw) * new Basis(Vector3.Right, Pitch * .55f) * Basis.FromScale(new(o, 1, .6f + .4f * o)), Position + new Vector3(0, 1.35f, 0));
    }
    void UpdateCam(float dt, float hs)
    {
        Wings(dt);
        stepOff = Mathf.Lerp(stepOff, 0, 1 - MathF.Exp(-13 * dt)); land = Mathf.Lerp(land, 0, 1 - MathF.Exp(-9 * dt)); Swing = Math.Max(0, Swing - dt * 4.2f); float want = BaseFov * (Sprint ? (Fly ? 1.12f : 1.07f) : 1) * (HeadWater ? .93f : 1) * (Keys.Down("zoom") && !(G?.Hud.Busy ?? false) ? .28f : 1); fov = Mathf.Lerp(fov, want, 1 - MathF.Exp(-11 * dt)); Cam.Fov = fov; float b = Bob && View == 0 ? bobAmt : 0; var rot = new Basis(Vector3.Up, Yaw + (View == 2 ? Mathf.Pi : 0)) * new Basis(Vector3.Right, View == 2 ? -Pitch : Pitch); var e = Eye + rot.X * MathF.Sin(bob * 1.0f) * .035f * b + new Vector3(0, -MathF.Abs(MathF.Cos(bob * 1.0f)) * .05f * b - land, 0);
        if (View != 0) { float dist = Riding != null ? 6 : 4.2f; var back = rot.Z; for (float s = .3f; s < dist; s += .15f) if (Blocks.Opaque(W.Get(Fl(e + back * (s + .25f))))) { dist = s; break; } e += back * dist; }
        Cam.Transform = new(rot * new Basis(Vector3.Back, MathF.Sin(bob) * .0035f * b), e); Body.Visible = View != 0; Body.Tick(dt, hs);
    }
}
