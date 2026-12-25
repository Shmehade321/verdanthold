using Godot;
namespace Verdanthold;

/// <summary>Melts the separate tubes of a creature into one continuous skin with joint weights, so shoulders, hips and necks bend instead of showing seams.</summary>
public sealed class Skin
{
    struct Seg { public Vector3 A, D, S0, U0, S1, U1; public float L2, W0, H0, W1, H1; public Color T0, U; }
    sealed class Prim { public int Bone; public Seg[] S; public Vector3 Lo, Hi; public Loft.Piece P; public Transform3D X; }
    public const int Bones = 13; // body, head, tail, four upper limbs, four lower limbs, two wings
    public Transform3D[] Rest = new Transform3D[Bones]; public int Tris; ImporterMesh made; ArrayMesh mesh;
    public ArrayMesh Mesh { get { if (mesh == null) { mesh = made.GetMesh(); mesh.CustomAabb = mesh.GetAabb().Grow(.45f); made = null; } return mesh; } }

    static float Dist(in Seg s, Vector3 p, out float t)
    {
        var q = p - s.A; t = Math.Clamp(q.Dot(s.D) / s.L2, 0, 1); q -= s.D * t; float w = s.W0 + (s.W1 - s.W0) * t, h = s.H0 + (s.H1 - s.H0) * t; var sd = s.S0.Lerp(s.S1, t); var u = s.U0.Lerp(s.U1, t);
        float a = q.Dot(sd), b = q.Dot(u); float r2 = Math.Max(0, q.LengthSquared() - a * a - b * b); float m = Math.Min(w, h); a /= w; b /= h; float e = MathF.Sqrt(a * a + b * b + r2 / (m * m)); float g = MathF.Sqrt(a * a / (w * w) + b * b / (h * h) + r2 / (m * m * m * m)); return e < .2f ? (e - 1) * m : e * (e - 1) / Math.Max(1e-5f, g);
    }
    static float Dist(Prim p, Vector3 v) { float d = 9; foreach (ref readonly var s in p.S.AsSpan()) d = Math.Min(d, Dist(s, v, out _)); return d; }

