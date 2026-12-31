using Godot;
namespace Verdanthold;

public enum Kind { Block, Furniture, Tool }
public sealed class Item { public string Key, Name, Tab, Find; public Kind Kind; public BlockDef Block; public FurnDef Furn; public int Icon = -1; public Item Base; public List<Item> Shapes; }

/// <summary>Everything that can be held: every block, every piece of furniture and a few tools.</summary>
public static class Items
{
    public static readonly List<Item> All = new(); public static readonly Dictionary<string, Item> ByKey = new(); public static readonly string[] Tabs = { "Nature", "Earth", "Building", "Wood", "Floors", "Colour", "Glass & light", "Machines", "Seating", "Tables", "Bedroom & storage", "Kitchen & electronics", "Bathroom", "Lighting", "Decoration", "Tools & creatures" };
    static readonly (string k, string n, string f)[] tools = { ("bucket_water", "Water bucket", "pour"), ("bucket_lava", "Lava bucket", "pour"), ("bucket", "Empty bucket", "collect"), ("lighter", "Lighter", "fire tnt ignite"), ("growth", "Growth powder", "bone meal grow tree"), ("hoe", "Garden hoe", "farm till"), ("wand", "Builder's wand", "fill copy paste select"), ("glider", "Hang glider", "wings fly"), ("firework", "Firework rocket", "rocket celebration"), ("boat", "Rowing boat", "vehicle water"), ("minecart", "Minecart", "vehicle rail"),
        ("spawn_cow", "Cow", "animal"), ("spawn_sheep", "Sheep", "animal"), ("spawn_pig", "Pig", "animal"), ("spawn_chicken", "Chicken", "animal bird"), ("spawn_horse", "Horse", "animal ride"), ("spawn_deer", "Deer", "animal"), ("spawn_fox", "Fox", "animal"), ("spawn_rabbit", "Rabbit", "animal"), ("spawn_dog", "Dog", "animal pet"), ("spawn_cat", "Cat", "animal pet"), ("spawn_robin", "Robin", "animal bird"), ("spawn_bluebird", "Bluebird", "animal bird"), ("spawn_gull", "Seagull", "animal bird"), ("spawn_fish", "Fish", "animal water"), ("spawn_villager", "Villager", "person people") };
    public static void Init()
    {
        if (All.Count > 0) return; FurnDefs.LoadIndex(); foreach (var d in Blocks.All) if (!d.Flags.HasFlag(BF.Hidden) && d.Tab != null) Add(new Item { Key = d.Key, Name = d.Name, Tab = d.Tab, Kind = Kind.Block, Block = d, Find = d.Find });
        foreach (var it in All.ToArray()) if (it.Block?.Base != null) { var b = ByKey[it.Block.Base.Key]; it.Base = b; (b.Shapes ??= new() { b }).Add(it); }
        foreach (var f in FurnDefs.All) Add(new Item { Key = "f:" + f.Key, Name = f.Name, Tab = f.Tab, Kind = Kind.Furniture, Furn = f, Find = f.Key }); foreach (var (k, n, f) in tools) Add(new Item { Key = "t:" + k, Name = n, Tab = "Tools & creatures", Kind = Kind.Tool, Find = f });
        for (int i = 0; i < All.Count; i++) All[i].Icon = i; Icons.Load();
    }
    static void Add(Item i) { All.Add(i); ByKey[i.Key] = i; if (Blocks.Renamed.GetValueOrDefault(i.Key) is { } old) ByKey[old] = i; }
    public static Item Get(string k) => k != null && ByKey.TryGetValue(k, out var i) ? i : null;
    public static List<Item> Search(string q) { var w = q.ToLowerInvariant().Split(' ', StringSplitOptions.RemoveEmptyEntries); return All.Where(i => { var s = (i.Name + " " + i.Tab + " " + i.Find + " " + i.Key).ToLowerInvariant(); return w.All(s.Contains); }).OrderBy(i => i.Name.StartsWith(q, StringComparison.OrdinalIgnoreCase) ? 0 : i.Base == null ? 1 : 2).ToList(); }
}
public static class Icons
{
    public const int S = 96, Cols = 32; public static Texture2D Atlas; static readonly Dictionary<string, int> slot = new();
    public static void Load() { using var f = FileAccess.Open("res://assets/icons/icons.json", FileAccess.ModeFlags.Read); if (f == null) return; int n = 0; foreach (var k in Json.ParseString(f.GetAsText()).AsStringArray()) slot[k] = n++; Atlas = GD.Load<Texture2D>("res://assets/icons/icons.res"); }
    public static Rect2 Region(Item i) => slot.TryGetValue(i.Key, out int s) ? new(s % Cols * S, s / Cols * S, S, S) : new(0, 0, 1, 1);
    public static void Draw(CanvasItem c, Item i, Rect2 r, Color? tint = null) { if (i == null) return; if (Atlas == null || !slot.TryGetValue(i.Key, out int s)) { c.DrawRect(r.Grow(-r.Size.X * .2f), i.Block != null ? Mats.AvgOf(i.Block) : new Color(.6f, .5f, .4f)); return; } c.DrawTextureRectRegion(Atlas, r, new Rect2(s % Cols * S, s / Cols * S, S, S), tint ?? Colors.White); }
}
