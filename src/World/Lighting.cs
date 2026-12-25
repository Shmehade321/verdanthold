namespace Verdanthold;

/// <summary>Flood-fill light for one column. It reads a 64 x 64 window around the column, so the result is exact and needs no hand-off between threads.</summary>
public sealed class Lighting
{
    const int W = 64, PAD = 16, L = W * W; [ThreadStatic] static Lighting inst; public static Lighting Inst => inst ??= new();
    readonly byte[] att = new byte[L * 257]; readonly byte[] sky = new byte[L * 257]; readonly byte[] ch = new byte[L * 257]; readonly int[] q = new int[1 << 20]; readonly ushort[] outp = new ushort[32768]; readonly List<(int i, ushort e)> em = new(); readonly byte[][] rgb = { new byte[32 * 32 * 256], new byte[32 * 32 * 256], new byte[32 * 32 * 256] };
    static readonly byte[] attOf = new byte[Blocks.MaxTypes];
    static Lighting() { for (int i = 0; i < Blocks.All.Count; i++) attOf[i] = Blocks.Flags[i].HasFlag(BF.Opaque) ? (byte)255 : Blocks.Flags[i].HasFlag(BF.Sink) ? (byte)254 : i == Blocks.Water ? SEA : Blocks.Attn[i]; }
    const byte SEA = 253; // water: daylight sinks through it, losing one level every third block
    static readonly int[] D = { 1, -1, L, -L, W, -W };
    /// <summary>n holds the 3 x 3 columns, centre at 4. Returns a bit per section whose light changed.</summary>
    public int Run(Column[] n)
    {
        int top = 0; bool emit = false; foreach (var c in n) { top = Math.Max(top, c.MaxY); emit |= c.HasEmit; }
        top = Math.Min(top + 2, 256); var me = n[4]; em.Clear();
        for (int y = 0; y < top; y++)
            for (int cz = 0; cz < 3; cz++) for (int cx = 0; cx < 3; cx++)
                {
                    var c = n[cz * 3 + cx]; var s = c.Sec[Math.Min(y, 255) >> 5]; var b = s.Blocks; int z0 = cz == 0 ? 16 : 0, z1 = cz == 2 ? 16 : 32, x0 = cx == 0 ? 16 : 0, x1 = cx == 2 ? 16 : 32; int oy = (y & 31) << 10;
                    if (y > 255) b = null; ushort fill = y > 255 ? (ushort)0 : s.Fill;
                    for (int z = z0; z < z1; z++)
                    {
                        int o = y * L + (cz * 32 + z - 16) * W + cx * 32 - 16; if (b == null) { att.AsSpan(o + x0, x1 - x0).Fill(attOf[fill >> 4]); if (Blocks.Emit[fill >> 4] == 0) continue; }
                        for (int x = x0; x < x1; x++) { ushort v = b == null ? fill : b[oy | z << 5 | x]; att[o + x] = attOf[v >> 4]; if (emit && Blocks.Emit[v >> 4] != 0) { ushort e = Blocks.EmitOf(v); if (e != 0) em.Add((o + x, e)); } if (v >> 4 == Blocks.LightAir) em.Add((o + x, Blocks.LightAirEmit[Math.Min(v & 15, 9)])); }
                    }
                }
        // sky: straight down first, then spread sideways from the edges of sunlit cells
        int cells = top * L; Array.Clear(sky, 0, cells); int qt = 0, qh = 0;
        Span<short> low = stackalloc short[L];
        for (int i = 0; i < L; i++) { int y = top - 1; int o = y * L + i; while (y >= 0 && att[o] == 0) { sky[o] = 15; y--; o -= L; } low[i] = (short)(y + 1); if (y >= 0) { byte a = att[o]; if (a < 255) { sky[o] = (byte)(a == 254 ? 15 : a == SEA ? 14 : 15 - a); if (a != 254) q[qt++] = o; } } }
        for (int z = 0; z < W; z++) for (int x = 0; x < W; x++) { int i = z * W + x; int l = low[i]; int m = l; if (x > 0) m = Math.Max(m, low[i - 1]); if (x < W - 1) m = Math.Max(m, low[i + 1]); if (z > 0) m = Math.Max(m, low[i - W]); if (z < W - 1) m = Math.Max(m, low[i + W]); for (int y = l; y < m; y++) q[qt++] = y * L + i; }
        Flood(sky, qh, qt, top);
        bool any = em.Count > 0; if (any) for (int c = 0; c < 3; c++)
            {
                Array.Clear(ch, 0, cells); qt = 0; int sh = 8 - c * 4; foreach (var (i, e) in em) { int v = e >> sh & 15; if (v > ch[i]) { ch[i] = (byte)v; q[qt++] = i; } } Flood(ch, 0, qt, top);
                var dst = rgb[c]; for (int y = 0; y < top && y < 256; y++) for (int z = 0; z < 32; z++) Buffer.BlockCopy(ch, y * L + (z + PAD) * W + PAD, dst, y << 10 | z << 5, 32);
            }
        int changed = 0;
        for (int s = 0; s < 8; s++)
        {
            var sec = me.Sec[s]; if (s * 32 >= top) { if (sec.Light != null || sec.LightFill != 0xF000) { sec.Light = null; sec.LightFill = 0xF000; changed |= 1 << s; } continue; }
            for (int y = 0; y < 32; y++) { int wy = s * 32 + y; for (int z = 0; z < 32; z++) { int o = wy * L + (z + PAD) * W + PAD, t = y << 10 | z << 5, k = wy << 10 | z << 5; if (wy >= top) { outp.AsSpan(t, 32).Fill(0xF000); continue; } if (any) for (int x = 0; x < 32; x++) outp[t + x] = (ushort)(sky[o + x] << 12 | rgb[0][k + x] << 8 | rgb[1][k + x] << 4 | rgb[2][k + x]); else for (int x = 0; x < 32; x++) outp[t + x] = (ushort)(sky[o + x] << 12); } }
            var sp = outp.AsSpan(); ushort f = sp[0]; if (sp.IndexOfAnyExcept(f) < 0) { if (sec.Light == null && sec.LightFill == f) continue; sec.LightFill = f; sec.Light = null; changed |= 1 << s; continue; }
            if (sec.Light != null && sp.SequenceEqual(sec.Light)) continue; sec.Light = sp.ToArray(); changed |= 1 << s;
        }
        return changed;
    }
    void Flood(byte[] l, int qh, int qt, int top)
    {
        int mask = q.Length - 1, maxI = top * L; 
        while (qh != qt)
        {
            int i = q[qh]; qh = (qh + 1) & mask; int v = l[i]; if (v <= 1 || att[i] == 254) continue; int x = i & 63, z = i >> 6 & 63;
            for (int d = 0; d < 6; d++)
            {
                if (d == 0 && x == 63 || d == 1 && x == 0 || d == 4 && z == 63 || d == 5 && z == 0) continue; int j = i + D[d]; if ((uint)j >= (uint)maxI) continue; int a = att[j]; if (a == 255) continue; int nv = v - 1 - (a == 254 ? 0 : a == SEA ? (d == 3 && (j >> 12) % 3 != 0 ? -1 : 0) : a); if (nv > l[j]) { l[j] = (byte)nv; q[qt] = j; qt = (qt + 1) & mask; }
            }
        }
    }
}