    public static Skin Build(Rig r, float step, float k)
    {
        var sk = new Skin(); float sp = r.Human ? 1.05f : 0; // people are melted with arms and legs held apart
        sk.Rest[0] = Transform3D.Identity; sk.Rest[1] = new(Basis.Identity, r.HeadAt); sk.Rest[2] = new(Basis.Identity, r.TailAt);
        for (int i = 0; i < 4; i++) { bool f = i < 2; var at = f ? r.FrontAt : r.BackAt; if ((i & 1) == 1) at.X = -at.X; float q = (i & 1) == 0 ? 1 : -1; var x = new Transform3D(new Basis(Vector3.Back, r.Human ? q * (f ? sp : .10f) : 0), at); sk.Rest[3 + i] = x; sk.Rest[7 + i] = x * new Transform3D(Basis.Identity, new(0, -(f ? r.KneeF : r.KneeB), 0)); }
        for (int i = 0; i < 2; i++) { var at = r.WingAt; if (i == 1) at.X = -at.X; sk.Rest[11 + i] = new(Basis.Identity, at); }
        var prims = new List<Prim>(); var hard = new List<(Loft.Piece, int)>();
        void Take(Loft l, int bone, bool melt = true) { if (l == null) return; foreach (var pc in l.Pieces) { if (!melt || pc.Hard || pc.Big < step * 1.25f) { hard.Add((pc, bone)); continue; } var x = sk.Rest[bone]; var p = new Prim { Bone = bone, P = pc, X = x, S = new Seg[pc.Pt.Length - 1], Lo = Vector3.One * 99, Hi = Vector3.One * -99 }; for (int i = 0; i < p.S.Length; i++) { var a = pc.Pt[i]; var b = pc.Pt[i + 1]; var s = new Seg { A = x * a.p, D = x.Basis * (b.p - a.p), S0 = x.Basis * a.s, U0 = x.Basis * a.u, S1 = x.Basis * b.s, U1 = x.Basis * b.u, W0 = a.w, H0 = a.h, W1 = b.w, H1 = b.h }; s.L2 = Math.Max(1e-8f, s.D.LengthSquared()); p.S[i] = s; foreach (var e in new[] { a, b }) { var c = x * e.p; float m = Math.Max(e.w, e.h); p.Lo = p.Lo.Min(c - Vector3.One * m); p.Hi = p.Hi.Max(c + Vector3.One * m); } } prims.Add(p); } }
        Take(r.Body, 0); Take(r.Head, 1); Take(r.Tail, 2); for (int i = 0; i < 4; i++) { Take(i < 2 ? r.UpF : r.UpB, 3 + i); Take(i < 2 ? r.LoF : r.LoB, 7 + i); } if (r.Wing != null) for (int i = 0; i < 2; i++) Take(r.Wing, 11 + i, false);
        var lo = Vector3.One * 99; var hi = -lo; foreach (var p in prims) { lo = lo.Min(p.Lo); hi = hi.Max(p.Hi); } lo -= Vector3.One * step * 2.6f; hi += Vector3.One * step * 2.6f; int nx = (int)((hi.X - lo.X) / step) + 2, ny = (int)((hi.Y - lo.Y) / step) + 2, nz = (int)((hi.Z - lo.Z) / step) + 2; var g = new float[nx * ny * nz]; Array.Fill(g, 1f);
        foreach (var p in prims)
        {
            float kk = p.Bone == 1 && p.P.Big > .02f || p.Bone == 1 && r.Human ? k * (r.Human ? .4f : .3f) : k; var a = ((p.Lo - lo) - Vector3.One * (k + step)) / step; var b = ((p.Hi - lo) + Vector3.One * (k + step)) / step; int x0 = Math.Max(0, (int)a.X), y0 = Math.Max(0, (int)a.Y), z0 = Math.Max(0, (int)a.Z), x1 = Math.Min(nx - 1, (int)b.X + 1), y1 = Math.Min(ny - 1, (int)b.Y + 1), z1 = Math.Min(nz - 1, (int)b.Z + 1);
            for (int z = z0; z <= z1; z++) for (int y = y0; y <= y1; y++) for (int x = x0; x <= x1; x++) { float d = Dist(p, lo + new Vector3(x, y, z) * step); ref float o = ref g[(z * ny + y) * nx + x]; float h = Math.Max(kk - MathF.Abs(o - d), 0) / kk; o = Math.Min(o, d) - h * h * kk * .25f; }
        }
        var id = new int[g.Length]; var v = new List<Vector3>(); var ix = new List<int>(); int[] st = { 1, nx, nx * ny };
        for (int z = 0; z < nz - 1; z++) for (int y = 0; y < ny - 1; y++) for (int x = 0; x < nx - 1; x++)
                {
                    int c = (z * ny + y) * nx + x; int m = 0; for (int i = 0; i < 8; i++) if (g[c + (i & 1) + (i >> 1 & 1) * nx + (i >> 2) * nx * ny] < 0) m |= 1 << i; id[c] = -1; if (m is 0 or 255) continue;
                    var s = Vector3.Zero; int n = 0; for (int e = 0; e < 3; e++) for (int i = 0; i < 8; i++) { if ((i >> e & 1) != 0) continue; int j = i | 1 << e; if (((m >> i ^ m >> j) & 1) == 0) continue; float da = g[c + (i & 1) + (i >> 1 & 1) * nx + (i >> 2) * nx * ny], db = g[c + (j & 1) + (j >> 1 & 1) * nx + (j >> 2) * nx * ny]; var q = new Vector3(i & 1, i >> 1 & 1, i >> 2); q[e] = da / (da - db); s += q; n++; }
                    id[c] = v.Count; v.Add(lo + (new Vector3(x, y, z) + s / n) * step);
                }
        for (int z = 1; z < nz - 1; z++) for (int y = 1; y < ny - 1; y++) for (int x = 1; x < nx - 1; x++) { int c = (z * ny + y) * nx + x; for (int e = 0; e < 3; e++) { bool i0 = g[c] < 0, i1 = g[c + st[e]] < 0; if (i0 == i1) continue; int b = st[(e + 1) % 3], d = st[(e + 2) % 3]; int q0 = id[c], q1 = id[c - b], q2 = id[c - b - d], q3 = id[c - d]; if (i0) { ix.Add(q0); ix.Add(q2); ix.Add(q1); ix.Add(q0); ix.Add(q3); ix.Add(q2); } else { ix.Add(q0); ix.Add(q1); ix.Add(q2); ix.Add(q0); ix.Add(q2); ix.Add(q3); } } }
        float Field(Vector3 p) { p = (p - lo) / step; int x = Math.Clamp((int)p.X, 0, nx - 2), y = Math.Clamp((int)p.Y, 0, ny - 2), z = Math.Clamp((int)p.Z, 0, nz - 2); float fx = Math.Clamp(p.X - x, 0, 1), fy = Math.Clamp(p.Y - y, 0, 1), fz = Math.Clamp(p.Z - z, 0, 1); int c = (z * ny + y) * nx + x; float L(int o) => (g[c + o] * (1 - fx) + g[c + o + 1] * fx) * (1 - fy) + (g[c + o + nx] * (1 - fx) + g[c + o + nx + 1] * fx) * fy; return L(0) * (1 - fz) + L(nx * ny) * fz; }
        int nv = v.Count; var nr = new List<Vector3>(nv); var col = new List<Color>(nv); var bi = new List<int>(nv * 4); var bw = new List<float>(nv * 4); var bd = new float[Bones]; Span<float> pw = stackalloc float[256]; float soft = Math.Max(k * 1.6f, step * 2.5f);
        for (int i = 0; i < nv; i++)
        {
            var p = v[i]; float e = step * .8f; var n = new Vector3(Field(p + new Vector3(e, 0, 0)) - Field(p - new Vector3(e, 0, 0)), Field(p + new Vector3(0, e, 0)) - Field(p - new Vector3(0, e, 0)), Field(p + new Vector3(0, 0, e)) - Field(p - new Vector3(0, 0, e))).Normalized(); nr.Add(n);
            Array.Fill(bd, 9); float best = 9; for (int j = 0; j < prims.Count; j++) { var q = prims[j]; float d = 9; if (p.X > q.Lo.X - .2f && p.Y > q.Lo.Y - .2f && p.Z > q.Lo.Z - .2f && p.X < q.Hi.X + .2f && p.Y < q.Hi.Y + .2f && p.Z < q.Hi.Z + .2f) d = Dist(q, p); pw[j] = d; best = Math.Min(best, d); bd[q.Bone] = Math.Min(bd[q.Bone], d); }
            var cs = new Color(0, 0, 0, 0); float tw = 0; for (int j = 0; j < prims.Count; j++) { float w = 1 - (pw[j] - best) / (step * .6f); if (w <= 0) continue; w *= w; var pc = prims[j].P; float up = Math.Clamp(-n.Y * .5f + .5f, 0, 1); cs += pc.Top.Lerp(pc.Under, MathF.Pow(up, 2.2f)) * w; tw += w; } col.Add(cs / tw); Weights(bd, best, soft, bi, bw);
        }
        foreach (var (pc, bone) in hard) { var x = sk.Rest[bone]; int b0 = v.Count; if (pc.Snap is { } off)
            {   // eyes, brows and mouths sit on the finished skin
                float my = pc.Pt.Average(q => q.p.Y), mz = pc.Pt.Average(q => q.p.Z); foreach (var q in pc.V) { var w = x * new Vector3(q.X, my, .2f); while (w.Z > x.Origin.Z && Field(w) > 0) w.Z -= .0015f; float cz = mz; float bd2 = 9; for (int j = 0; j < pc.Pt.Length - 1; j++) { var a = pc.Pt[j].p; var b = pc.Pt[j + 1].p; float t = MathF.Abs(b.X - a.X) < 1e-4f ? .5f : Math.Clamp((q.X - a.X) / (b.X - a.X), 0, 1); float dd = MathF.Abs(a.X + (b.X - a.X) * t - q.X); if (dd < bd2) { bd2 = dd; cz = a.Z + (b.Z - a.Z) * t; } } v.Add(x * q + new Vector3(0, 0, w.Z - x.Origin.Z - cz + off)); }
            }
            else if (pc.Side)
            {   // an eye: move it along x until a third of it shows
                var c = Vector3.Zero; foreach (var q in pc.V) c += q; c = x * (c / pc.V.Length); float sg = MathF.Sign(c.X - x.Origin.X), o = .3f; while (o > 0 && Field(new(x.Origin.X + sg * o, c.Y, c.Z)) > 0) o -= .001f; var mv = new Vector3(x.Origin.X + sg * (o - pc.Big * .35f) - c.X, 0, 0); foreach (var q in pc.V) v.Add(x * q + mv);
            }
            else foreach (var q in pc.V) v.Add(x * q); foreach (var q in pc.N) nr.Add((x.Basis * q).Normalized()); col.AddRange(pc.C); foreach (var q in pc.Ix) ix.Add(b0 + q); for (int i = 0; i < pc.V.Length; i++) { bi.Add(bone); bi.Add(0); bi.Add(0); bi.Add(0); bw.Add(1); bw.Add(0); bw.Add(0); bw.Add(0); } }
        var cu = new float[v.Count * 3]; for (int i = 0; i < v.Count; i++) { cu[i * 3] = v[i].X; cu[i * 3 + 1] = v[i].Y; cu[i * 3 + 2] = v[i].Z; }
        var a2 = new Godot.Collections.Array(); a2.Resize((int)Godot.Mesh.ArrayType.Max); a2[(int)Godot.Mesh.ArrayType.Vertex] = v.ToArray(); a2[(int)Godot.Mesh.ArrayType.Normal] = nr.ToArray(); a2[(int)Godot.Mesh.ArrayType.Color] = col.ToArray(); a2[(int)Godot.Mesh.ArrayType.Bones] = bi.ToArray(); a2[(int)Godot.Mesh.ArrayType.Weights] = bw.ToArray(); a2[(int)Godot.Mesh.ArrayType.Custom0] = cu; a2[(int)Godot.Mesh.ArrayType.Index] = ix.ToArray(); sk.made = new ImporterMesh(); sk.made.AddSurface(Godot.Mesh.PrimitiveType.Triangles, a2, null, null, null, "", (ulong)Godot.Mesh.ArrayCustomFormat.RgbFloat << (int)Godot.Mesh.ArrayFormat.FormatCustom0Shift); sk.made.GenerateLods(60, -1, new Godot.Collections.Array()); sk.Tris = ix.Count / 3; return sk;
    }
    static void Weights(float[] bd, float best, float soft, List<int> bi, List<float> bw)
    {
        Span<int> t = stackalloc int[4]; Span<float> w = stackalloc float[4]; float sum = 0; for (int s = 0; s < 4; s++) { int m = -1; float d = 9; for (int b = 0; b < Bones; b++) { bool used = false; for (int q = 0; q < s; q++) used |= t[q] == b; if (!used && bd[b] < d) { d = bd[b]; m = b; } } if (m < 0) { t[s] = 0; w[s] = 0; continue; } t[s] = m; float x = Math.Max(0, 1 - (d - best) / soft); w[s] = x * x * (3 - 2 * x); sum += w[s]; }
        for (int s = 0; s < 4; s++) { bi.Add(t[s]); bw.Add(w[s] / sum); }
    }
}
