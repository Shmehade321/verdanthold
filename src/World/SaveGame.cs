using System.IO.Compression; using System.Text.Json; using Godot;
namespace Verdanthold;

public sealed class WorldInfo { public string Name { get; set; } = "New world"; public int Seed { get; set; } public bool Flat { get; set; } public bool Structures { get; set; } = true; public float X { get; set; } public float Y { get; set; } public float Z { get; set; } public float Yaw { get; set; } public float Pitch { get; set; } public float Hour { get; set; } = 9.2f; public bool Fly { get; set; } public bool Started { get; set; } public bool NoGrowth { get; set; } public bool NoAnimals { get; set; } public string[] Hotbar { get; set; } public int Slot { get; set; } public string LastPlayed { get; set; } = ""; public float SpawnX { get; set; } public float SpawnY { get; set; } public float SpawnZ { get; set; } public double Minutes { get; set; } public int Placed { get; set; } public int Broken { get; set; } public string[] Pack { get; set; } public string[] Things { get; set; } public string Map { get; set; } public float Rain { get; set; } public bool FreezeTime { get; set; } }

/// <summary>How the game's own JSON files are read and written, worked out while compiling: phones cannot look types up at run time.</summary>
[System.Text.Json.Serialization.JsonSourceGenerationOptions(WriteIndented = true)]
[System.Text.Json.Serialization.JsonSerializable(typeof(WorldInfo))] [System.Text.Json.Serialization.JsonSerializable(typeof(SettingsData))] [System.Text.Json.Serialization.JsonSerializable(typeof(UpdateInfo))]
public sealed partial class JsonTypes : System.Text.Json.Serialization.JsonSerializerContext { }

