using Godot;
namespace Verdanthold;

/// <summary>Turns the finished art into a copy for phones. Few of them can read the BC formats that computers use, and all of them read ASTC.</summary>
public static class MobileArt
{
    static readonly Dictionary<string, ImageTexture> made = new();
    /// <summary>Both formats keep 4 x 4 texels in 16 bytes, so a pack keeps its layout and only the blocks change.</summary>
    static Image Astc(Image im)
    {
        if (!im.IsCompressed()) return im; if (im.Decompress() != Error.Ok) throw new Exception("could not unpack a texture"); if (im.GetFormat() != Image.Format.Rgba8) im.Convert(Image.Format.Rgba8);
        if (im.Compress(Image.CompressMode.Astc, Image.CompressSource.Generic, Image.AstcFormat.Format4X4) != Error.Ok || im.GetFormat() != Image.Format.Astc4X4) throw new Exception("ASTC failed"); return im;
    }
    static ImageTexture Tex(Texture2D t) { var im = t.GetImage(); var h = Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(im.GetData())); if (!made.TryGetValue(h, out var o)) made[h] = o = ImageTexture.CreateFromImage(Astc(im)); return o; }
    static void Pack(string from, string to)
    {
        using var f = FileAccess.Open(from, FileAccess.ModeFlags.Read); using var o = FileAccess.Open(to, FileAccess.ModeFlags.Write); uint n = f.Get32(), size = f.Get32(), fmt = f.Get32(); if ((Image.Format)fmt != Image.Format.BptcRgba) throw new Exception(from + " has an unexpected format");
        o.Store32(n); o.Store32(size); o.Store32((uint)Image.Format.Astc4X4); for (uint i = 0; i < n; i++) { o.StorePascalString(f.GetPascalString()); for (int k = 0; k < 3; k++) o.StoreFloat(f.GetFloat()); }
        long total = 0; for (uint s = size; s > 0; s >>= 1) total += Math.Max(1, (s + 3) / 4) * Math.Max(1, (s + 3) / 4) * 16L;
        for (uint i = 0; i < n; i++) { var d = Astc(Image.CreateFromData((int)size, (int)size, true, Image.Format.BptcRgba, f.GetBuffer(total))).GetData(); if (d.Length != total) throw new Exception($"{from}: a layer has {d.Length} bytes instead of {total}"); o.StoreBuffer(d); }
    }
    public static void Run(string to)
    {
        if (!ArtPack.Load()) throw new Exception("There is no art to convert"); var tmp = to + ".parts"; System.IO.Directory.CreateDirectory(tmp); var p = new PckPacker(); void Ok(Error e) { if (e != Error.Ok) throw new Exception("phone art: " + e); } Ok(p.PckStart(to));
        foreach (var d in ArtPack.Folders) foreach (var f in DirAccess.GetFilesAt("res://assets/" + d).Where(x => x.GetExtension() is "bin" or "res" or "json").OrderBy(x => x, StringComparer.Ordinal))
            {
                var src = $"res://assets/{d}/{f}"; var dst = $"{tmp}/{d}_{f}";
                if (f.GetExtension() == "json") System.IO.File.WriteAllBytes(dst, FileAccess.GetFileAsBytes(src)); else if (d == "packs") Pack(src, dst);
                else
                {
                    var r = GD.Load(src); if (r is Texture2D t) r = Tex(t); else if (r is Mesh m) for (int i = 0; i < m.GetSurfaceCount(); i++) { if (m.SurfaceGetMaterial(i) is not ShaderMaterial s) continue; foreach (var k in new[] { "tex_a", "tex_n", "tex_orm" }) if (s.GetShaderParameter(k).As<Texture2D>() is { } x) s.SetShaderParameter(k, Tex(x)); }
                    Ok(ResourceSaver.Save(r, dst, ResourceSaver.SaverFlags.Compress)); made.Clear();
                }
                Ok(p.AddFile(src, dst));
            }
        Ok(p.Flush()); System.IO.Directory.Delete(tmp, true); GD.Print("phone art written");
    }
}
