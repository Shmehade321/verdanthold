using Godot;
namespace Verdanthold;

/// <summary>Small particles drawn as one batch: block chips, splashes, dust, smoke, sparks and torch flames.</summary>
public sealed partial class Fx : Node3D
{
    struct P { public Vector3 Pos, Vel; public float Life, Max, Size, Grav, Drag; public Color C; public byte Kind; } const int N = 2400; readonly P[] p = new P[N]; int next; MultiMesh mm; readonly Random r = new(3); World w; float[] buf = new float[N * 16]; public int Alive; public float Scale = 1;
    public override void _Ready()
    {
        var q = new QuadMesh { Size = Vector2.One }; mm = new MultiMesh { TransformFormat = MultiMesh.TransformFormatEnum.Transform3D, UseColors = true, Mesh = q, InstanceCount = N }; var m = new ShaderMaterial { Shader = Mats.Sh("particle") }; var i = new MultiMeshInstance3D { Multimesh = mm, MaterialOverride = m, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off, CustomAabb = new Aabb(new(-1e5f, -1e4f, -1e5f), new(2e5f, 2e4f, 2e5f)) }; AddChild(i); mm.VisibleInstanceCount = 0;
    }
    MultiMeshInstance3D rays; Vector3 rayAt = new(1e9f, 0, 0);
    /// <summary>Shafts of light and drifting specks while the camera is under open water.</summary>
    public void Sea(bool on, Vector3 cam, World world, float sky, float dt)
    {
        if (on && rays == null) { var q = new QuadMesh { Size = Vector2.One }; var mm2 = new MultiMesh { TransformFormat = MultiMesh.TransformFormatEnum.Transform3D, Mesh = q, InstanceCount = 48 }; rays = new MultiMeshInstance3D { Multimesh = mm2, MaterialOverride = new ShaderMaterial { Shader = Mats.Sh("ray") }, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off, CustomAabb = new Aabb(new(-1e5f, -1e4f, -1e5f), new(2e5f, 2e4f, 2e5f)) }; AddChild(rays); }
        if (rays != null) rays.Visible = on && sky > .1f; if (!on) return; var g = new Vector3(MathF.Floor(cam.X / 8) * 8, 0, MathF.Floor(cam.Z / 8) * 8);
        if (g != rayAt) { rayAt = g; int n = 0; for (int z = -3; z <= 3 && n < 48; z++) for (int x = -3; x <= 3 && n < 48; x++) { int cx = (int)g.X + x * 8, cz = (int)g.Z + z * 8; var p = new Vector3(cx + Hash.F(cx, cz, 1) * 8, 63.9f, cz + Hash.F(cx, cz, 2) * 8); bool open = world.Get(Mathf.FloorToInt(p.X), 63, Mathf.FloorToInt(p.Z)) >> 4 == Blocks.Water && world.Get(Mathf.FloorToInt(p.X), 64, Mathf.FloorToInt(p.Z)) == 0; rays.Multimesh.SetInstanceTransform(n++, new(Basis.Identity, open ? p : new Vector3(0, -900, 0))); } }
        if (R() < dt * 26 * Scale) { var p = cam + Rv() * 7; if (world.Get(Mathf.FloorToInt(p.X), Mathf.FloorToInt(p.Y), Mathf.FloorToInt(p.Z)) >> 4 == Blocks.Water) Add(p, Rv() * .12f, 5, .012f + R() * .012f, new(.55f, .75f, .7f, .5f), 0, .1f, 1); }
    }
    void Add(Vector3 pos, Vector3 vel, float life, float size, Color c, float grav = 14, float drag = .8f, byte kind = 0) { ref var q = ref p[next]; next = (next + 1) % N; q = new P { Pos = pos, Vel = vel, Life = life, Max = life, Size = size, C = c, Grav = grav, Drag = drag, Kind = kind }; }
    float R() => r.NextSingle(); Vector3 Rv() => new(R() * 2 - 1, R() * 2 - 1, R() * 2 - 1);
    static Color Lit(World w, Vector3 p, Color c) { var l = Furniture.LightAt(w, p); float d = Math.Max(.05f, w.G == null ? 1 : w.G.Sky.SunDir.Y > 0 ? 1 : .15f); float s = l.X * l.X * d; return new(c.R * Math.Min(1.1f, s + l.Y), c.G * Math.Min(1.1f, s + l.Z), c.B * Math.Min(1.1f, s + l.W)); }
    public void Break(Vector3I c, ushort b, World w) { this.w = w; if (b == 0 || Blocks.All[b >> 4].Flags.HasFlag(BF.Hidden)) return; var col = Lit(w, (Vector3)c + Vector3.One * .5f, Mats.AvgOf(Blocks.All[b >> 4])); int n = (int)(26 * Scale); for (int i = 0; i < n; i++) { float k = .7f + R() * .5f; Add((Vector3)c + new Vector3(R(), R(), R()), Rv() * 1.6f + new Vector3(0, 1.6f, 0), .4f + R() * .55f, .05f + R() * .07f, new(col.R * k, col.G * k, col.B * k)); } }
    public void Land(Vector3 pos, World w) { ushort b = w.Get(Mathf.FloorToInt(pos.X), Mathf.FloorToInt(pos.Y - .1f), Mathf.FloorToInt(pos.Z)); if (b == 0) return; var col = Lit(w, pos + Vector3.Up * .3f, Mats.AvgOf(Blocks.All[b >> 4])); for (int i = 0; i < 14; i++) { float a = R() * 6.28f; Add(pos + new Vector3(MathF.Cos(a) * .3f, .05f, MathF.Sin(a) * .3f), new(MathF.Cos(a) * 1.4f, .7f + R(), MathF.Sin(a) * 1.4f), .5f, .06f, col); } }
    public void Splash(Vector3 pos, int n) { for (int i = 0; i < n; i++) { float a = R() * 6.28f; Add(pos + new Vector3(MathF.Cos(a) * .3f, .5f, MathF.Sin(a) * .3f), new(MathF.Cos(a) * R() * 2, 2.5f + R() * 2.5f, MathF.Sin(a) * R() * 2), .7f, .05f + R() * .05f, new(.75f, .86f, .92f, .8f), 11, .8f, 1); } }
    public void Smoke(Vector3 pos, float size, float grey = .3f) => Add(pos + Rv() * .06f, new((R() - .5f) * .2f, .5f + R() * .4f, (R() - .5f) * .2f), 1.6f + R(), size, new(grey, grey, grey, .35f), -.2f, .4f, 2);
    public void Flame(Vector3 pos, float size) => Add(pos + Rv() * size * .3f, new(0, .5f + R() * .5f, 0), .35f + R() * .25f, size, new(1, .55f + R() * .25f, .16f, .9f), -1, .5f, 3);
    public void Boom(Vector3 pos) { for (int i = 0; i < 60; i++) Add(pos + Rv() * 1.2f, Rv() * 7, .5f + R() * .5f, .5f + R() * .8f, new(1, .5f, .15f, .9f), 0, 3, 3); for (int i = 0; i < 70; i++) { float g = .1f + R() * .25f; Add(pos + Rv() * 2, Rv() * 5, 1.4f + R() * 1.6f, 1 + R() * 1.6f, new(g, g, g, .6f), -.6f, 2.2f, 2); } }
    public void Sparkle(Vector3 c) { for (int i = 0; i < 18; i++) Add(c + Rv() * .6f, Rv() * .4f + Vector3.Up * .3f, .8f + R() * .5f, .05f, new(.5f, 1f, .35f, 1), 0, 1, 3); }
    sealed class Rock { public Vector3 Pos, Vel; public float Life, Spark; public Audio A; } readonly List<Rock> rocks = new(); static readonly Color[] glow = { new(1f, .25f, .18f), new(.3f, .6f, 1f), new(.35f, 1f, .4f), new(1f, .75f, .2f), new(1f, .4f, .9f), new(.9f, .95f, 1f), new(.65f, .35f, 1f) };
    /// <summary>A firework: climbs with a trail of sparks, then opens in one of a few shapes.</summary>
    public void Rocket(Vector3 pos, Vector3 vel, float life, Audio a) { if (rocks.Count > 24) return; rocks.Add(new Rock { Pos = pos, Vel = vel + Rv() * .9f, Life = life * (.85f + R() * .3f), A = a }); a?.Play("fuse", pos, .5f, 1.6f); }
    void Rockets(float dt)
    {
        for (int i = rocks.Count - 1; i >= 0; i--)
        {
            var k = rocks[i]; k.Life -= dt; k.Vel += Vector3.Down * 3 * dt; k.Pos += k.Vel * dt; for (k.Spark += dt * 70; k.Spark > 1; k.Spark--) Add(k.Pos + Rv() * .06f, -k.Vel * .12f + Rv() * .7f, .35f + R() * .5f, .10f, new(1, .72f, .3f, 1), 3, 1, 3); if (k.Life > 0) continue; rocks.RemoveAt(i); if (k.Vel.Y < 0) continue; Burst(k.Pos); k.A?.Play("boom", k.Pos, .55f, 1.7f);
        }
    }
    void Burst(Vector3 c)
    {
        var a = glow[r.Next(glow.Length)]; var b = glow[r.Next(glow.Length)]; int kind = r.Next(4), n = (int)(260 * Math.Max(.6f, Scale)); var ax = Rv().Normalized(); for (int i = 0; i < n; i++)
        {
            float t = (i + .5f) / n, y = 1 - 2 * t, q = MathF.Sqrt(1 - y * y), an = i * 2.39996f; var d = new Vector3(MathF.Cos(an) * q, y, MathF.Sin(an) * q); float sp = 9; if (kind == 1) sp = i % 3 == 0 ? 4.5f : 9.5f; else if (kind == 2) { d = (d - ax * d.Dot(ax)).Normalized() + ax * d.Y * .05f; sp = i % 2 == 0 ? 10 : 6; } else if (kind == 3) sp = 5 + 6 * MathF.Pow(MathF.Abs(MathF.Sin(an * 2.5f)), 2);
            var col = (kind == 1 ? i % 3 == 0 : i % 2 == 0 && kind != 0) ? b : a; Add(c, d * sp * (.94f + R() * .12f), 1.3f + R() * .9f, .24f, new(col.R * 1.6f, col.G * 1.6f, col.B * 1.6f, 1), 2.2f, 1.5f, 3);
        }
    }
    public void Bubble(Vector3 c) => Add(c + Rv() * .2f, new(0, 1 + R(), 0), 1, .03f + R() * .03f, new(.8f, .95f, 1, .6f), -1, .5f, 1);
    public void Tick(float dt, World world, Camera3D cam)
    {
        w = world; Rockets(dt); int n = 0; var cb = cam.GlobalBasis; for (int i = 0; i < N; i++)
        {
            ref var q = ref p[i]; if (q.Life <= 0) continue; q.Life -= dt; if (q.Life <= 0) continue; q.Vel.Y -= q.Grav * dt; q.Vel *= MathF.Exp(-q.Drag * dt); var np = q.Pos + q.Vel * dt; if (q.Kind < 2 && w != null) { ushort b = w.Get(Mathf.FloorToInt(np.X), Mathf.FloorToInt(np.Y), Mathf.FloorToInt(np.Z)); if (Blocks.Opaque(b)) { q.Vel = new(q.Vel.X * .4f, 0, q.Vel.Z * .4f); np = q.Pos; if (q.Kind == 1) q.Life = 0; } } q.Pos = np;
            float t = q.Life / q.Max, s = q.Size * (q.Kind == 2 ? 1.6f - t : q.Kind == 3 ? t : Math.Min(1, t * 3)); int o = n * 16; var x = cb.X * s; var y = cb.Y * s; var z = cb.Z; buf[o] = x.X; buf[o + 1] = y.X; buf[o + 2] = z.X; buf[o + 3] = np.X; buf[o + 4] = x.Y; buf[o + 5] = y.Y; buf[o + 6] = z.Y; buf[o + 7] = np.Y; buf[o + 8] = x.Z; buf[o + 9] = y.Z; buf[o + 10] = z.Z; buf[o + 11] = np.Z; buf[o + 12] = q.C.R; buf[o + 13] = q.C.G; buf[o + 14] = q.C.B; buf[o + 15] = q.Kind + Math.Clamp(q.C.A * (q.Kind == 2 ? t : 1), 0, .99f); n++;
        }
        if (n > 0) RenderingServer.MultimeshSetBuffer(mm.GetRid(), buf); mm.VisibleInstanceCount = n; Alive = n;
    }
}
