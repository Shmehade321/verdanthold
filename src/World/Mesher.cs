using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using Godot;
namespace Verdanthold;

public sealed class SurfData { public byte[] V, A; public int[] Idx32; public byte[] I; public int Verts, Indices; public Vector3 Min, Max; }
public sealed class MeshResult { public Column Col; public int S, Rev, Lod; public SurfData Opaque, Leaves, Glass, Water, Fuzz, Shadow, LeafShadow; public ulong Conn; public bool SkyLit; public double Ms; }

sealed class Buf
{
    public byte[] V = new byte[1 << 16], A = new byte[1 << 16]; public int N, Stride; Vector3 mn, mx; public Buf(int attr) { Stride = attr; }
    public void Reset() { N = 0; mn = new(1e9f, 1e9f, 1e9f); mx = -mn; }
    [MethodImpl(MethodImplOptions.AggressiveInlining)] public void Vtx(float x, float y, float z, uint c0, uint c1)
    {
        int v = N * 12, a = N * Stride; if (v + 12 > V.Length) Array.Resize(ref V, V.Length * 2); if (a + Stride > A.Length) Array.Resize(ref A, A.Length * 2); ref byte p = ref V[v]; Unsafe.WriteUnaligned(ref p, x); Unsafe.WriteUnaligned(ref Unsafe.Add(ref p, 4), y); Unsafe.WriteUnaligned(ref Unsafe.Add(ref p, 8), z);
        ref byte q = ref A[a + Stride - 8]; Unsafe.WriteUnaligned(ref q, c0); Unsafe.WriteUnaligned(ref Unsafe.Add(ref q, 4), c1); N++; if (x < mn.X) mn.X = x; if (y < mn.Y) mn.Y = y; if (z < mn.Z) mn.Z = z; if (x > mx.X) mx.X = x; if (y > mx.Y) mx.Y = y; if (z > mx.Z) mx.Z = z;
    }
    public void Pos(float x, float y, float z)
    {
        int v = N * 12; if (v + 12 > V.Length) Array.Resize(ref V, V.Length * 2); ref byte p = ref V[v]; Unsafe.WriteUnaligned(ref p, x); Unsafe.WriteUnaligned(ref Unsafe.Add(ref p, 4), y); Unsafe.WriteUnaligned(ref Unsafe.Add(ref p, 8), z);
        N++; if (x < mn.X) mn.X = x; if (y < mn.Y) mn.Y = y; if (z < mn.Z) mn.Z = z; if (x > mx.X) mx.X = x; if (y > mx.Y) mx.Y = y; if (z > mx.Z) mx.Z = z;
    }
    /// <summary>Takes over the positions of another buffer from one vertex on.</summary>
    public void Copy(Buf o, int from) { var f = MemoryMarshal.Cast<byte, float>(o.V.AsSpan(from * 12, (o.N - from) * 12)); for (int i = 0; i < f.Length; i += 3) Pos(f[i], f[i + 1], f[i + 2]); }
    public void Uv(float u, float v) { ref byte q = ref A[(N - 1) * Stride]; Unsafe.WriteUnaligned(ref q, u); Unsafe.WriteUnaligned(ref Unsafe.Add(ref q, 4), v); }
    public SurfData Take()
    {
        if (N == 0) return null; int quads = N / 4; var d = new SurfData { V = V.AsSpan(0, N * 12).ToArray(), A = A.AsSpan(0, N * Stride).ToArray(), Verts = N, Indices = quads * 6, Min = mn, Max = mx };
        if (N <= 65535) { d.I = new byte[quads * 12]; var s = MemoryMarshal.Cast<byte, ushort>(d.I.AsSpan()); for (int i = 0, k = 0, v = 0; i < quads; i++, v += 4) { s[k++] = (ushort)v; s[k++] = (ushort)(v + 1); s[k++] = (ushort)(v + 2); s[k++] = (ushort)v; s[k++] = (ushort)(v + 2); s[k++] = (ushort)(v + 3); } }
        else { d.I = new byte[quads * 24]; var s = MemoryMarshal.Cast<byte, int>(d.I.AsSpan()); for (int i = 0, k = 0, v = 0; i < quads; i++, v += 4) { s[k++] = v; s[k++] = v + 1; s[k++] = v + 2; s[k++] = v; s[k++] = v + 2; s[k++] = v + 3; } }
        return d;
    }
}

/// <summary>Builds the triangles for one section from a padded copy of its blocks and light.</summary>
public sealed class Mesher
{
    [ThreadStatic] static Mesher inst; public static Mesher Inst => inst ??= new();
    const int P = 34, PP = P * P; readonly ushort[] b = new ushort[P * PP], l = new ushort[P * PP]; readonly byte[] tint = new byte[PP]; readonly Buf op = new(8), lv = new(16), gl = new(8), wa = new(8), fz = new(16), sh = new(0), ls = new(0); readonly uint[] sunny = new uint[32], leafy = new uint[32];
    struct Cell { public uint C0, L0, L1, L2, L3, Ao; } readonly Cell[] mask = new Cell[1024];
    static readonly uint[] spread = new uint[65536]; static readonly byte[][] norm = new byte[9][];
    static Mesher() { for (int i = 0; i < 65536; i++) spread[i] = (uint)(i >> 12 | (i >> 8 & 15) << 8 | (i >> 4 & 15) << 16 | (i & 15) << 24); for (int c = 1; c <= 8; c++) { norm[c] = new byte[256]; for (int v = 0; v < 256; v++) norm[c][v] = (byte)Math.Min(255, v * 17 / c); } norm[0] = new byte[256]; }
    [MethodImpl(MethodImplOptions.AggressiveInlining)] static uint Nm(uint s, int c) { var t = norm[c]; return t[s & 255] | (uint)t[s >> 8 & 255] << 8 | (uint)t[s >> 16 & 255] << 16 | (uint)t[s >> 24] << 24; }
    static readonly int[] Dir = { 1, -1, PP, -PP, P, -P };
    // for each face: the two in-plane axes, chosen so quads wind clockwise seen from outside
    static readonly int[] UA = { P, P, 1, 1, 1, 1 }, VA = { PP, PP, P, P, PP, PP };

