using Godot;
namespace Verdanthold;

/// <summary>Build step: compresses the prepared layers to BC7 with every mip level and writes the packs the game loads. Needs the editor binary.</summary>
public static class Packer
{
    public static void Run(string work)
    {
        DirAccess.MakeDirRecursiveAbsolute(ProjectSettings.GlobalizePath("res://assets/packs")); var names = System.IO.Directory.GetFiles(work + "/block", "*_a.png").Select(p => System.IO.Path.GetFileName(p)[..^6]).OrderBy(s => s, StringComparer.Ordinal).ToArray();
        Write("block_a", names, n => $"{work}/block/{n}_a.png", 1024, false); Write("block_n", names, n => $"{work}/block/{n}_n.png", 1024, false); var lf = System.IO.Directory.GetFiles(work + "/leaf", "*.png").Select(System.IO.Path.GetFileNameWithoutExtension).OrderBy(s => s, StringComparer.Ordinal).ToArray(); Write("leaf", lf, n => $"{work}/leaf/{n}.png", 512, true);
    }
    static void Write(string pack, string[] names, Func<string, string> path, int size, bool cutout)
    {
        var data = new byte[names.Length][]; var avg = new Color[names.Length]; var sw = System.Diagnostics.Stopwatch.StartNew();
        Parallel.For(0, names.Length, new ParallelOptions { MaxDegreeOfParallelism = 10 }, i =>
        {
            var im = Image.LoadFromFile(path(names[i])); im.Convert(Image.Format.Rgba8); if (im.GetWidth() != size) im.Resize(size, size, Image.Interpolation.Lanczos); avg[i] = Avg(im, cutout); var o = new System.IO.MemoryStream(); float want = cutout ? Cover(im, .42f, 1) : 0; var cur = im;
            for (int s = size; s > 0; s >>= 1)
            {
                var m = (Image)cur.Duplicate(); if (cutout && s < size) { float lo = .5f, hi = 6; for (int k = 0; k < 12; k++) { float mid = (lo + hi) / 2; if (Cover(m, .42f, mid) < want) lo = mid; else hi = mid; } var d = m.GetData(); for (int p = 3; p < d.Length; p += 4) d[p] = (byte)Math.Min(255, d[p] * hi); m = Image.CreateFromData(s, s, false, Image.Format.Rgba8, d); }
                if (s < 4) { m.Resize(4, 4, Image.Interpolation.Nearest); } m.Compress(Image.CompressMode.Bptc, Image.CompressSource.Generic); var c = m.GetData(); if (m.GetFormat() != Image.Format.BptcRgba) throw new Exception("BC7 failed"); o.Write(c, 0, Math.Max(1, (s + 3) / 4) * Math.Max(1, (s + 3) / 4) * 16); if (s > 1) { cur = (Image)cur.Duplicate(); cur.Resize(s / 2, s / 2, Image.Interpolation.Bilinear); }
            }
            data[i] = o.ToArray();
        });
        using var f = FileAccess.Open($"res://assets/packs/{pack}.bin", FileAccess.ModeFlags.Write); f.Store32((uint)names.Length); f.Store32((uint)size); f.Store32((uint)Image.Format.BptcRgba); for (int i = 0; i < names.Length; i++) { f.StorePascalString(names[i]); f.StoreFloat(avg[i].R); f.StoreFloat(avg[i].G); f.StoreFloat(avg[i].B); } foreach (var d in data) f.StoreBuffer(d); GD.Print($"PACK {pack} {names.Length} layers {sw.Elapsed.TotalSeconds:0.0}s");
    }
    static float Cover(Image im, float t, float k) { var d = im.GetData(); int n = 0; float lim = t * 255 / k; for (int p = 3; p < d.Length; p += 4) if (d[p] > lim) n++; return n * 4f / d.Length; }
    static Color Avg(Image im, bool cut) { var d = im.GetData(); double r = 0, g = 0, b = 0; int n = 0; for (int p = 0; p < d.Length; p += 64) { if (cut && d[p + 3] < 128) continue; var c = new Color(d[p] / 255f, d[p + 1] / 255f, d[p + 2] / 255f).SrgbToLinear(); r += c.R; g += c.G; b += c.B; n++; } n = Math.Max(1, n); return new((float)(r / n), (float)(g / n), (float)(b / n)); }
}