/// <summary>A world on disk: one JSON file plus one compressed file per column that was changed. Untouched land is generated again from the seed.</summary>
public sealed class SaveGame
{
    public readonly string Dir; public WorldInfo Info; public Action<Vector3I> Found; const int Version = 1; readonly object[] locks = Enumerable.Range(0, 32).Select(_ => new object()).ToArray();
    public static string Root => ProjectSettings.GlobalizePath("user://worlds");
    public SaveGame(string dir) { Dir = dir; System.IO.Directory.CreateDirectory(dir + "/c"); var f = dir + "/world.json"; try { if (System.IO.File.Exists(f)) Info = JsonSerializer.Deserialize(System.IO.File.ReadAllText(f), JsonTypes.Default.WorldInfo); } catch (Exception e) { GD.PrintErr("world.json: ", e.Message); if (System.IO.File.Exists(f + ".bak")) try { Info = JsonSerializer.Deserialize(System.IO.File.ReadAllText(f + ".bak"), JsonTypes.Default.WorldInfo); } catch { } } Info ??= new(); }
    public void SaveInfo() { Info.LastPlayed = DateTime.Now.ToString("s"); var f = Dir + "/world.json"; var t = f + ".tmp"; System.IO.File.WriteAllText(t, JsonSerializer.Serialize(Info, JsonTypes.Default.WorldInfo)); if (System.IO.File.Exists(f)) System.IO.File.Copy(f, f + ".bak", true); System.IO.File.Move(t, f, true); }
    string PathOf(Column c) => $"{Dir}/c/{c.X}.{c.Z}.vc"; object Lk(Column c) => locks[(c.X * 7 + c.Z & 31)];
    public void SaveColumn(Column c)
    {
        var ms = new MemoryStream(); using (var z = new BrotliStream(ms, CompressionLevel.Fastest, true)) using (var w = new BinaryWriter(z))
        {   // block names are stored, so saves survive when the block list grows
            w.Write(Version); var ids = new HashSet<int>(); foreach (var s in c.Sec) if (s.Blocks == null) ids.Add(s.Fill >> 4); else foreach (var b in s.Blocks) ids.Add(b >> 4); w.Write(ids.Count); foreach (var i in ids) { w.Write(i); w.Write(Blocks.All[i].Key); }
            foreach (var s in c.Sec) { w.Write(s.Blocks != null); if (s.Blocks == null) w.Write(s.Fill); else w.Write(System.Runtime.InteropServices.MemoryMarshal.AsBytes(s.Blocks.AsSpan())); }
            w.Write(c.Tint); w.Write(c.Biome); var fu = c.Furn; lock (fu) { w.Write(fu.Count); foreach (var f in fu) { w.Write(f.Type); w.Write(f.Pos.X); w.Write(f.Pos.Y); w.Write(f.Pos.Z); w.Write(f.Rot); w.Write(f.State); w.Write(f.Data ?? ""); w.Write(f.HasLight); w.Write(f.Lit.X); w.Write(f.Lit.Y); w.Write(f.Lit.Z); } } w.Write(c.Data.Count); foreach (var (k, v) in c.Data) { w.Write(k); w.Write(v); }
        }
        lock (Lk(c)) { var p = PathOf(c); System.IO.File.WriteAllBytes(p + ".tmp", ms.ToArray()); System.IO.File.Move(p + ".tmp", p, true); }
    }
    public bool LoadColumn(Column c, WorldGen gen)
    {
        var p = PathOf(c); byte[] d; lock (Lk(c)) { if (!System.IO.File.Exists(p)) return false; d = System.IO.File.ReadAllBytes(p); }
        try
        {
            using var r = new BinaryReader(new BrotliStream(new MemoryStream(d), CompressionMode.Decompress)); if (r.ReadInt32() != Version) return false; int n = r.ReadInt32(); var map = new Dictionary<int, int>(); bool same = true; for (int i = 0; i < n; i++) { int id = r.ReadInt32(); var k = r.ReadString(); int now = Blocks.ByKey.TryGetValue(k, out var bd) ? bd.Id : 0; map[id] = now; same &= now == id; } ushort M(ushort b) => same ? b : (ushort)(map[b >> 4] << 4 | b & 15);
            var full = new ushort[32768 * 8]; for (int s = 0; s < 8; s++) { var span = full.AsSpan(s * 32768, 32768); if (r.ReadBoolean()) { var by = System.Runtime.InteropServices.MemoryMarshal.AsBytes(span); int got = 0; while (got < by.Length) { int k = r.Read(by[got..]); if (k <= 0) throw new EndOfStreamException(); got += k; } if (!same) for (int i = 0; i < span.Length; i++) span[i] = M(span[i]); } else span.Fill(M(r.ReadUInt16())); }
            c.Tint = r.ReadBytes(1024); c.Biome = r.ReadBytes(1024); int fn = r.ReadInt32(); for (int i = 0; i < fn; i++) { var f = new FurnItem { Type = r.ReadString(), Pos = new(r.ReadSingle(), r.ReadSingle(), r.ReadSingle()), Rot = r.ReadInt32(), State = r.ReadInt32(), Data = r.ReadString(), HasLight = r.ReadBoolean() }; f.Lit = new(r.ReadInt32(), r.ReadInt32(), r.ReadInt32()); c.Furn.Add(f); } int dn = r.ReadInt32(); for (int i = 0; i < dn; i++) { int k = r.ReadInt32(); c.Data[k] = r.ReadString(); } c.Load(full); if (map.ContainsValue(Blocks.Sensor)) for (int i = 0; i < full.Length; i++) if (full[i] >> 4 == Blocks.Sensor) Found?.Invoke(new(c.X * 32 + (i & 31), i >> 10, c.Z * 32 + (i >> 5 & 31))); c.Modified = false; return true;
        }
        catch (Exception e) { GD.PrintErr($"Column {c.X},{c.Z} could not be read and will be generated again: {e.Message}"); try { System.IO.File.Move(p, p + ".broken", true); } catch { } c.Furn.Clear(); c.Data.Clear(); return false; }
    }
    /// <summary>Moves a world or blueprint to the Recycle Bin. Phones have none, so there it is deleted.</summary>
    public static void Trash(string path)
    {
        if (!OS.HasFeature("mobile")) OS.MoveToTrash(path); else if (System.IO.Directory.Exists(path)) System.IO.Directory.Delete(path, true); else System.IO.File.Delete(path);
    }
    public static List<(string dir, WorldInfo info)> List() { var l = new List<(string, WorldInfo)>(); System.IO.Directory.CreateDirectory(Root); foreach (var d in System.IO.Directory.GetDirectories(Root)) { try { if (System.IO.File.Exists(d + "/world.json")) l.Add((d, JsonSerializer.Deserialize(System.IO.File.ReadAllText(d + "/world.json"), JsonTypes.Default.WorldInfo))); } catch (Exception e) { GD.PrintErr(d, " ", e.Message); } } l.Sort((a, b) => string.CompareOrdinal(b.Item2.LastPlayed, a.Item2.LastPlayed)); return l; }
}
