using Godot;
namespace Verdanthold;

/// <summary>The materials, models and icons, kept in Art.pck next to the program so that updates which do not change them stay small.</summary>
public static class ArtPack
{
    public static readonly string[] Folders = { "icons", "models", "packs" };
    /// <summary>Phones carry the art inside the app. A Mac app keeps it in Resources, and Windows next to the program.</summary>
    static string Place()
    {
        if (OS.HasFeature("mobile")) return "res://Art.pck"; var mac = System.IO.Path.Combine(Updater.GameDir, "../Resources/Art.pck");
        return OperatingSystem.IsMacOS() && System.IO.File.Exists(mac) ? mac : System.IO.Path.Combine(Updater.GameDir, "Art.pck");
    }
    /// <summary>Opens the art. From the source folder it is already there.</summary>
    public static bool Load() => FileAccess.FileExists("res://assets/packs/block_a.bin") || ProjectSettings.LoadResourcePack(Place(), false) && FileAccess.FileExists("res://assets/packs/block_a.bin");
    /// <summary>Writes the art file. The order is fixed, so the same art always gives the same file.</summary>
    public static void Write(string to)
    {
        var p = new PckPacker(); void Ok(Error e) { if (e != Error.Ok) throw new InvalidOperationException("art file: " + e); } Ok(p.PckStart(to));
        foreach (var d in Folders) foreach (var f in DirAccess.GetFilesAt("res://assets/" + d).Where(x => x.GetExtension() is "bin" or "res" or "json").OrderBy(x => x, StringComparer.Ordinal)) Ok(p.AddFile($"res://assets/{d}/{f}", ProjectSettings.GlobalizePath($"res://assets/{d}/{f}")));
        Ok(p.Flush()); GD.Print("art file written");
    }
}
