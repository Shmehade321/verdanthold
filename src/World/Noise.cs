using System.Runtime.CompilerServices;
namespace Verdanthold;

/// <summary>Seeded gradient noise. Values are roughly -1..1. No allocation, safe from any thread.</summary>
public sealed class Noise
{
    readonly byte[] p = new byte[512]; static readonly float[] gx = new float[256], gy = new float[256]; static readonly sbyte[] g3 = new sbyte[256 * 3];
    static Noise() { for (int i = 0; i < 256; i++) { double a = i * Math.PI * 2 / 256; gx[i] = (float)Math.Cos(a) * 1.5f; gy[i] = (float)Math.Sin(a) * 1.5f; int h = i % 12; int[] v = h < 4 ? new[] { (h & 1) * 2 - 1, (h & 2) - 1, 0 } : h < 8 ? new[] { (h & 1) * 2 - 1, 0, (h & 2) - 1 } : new[] { 0, (h & 1) * 2 - 1, (h & 2) - 1 }; for (int k = 0; k < 3; k++) g3[i * 3 + k] = (sbyte)v[k]; } }
    public Noise(int seed) { var r = new Random(seed); for (int i = 0; i < 256; i++) p[i] = (byte)i; for (int i = 255; i > 0; i--) { int j = r.Next(i + 1); (p[i], p[j]) = (p[j], p[i]); } Array.Copy(p, 0, p, 256, 256); }
    [MethodImpl(MethodImplOptions.AggressiveInlining)] static int Fl(float x) { int i = (int)x; return x < i ? i - 1 : i; }
    [MethodImpl(MethodImplOptions.AggressiveInlining)] static float Q(float t) => t * t * t * (t * (t * 6 - 15) + 10);
    public float At(float x, float y)
    {
        int xi = Fl(x), yi = Fl(y); x -= xi; y -= yi; xi &= 255; yi &= 255; float u = Q(x), v = Q(y); int a = p[xi] + yi, b = p[xi + 1] + yi;
        int h00 = p[a], h10 = p[b], h01 = p[a + 1], h11 = p[b + 1];
        float n00 = gx[h00] * x + gy[h00] * y, n10 = gx[h10] * (x - 1) + gy[h10] * y, n01 = gx[h01] * x + gy[h01] * (y - 1), n11 = gx[h11] * (x - 1) + gy[h11] * (y - 1);
        float l = n00 + u * (n10 - n00), r = n01 + u * (n11 - n01); return l + v * (r - l);
    }
    [MethodImpl(MethodImplOptions.AggressiveInlining)] static float G(int h, float x, float y, float z) { h *= 3; return g3[h] * x + g3[h + 1] * y + g3[h + 2] * z; }
    public float At(float x, float y, float z)
    {
        int xi = Fl(x), yi = Fl(y), zi = Fl(z); x -= xi; y -= yi; z -= zi; xi &= 255; yi &= 255; zi &= 255; float u = Q(x), v = Q(y), w = Q(z);
        int A = p[xi] + yi, AA = p[A & 511] + zi, AB = p[(A + 1) & 511] + zi, B = p[xi + 1] + yi, BA = p[B & 511] + zi, BB = p[(B + 1) & 511] + zi;
        float L(float a, float b, float t) => a + t * (b - a);
        return L(L(L(G(p[AA], x, y, z), G(p[BA], x - 1, y, z), u), L(G(p[AB], x, y - 1, z), G(p[BB], x - 1, y - 1, z), u), v), L(L(G(p[(AA + 1) & 511], x, y, z - 1), G(p[(BA + 1) & 511], x - 1, y, z - 1), u), L(G(p[(AB + 1) & 511], x, y - 1, z - 1), G(p[(BB + 1) & 511], x - 1, y - 1, z - 1), u), v), w);
    }
    public float Fbm(float x, float y, int oct, float gain = .5f) { float s = 0, a = 1, t = 0; for (int i = 0; i < oct; i++) { s += a * At(x, y); t += a; a *= gain; (x, y) = (x * 1.6f - y * 1.2f + 17.3f, x * 1.2f + y * 1.6f - 9.1f); } return s / t; }
    /// <summary>Ridged noise whose detail fades on ridges and in valleys, which reads as eroded rock. 0..1.</summary>
    public float Ridge(float x, float y, int oct) { float s = 0, a = .5f, w = 1; for (int i = 0; i < oct; i++) { float n = 1 - MathF.Abs(At(x, y)); n *= n; n *= w; w = Math.Clamp(n * 1.8f, 0, 1); s += n * a; a *= .5f; (x, y) = (x * 1.6f - y * 1.2f + 31.7f, x * 1.2f + y * 1.6f + 12.9f); } return s; }
}
public static class Hash
{
    [MethodImpl(MethodImplOptions.AggressiveInlining)] public static uint U(int x, int y, int z = 0, int w = 0) { uint h = (uint)x * 0x9E3779B1u ^ (uint)y * 0x85EBCA77u ^ (uint)z * 0xC2B2AE3Du ^ (uint)w * 0x27D4EB2Fu; h ^= h >> 15; h *= 0x2C1B3C6Du; h ^= h >> 12; h *= 0x297A2D39u; return h ^ h >> 15; }
    [MethodImpl(MethodImplOptions.AggressiveInlining)] public static float F(int x, int y, int z = 0, int w = 0) => (U(x, y, z, w) & 0xFFFFFF) / 16777216f;
}
