namespace Verdanthold;

/// <summary>32 x 32 x 32 blocks. An array is only allocated when the section holds more than one value.</summary>
public sealed class Section
{
    public ushort[] Blocks; public ushort Fill; public ushort[] Light; public ushort LightFill;
    public ushort Get(int i) { var b = Blocks; return b == null ? Fill : b[i]; }
    public ushort GetLight(int i) { var b = Light; return b == null ? LightFill : b[i]; }
    public int MeshRev, Applied; // newest requested and newest shown mesh
    public bool Any => Blocks != null || Fill != 0;
}
public sealed class FurnItem { public int Id; public string Type; public Godot.Vector3 Pos; public int Rot; public int State; public string Data; public object Node; public Godot.Vector3I Lit; public Godot.Vector4 SentLit; public Godot.Vector3 SentGlow; public bool HasLight; }

public sealed class Column
{
    public const int S = 32, H = 256, NS = 8, SEA = 64;
    public readonly int X, Z; public readonly Section[] Sec = new Section[NS]; public byte[] Tint; public byte[] Biome; // S*S each
    public volatile int State; // 1 generating, 2 generated, 3 lighting, 4 lit, 5 meshed once
    public bool Modified, LightBusy, LightDirty, MeshQueued; public int Lod = -1; public int MaxY; public ushort[] Emitters; public bool HasEmit;
    public List<FurnItem> Furn = new(); public Dictionary<int, string> Data = new(); public bool FurnShown; public object View;
    public Column(int x, int z) { X = x; Z = z; for (int i = 0; i < NS; i++) Sec[i] = new Section(); }
    public static int I(int x, int y, int z) => (y & 31) << 10 | (z & 31) << 5 | (x & 31);
    public ushort Get(int x, int y, int z) => (uint)y >= H ? (ushort)0 : Sec[y >> 5].Get(I(x, y, z));
    public ushort Light(int x, int y, int z) => y >= H ? (ushort)0xF000 : y < 0 ? (ushort)0 : Sec[y >> 5].GetLight(I(x, y, z));
    public void Set(int x, int y, int z, ushort b)
    {
        if ((uint)y >= H) return; var s = Sec[y >> 5]; if (s.Blocks == null) { if (s.Fill == b) return; var a = new ushort[32768]; if (s.Fill != 0) Array.Fill(a, s.Fill); a[I(x, y, z)] = b; s.Blocks = a; } else s.Blocks[I(x, y, z)] = b;
        if (b != 0 && y > MaxY) MaxY = y; if (Verdanthold.Blocks.Emit[b >> 4] != 0) HasEmit = true;
    }
    /// <summary>Splits a full column buffer into sections and collapses uniform ones.</summary>
    public void Load(ushort[] full)
    {
        MaxY = 0; HasEmit = false;
        for (int s = 0; s < NS; s++)
        {
            var span = full.AsSpan(s * 32768, 32768); ushort f = span[0]; if (span.IndexOfAnyExcept(f) < 0) { Sec[s].Fill = f; Sec[s].Blocks = null; if (f != 0) MaxY = s * 32 + 31; if (Verdanthold.Blocks.Emit[f >> 4] != 0) HasEmit = true; continue; }
            var a = span.ToArray(); Sec[s].Blocks = a; for (int y = 31; y >= 0; y--) if (a.AsSpan(y << 10, 1024).IndexOfAnyExcept((ushort)0) >= 0) { MaxY = Math.Max(MaxY, s * 32 + y); break; }
            if (!HasEmit) foreach (var b in a) if (Verdanthold.Blocks.Emit[b >> 4] != 0) { HasEmit = true; break; }
        }
    }
}