    public bool Fancy = true;
    public MeshResult Build(Column[] n, int s, int lod, int rev)
    {
        long t0 = System.Diagnostics.Stopwatch.GetTimestamp(); var c = n[4]; var r = new MeshResult { Col = c, S = s, Rev = rev, Lod = lod }; var me = c.Sec[s]; op.Reset(); lv.Reset(); gl.Reset(); wa.Reset(); fz.Reset();
        if (me.Blocks == null && (me.Fill == 0 || Blocks.Opaque(me.Fill) && Buried(n, s))) { r.Conn = me.Fill == 0 ? ulong.MaxValue : 0; r.SkyLit = me.LightFill >= 0x1000; return r; }
        Snapshot(n, s); sh.Reset(); ls.Reset(); Cubes(); Special(lod, c, s); r.Shadow = sh.Take(); r.LeafShadow = ls.Take(); r.Opaque = op.Take(); r.Leaves = lv.Take(); r.Glass = gl.Take(); r.Water = wa.Take(); r.Fuzz = fz.Take(); r.Conn = Connect(); r.SkyLit = false; for (int i = 0; i < l.Length; i += 3) if (l[i] >= 0x1000) { r.SkyLit = true; break; }
        r.Ms = System.Diagnostics.Stopwatch.GetElapsedTime(t0).TotalMilliseconds; return r;
    }
    public int ShadowPoints => sh.N + ls.N;
    /// <summary>One loose block, lit evenly, for the hand, icons and falling blocks.</summary>
    public MeshResult Single(ushort q, ushort light, byte tn)
    {
        op.Reset(); lv.Reset(); gl.Reset(); wa.Reset(); fz.Reset(); sh.Reset(); ls.Reset(); Array.Clear(b); Array.Fill(l, light); Array.Fill(tint, tn); b[PP + P + 1] = q; if (Blocks.Sh(q) == Shape.Door) b[PP * 2 + P + 1] = (ushort)(q | 8); bool f = Fancy; Fancy = false; Cubes(); Special(0, one, 0); Fancy = f; return new MeshResult { Opaque = op.Take(), Leaves = lv.Take(), Glass = gl.Take(), Water = wa.Take() };
    }
    static readonly Column one = new(0, 0);
    static bool Buried(Column[] n, int s) { bool O(Section q) => q.Blocks == null && Blocks.Opaque(q.Fill); return s > 0 && s < 7 && O(n[4].Sec[s - 1]) && O(n[4].Sec[s + 1]) && O(n[1].Sec[s]) && O(n[3].Sec[s]) && O(n[5].Sec[s]) && O(n[7].Sec[s]); }
    void Snapshot(Column[] n, int s)
    {
        for (int y = -1; y <= 32; y++)
        {
            int wy = s * 32 + y; for (int cz = 0; cz < 3; cz++) for (int cx = 0; cx < 3; cx++)
                {
                    int z0 = cz == 0 ? 31 : 0, z1 = cz == 2 ? 1 : 32, x0 = cx == 0 ? 31 : 0, x1 = cx == 2 ? 1 : 32, len = x1 - x0; int bx = (cx - 1) * 32 + 1 + x0; var col = n[cz * 3 + cx]; Section q = (uint)wy < 256 ? col.Sec[wy >> 5] : null;
                    ushort fb = q == null ? (wy < 0 ? (ushort)(Blocks.Bedrock << 4) : (ushort)0) : q.Fill, fl = q == null ? (wy < 0 ? (ushort)0 : (ushort)0xF000) : q.LightFill; var qb = q?.Blocks; var ql = q?.Light;
                    for (int z = z0; z < z1; z++) { int o = (y + 1) * PP + ((cz - 1) * 32 + 1 + z) * P + bx, i = (wy & 31) << 10 | z << 5 | x0; if (qb != null) Array.Copy(qb, i, b, o, len); else b.AsSpan(o, len).Fill(fb); if (ql != null) Array.Copy(ql, i, l, o, len); else l.AsSpan(o, len).Fill(fl); }
                    if (y == 0 && col.Tint != null) for (int z = z0; z < z1; z++) Array.Copy(col.Tint, z << 5 | x0, tint, ((cz - 1) * 32 + 1 + z) * P + bx, len);
                }
        }
    }
    /// <summary>Average light and occlusion at one corner of a face. f is the open cell in front of the face.</summary>
    [MethodImpl(MethodImplOptions.AggressiveInlining)] uint Corner(int f, int du, int dv, ref uint ao)
    {
        bool a = Blocks.Opaque(b[f + du]), d = Blocks.Opaque(b[f + dv]); uint sum = spread[l[f]]; int c = 1, k = 3; if (!a) { sum += spread[l[f + du]]; c++; } else k--; if (!d) { sum += spread[l[f + dv]]; c++; } else k--; if (a && d) k = 0; else { int e = f + du + dv; if (!Blocks.Opaque(b[e])) { sum += spread[l[e]]; c++; } else k--; }
        ao = ao << 8 | aoLut[k]; return Nm(sum, c);
    }
    static readonly byte[] aoLut = { 92, 150, 205, 255 };
    void Cubes()
    {
        for (int f = 0; f < 6; f++)
        {
            int nd = Dir[f], ua = UA[f], va = VA[f]; int na = Math.Abs(nd); bool side = f != 2 && f != 3;
            for (int s = 0; s < 32; s++)
            {
                int cnt = 0; int bs = (s + 1) * na; Array.Clear(mask); Array.Clear(sunny); Array.Clear(leafy); bool any = false, leaf = false;
                for (int v = 0; v < 32; v++) for (int u = 0; u < 32; u++)
                    {
                        int i = bs + (v + 1) * va + (u + 1) * ua; ushort q = b[i]; int j = i + nd; if ((Blocks.Flags[q >> 4] & BF.Cube) == 0) { if (q != 0 && f != 3 && Blocks.Shapes[q >> 4] == Shape.Leaves && !Blocks.Opaque(b[j]) && Blocks.Shapes[b[j] >> 4] != Shape.Leaves && (Blocks.Shapes[b[i - nd] >> 4] == Shape.Leaves && Blocks.Shapes[b[i - 2 * nd < 0 || i - 2 * nd >= b.Length ? i : i - 2 * nd] >> 4] == Shape.Leaves || (u * 7 + v * 13 + (u ^ v)) % 5 < 2)) { leafy[v] |= 1u << u; leaf = true; } continue; } if (Blocks.Opaque(b[j])) continue; var d = Blocks.All[q >> 4]; if (f != 3 && l[j] >= 0x1000) { sunny[v] |= 1u << u; any = true; }
                        int mat; uint rot = 0; if (d.Shape == Shape.Log) { int ax = q & 15; int fa = f >> 1; int la = ax == 1 ? 0 : ax == 2 ? 2 : 1; if (fa == la) mat = d.Top; else { mat = d.Side; rot = la == 1 ? 0u : (la == 0 ? (f >= 4 || f is 2 or 3 ? 1u : 0u) : (f < 2 ? 1u : 0u)); } } else mat = f == 2 ? d.Top : f == 3 ? d.Bottom : d.Side; if (q >> 4 == Blocks.LampSw && (q & 1) != 0) mat = d.Top;
                        uint ao = 0; ref var m = ref mask[v << 5 | u]; m.L0 = Corner(j, -ua, -va, ref ao); m.L1 = Corner(j, ua, -va, ref ao); m.L2 = Corner(j, ua, va, ref ao); m.L3 = Corner(j, -ua, va, ref ao); m.Ao = ao; uint tn = (d.Flags & BF.Biome) != 0 ? tint[i % PP] : 0u; m.C0 = (uint)mat & 255 | ((uint)mat >> 8 & 15 | (uint)f << 4 | rot << 7) << 8 | tn << 24 | 1u << 16; cnt++;
                    }
                if (leaf) Sunny(ls, leafy, f, s, .8f); if (cnt == 0) continue; if (any) Sunny(sh, sunny, f, s);
                for (int v = 0; v < 32; v++) for (int u = 0; u < 32;)
                    {
                        ref var m = ref mask[v << 5 | u]; if (m.C0 == 0) { u++; continue; } int w = 1, h = 1;
                        if (m.L0 == m.L1 && m.L1 == m.L2 && m.L2 == m.L3 && m.Ao == 0xFFFFFFFF)
                        {
                            while (u + w < 32 && Same(m, mask[v << 5 | u + w])) w++; for (; v + h < 32; h++) { bool ok = true; for (int k = 0; k < w; k++) if (!Same(m, mask[v + h << 5 | u + k])) { ok = false; break; } if (!ok) break; }
                        }
                        Quad(f, s, u, v, w, h, m); for (int y = 0; y < h; y++) for (int x = 0; x < w; x++) mask[v + y << 5 | u + x].C0 = 0; u += w;
                    }
            }
        }
    }
    /// <summary>Joins the faces the sun can reach into large plain ones, used only to cast shadows. Undersides and dark caves are left out: sun and moon stand above, and the shader keeps their light out of dark places. Leaves are set in, so that a tree does not darken its own outer leaves.</summary>
    static void Sunny(Buf t, uint[] m, int f, int s, float inset = 0)
    {
        float d = s + ((f & 1) == 0 ? 1 - inset : inset); bool rev = f is 1 or 3 or 4; for (int v = 0; v < 32; v++) while (m[v] != 0)
            {
                uint row = m[v]; int u = System.Numerics.BitOperations.TrailingZeroCount(row), w = System.Numerics.BitOperations.TrailingZeroCount(~(row >> u)); if (w > 32 - u) w = 32 - u; uint bits = (w == 32 ? uint.MaxValue : (1u << w) - 1) << u; int h = 1; m[v] &= ~bits; while (v + h < 32 && (m[v + h] & bits) == bits) { m[v + h] &= ~bits; h++; }
                for (int i = 0; i < 4; i++) { int k = (rev ? 4 - i : i) & 3; float cu = u + (k is 1 or 2 ? w : 0), cv = v + (k >= 2 ? h : 0); switch (f >> 1) { case 0: t.Pos(d, cv, cu); break; case 1: t.Pos(cu, d, cv); break; default: t.Pos(cu, cv, d); break; } }
            }
    }
    [MethodImpl(MethodImplOptions.AggressiveInlining)] static bool Same(in Cell a, in Cell b) => a.C0 == b.C0 && a.Ao == b.Ao && a.L0 == b.L0 && b.L0 == b.L1 && b.L1 == b.L2 && b.L2 == b.L3;
    void Quad(int f, int s, int u, int v, int w, int h, in Cell m)
    {
        float d = s + ((f & 1) == 0 ? 1 : 0); uint a0 = m.Ao >> 24, a1 = m.Ao >> 16 & 255, a2 = m.Ao >> 8 & 255, a3 = m.Ao & 255; uint c = m.C0 & 0xFF00FFFF;
        // corners in (u,v): 0 = low low, 1 = high low, 2 = high high, 3 = low high; split along the brighter diagonal
        bool rev = f is 1 or 3 or 4; long k0 = a0 + a2 + (m.L0 & 255) + (m.L2 & 255), k1 = a1 + a3 + (m.L1 & 255) + (m.L3 & 255); int st = k0 >= k1 ? 0 : 1;
        for (int i = 0; i < 4; i++) { int k = (rev ? 4 - i + st : i + st) & 3; float cu = u + (k is 1 or 2 ? w : 0), cv = v + (k >= 2 ? h : 0); uint a = k switch { 0 => a0, 1 => a1, 2 => a2, _ => a3 }, li = k switch { 0 => m.L0, 1 => m.L1, 2 => m.L2, _ => m.L3 }; switch (f >> 1) { case 0: op.Vtx(d, cv, cu, c | a << 16, li); break; case 1: op.Vtx(cu, d, cv, c | a << 16, li); break; default: op.Vtx(cu, cv, d, c | a << 16, li); break; } }
    }
    readonly uint[] cl = new uint[8]; readonly byte[] ca = new byte[8]; readonly Box[] boxes = new Box[40];
    void CellLight(int i)
    {
        for (int k = 0; k < 8; k++) { int dx = (k & 1) != 0 ? 1 : -1, dy = (k & 2) != 0 ? PP : -PP, dz = (k & 4) != 0 ? P : -P; uint sum = spread[l[i]]; int c = 1, o = 0; void A(int j, ref uint sm) { if (Blocks.Opaque(b[j])) o++; else { sm += spread[l[j]]; c++; } } A(i + dx, ref sum); A(i + dy, ref sum); A(i + dz, ref sum); A(i + dx + dy, ref sum); A(i + dx + dz, ref sum); A(i + dy + dz, ref sum); A(i + dx + dy + dz, ref sum); cl[k] = Nm(sum, c); ca[k] = (byte)(255 - Math.Max(0, o - 2) * 26); }
    }
    uint Tri(float x, float y, float z, out uint ao)
    {
        x = Math.Clamp(x, 0, 1); y = Math.Clamp(y, 0, 1); z = Math.Clamp(z, 0, 1); float s0 = 0, s1 = 0, s2 = 0, s3 = 0, a = 0; for (int k = 0; k < 8; k++) { float w = ((k & 1) != 0 ? x : 1 - x) * ((k & 2) != 0 ? y : 1 - y) * ((k & 4) != 0 ? z : 1 - z); uint q = cl[k]; s0 += (q & 255) * w; s1 += (q >> 8 & 255) * w; s2 += (q >> 16 & 255) * w; s3 += (q >> 24) * w; a += ca[k] * w; }
        ao = (uint)a; return (uint)s0 | (uint)s1 << 8 | (uint)s2 << 16 | (uint)s3 << 24;
    }
    static readonly (int f, int[] c)[] FaceV = { (0, new[] { 5, 7, 3, 1 }), (1, new[] { 0, 2, 6, 4 }), (2, new[] { 3, 7, 6, 2 }), (3, new[] { 4, 5, 1, 0 }), (4, new[] { 4, 6, 7, 5 }), (5, new[] { 1, 3, 2, 0 }) };
    void BoxFaces(Buf t, in Box q, int x, int y, int z, int i, BlockDef d, int mt, bool glass)
    {
        Span<float> e = stackalloc float[6] { q.X1, q.X0, q.Y1, q.Y0, q.Z1, q.Z0 };
        for (int f = 0; f < 6; f++)
        {
            float edge = (f & 1) == 0 ? 1 : 0; if (e[f] == edge) { ushort o = b[i + Dir[f]]; if (Blocks.Opaque(o)) continue; if (glass && (o >> 4 == b[i] >> 4 || Blocks.Sh(o) == Shape.Cube && Blocks.Has(o, BF.Glass))) continue; if (d.Shape is Shape.Slab or Shape.Column or Shape.Wall or Shape.Beam && o == b[i] && (d.Shape != Shape.Slab || f != 2 && f != 3)) continue; }
            int mat = q.Mat >= 0 ? q.Mat : mt >= 0 ? mt : d.Shape is Shape.Column or Shape.Beam ? ((f >> 1) == ((b[i] & 15) switch { 1 => 0, 2 => 2, _ => 1 }) ? d.Top : d.Side) : d.Shape is Shape.Slab or Shape.Stairs ? (f == 2 ? d.Top : f == 3 ? d.Bottom : d.Side) : d.Side; uint rot = q.Rot ? 1u : 0; if (d.Shape is Shape.Column && (b[i] & 15) != 0) rot = 1;
            uint c0 = (uint)mat & 255 | ((uint)mat >> 8 & 15 | (uint)f << 4 | rot << 7) << 8; foreach (int k in FaceV[f].c) { float px = (k & 1) != 0 ? q.X1 : q.X0, py = (k & 2) != 0 ? q.Y1 : q.Y0, pz = (k & 4) != 0 ? q.Z1 : q.Z0; uint li = Tri(px + Blocks.Face[f].X * .25f, py + Blocks.Face[f].Y * .25f, pz + Blocks.Face[f].Z * .25f, out var ao); t.Vtx(x + px, y + py, z + pz, c0 | ao << 16, li); }
        }
    }
    void Special(int lod, Column col, int s)
    {
        Span<ushort> nb = stackalloc ushort[6]; int wx0 = col.X * 32, wy0 = s * 32, wz0 = col.Z * 32;
        for (int y = 0; y < 32; y++) for (int z = 0; z < 32; z++) for (int x = 0; x < 32; x++)
                {
                    int i = (y + 1) * PP + (z + 1) * P + x + 1; ushort q = b[i]; if (q == 0) continue; int id = q >> 4; var sh = Blocks.Shapes[id];
                    if (sh == Shape.Cube && (Blocks.Flags[id] & BF.Opaque) != 0 || sh == Shape.Log) { if (Fancy && Mats.Plants > 0 && lod == 0 && (id == Blocks.Grass) && b[i + PP] == 0) Fuzz(x, y, z, i, wx0 + x, wz0 + z); else if (lod < 2 && b[i + PP] >> 4 == Blocks.Water && Blocks.Seabed(id)) SeaLife(col, x, y, z, i, id, wx0 + x, wy0 + y, wz0 + z); continue; }
                    if (sh is Shape.Light or Shape.Air) continue; var d = Blocks.All[id]; int was = op.N;
                    switch (sh)
                    {
                        case Shape.Water: WaterCell(wa, x, y, z, i, d, 0); break;
                        case Shape.Lava: WaterCell(op, x, y, z, i, d, d.Side); break;
                        case Shape.Leaves: Leaf(x, y, z, i, d, lod, wx0 + x, wy0 + y, wz0 + z); break;
                        case Shape.Cross: case Shape.Crop: Cross(x, y, z, i, d, q, lod, wx0 + x, wz0 + z); break;
                        case Shape.Vine: { int f = q & 3; float o = .08f; CellLight(i); var n = Blocks.Facing[f]; Vector3 c = new Vector3(x + .5f, y + .5f, z + .5f) + (Vector3)n * (.5f - o), u = new Vector3(-n.Z, 0, n.X) * .62f, v = new(0, .62f, 0); Card(lv, c - u - v, c + u - v, c + u + v, c - u + v, d.Leaf, -(Vector3)n * .8f + new Vector3(0, .5f, 0), 20, 230, Avg(i), .15f, .15f); break; }
                        case Shape.Lily: { var c = new Vector3(x + .5f, y + .02f, z + .5f); float a = Hash.F(wx0 + x, wz0 + z) * 6.28f; var u = new Vector3(MathF.Cos(a), 0, MathF.Sin(a)) * .62f; var v = new Vector3(-u.Z, 0, u.X); Card(lv, c - u - v, c + u - v, c + u + v, c - u + v, d.Leaf, Vector3.Up, 24, 255, l[i] == 0 ? 0 : Avg(i), 0, 0); break; }
                        default:
                            {
                                for (int f = 0; f < 6; f++) nb[f] = b[i + Dir[f]]; int n = Blocks.Boxes(q, nb, boxes, true); CellLight(i); bool glass = (d.Flags & BF.Glass) != 0;
                                if (d.Shape == Shape.Spike) { if (lod == 0) Spike(x, y, z, i, d, q, Hash.U(wx0 + x, wy0 + y, wz0 + z)); break; } if (d.Shape == Shape.Column && (q & 15) == 3) { Branch(x, y, z, i, d, lod == 0 ? 7 : lod == 1 ? 4 : 3); break; } if (d.Shape == Shape.Column) { Round(x, y, z, i, d, q, lod == 0 ? 1 : 2); break; }
                                for (int k = 0; k < n; k++) { bool gz = glass && boxes[k].Mat < 0; BoxFaces(gz ? gl : op, boxes[k], x, y, z, i, d, -1, gz); }
                                break;
                            }
                    }
                    if (op.N > was) { bool lit = l[i] >= 0x1000; for (int f = 0; f < 6 && !lit; f++) lit = l[i + Dir[f]] >= 0x1000; if (lit) this.sh.Copy(op, was); }
                }
    }
    /// <summary>Dripstone and crystals: a cluster of leaning six-sided points, standing on the floor or hanging from the roof.</summary>
    void Spike(int x, int y, int z, int i, BlockDef d, ushort q, uint h)
    {
        bool hang = (q & 1) != 0, gem = (d.R | d.G | d.B) > 0; int n = 3 + (int)(h % 3); uint li = Avg(i); for (int k = 0; k < n; k++)
        {
            uint g = h * (uint)(k * 7919 + 1) >> 7; float ang = k * 2.4f + (g & 15) * .05f, off = k == 0 ? .04f : .20f + (g >> 4 & 7) * .012f, hh = k == 0 ? .92f - (g & 7) * .03f : .34f + (g >> 7 & 15) * .02f, r = k == 0 ? (gem ? .12f : .17f) : (gem ? .07f : .10f), lean = k == 0 ? .05f : gem ? .30f : .08f; var o = new Vector3(.5f + MathF.Cos(ang) * off, 0, .5f + MathF.Sin(ang) * off); var tip = o + new Vector3(MathF.Cos(ang) * lean, hh, MathF.Sin(ang) * lean); var mid = gem ? o.Lerp(tip, .74f) : o.Lerp(tip, .45f); float rm = gem ? r * .95f : r * .55f;
            for (int s = 0; s < 6; s++)
            {
                float a0 = s * MathF.Tau / 6 + k, a1 = a0 + MathF.Tau / 6, am = (a0 + a1) / 2; var nn = new Vector3(MathF.Cos(am), hang ? -.25f : .25f, MathF.Sin(am)).Normalized(); int f = MathF.Abs(nn.X) > MathF.Abs(nn.Z) ? (nn.X > 0 ? 0 : 1) : nn.Z > 0 ? 4 : 5; int az = (int)MathF.Round(MathF.Atan2(nn.Z, nn.X) / MathF.Tau * 15 + 15) % 15, el = Math.Clamp((int)(MathF.Acos(nn.Y) / MathF.PI * 8), 0, 7); uint c0 = (uint)d.Side & 255 | ((uint)d.Side >> 8 & 15 | (uint)f << 4) << 8 | (uint)(136 + el * 15 + az) << 24;
                Vector3 D(float a) => new(MathF.Cos(a), 0, MathF.Sin(a)); void E(Vector3 v, uint ao) => op.Vtx(x + v.X, y + (hang ? 1 - v.Y : v.Y), z + v.Z, c0 | ao << 16, li); var A = o + D(a0) * r; var B = o + D(a1) * r; var C = mid + D(a1) * rm; var G = mid + D(a0) * rm; if (!hang) { E(A, 170); E(B, 170); E(C, 235); E(G, 235); E(G, 235); E(C, 235); E(tip, 255); E(tip, 255); } else { E(G, 235); E(C, 235); E(B, 170); E(A, 170); E(tip, 255); E(tip, 255); E(C, 235); E(G, 235); }
            }
        }
    }
    /// <summary>A limb: tapering tubes from the middle of the block towards every piece of the same tree it touches, corners included.</summary>
    void Branch(int x, int y, int z, int i, BlockDef d, int m)
    {
        bool W(int j) => b[j] >> 4 == d.Id; Span<Vector3I> to = stackalloc Vector3I[26]; int n = 0; for (int dy = -1; dy <= 1; dy++) for (int dz = -1; dz <= 1; dz++) for (int dx = -1; dx <= 1; dx++)
                { int k = (dx != 0 ? 1 : 0) + (dy != 0 ? 1 : 0) + (dz != 0 ? 1 : 0); if (k == 0 || !W(i + dx + dy * PP + dz * P)) continue; if (k > 1 && (dx != 0 && (dy | dz) != 0 && W(i + dy * PP + dz * P) || dy != 0 && (dx | dz) != 0 && W(i + dx + dz * P) || dz != 0 && (dx | dy) != 0 && W(i + dx + dy * PP) || k == 3 && (W(i + dx) || W(i + dy * PP) || W(i + dz * P)))) continue; to[n++] = new(dx, dy, dz); }
        if (n == 0) to[n++] = Vector3I.Up; bool slim = d.Key is "trunk_palm"; float r0 = slim ? .17f : d.Key == "cactus" ? .30f : n == 1 ? .15f : .21f; var o = new Vector3(.5f, .5f, .5f); Span<uint> li = stackalloc uint[14], ao = stackalloc uint[14]; for (int q = 0; q < n; q++)
        {
            bool trunk = (b[i + to[q].X + to[q].Y * PP + to[q].Z * P] & 15) != 3 && n > 0 && W(i + to[q].X + to[q].Y * PP + to[q].Z * P); var v = (Vector3)to[q]; var e = o + v * (trunk ? .75f : .5f); float r1 = slim ? .17f : d.Key == "cactus" ? .30f : trunk ? .30f : .19f; var ax = v.Normalized(); var s = (MathF.Abs(ax.Y) > .9f ? Vector3.Right : Vector3.Up).Cross(ax).Normalized(); var u = ax.Cross(s); bool flat = MathF.Abs(ax.Y) < .75f; var a = o - ax * .06f;
            for (int k = 0; k < m; k++) { float t = k * MathF.Tau / m; var dir = s * MathF.Cos(t) + u * MathF.Sin(t); var p0 = a + dir * r0; var p1 = o + v * .5f; li[k] = Tri(p0.X, p0.Y, p0.Z, out ao[k]); var c1 = p1.Clamp(Vector3.Zero, Vector3.One); li[k + m] = Tri(c1.X, c1.Y, c1.Z, out ao[k + m]); }
            for (int k = 0; k < m; k++)
            {
                int k1 = (k + 1) % m; float t0 = k * MathF.Tau / m, t1 = (k + 1) * MathF.Tau / m, tm = (t0 + t1) / 2; Vector3 D(float t) => s * MathF.Cos(t) + u * MathF.Sin(t); var nn = D(tm); var an = nn.Abs(); int f = an.X >= an.Y && an.X >= an.Z ? (nn.X > 0 ? 0 : 1) : an.Y >= an.Z ? (nn.Y > 0 ? 2 : 3) : nn.Z > 0 ? 4 : 5; uint rot = f < 2 ? flat ? 1u : 0 : f < 4 ? MathF.Abs(ax.X) > MathF.Abs(ax.Z) ? 1u : 0 : flat ? 1u : 0;
                int az = (int)MathF.Round(MathF.Atan2(nn.Z, nn.X) / MathF.Tau * 15 + 15) % 15, el = Math.Clamp((int)(MathF.Acos(Math.Clamp(nn.Y, -1, 1)) / MathF.PI * 8), 0, 7); uint c0 = (uint)d.Side & 255 | ((uint)d.Side >> 8 & 15 | (uint)f << 4 | rot << 7) << 8 | (uint)(136 + el * 15 + az) << 24;
                void E(Vector3 g, uint l0, uint a0) => op.Vtx(x + g.X, y + g.Y, z + g.Z, c0 | a0 << 16, l0); var A = a + D(t0) * r0; var B = a + D(t1) * r0; var C = e + D(t1) * r1; var G = e + D(t0) * r1; if ((B - A).Cross(C - B).Dot(nn) < 0) { E(A, li[k], ao[k]); E(B, li[k1], ao[k1]); E(C, li[k1 + m], ao[k1 + m]); E(G, li[k + m], ao[k + m]); } else { E(G, li[k + m], ao[k + m]); E(C, li[k1 + m], ao[k1 + m]); E(B, li[k1], ao[k1]); E(A, li[k], ao[k]); }
            }
        }
    }
    /// <summary>Columns and tree trunks are eight-sided.</summary>
    void Round(int x, int y, int z, int i, BlockDef d, ushort q, int step)
    {
        int ax = q & 15; bool trunk = d.Tab == "Wood" && d.Key.StartsWith("trunk"), flare = trunk && ax == 0 && Blocks.Opaque(b[i - PP]); bool fir = d.Key is "trunk_spruce" or "trunk_pine"; float r = fir ? .33f : trunk ? .43f : d.Tab == "Wood" ? .46f : .42f; int axisN = ax == 1 ? 1 : ax == 2 ? P : PP; bool capA = !(b[i + axisN] == q || Blocks.Opaque(b[i + axisN])), capB = !(b[i - axisN] == q || Blocks.Opaque(b[i - axisN]));
        for (int k = 0; k < 8; k += step)
        {
            float a0 = (step == 1 ? k + .5f : k - 1) * MathF.PI / 4, a1 = a0 + step * MathF.PI / 4, am = (a0 + a1) / 2; int f; float c = MathF.Cos(am), s = MathF.Sin(am); int near = MathF.Abs(c) >= MathF.Abs(s) - .001f ? (c > 0 ? 0 : 1) : (s > 0 ? 2 : 3); // side in the ring plane
            f = ax switch { 1 => near switch { 0 => 2, 1 => 3, 2 => 4, _ => 5 }, 2 => near switch { 0 => 0, 1 => 1, 2 => 2, _ => 3 }, _ => near switch { 0 => 0, 1 => 1, 2 => 4, _ => 5 } }; uint rot = ax == 0 ? 0u : 1u; if (ax == 2 && f >= 2) rot = 0;
            uint c0 = (uint)d.Side & 255 | ((uint)d.Side >> 8 & 15 | (uint)f << 4 | rot << 7) << 8 | (uint)(128 + (int)(am * 4 / MathF.PI + .01f) % 8) << 24;
            Vector3 V(float a, float t) { float r1 = flare && t < .5f ? r * 1.42f : r; float p = .5f + MathF.Cos(a) * r1, w = .5f + MathF.Sin(a) * r1; return ax switch { 1 => new(t, p, w), 2 => new(p, w, t), _ => new(p, t, w) }; }
            void E(Vector3 v) { uint li = Tri(v.X, v.Y, v.Z, out var ao); op.Vtx(x + v.X, y + v.Y, z + v.Z, c0 | ao << 16, li); }
            bool flip = ax != 0; if (flip) { E(V(a0, 0)); E(V(a0, 1)); E(V(a1, 1)); E(V(a1, 0)); } else { E(V(a1, 0)); E(V(a1, 1)); E(V(a0, 1)); E(V(a0, 0)); }
            if (k % 2 == 0) for (int e = 0; e < 2; e++) if (e == 0 ? capA : capB)
                    {   // each cap quad covers a quarter of the octagon
                        int cf = ax switch { 1 => 0, 2 => 4, _ => 2 } + e; uint save = c0; c0 = (uint)d.Top & 255 | ((uint)d.Top >> 8 & 15 | (uint)cf << 4) << 8; float t = 1 - e, a2 = step == 1 ? a1 + MathF.PI / 4 : a1; Vector3 m = ax switch { 1 => new(t, .5f, .5f), 2 => new(.5f, .5f, t), _ => new(.5f, t, .5f) }; bool fl = (e == 0) != (ax == 0); if (fl) { E(m); E(V(a0, t)); E(V(a1, t)); E(V(a2, t)); } else { E(m); E(V(a2, t)); E(V(a1, t)); E(V(a0, t)); } c0 = save;
                    }
        }
    }
    uint Avg(int i) { uint s = spread[l[i]]; int c = 1; for (int d = 0; d < 6; d++) if ((uint)(i + Dir[d]) < (uint)b.Length && !Blocks.Opaque(b[i + Dir[d]])) { s += spread[l[i + Dir[d]]]; c++; } return Nm(s, c); }
    /// <summary>One textured card. The integer part of u carries the biome tint and the integer part of v the shade.</summary>
    static void Card(Buf t, Vector3 a, Vector3 b, Vector3 c, Vector3 d, int tex, Vector3 n, int tint, int shade, uint light, float swLow, float swHigh)
    {
        n = n.Normalized(); uint c0 = (uint)tex | (uint)((n.X * .5f + .5f) * 255) << 8 | (uint)((n.Z * .5f + .5f) * 255) << 16; uint lo = c0 | (uint)(swLow * 255) << 24, hi = c0 | (uint)(swHigh * 255) << 24; float U = tint * 2, W = (shade >> 3) * 2;
        t.Vtx(a.X, a.Y, a.Z, lo, light); t.Uv(U, W + 1); t.Vtx(d.X, d.Y, d.Z, hi, light); t.Uv(U, W); t.Vtx(c.X, c.Y, c.Z, hi, light); t.Uv(U + 1, W); t.Vtx(b.X, b.Y, b.Z, lo, light); t.Uv(U + 1, W + 1);
    }
    static readonly int Spruce = Blocks.ByKey["leaves_spruce"].Leaf, Pine = Blocks.ByKey["leaves_pine"].Leaf;
    void Leaf(int x, int y, int z, int i, BlockDef d, int lod, int wx, int wy, int wz)
    {
        Vector3 n = Vector3.Zero; int open = 0, solidN = 0; for (int f = 0; f < 6; f++) { ushort o = b[i + Dir[f]]; if (Blocks.Sh(o) != Shape.Leaves && !Blocks.Opaque(o)) { n += Blocks.Face[f]; open++; } else solidN++; }
        if (open == 0) return; n.Y += .55f; uint h = Hash.U(wx, wy, wz); int cards = lod == 0 ? 3 : lod == 1 ? 2 : 1; float sz = d.LeafSize * (lod == 0 ? 1 : lod == 1 ? 1.14f : 1.35f) * .5f; uint li = Avg(i); int shade = 175 + (int)(h >> 24) * 80 / 256; int ti = tint[(z + 1) * P + x + 1]; var o0 = new Vector3(x + .5f + ((h & 15) - 7.5f) * .018f, y + .5f + ((h >> 4 & 15) - 7.5f) * .018f, z + .5f + ((h >> 8 & 15) - 7.5f) * .018f); if (d.LeafSize > 2)
        {   // a palm crown: fronds that rise, arch and hang
            int nf = lod == 0 ? 11 : lod == 1 ? 8 : 6; var o1 = new Vector3(x + .5f, y + .05f, z + .5f); for (int k = 0; k < nf; k++)
            {
                uint g = Hash.U(wx, wy, wz, k); float a = k * MathF.Tau / nf + (g & 15) * .05f, len = 4.6f + (g >> 4 & 15) * .07f, rise = .7f + (k % 3) * .42f; var f = new Vector3(MathF.Cos(a), 0, MathF.Sin(a)); var side = new Vector3(-f.Z, 0, f.X) * .95f; Vector3 p1 = o1, p2 = o1 + f * len * .5f + new Vector3(0, rise, 0), p3 = o1 + f * len + new Vector3(0, rise - 1.9f + (k % 3) * .25f, 0); int sh = 190 + (int)(g >> 8 & 63); var nn = f * .5f + Vector3.Up;
                Half(p1, p2, 1, .5f, .10f, .25f); Half(p2, p3, .5f, 0, .25f, .5f); void Half(Vector3 q0, Vector3 q1, float v0, float v1, float s0, float s1) { nn = nn.Normalized(); uint c0 = (uint)d.Leaf | (uint)((nn.X * .5f + .5f) * 255) << 8 | (uint)((nn.Z * .5f + .5f) * 255) << 16; uint lo = c0 | (uint)(s0 * 255) << 24, hi = c0 | (uint)(s1 * 255) << 24; float U = 32 * 2, W = (sh >> 3) * 2; Vector3 A = q0 - side, B = q0 + side, C = q1 + side, D = q1 - side; lv.Vtx(A.X, A.Y, A.Z, lo, li); lv.Uv(U, W + v0); lv.Vtx(D.X, D.Y, D.Z, hi, li); lv.Uv(U, W + v1); lv.Vtx(C.X, C.Y, C.Z, hi, li); lv.Uv(U + 1, W + v1); lv.Vtx(B.X, B.Y, B.Z, lo, li); lv.Uv(U + 1, W + v0); }
            }
            return;
        }
        if (d.Leaf == Spruce || d.Leaf == Pine)
        {   // boughs that reach out from the trunk and droop at the tip
            float ba = MathF.Abs(n.X) + MathF.Abs(n.Z) > .1f ? MathF.Atan2(n.Z, n.X) + ((h >> 9 & 15) - 7.5f) * .05f : (h >> 9 & 63) * .1f; float L = sz * 1.25f; int m = lod == 0 ? 5 : lod == 1 ? 4 : 2;
            if (open >= 5) { for (int k = 0; k < 3; k++) { float a = ba + k * MathF.PI / 3; var u = new Vector3(MathF.Cos(a), 0, MathF.Sin(a)) * .34f; var up = new Vector3(0, 1.5f, 0); var q0 = o0 - Vector3.Up * .75f; Card(lv, q0 - u, q0 + u, q0 + u + up, q0 - u + up, d.Leaf, new(u.X, .8f, u.Z), ti, shade, li, .10f, .30f); } m = 3; L *= .7f; } for (int k = 0; k < m; k++)
            {
                float a = ba + (k == 0 ? 0 : k == 1 ? .85f : k == 2 ? -.85f : k == 3 ? .3f : 3.0f), dr = k == 4 ? .15f : k == 3 ? 1.05f : .42f + (h >> (k * 3) & 7) * .03f, l2 = k == 0 ? L : L * .86f; var f = new Vector3(MathF.Cos(a), 0, MathF.Sin(a)); var sd = new Vector3(-f.Z, 0, f.X) * (sz * (lod == 0 ? .70f : .85f)); var p0 = o0 - f * (l2 * .85f) + new Vector3(0, k == 3 ? .55f : .30f + k * .05f, 0); var p1 = o0 + f * (l2 * .8f) + new Vector3(0, .24f - dr * l2 * 1.25f, 0);
                Card(lv, p0 - sd, p0 + sd, p1 + sd, p1 - sd, d.Leaf, f * .55f + Vector3.Up * .8f, ti, shade, li, .10f, .30f);
            }
            return;
        }
        const bool palm = false;
        float a0 = (h >> 12 & 255) * .0246f; for (int k = 0; k < cards; k++)
        {
            float a = a0 + k * MathF.PI / cards, tilt = palm ? 1.45f : (((h >> (k * 3 + 16)) & 7) - 3.5f) * .16f; if (k == 2 && !palm) tilt = 1.15f; Vector3 u = new(MathF.Cos(a), 0, MathF.Sin(a)), w = new Vector3(-u.Z * MathF.Sin(tilt), MathF.Cos(tilt), u.X * MathF.Sin(tilt)); if (palm) w.Y -= .12f * k; u *= sz; w *= sz; Card(lv, o0 - u - w, o0 + u - w, o0 + u + w, o0 - u + w, d.Leaf, n + new Vector3(((h >> k & 7) - 3.5f) * .09f, 0, ((h >> k + 5 & 7) - 3.5f) * .09f), ti, shade, li, .22f, .3f);
        }
    }
    void Cross(int x, int y, int z, int i, BlockDef d, ushort q, int lod, int wx, int wz)
    {
        if (lod > 1) return; uint h = Hash.U(wx, wz, 7); float hh = d.Shape == Shape.Crop ? .22f + (q & 7) * .12f : d.PlantH * (.85f + (h >> 4 & 15) * .02f), w = MathF.Max(hh, .7f) * .5f; if (d.Shape == Shape.Crop) w = .5f; bool dbl = Blocks.Sh(b[i - PP]) == Shape.Cross; float jx = d.Shape == Shape.Crop ? 0 : ((h >> 8 & 15) - 7.5f) * .03f, jz = d.Shape == Shape.Crop ? 0 : ((h >> 12 & 15) - 7.5f) * .03f; var c = new Vector3(x + .5f + jx, y - .02f, z + .5f + jz); float a0 = (h >> 16 & 255) * .0123f; uint li = Avg(i); int ti = (d.Flags & BF.Biome) != 0 ? tint[(z + 1) * P + x + 1] : 24; int cards = lod == 0 ? 3 : 2;
        for (int k = 0; k < cards; k++) { float a = a0 + k * MathF.PI / cards; var u = new Vector3(MathF.Cos(a), 0, MathF.Sin(a)) * w; var v = new Vector3(-u.Z * .12f, hh, u.X * .12f); Card(lv, c - u, c + u, c + u + v, c - u + v, d.Leaf, new(u.Z * .3f, 1, -u.X * .3f), ti, 235, li, 0, MathF.Min(1, hh * .75f)); }
    }
    static readonly int gShort = Blocks.LeafTex.IndexOf("grass_short"), gSeed = Blocks.LeafTex.IndexOf("grass_seed");
    void Fuzz(int x, int y, int z, int i, int wx, int wz)
    {
        uint h = Hash.U(wx, wz, 21); int ti = tint[(z + 1) * P + x + 1]; uint li = Avg(i + PP); if ((li & 255) < 60) return;
        for (int k = 0; k < 4; k++)
        {   // stratified upright cards, so the turf reads as a mat of blades and not as scattered strokes
            uint g = Hash.U(wx, wz, k, 33); float px = x + ((k & 1) + (g & 255) / 255f) * .5f, pz = z + ((k >> 1) + (g >> 8 & 255) / 255f) * .5f, a = (g >> 16 & 255) * .0123f, hh = .20f + (g >> 24) * .0007f; var u = new Vector3(MathF.Cos(a), 0, MathF.Sin(a)) * .5f; var c = new Vector3(px, y + .97f, pz); var v = new Vector3(u.Z * .10f, hh * 1.7f, -u.X * .10f); Card(fz, c - u, c + u, c + u + v, c - u + v, (g & 15) == 0 ? gSeed : gShort, new(0, 1, 0), ti, 238, li, 0, .3f);
        }
    }
    /// <summary>Kelp, seagrass and coral that grow by themselves on a natural sea floor. They are drawn, not stored, so they never get in the way of building.</summary>
    void SeaLife(Column col, int x, int y, int z, int i, int id, int wx, int wy, int wz)
    {
        uint h = Hash.U(wx, wz, 77); uint li = Avg(i + PP); int deep = 1; while (deep < 24 && wy + 1 + deep < 256 && col.Get(x, wy + 1 + deep, z) >> 4 == Blocks.Water) deep++; float px = x + .3f + (h & 31) / 80f, pz = z + .3f + (h >> 5 & 31) / 80f, a0 = (h >> 10 & 63) * .1f;
        void Up(Buf t, float y0, float w, float hh, int tex, int n, float lo, float hi, int shade) { for (int k = 0; k < n; k++) { float a = a0 + k * MathF.PI / n; var u = new Vector3(MathF.Cos(a), 0, MathF.Sin(a)) * w; var c = new Vector3(px, y + y0, pz); var v = new Vector3(0, hh, 0); Card(t, c - u, c + u, c + u + v, c - u + v, tex, new(u.Z * .3f, 1, -u.X * .3f), 24, shade, li, lo, hi); } }
        if (id >= Blocks.Coral0 && id <= Blocks.Coral1) { float s = .55f + (h >> 16 & 15) * .035f; int k = (h >> 21 & 3) == 0 ? (int)(h >> 23 & 1) + id - Blocks.Coral0 + 1 : id - Blocks.Coral0; Up(lv, .94f, s, s * 1.8f, (k % 3) switch { 0 => Blocks.SeaFan, 1 => Blocks.SeaHorn, _ => Blocks.SeaTube }, 2, 0, .04f, 250); return; }
        float patch = Hash.F(wx >> 3, wz >> 3, 5) * .5f + Hash.F((wx + 4) >> 3, (wz + 4) >> 3, 6) * .5f, f = (h >> 16 & 1023) / 1023f; if (deep >= 5 && patch > .56f && f < .17f) { int n = Math.Min(deep - 2, 4 + (int)(h >> 26 & 15)); for (int k = 0; k < n; k++) Up(lv, .96f + k, .5f, k == n - 1 ? .75f : 1f, Blocks.SeaKelp, 2, k == 0 ? 0 : .22f, .22f, 255 - k * 0); return; }
        if (deep >= 2 && f > .52f - (.6f - patch) * .5f) Up(fz, .97f, .5f, .45f + (h >> 26 & 15) * .035f, Blocks.SeaGrass, 2, 0, .30f, 240);
    }
    static float Lvl(ushort q) { int s = q & 15; return s >= 8 ? 1f : (8 - s) / 9f; }
    void WaterCell(Buf t, int x, int y, int z, int i, BlockDef d, int mat)
    {
        int id = d.Id; bool above = b[i + PP] >> 4 == id; uint li = 0; float h00 = 1, h10 = 1, h11 = 1, h01 = 1; uint C(int f) => (uint)mat & 255 | ((uint)mat >> 8 & 15 | (uint)f << 4) << 8 | 255u << 16;
        if (!above)
        {
            float H(int dx, int dz) { float s = 0; int c = 0; for (int k = 0; k < 4; k++) { int j = i + (k & 1) * dx + (k >> 1) * dz * P; if (b[j + PP] >> 4 == id) return 1; if (b[j] >> 4 == id) { float v = Lvl(b[j]); if ((b[j] & 15) == 0) { s += v * 8; c += 8; } else { s += v; c++; } } else if (!Blocks.Has(b[j], BF.Solid)) c++; } return s / Math.Max(1, c); }
            h00 = H(-1, -1); h10 = H(1, -1); h11 = H(1, 1); h01 = H(-1, 1); ushort up = b[i + PP]; li = Avg(i + PP); if (Blocks.Opaque(up) && h00 > .99f) { } else { uint c = C(2); t.Vtx(x + 1, y + h10, z, c, li); t.Vtx(x + 1, y + h11, z + 1, c, li); t.Vtx(x, y + h01, z + 1, c, li); t.Vtx(x, y + h00, z, c, li); }
        }
        for (int f = 0; f < 6; f++)
        {
            if (f == 2) continue; ushort o = b[i + Dir[f]]; if (o >> 4 == id || Blocks.Opaque(o)) continue; if (Blocks.Has(o, BF.Glass) && mat == 0) { } uint lf = Avg(i + Dir[f]), c = C(f);
            switch (f) { case 0: t.Vtx(x + 1, y, z + 1, c, lf); t.Vtx(x + 1, y + h11, z + 1, c, lf); t.Vtx(x + 1, y + h10, z, c, lf); t.Vtx(x + 1, y, z, c, lf); break; case 1: t.Vtx(x, y, z, c, lf); t.Vtx(x, y + h00, z, c, lf); t.Vtx(x, y + h01, z + 1, c, lf); t.Vtx(x, y, z + 1, c, lf); break; case 3: t.Vtx(x, y, z + 1, c, lf); t.Vtx(x + 1, y, z + 1, c, lf); t.Vtx(x + 1, y, z, c, lf); t.Vtx(x, y, z, c, lf); break; case 4: t.Vtx(x, y, z + 1, c, lf); t.Vtx(x, y + h01, z + 1, c, lf); t.Vtx(x + 1, y + h11, z + 1, c, lf); t.Vtx(x + 1, y, z + 1, c, lf); break; default: t.Vtx(x + 1, y, z, c, lf); t.Vtx(x + 1, y + h10, z, c, lf); t.Vtx(x, y + h00, z, c, lf); t.Vtx(x, y, z, c, lf); break; }
        }
    }
    readonly byte[] seen = new byte[32768]; readonly int[] stack = new int[32768];
    /// <summary>Which pairs of section faces can see each other through open cells, as a 6 x 6 bit matrix. Drives cave culling.</summary>
    ulong Connect()
    {
        Array.Clear(seen); ulong m = 0; bool Op(int i) => Blocks.Opaque(b[((i >> 10) + 1) * PP + ((i >> 5 & 31) + 1) * P + (i & 31) + 1]);
        for (int st = 0; st < 32768; st++)
        {
            int x0 = st & 31, z0 = st >> 5 & 31, y0 = st >> 10; if (x0 != 0 && x0 != 31 && y0 != 0 && y0 != 31 && z0 != 0 && z0 != 31) continue; if (seen[st] != 0 || Op(st)) continue; int n = 0, faces = 0; stack[n++] = st; seen[st] = 1;
            while (n > 0) { int i = stack[--n]; int x = i & 31, z = i >> 5 & 31, y = i >> 10; void T(int j) { if (seen[j] == 0) { seen[j] = 1; if (!Op(j)) stack[n++] = j; } } if (x == 31) faces |= 1; else T(i + 1); if (x == 0) faces |= 2; else T(i - 1); if (y == 31) faces |= 4; else T(i + 1024); if (y == 0) faces |= 8; else T(i - 1024); if (z == 31) faces |= 16; else T(i + 32); if (z == 0) faces |= 32; else T(i - 32); }
            for (int f = 0; f < 6; f++) if ((faces >> f & 1) != 0) m |= (ulong)faces << (f * 6);
        }
        return m;
    }
}
