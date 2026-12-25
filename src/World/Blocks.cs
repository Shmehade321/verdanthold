using System.Runtime.CompilerServices;
using Godot;
namespace Verdanthold;

public enum Shape : byte { Air, Cube, Log, Leaves, Slab, Stairs, Fence, Wall, Pane, Door, Trapdoor, Gate, Ladder, Vine, Torch, Cross, Water, Lava, Carpet, Snow, Lever, Button, Plate, Wire, Repeater, Lily, Column, Crop, Light, Panel, Rail, Piston, PistonHead, Beam, Machine, Sensor }
public enum Snd : byte { Stone, Grass, Dirt, Sand, Snow, Wood, Glass, Metal, Cloth, Leaves, Water }
[Flags] public enum BF : ushort { None = 0, Opaque = 1, Solid = 2, Sink = 4, Replace = 8, Falls = 16, Glass = 32, NeedsFloor = 64, Climb = 128, Hidden = 256, Biome = 512, Tick = 1024, Sway = 2048, Cube = 4096 }

/// <summary>One row of the shader's material table.</summary>
public sealed class Mat
{
    public string Tex; public float Scale = 2, Metal, Emit, Rough = 1, Normal = 1; public Color Tint = Colors.White; public string Overlay; public bool Biome; public int Id;
    public float Avg; // filled when textures load
}
public sealed class BlockDef
{
    public ushort Id; public string Key, Name, Tab; public Shape Shape; public BF Flags; public Snd Sound; public int Top, Side, Bottom; public int Leaf = -1; public byte R, G, B; public int Attn; public float LeafSize = 1.45f, PlantH = 1f;
    public string Family; public BlockDef Base; public string Find;
}
public struct Box { public float X0, Y0, Z0, X1, Y1, Z1; public int Mat; public bool Rot; public Box(float a, float b, float c, float d, float e, float f, int m = -1, bool r = false) { X0 = a / 16; Y0 = b / 16; Z0 = c / 16; X1 = d / 16; Y1 = e / 16; Z1 = f / 16; Mat = m; Rot = r; } }

public static class Blocks
{
    public static readonly List<BlockDef> All = new(); public static readonly Dictionary<string, BlockDef> ByKey = new(); public static readonly List<Mat> Mats = new(); static readonly Dictionary<string, int> matIds = new();
    public static readonly List<string> LeafTex = new();
    public const int MaxTypes = 4096;
    public static readonly BF[] Flags = new BF[MaxTypes]; public static readonly Shape[] Shapes = new Shape[MaxTypes]; public static readonly byte[] Attn = new byte[MaxTypes]; public static readonly ushort[] Emit = new ushort[MaxTypes];
    [MethodImpl(MethodImplOptions.AggressiveInlining)] public static bool Opaque(ushort b) => (Flags[b >> 4] & BF.Opaque) != 0;
    [MethodImpl(MethodImplOptions.AggressiveInlining)] public static bool Has(ushort b, BF f) => (Flags[b >> 4] & f) != 0;
    [MethodImpl(MethodImplOptions.AggressiveInlining)] public static Shape Sh(ushort b) => Shapes[b >> 4];
    public static BlockDef Def(ushort b) => All[b >> 4];
    public static ushort B(string key, int state = 0) => (ushort)(ByKey[key].Id << 4 | state);
    /// <summary>State-dependent light: lamps and lit devices only glow when on.</summary>
    [MethodImpl(MethodImplOptions.AggressiveInlining)] public static ushort EmitOf(ushort b) { var e = Emit[b >> 4]; if (e == 0) return 0; if (b >> 4 == LampSw && (b & 1) == 0 || b >> 4 == TorchPow && (b & 8) != 0) return 0; return e; }

    static int M(string tex, float scale = 2, float metal = 0, float emit = 0, float rough = 1, float normal = 1, Color? tint = null, string over = null, bool biome = false, string key = null)
    {
        key ??= tex + scale + tint + over + emit + metal + rough; if (matIds.TryGetValue(key, out var i)) return i;
        i = Mats.Count; Mats.Add(new Mat { Id = i, Tex = tex, Scale = scale, Metal = metal, Emit = emit, Rough = rough, Normal = normal, Tint = tint ?? Colors.White, Overlay = over, Biome = biome }); matIds[key] = i; return i;
    }
    static BlockDef Add(string key, string name, string tab, Shape s, BF f, Snd snd, int side, int top = -1, int bottom = -1, string find = "")
    {
        var d = new BlockDef { Id = (ushort)All.Count, Key = key, Name = name, Tab = tab, Shape = s, Flags = f, Sound = snd, Side = side, Top = top < 0 ? side : top, Bottom = bottom < 0 ? (top < 0 ? side : top) : bottom, Find = find };
        All.Add(d); ByKey[key] = d; Flags[d.Id] = f; Shapes[d.Id] = s; if (s == Shape.Cube && f.HasFlag(BF.Opaque)) Flags[d.Id] |= BF.Cube; if (s == Shape.Log) Flags[d.Id] |= BF.Cube; return d;
    }
    const BF CUBE = BF.Opaque | BF.Solid;
    static BlockDef Cube(string key, string name, string tab, Snd snd, int side, int top = -1, int bottom = -1, BF extra = 0) => Add(key, name, tab, Shape.Cube, CUBE | extra, snd, side, top, bottom);
    static BlockDef Glow(BlockDef d, int r, int g, int b) { d.R = (byte)r; d.G = (byte)g; d.B = (byte)b; Emit[d.Id] = (ushort)(r << 8 | g << 4 | b); return d; }
    static BlockDef At(BlockDef d, int a) { d.Attn = a; Attn[d.Id] = (byte)a; return d; }
    static int Leaf(string t) { int i = LeafTex.IndexOf(t); if (i < 0) { i = LeafTex.Count; LeafTex.Add(t); } return i; }
    static int Bark(string b, float sc) { float k = b switch { "bark_oak" => 3.0f, "bark_willow" => 3.6f, "bark_cherry" => 2.0f, "bark_pine" => 1.35f, _ => 1 }; return M(b, sc, tint: new(k, k * .97f, k * .92f)); }
    static BlockDef Plant(string key, string name, string tex, float h, BF extra = 0, string tab = "Nature") { var d = Add(key, name, tab, Shape.Cross, BF.Replace | BF.NeedsFloor | BF.Sway | extra, Snd.Grass, 0); d.Leaf = Leaf(tex); d.PlantH = h; if (!extra.HasFlag(BF.Replace)) { } return d; }
    static void Family(BlockDef b, bool wood = false, bool wall = true)
    {
        BlockDef V(string suf, string nm, Shape s, BF f) { var d = Add(b.Key + "_" + suf, b.Name + " " + nm, "Shapes", s, f, b.Sound, b.Side, b.Top, b.Bottom); d.Base = b; d.Family = b.Key; return d; }
        V("slab", "slab", Shape.Slab, BF.Solid | BF.Sink); V("stairs", "stairs", Shape.Stairs, BF.Solid | BF.Sink);
        if (wood) { V("fence", "fence", Shape.Fence, BF.Solid); V("gate", "gate", Shape.Gate, BF.Solid); V("trapdoor", "trapdoor", Shape.Trapdoor, BF.Solid); } else if (wall) V("wall", "wall", Shape.Wall, BF.Solid);
        V("column", "column", Shape.Column, BF.Solid); V("panel", "panel", Shape.Panel, BF.Solid); V("beam", "beam", Shape.Beam, BF.Solid);
    }
    public static readonly (string key, string name, Color c)[] Dyes = {
        ("white","White",new(.93f,.93f,.92f)),("light_grey","Light grey",new(.62f,.63f,.63f)),("grey","Grey",new(.27f,.29f,.31f)),("black","Black",new(.055f,.055f,.065f)),("brown","Brown",new(.30f,.17f,.09f)),("red","Red",new(.60f,.06f,.05f)),("orange","Orange",new(.88f,.33f,.04f)),("yellow","Yellow",new(.92f,.66f,.08f)),
        ("lime","Lime",new(.38f,.62f,.07f)),("green","Green",new(.13f,.30f,.09f)),("teal","Teal",new(.05f,.36f,.36f)),("cyan","Cyan",new(.08f,.52f,.66f)),("blue","Blue",new(.08f,.16f,.52f)),("purple","Purple",new(.30f,.10f,.46f)),("magenta","Magenta",new(.62f,.13f,.48f)),("pink","Pink",new(.90f,.48f,.56f)) };

    public static int Air, Water, Lava, Stone, Dirt, Grass, Sand, Gravel, Snow, SnowLayer, Bedrock, LampSw, Wire, Torch, Lever, Button, PlateStone, Tnt, Repeater, TorchPow, Piston, PistonHead, LightAir, Farmland, Wheat, Ice, Obsidian, Leaf0, Leaf1, Glass, Coral0, Coral1, Comparator, Observer, Dispenser, Note, RailPower, RailDetect, Sensor; public static int SeaKelp, SeaGrass, SeaFan, SeaHorn, SeaTube; public static bool Seabed(int id) => id == Sand || id == Gravel || id == Dirt || id >= Coral0 && id <= Coral1;
    public static ushort Default(int id) => (ushort)(id << 4);
    static Blocks()
    {
        const string N = "Nature", E = "Earth", W = "Wood", Bd = "Building", F = "Floors", C = "Colour", L = "Glass & light", X = "Machines";
        Add("air", "Air", null, Shape.Air, BF.Replace | BF.Hidden, Snd.Stone, M("stone", 4)); Air = 0;
        int stone = M("stone", 4), dirt = M("dirt", 2);
        Stone = Cube("stone", "Stone", E, Snd.Stone, stone).Id;
        Grass = Cube("grass", "Grass", N, Snd.Grass, M("dirt", 2, over: "turf", biome: true), M("turf", 2, biome: true, tint: new(1.0f, 1.0f, 1.0f)), dirt, BF.Tick | BF.Biome).Id;
        Dirt = Cube("dirt", "Dirt", N, Snd.Dirt, dirt).Id;
        Cube("forest_grass", "Forest floor", N, Snd.Grass, M("dirt", 2, over: "forest_floor", biome: true), M("forest_floor", 2, biome: true), dirt, BF.Biome);
        Cube("podzol", "Podzol", N, Snd.Grass, M("dirt", 2, over: "podzol"), M("podzol", 2), dirt);
        Cube("autumn_floor", "Fallen leaves", N, Snd.Leaves, M("dirt", 2, over: "autumn_floor"), M("autumn_floor", 2), dirt);
        Cube("snowy_grass", "Snowy grass", N, Snd.Snow, M("dirt", 2, over: "snow"), M("snow", 4), dirt);
        Cube("mud", "Mud", N, Snd.Dirt, M("mud", 2, rough: .7f)); Cube("moss", "Moss", N, Snd.Grass, M("moss", 2)); Cube("clay", "Clay", N, Snd.Dirt, M("clay", 2));
        Sand = Cube("sand", "Sand", N, Snd.Sand, M("sand", 4), extra: BF.Falls).Id; Cube("red_sand", "Red sand", N, Snd.Sand, M("red_sand", 4), extra: BF.Falls); Gravel = Cube("gravel", "Gravel", N, Snd.Sand, M("gravel", 2), extra: BF.Falls).Id;
        foreach (var (k, n, c) in new[] { ("rose", "Rose coral", new Color(1.05f, .42f, .52f)), ("amber", "Amber coral", new Color(1.25f, .72f, .30f)), ("violet", "Violet coral", new Color(.62f, .46f, .98f)) }) { Coral1 = Cube("coral_" + k, n, N, Snd.Stone, M("sandstone", 1, normal: 1.4f, tint: c)).Id; if (Coral0 == 0) Coral0 = Coral1; }
        SeaKelp = Leaf("sea_kelp"); SeaGrass = Leaf("sea_grass"); SeaFan = Leaf("sea_fan"); SeaHorn = Leaf("sea_horn"); SeaTube = Leaf("sea_tube");
        Snow = Cube("snow", "Snow", N, Snd.Snow, M("snow", 4)).Id; Cube("packed_snow", "Packed snow", N, Snd.Snow, M("snow_packed", 2));
        var ice = Cube("ice", "Ice", N, Snd.Glass, M("ice", 2, rough: .5f)); Ice = ice.Id; Cube("blue_ice", "Blue ice", N, Snd.Glass, M("ice_blue", 2, rough: .5f));
        Cube("dry_ground", "Cracked earth", N, Snd.Dirt, M("dry_ground", 2)); Farmland = Cube("farmland", "Farmland", N, Snd.Dirt, dirt, M("farmland", 2)).Id;
        Bedrock = Cube("bedrock", "Bedrock", E, Snd.Stone, M("basalt", 2, tint: new(.5f, .5f, .55f))).Id;
        var st = new List<BlockDef> { All[Stone] };
        BlockDef S(string k, string n, string tex, float sc = 2, string tab = E, Snd snd = Snd.Stone, Color? tint = null, float metal = 0, float rough = 1) { var d = Cube(k, n, tab, snd, M(tex, sc, tint: tint, metal: metal, rough: rough)); st.Add(d); return d; }
        S("deepslate", "Deepslate", "deepslate", 4); S("granite", "Granite", "granite"); S("basalt", "Basalt", "basalt", 4); S("lichen_rock", "Lichen rock", "lichen_rock"); Obsidian = S("obsidian", "Obsidian", "obsidian", 2, rough: .4f).Id;
        S("sandstone", "Sandstone", "sandstone"); S("red_sandstone", "Red sandstone", "sandstone", 2, tint: new(.86f, .55f, .42f)); S("white_sandstone", "Pale sandstone", "sandstone", 2, tint: new(1.05f, 1.08f, 1.1f));
        S("cobblestone", "Cobblestone", "cobblestone"); S("mossy_cobblestone", "Mossy cobblestone", "mossy_cobble");
        foreach (var o in new[] { ("coal", "Coal ore"), ("iron", "Iron ore"), ("copper", "Copper ore"), ("gold", "Gold ore"), ("lapis", "Lapis ore"), ("ruby", "Ruby ore"), ("emerald", "Emerald ore"), ("diamond", "Diamond ore") }) Cube("ore_" + o.Item1, o.Item2, E, Snd.Stone, M("ore_" + o.Item1, 1, metal: o.Item1 is "gold" or "copper" ? .35f : 0));
        S("stone_bricks", "Stone bricks", "stone_bricks", 2, Bd); S("stacked_stone", "Stacked stone", "stacked_stone", 2, Bd); S("castle_stone", "Castle stone", "sandstone_blocks", 2, Bd); S("rubble_stone", "Rubble wall", "stone_medieval", 2, Bd); S("limestone_bricks", "Limestone bricks", "sandstone_bricks", 2, Bd);
        S("brick", "Red bricks", "brick_red", 2, Bd); S("old_brick", "Weathered bricks", "brick_castle", 2, Bd); S("white_brick", "Whitewashed bricks", "brick_white", 2, Bd); S("yellow_brick", "Yellow bricks", "brick_yellow", 2, Bd); S("glazed_brick", "Glazed bricks", "tile_blue", 2, Bd); S("dark_brick", "Dark bricks", "brick_dark", 2, Bd); S("mossy_brick", "Mossy bricks", "brick_mossy", 2, Bd);
        S("cinder_block", "Cinder blocks", "cinder_block", 2, Bd); S("concrete_raw", "Cast concrete", "concrete_raw", 2, Bd); S("concrete_panels", "Concrete cladding", "concrete_panels", 2, Bd); S("plaster", "Plaster", "plaster", 2, Bd); S("stucco", "White stucco", "stucco", 2, Bd); S("clay_plaster", "Clay plaster", "clay_plaster", 2, Bd);
        S("fluted_stone", "Fluted stone", "fluted", 1, Bd); S("roof_clay", "Clay roof tiles", "roof_clay", 2, Bd); S("roof_grey", "Slate roof", "roof_grey", 2, Bd); S("roof_shingle", "Shingle roof", "roof_slate", 2, Bd); S("thatch", "Thatch", "thatch", 2, Bd, Snd.Grass);
        S("iron_block", "Brushed steel", "metal_brushed", 2, Bd, Snd.Metal, metal: .9f, rough: .8f); S("gold_block", "Gold", "metal_brushed", 2, Bd, Snd.Metal, new(1.75f, 1.18f, .40f), .95f, .55f); S("copper_block", "Copper", "metal_brushed", 2, Bd, Snd.Metal, new(1.55f, .78f, .48f), .95f, .7f); S("diamond_plate", "Diamond plate", "metal_plate", 1, Bd, Snd.Metal, metal: .8f); S("corrugated", "Corrugated steel", "corrugated", 2, Bd, Snd.Metal, metal: .7f); S("rusty_metal", "Rusty metal", "rusty_metal", 2, Bd, Snd.Metal, metal: .35f); S("green_metal", "Painted green metal", "metal_green", 2, Bd, Snd.Metal);
        S("marble", "Marble", "marble", 2, F, rough: .45f); S("black_marble", "Black marble", "marble", 2, F, tint: new(.10f, .10f, .115f), rough: .35f); S("tile_marble", "Stone mosaic", "tile_marble", 2, F, rough: .7f); S("tile_metro", "Metro tiles", "tile_metro", 2, F, rough: .5f); S("tile_checker", "Checkered paving", "tile_checker", 2, F); S("tile_floor", "Stone check tiles", "tile_floor", 2, F, rough: .7f); S("tile_interior", "Diagonal tiles", "tile_interior", 2, F, rough: .7f);
        S("tile_mosaic", "Marble mosaic", "tile_mosaic", 2, F, rough: .7f); S("tile_square", "Small square tiles", "tile_square", 2, F); S("tile_terracotta", "Terracotta tiles", "tile_terracotta", 2, F); S("terrazzo", "Terrazzo", "terrazzo", 2, F, rough: .7f); S("slate_floor", "Slate floor", "slate_floor", 2, F); S("pavers", "Interlocking pavers", "pavers", 2, F); S("pavement_herringbone", "Herringbone paving", "pavement_herringbone", 2, F); S("cobble_road", "Cobbled road", "cobble_road", 2, F); S("stone_path", "Flagstone path", "stone_path", 2, F); S("asphalt", "Asphalt", "asphalt", 4, F); S("gravel_road", "Dirt road", "gravel_road", 2, F, Snd.Dirt);
        foreach (var d in st) Family(d);
        var wd = new List<BlockDef>(); BlockDef P(string k, string n, string tex, string tab = W, Color? tint = null, float rough = 1) { var d = Cube(k, n, tab, Snd.Wood, M(tex, 2, tint: tint, rough: rough)); wd.Add(d); return d; }
        P("planks_oak", "Oak planks", "planks_oak"); P("planks_walnut", "Walnut planks", "planks_walnut"); P("planks_pine", "Bleached pine planks", "planks_pine"); P("planks_white", "White panelling", "planks_white"); P("planks_cedar", "Cedar planks", "planks_cedar"); P("planks_mahogany", "Mahogany decking", "planks_deck"); P("planks_weathered", "Weathered planks", "planks_weathered"); P("siding", "Log siding", "siding"); P("bamboo", "Bamboo", "bamboo"); P("plywood", "Plywood", "plywood"); P("veneer_oak", "Oak veneer", "veneer_oak"); P("veneer_walnut", "Walnut veneer", "veneer_walnut", rough: .7f); P("panel_wood", "Carved panels", "panel_wood", rough: .7f);
        P("parquet_herringbone", "Herringbone parquet", "parquet_herringbone", F, rough: .7f); P("parquet_diagonal", "Cherry parquet", "parquet_diagonal", F, rough: .7f); P("laminate", "Pale floorboards", "laminate", F, rough: .7f); P("tatami", "Tatami mat", "tatami", F);
        foreach (var d in wd) Family(d, true);
        foreach (var (k, n, bark, end, sc) in new[] { ("oak", "Oak", "bark_oak", "end_oak", 1f), ("birch", "Birch", "bark_birch", "end_birch", 1f), ("spruce", "Spruce", "bark_grey", "end_pine", 1f), ("pine", "Pine", "bark_pine", "end_pine", 2f), ("willow", "Willow", "bark_willow", "end_dark", 1f), ("palm", "Palm", "bark_palm", "end_pine", 1f), ("cherry", "Cherry", "bark_cherry", "end_cherry", 1f), ("jungle", "Jungle", "bark_plane", "end_oak", 2f) })
        { Add("log_" + k, n + " log", W, Shape.Log, CUBE, Snd.Wood, Bark(bark, sc), M(end, 1)); Add("trunk_" + k, n + " trunk", W, Shape.Column, BF.Solid, Snd.Wood, Bark(bark, sc), M(end, 1)); }
        foreach (var (k, n, tex, sz) in new[] { ("oak", "Oak leaves", "leaves_oak", 1.55f), ("beech", "Beech leaves", "leaves_beech", 1.5f), ("birch", "Birch leaves", "leaves_birch", 1.5f), ("maple", "Maple leaves", "leaves_maple", 1.5f), ("autumn", "Autumn leaves", "leaves_autumn", 1.5f), ("golden", "Golden leaves", "leaves_golden", 1.5f), ("spruce", "Spruce branches", "leaves_spruce", 1.7f), ("pine", "Pine branches", "leaves_pine", 1.6f), ("jungle", "Jungle leaves", "leaves_jungle", 1.7f), ("willow", "Willow leaves", "leaves_willow", 1.8f), ("palm", "Palm leaves", "leaves_palm", 2.6f), ("cherry", "Cherry blossom", "leaves_cherry", 1.55f), ("acacia", "Acacia leaves", "leaves_acacia", 1.5f), ("hedge", "Ivy hedge", "leaves_ivy", 1.3f) })
        { var d = At(Add("leaves_" + k, n, N, Shape.Leaves, BF.Solid | BF.Sway, Snd.Leaves, 0), 1); d.Leaf = Leaf(tex); d.LeafSize = sz; if (Leaf0 == 0) Leaf0 = d.Id; Leaf1 = d.Id; }
        foreach (var (k, n, c) in Dyes) { S("concrete_" + k, n + " concrete", "concrete", 2, C, tint: c * 1.5f); }
        foreach (var (k, n, c) in Dyes) S("plaster_" + k, n + " plaster", "plaster", 2, C, tint: c * 1.25f);
        for (int i = st.Count - 32; i < st.Count; i++) Family(st[i], false, false);
        foreach (var (k, n, c) in Dyes) { int m = M("velvet", 1, tint: c * 1.75f); Cube("wool_" + k, n + " velvet", C, Snd.Cloth, m); Add("wool_" + k + "_panel", n + " velvet hanging", C, Shape.Panel, BF.Solid, Snd.Cloth, m); }
        foreach (var (k, n, c) in Dyes) Cube("tile_" + k, n + " glazed tile", C, Snd.Stone, M("tile_metro", 1, tint: c * 1.05f, rough: .35f));
        foreach (var (k, n, c) in Dyes) Cube("metal_" + k, n + " painted metal", C, Snd.Metal, M("metal_blue", 2, tint: c * 1.5f, rough: .7f));
        foreach (var (k, n, c) in Dyes) { var d = Add("carpet_" + k, n + " carpet", C, Shape.Carpet, BF.Solid | BF.NeedsFloor, Snd.Cloth, M("velvet", 1, tint: c * 1.7f)); }
        Cube("leather", "Leather", C, Snd.Cloth, M("leather", 1)); Cube("tweed", "Tweed", C, Snd.Cloth, M("wool", 1)); Cube("hessian", "Hessian", C, Snd.Cloth, M("hessian", 1)); Cube("carpet_block", "Woven carpet", C, Snd.Cloth, M("carpet", 1, tint: new(1.2f, 1f, .8f)));
        int pl = All.First(q => q?.Key == "stucco").Side; foreach (var k in new[] { "parquet_herringbone", "parquet_diagonal", "laminate", "tatami", "planks_oak" }) { var d = All.First(q => q?.Key == k); Cube("storey_" + k, d.Name + " over a ceiling", F, Snd.Wood, pl, d.Side, pl); }
        int frame = M("smooth", 1, tint: new(.16f, .16f, .17f)), wframe = M("smooth", 1, tint: new(.95f, .95f, .93f));
        Glass = Add("glass", "Glass", L, Shape.Cube, BF.Solid | BF.Glass, Snd.Glass, M("smooth", 1, tint: new(.93f, .97f, .96f), key: "glass")).Id; Add("glass_pane", "Glass pane", L, Shape.Pane, BF.Solid | BF.Glass, Snd.Glass, M("smooth", 1, key: "glass"), frame, wframe);
        foreach (var (k, n, c) in Dyes) { int m = M("smooth", 1, tint: c, key: "glass_" + k); Add("glass_" + k, n + " glass", L, Shape.Cube, BF.Solid | BF.Glass, Snd.Glass, m); Add("glass_pane_" + k, n + " glass pane", L, Shape.Pane, BF.Solid | BF.Glass, Snd.Glass, m, frame, wframe); }
        Add("iron_bars", "Iron bars", L, Shape.Pane, BF.Solid, Snd.Metal, M("smooth", 1, .8f, tint: new(.10f, .10f, .11f)));
        Torch = Glow(Add("torch", "Torch", L, Shape.Torch, BF.NeedsFloor, Snd.Wood, M("bark_oak", 1), M("smooth", 1, emit: 5.5f, tint: new(1f, .66f, .26f))), 15, 14, 12).Id;
        void G(string k, string n, string tex, Color t, float e, int r, int g, int b, float sc = 1) => Glow(Cube(k, n, L, Snd.Glass, M(tex, sc, emit: e, tint: t, rough: .5f)), r, g, b);
        G("lamp_warm", "Warm light panel", "lamp_panel", new(1, .80f, .55f), 3.2f, 15, 14, 12); G("lamp_white", "White light panel", "lamp_panel", new(.95f, .97f, 1), 3.2f, 15, 15, 15); G("lamp_grid", "Lattice lantern", "lamp_grid", new(1, .72f, .42f), 3f, 15, 13, 10); G("glowstone", "Glowstone", "ice", new(3.4f, 2.0f, .7f), 3.2f, 15, 14, 11, 1); G("magma", "Magma", "lava", new(.9f, .6f, .5f), 1.6f, 11, 5, 2);
        foreach (var (k, n, c, r, g, b) in new[] { ("red", "Red", new Color(1, .10f, .08f), 15, 2, 2), ("orange", "Orange", new Color(1, .42f, .08f), 15, 7, 2), ("green", "Green", new Color(.15f, 1, .25f), 3, 15, 5), ("cyan", "Cyan", new Color(.12f, .85f, 1), 3, 13, 15), ("blue", "Blue", new Color(.12f, .25f, 1), 3, 5, 15), ("purple", "Purple", new Color(.58f, .18f, 1), 10, 4, 15), ("pink", "Pink", new Color(1, .28f, .62f), 15, 5, 11) }) G("neon_" + k, n + " neon", "smooth", c, 3.4f, r, g, b);
        Water = At(Add("water", "Water", N, Shape.Water, BF.Replace, Snd.Water, 0), 1).Id; Lava = Glow(Add("lava", "Lava", N, Shape.Lava, BF.Replace, Snd.Water, M("lava", 4, emit: 4.5f)), 15, 10, 5).Id;
        int door = M("planks_oak", 2), dd = M("panel_wood", 2), dw = M("smooth", 1, tint: new(.92f, .92f, .90f)), dk = M("smooth", 1, tint: new(.05f, .08f, .10f)), brass = M("metal_brushed", 1, .95f, tint: new(1.5f, 1.05f, .45f), rough: .6f);
        Add("door_oak", "Oak door", X, Shape.Door, BF.Solid, Snd.Wood, door, brass); Add("door_walnut", "Walnut door", X, Shape.Door, BF.Solid, Snd.Wood, M("planks_walnut", 2), brass); Add("door_mahogany", "Panelled door", X, Shape.Door, BF.Solid, Snd.Wood, dd, brass); Add("door_white", "White door", X, Shape.Door, BF.Solid, Snd.Wood, dw, frame); Add("door_black", "Black door", X, Shape.Door, BF.Solid, Snd.Wood, dk, brass); Add("door_red", "Red door", X, Shape.Door, BF.Solid, Snd.Wood, M("smooth", 1, tint: new(.42f, .05f, .04f)), brass); Add("door_iron", "Steel door", X, Shape.Door, BF.Solid, Snd.Metal, M("metal_brushed", 2, .9f), frame);
        Add("ladder", "Ladder", X, Shape.Ladder, BF.Climb, Snd.Wood, M("veneer_oak", 1)); var iv = Add("ivy", "Climbing ivy", N, Shape.Vine, BF.Climb | BF.Sway, Snd.Leaves, 0); iv.Leaf = Leaf("leaves_ivy");
        Wire = Add("wire", "Signal wire", X, Shape.Wire, BF.NeedsFloor, Snd.Stone, M("smooth", 1, tint: new(.45f, .02f, .02f), key: "wire0"), M("smooth", 1, emit: 2.6f, tint: new(1f, .10f, .05f), key: "wire1")).Id; Lever = Add("lever", "Lever", X, Shape.Lever, BF.None, Snd.Wood, M("veneer_oak", 1), M("cobblestone", 1)).Id; Button = Add("button", "Button", X, Shape.Button, BF.None, Snd.Stone, M("smooth", 1, tint: new(.45f, .45f, .47f))).Id; PlateStone = Add("pressure_plate", "Pressure plate", X, Shape.Plate, BF.NeedsFloor, Snd.Stone, M("stone", 2)).Id;
        Repeater = Add("repeater", "Repeater", X, Shape.Repeater, BF.NeedsFloor | BF.Solid, Snd.Stone, M("smooth", 1, tint: new(.42f, .42f, .44f)), M("smooth", 1, emit: 2.6f, tint: new(1f, .10f, .05f), key: "wire1"), M("smooth", 1, tint: new(.45f, .02f, .02f), key: "wire0")).Id; TorchPow = Glow(Add("signal_torch", "Signal torch", X, Shape.Torch, BF.NeedsFloor, Snd.Wood, M("bark_oak", 1), M("smooth", 1, emit: 5, tint: new(1f, .12f, .06f))), 7, 1, 1).Id;
        LampSw = Glow(Cube("signal_lamp", "Signal lamp", X, Snd.Glass, M("lamp_grid", 1, tint: new(.42f, .32f, .22f)), M("lamp_grid", 1, tint: new(1, .74f, .45f), emit: 3.2f)), 15, 13, 10).Id;
        Piston = Add("piston", "Piston", X, Shape.Piston, BF.Solid, Snd.Metal, M("cobblestone", 1), M("veneer_oak", 1)).Id; PistonHead = Add("piston_head", "Piston head", null, Shape.PistonHead, BF.Solid | BF.Hidden, Snd.Metal, M("veneer_oak", 1), M("metal_brushed", 1, .9f)).Id;
        Tnt = Cube("tnt", "TNT", X, Snd.Grass, M("tnt", 1), M("smooth", 1, tint: new(.7f, .62f, .5f))).Id; Cube("signal_block", "Signal block", X, Snd.Metal, M("smooth", 1, emit: .5f, tint: new(.7f, .05f, .04f)));
        Comparator = Add("comparator", "Comparator", X, Shape.Repeater, BF.NeedsFloor | BF.Solid, Snd.Stone, M("smooth", 1, tint: new(.62f, .60f, .55f), key: "comparator"), M("smooth", 1, emit: 2.6f, tint: new(1f, .10f, .05f), key: "wire1"), M("smooth", 1, tint: new(.45f, .02f, .02f), key: "wire0")).Id;
        Observer = Add("observer", "Observer", X, Shape.Machine, BF.Solid, Snd.Stone, M("cobblestone", 1, tint: new(.62f, .62f, .66f), key: "observer"), M("smooth", 1, tint: new(.05f, .05f, .06f), key: "machine_dark"), M("smooth", 1, tint: new(.45f, .02f, .02f), key: "wire0")).Id; Dispenser = Add("dispenser", "Dispenser", X, Shape.Machine, BF.Solid, Snd.Stone, M("cobblestone", 1), M("smooth", 1, tint: new(.05f, .05f, .06f), key: "machine_dark"), M("metal_brushed", 1, .95f, tint: new(1.5f, 1.05f, .45f), rough: .6f)).Id; Lit = M("smooth", 1, emit: 2.6f, tint: new(1f, .10f, .05f), key: "wire1");
        Note = Cube("note_block", "Note block", X, Snd.Wood, M("veneer_walnut", 1), M("panel_wood", 1)).Id; Sensor = Add("daylight_sensor", "Daylight sensor", X, Shape.Sensor, BF.Solid, Snd.Wood, M("veneer_oak", 1), M("smooth", 1, tint: new(.10f, .16f, .30f), rough: .35f, key: "sensor_day"), M("smooth", 1, tint: new(.42f, .30f, .12f), rough: .35f, key: "sensor_night")).Id;
        Add("rail", "Rail", X, Shape.Rail, BF.NeedsFloor, Snd.Metal, M("metal_brushed", 1, .9f, rough: .7f), M("planks_weathered", 1)); RailPower = Add("rail_powered", "Powered rail", X, Shape.Rail, BF.NeedsFloor, Snd.Metal, M("metal_brushed", 1, .95f, tint: new(1.5f, 1.05f, .45f), rough: .6f), M("planks_weathered", 1), M("smooth", 1, tint: new(.45f, .02f, .02f), key: "wire0")).Id; RailDetect = Add("rail_detector", "Detector rail", X, Shape.Rail, BF.NeedsFloor, Snd.Metal, M("metal_brushed", 1, .9f, rough: .7f), M("planks_weathered", 1), M("smooth", 1, tint: new(.45f, .45f, .47f), key: "plate_rail")).Id;
        Cube("bookshelf", "Bookshelf", W, Snd.Wood, M("books", 1), M("veneer_walnut", 1)); Cube("cactus", "Cactus", N, Snd.Cloth, M("cactus", 1), M("cactus", 1, tint: new(1.3f, 1.2f, 1.1f))); Cube("pumpkin", "Pumpkin", N, Snd.Wood, M("pumpkin", 1)); Cube("melon", "Melon", N, Snd.Wood, M("melon", 1)); Glow(Cube("jack_lantern", "Lit pumpkin", L, Snd.Wood, M("pumpkin", 1, emit: 1.6f)), 15, 12, 7);
        Plant("grass_short", "Short grass", "grass_short", .8f, BF.Biome); Plant("grass_tall", "Tall grass", "grass_tall", 1.25f, BF.Biome); Plant("grass_seed", "Meadow grass", "grass_seed", 1.0f, BF.Biome); Plant("grass_dry", "Dry grass", "grass_dry", .9f); Plant("reeds", "Reeds", "reeds", 1.9f);
        foreach (var (k, n, h) in new[] { ("fern_02", "Fern", 1.1f), ("nettle_plant", "Nettles", 1.1f), ("weed_plant_02", "Broad weed", .8f), ("shrub_sorrel_01", "Sorrel", .8f), ("shrub_02", "Heath shrub", 1.2f), ("shrub_03", "Bush", 1.2f), ("shrub_04", "Leafy bush", 1.2f), ("flower_empodium", "Empodium", .6f), ("flower_gazania", "Gazania", .6f), ("flower_heliophila", "Blue heliophila", .8f), ("flower_stinkkruid", "Yellow stinkkruid", .7f), ("flower_ursinia", "Orange ursinia", .7f), ("dandelion_01", "Dandelion", .6f), ("periwinkle_plant", "Periwinkle", .7f), ("crystalline_iceplant", "Iceplant", .5f), ("cheiridopsis_succulent", "Succulent", .5f), ("fir_sapling", "Fir sapling", 1.3f) }) Plant(k, n, "plant_" + k, h, k == "fir_sapling" ? BF.Tick : 0);
        Wheat = Add("wheat", "Wheat", N, Shape.Crop, BF.NeedsFloor | BF.Sway | BF.Tick | BF.Replace, Snd.Grass, 0).Id; All[Wheat].Leaf = Leaf("wheat"); var ly = Add("lily", "Lily pad", N, Shape.Lily, BF.NeedsFloor, Snd.Leaves, 0); ly.Leaf = Leaf("leaves_jungle");
        SnowLayer = Add("snow_layer", "Snow layer", N, Shape.Snow, BF.NeedsFloor | BF.Replace, Snd.Snow, M("snow", 4)).Id;
        LightAir = Add("light_air", "Hidden light", null, Shape.Light, BF.Replace | BF.Hidden, Snd.Glass, 0).Id; // state picks the brightness and hue for furniture lamps
    }
    public static readonly ushort[] LightAirEmit = { 0, 0xFEC, 0xFED, 0xFFF, 0xFDA, 0xCB9, 0x876, 0x9BF, 0xFB7, 0xDCA };

    static int Lit; static int Rot(Span<Box> o, int n, int f) { for (int i = 0; i < n; i++) { ref var b = ref o[i]; for (int k = 0; k < f; k++) { (b.X0, b.X1, b.Z0, b.Z1) = (1 - b.Z1, 1 - b.Z0, b.X0, b.X1); } } return n; } // facing 0:+Z 1:-X 2:-Z 3:+X
    public static readonly Vector3I[] Face = { new(1, 0, 0), new(-1, 0, 0), new(0, 1, 0), new(0, -1, 0), new(0, 0, 1), new(0, 0, -1) };
    public static readonly Vector3I[] Facing = { new(0, 0, 1), new(-1, 0, 0), new(0, 0, -1), new(1, 0, 0) };
    static readonly int[] FacingToFace = { 4, 1, 5, 0 };
    /// <summary>Fills the boxes that make up a block. nb holds the six neighbours in Face order. detail adds parts that matter only for looks.</summary>
    public static int Boxes(ushort b, ReadOnlySpan<ushort> nb, Span<Box> o, bool detail)
    {
        var d = All[b >> 4]; int s = b & 15, n = 0;
        switch (d.Shape)
        {
            case Shape.Slab: o[0] = s switch { 0 => new(0, 0, 0, 16, 8, 16), 1 => new(0, 8, 0, 16, 16, 16), 2 => new(0, 0, 8, 16, 16, 16), 3 => new(0, 0, 0, 8, 16, 16), 4 => new(0, 0, 0, 16, 16, 8), _ => new(8, 0, 0, 16, 16, 16) }; return 1;
            case Shape.Panel: { o[0] = s switch { 4 => new(0, 0, 0, 16, 2, 16), 5 => new(0, 14, 0, 16, 16, 16), _ => new(0, 0, 14, 16, 16, 16) }; return s < 4 ? Rot(o, 1, s) : 1; }
            case Shape.Beam: o[0] = s switch { 1 => new(0, 4, 4, 16, 12, 12, d.Side, true), 2 => new(4, 4, 0, 12, 12, 16, d.Side, true), _ => new(4, 0, 4, 12, 16, 12) }; return 1;
            case Shape.Stairs: { bool up = (s & 4) != 0; o[0] = up ? new(0, 8, 0, 16, 16, 16) : new(0, 0, 0, 16, 8, 16); int f = s & 3; // back half is towards facing
                    int back = StairF(nb, FacingToFace[f], up), front = StairF(nb, FacingToFace[(f + 2) & 3], up); float y0 = up ? 0 : 8, y1 = up ? 8 : 16;
                    if (back >= 0 && ((back - f) & 1) == 1) { o[1] = ((back - f) & 3) == 1 ? new(0, y0, 8, 8, y1, 16) : new(8, y0, 8, 16, y1, 16); Rot(o.Slice(1), 1, f); return 2; } // outer corner
                    o[1] = new(0, y0, 8, 16, y1, 16); n = 2; if (front >= 0 && ((front - f) & 1) == 1) { o[2] = ((front - f) & 3) == 1 ? new(0, y0, 0, 8, y1, 8) : new(8, y0, 0, 16, y1, 8); n = 3; } Rot(o.Slice(1), n - 1, f); return n; }
            case Shape.Fence: o[n++] = new(6, 0, 6, 10, detail ? 17 : 24, 10); for (int f = 0; f < 4; f++) if (Joins(d.Shape, nb[FacingToFace[f]])) { if (detail) { o[n++] = new(7, 12, 10, 9, 15, 16, d.Side, true); Rot(o.Slice(n - 1), 1, f); o[n++] = new(7, 5, 10, 9, 8, 16, d.Side, true); Rot(o.Slice(n - 1), 1, f); } else { o[n++] = new(6.5f, 0, 10, 9.5f, 24, 16); Rot(o.Slice(n - 1), 1, f); } } return n;
            case Shape.Wall: { int c = 0, m = 0; for (int f = 0; f < 4; f++) if (Joins(d.Shape, nb[FacingToFace[f]])) { c++; m |= 1 << f; } bool line = m == 5 || m == 10; float h = detail ? 14 : 24; if (!line || nb[2] != 0) o[n++] = new(4, 0, 4, 12, detail ? 16 : 24, 12); if (line && nb[2] == 0) { o[n++] = m == 5 ? new(5, 0, 0, 11, h, 16) : new(0, 0, 5, 16, h, 11); return n; } for (int f = 0; f < 4; f++) if ((m >> f & 1) != 0) { o[n++] = new(5, 0, 12, 11, h, 16); Rot(o.Slice(n - 1), 1, f); } return n; }
            case Shape.Pane: { int m = 0; for (int f = 0; f < 4; f++) if (Joins(d.Shape, nb[FacingToFace[f]])) m |= 1 << f; if (m == 0) m = 15; if (m == 1 || m == 4) m = 5; if (m == 2 || m == 8) m = 10; bool bars = !d.Flags.HasFlag(BF.Glass);
                    if (bars && detail) { for (int k = 0; k < 4; k++) { if ((m & 1) != 0) o[n++] = new(7.4f, 0, 9 + k * 2 - .6f, 8.6f, 16, 9 + k * 2 + .6f); if ((m & 4) != 0) o[n++] = new(7.4f, 0, 7 - k * 2 - .6f, 8.6f, 16, 7 - k * 2 + .6f); if ((m & 2) != 0) o[n++] = new(7 - k * 2 - .6f, 0, 7.4f, 7 - k * 2 + .6f, 16, 8.6f); if ((m & 8) != 0) o[n++] = new(9 + k * 2 - .6f, 0, 7.4f, 9 + k * 2 + .6f, 16, 8.6f); } if ((m & 5) != 0) { o[n++] = new(7.2f, 1, (m & 4) != 0 ? 0 : 8, 8.8f, 2, (m & 1) != 0 ? 16 : 8); o[n++] = new(7.2f, 14, (m & 4) != 0 ? 0 : 8, 8.8f, 15, (m & 1) != 0 ? 16 : 8); } if ((m & 10) != 0) { o[n++] = new((m & 2) != 0 ? 0 : 8, 1, 7.2f, (m & 8) != 0 ? 16 : 8, 2, 8.8f); o[n++] = new((m & 2) != 0 ? 0 : 8, 14, 7.2f, (m & 8) != 0 ? 16 : 8, 15, 8.8f); } return n; }
                    if (m == 5) { o[n++] = new(7, 0, 0, 9, 16, 16); } else if (m == 10) { o[n++] = new(0, 0, 7, 16, 16, 9); } else for (int f = 0; f < 4; f++) if ((m >> f & 1) != 0) { o[n++] = new(7, 0, n == 0 ? 7 : 9, 9, 16, 16); Rot(o.Slice(n - 1), 1, f); }
                    if (detail && !bars) { bool u = Blocks.Sh(nb[2]) != Shape.Pane, dn = Blocks.Sh(nb[3]) != Shape.Pane; int k = n; for (int i = 0; i < k; i++) { var q = o[i]; bool x = q.X1 - q.X0 > q.Z1 - q.Z0; if (u) o[n++] = Fr(q, 14.6f, 16, d.Top); if (dn) o[n++] = Fr(q, 0, 1.4f, d.Top); }
                        static bool Shut(ushort q) => Opaque(q) || Sh(q) == Shape.Pane; if (d.Bottom != d.Side && (m == 5 || m == 10) && Shut(nb[2]) && Shut(nb[3])) { int c = d.Bottom; // a window gets a painted casing over the cut wall
                            if (Opaque(nb[2])) o[n++] = new(0, 15.5f, 0, 16, 16, 16, c); if (Opaque(nb[3])) o[n++] = new(0, 0, 0, 16, .7f, 16, c); if (m == 5) { if (Opaque(nb[FacingToFace[0]])) o[n++] = new(0, 0, 15.5f, 16, 16, 16, c); if (Opaque(nb[FacingToFace[2]])) o[n++] = new(0, 0, 0, 16, 16, .5f, c); } else { if (Opaque(nb[FacingToFace[1]])) o[n++] = new(0, 0, 0, .5f, 16, 16, c); if (Opaque(nb[FacingToFace[3]])) o[n++] = new(15.5f, 0, 0, 16, 16, 16, c); } } }
                    return n; }
            case Shape.Gate: { bool open = (s & 4) != 0; o[n++] = new(0, 4, 7, 2, 16, 9); o[n++] = new(14, 4, 7, 16, 16, 9); if (!open) { if (detail) { o[n++] = new(2, 6, 7.4f, 14, 8, 8.6f, d.Side, true); o[n++] = new(2, 12, 7.4f, 14, 14, 8.6f, d.Side, true); o[n++] = new(7, 8, 7.4f, 9, 12, 8.6f); } else o[n++] = new(2, 0, 7, 14, 24, 9); } else if (detail) { o[n++] = new(.4f, 6, 9, 1.6f, 14, 15); o[n++] = new(14.4f, 6, 9, 15.6f, 14, 15); } return Rot(o, n, s & 3); }
            case Shape.Door: { bool open = (s & 4) != 0, top = (s & 8) != 0; int f = s & 3; o[n++] = new(0, 0, 13, 16, 16, 16); if (detail) { // raised panels and a handle
                        o[0] = new(0, 0, 13.6f, 16, 16, 15.4f); o[n++] = new(0, 0, 13, 2.4f, 16, 16); o[n++] = new(13.6f, 0, 13, 16, 16, 16); if (top) { o[n++] = new(2.4f, 13.6f, 13, 13.6f, 16, 16, -1, true); o[n++] = new(2.4f, 0, 13, 13.6f, 1.6f, 16, -1, true); o[n++] = new(7, 1.6f, 13.2f, 9, 13.6f, 15.8f); o[n++] = new(13.9f, .2f, 11.6f, 14.9f, 1.4f, 17.4f, d.Top); o[n++] = new(12, .4f, 11.6f, 14.9f, 1.2f, 12.2f, d.Top); o[n++] = new(12, .4f, 16.8f, 14.9f, 1.2f, 17.4f, d.Top); } else { o[n++] = new(2.4f, 0, 13, 13.6f, 3, 16, -1, true); o[n++] = new(2.4f, 13.4f, 13, 13.6f, 16, 16, -1, true); o[n++] = new(7, 3, 13.2f, 9, 13.4f, 15.8f); } }
                    if (open) { for (int i = 0; i < n; i++) { ref var q = ref o[i]; (q.X0, q.X1, q.Z0, q.Z1) = (1 - q.Z1, 1 - q.Z0, 1 - q.X1, 1 - q.X0); } } return Rot(o, n, f); }
            case Shape.Trapdoor: if ((s & 4) != 0) { o[n++] = new(0, 0, 14, 16, 16, 16); return Rot(o, n, s & 3); } o[n++] = (s & 8) != 0 ? new(0, 14, 0, 16, 16, 16) : new(0, 0, 0, 16, 2, 16); return n;
            case Shape.Ladder: if (detail) { o[n++] = new(1.6f, 0, 14.4f, 3, 16, 16); o[n++] = new(13, 0, 14.4f, 14.4f, 16, 16); for (int k = 0; k < 4; k++) o[n++] = new(3, 1.4f + k * 4, 14.8f, 13, 2.6f + k * 4, 15.8f, d.Side, true); } else o[n++] = new(1, 0, 14, 15, 16, 16); return Rot(o, n, s & 3);
            case Shape.Vine: o[0] = new(0, 0, 15, 16, 16, 16); return Rot(o, 1, s & 3);
            case Shape.Torch: s &= 7; if (s == 0) { o[n++] = new(7.1f, 0, 7.1f, 8.9f, 9, 8.9f); if (detail) o[n++] = new(7f, 8.6f, 7f, 9f, 11f, 9f, d.Top); if (detail) o[n++] = new(7.55f, 11, 7.55f, 8.45f, 13f, 8.45f, d.Top); } else { o[n++] = new(7.1f, 3, 13, 8.9f, 12, 14.8f); if (detail) { o[n++] = new(7f, 11.6f, 12.9f, 9f, 14f, 14.9f, d.Top); o[n++] = new(7.55f, 14, 13.45f, 8.45f, 16f, 14.35f, d.Top); o[n++] = new(7.3f, 5, 14.6f, 8.7f, 6.4f, 16); } Rot(o, n, s - 1); } return n;
            case Shape.Carpet: o[0] = new(0, 0, 0, 16, 1, 16); return 1;
            case Shape.Snow: o[0] = new(0, 0, 0, 16, 2 * (s & 7) + 2, 16); return 1;
            case Shape.Lever: { bool on = (s & 8) != 0; o[n++] = new(5, 0, 4, 11, 2.6f, 12, d.Top); if (detail) { o[n++] = on ? new(7.3f, 2, 8.6f, 8.7f, 9.5f, 10) : new(7.3f, 2, 6, 8.7f, 9.5f, 7.4f); o[n++] = on ? new(7, 8.5f, 9.6f, 9, 10.5f, 11.6f) : new(7, 8.5f, 4.4f, 9, 10.5f, 6.4f); } return Mount(o, n, s & 7); }
            case Shape.Button: o[n++] = new(5, 0, 6, 11, (s & 8) != 0 ? .8f : 2, 10); return Mount(o, n, s & 7);
            case Shape.Plate: o[0] = new(1, 0, 1, 15, s != 0 ? .4f : 1, 15); return 1;
            case Shape.Wire: { int m = s > 0 ? d.Top : d.Side; int j = 0; for (int f = 0; f < 4; f++) if (WireJoin(nb[FacingToFace[f]])) j |= 1 << f; o[n++] = new(6.5f, 0, 6.5f, 9.5f, .7f, 9.5f, m); if (!detail) { o[0] = new(2, 0, 2, 14, .7f, 14, m); return 1; } if (j == 0) j = 15; if (j is 1 or 4) j = 5; if (j is 2 or 8) j = 10; for (int f = 0; f < 4; f++) if ((j >> f & 1) != 0) { o[n++] = new(7.2f, 0, 9.5f, 8.8f, .55f, 16, m); Rot(o.Slice(n - 1), 1, f); } return n; }
            case Shape.Repeater: { bool on = (s & 4) != 0; int m = on ? d.Top : d.Bottom; o[n++] = new(0, 0, 0, 16, 2, 16); if (detail) { o[n++] = new(7.4f, 2, 3, 8.6f, 2.5f, 13, m); o[n++] = new(7, 2, 12, 9, 6, 14, m); if (b >> 4 == Comparator) { o[n++] = new(2.5f, 2, 3, 4.5f, 6, 5, m); o[n++] = new(11.5f, 2, 3, 13.5f, 6, 5, m); o[n++] = new(3.2f, 2, 3.7f, 12.8f, 2.5f, 4.6f, (s & 8) != 0 ? Lit : d.Bottom); } else { float z = (s & 8) != 0 ? 3 : 7; o[n++] = new(7, 2, z, 9, 6, z + 2, m); } } return Rot(o, n, s & 3); }
            case Shape.Lily: o[0] = new(1, 0, 1, 15, .4f, 15); return 1;
            case Shape.Column: o[0] = s switch { 1 => new(0, 1.5f, 1.5f, 16, 14.5f, 14.5f), 2 => new(1.5f, 1.5f, 0, 14.5f, 14.5f, 16), _ => new(1.5f, 0, 1.5f, 14.5f, 16, 14.5f) }; return 1;
            case Shape.Rail: if (detail) { bool x = (s & 1) != 0; for (int k = 0; k < 4; k++) o[n++] = new(1.5f, 0, 1 + k * 4, 14.5f, 1, 3 + k * 4, d.Top, true); o[n++] = new(3, 1, 0, 4.2f, 2.4f, 16); o[n++] = new(11.8f, 1, 0, 13, 2.4f, 16); if (b >> 4 == RailPower) o[n++] = new(7, .9f, 0, 9, 1.6f, 16, (s & 8) != 0 ? Lit : d.Bottom); else if (b >> 4 == RailDetect) o[n++] = new(5, .9f, 4, 11, (s & 8) != 0 ? 1.2f : 2, 12, (s & 8) != 0 ? Lit : d.Bottom); return Rot(o, n, x ? 1 : 0); } o[0] = new(0, 0, 0, 16, 2, 16); return 1;
            case Shape.Piston: { bool ext = (s & 8) != 0; int f = s & 7; o[n++] = Orient(ext ? new(0, 0, 0, 16, 12, 16) : new(0, 0, 0, 16, 12, 16), f); if (!ext) o[n++] = Orient(new(0, 12, 0, 16, 16, 16, d.Top), f); return n; }
            case Shape.Machine: { int f = s & 7; o[n++] = new(0, 0, 0, 16, 16, 16); if (!detail) return n; if (b >> 4 == Observer) { o[n++] = Orient(new(2, 15.9f, 4, 14, 16.25f, 12, d.Top), f); o[n++] = Orient(new(3.5f, 16, 6, 6.5f, 16.5f, 10, (s & 8) != 0 ? Lit : d.Bottom), f); o[n++] = Orient(new(9.5f, 16, 6, 12.5f, 16.5f, 10, (s & 8) != 0 ? Lit : d.Bottom), f); o[n++] = Orient(new(5, -.3f, 5, 11, .1f, 11, (s & 8) != 0 ? Lit : d.Bottom), f); } else { o[n++] = Orient(new(3, 15.9f, 3, 13, 16.4f, 13, d.Bottom), f); o[n++] = Orient(new(4.5f, 16, 4.5f, 11.5f, 16.5f, 11.5f, d.Top), f); } return n; }
            case Shape.Sensor: o[n++] = new(0, 0, 0, 16, 5, 16); if (detail) { int m = (s & 8) != 0 ? d.Bottom : d.Top; for (int k = 0; k < 9; k++) o[n++] = new(1 + k % 3 * 5, 4.9f, 1 + k / 3 * 5, 5 + k % 3 * 5, 5.4f, 5 + k / 3 * 5, m); if ((s & 1) != 0) o[n++] = new(7.5f, 5, 0, 8.5f, 5.5f, 1, Lit); } return n;
            case Shape.PistonHead: { int f = s & 7; o[n++] = Orient(new(0, 12, 0, 16, 16, 16), f); o[n++] = Orient(new(6, -4, 6, 10, 12, 10, d.Top), f); return n; }
            case Shape.Cross: case Shape.Crop: { float h = Mathf.Min(16, d.PlantH * 14); if (d.Shape == Shape.Crop) h = 3 + s * 1.7f; o[0] = new(3, 0, 3, 13, h, 13); return 1; }
            case Shape.Air: case Shape.Light: case Shape.Water: case Shape.Lava: return 0;
            default: o[0] = new(0, 0, 0, 16, 16, 16); return 1;
        }
        return 0;
    }
    static Box Fr(Box q, float y0, float y1, int m) { q.Y0 = y0 / 16; q.Y1 = y1 / 16; float e = .25f / 16; if (q.X1 - q.X0 > q.Z1 - q.Z0) { q.Z0 -= e; q.Z1 += e; } else { q.X0 -= e; q.X1 += e; } q.Mat = m; return q; }
    static int StairF(ReadOnlySpan<ushort> nb, int face, bool up) { var q = nb[face]; if (Sh(q) != Shape.Stairs || ((q & 4) != 0) != up) return -1; return q & 3; }
    public static bool WireJoin(ushort q) { int t = q >> 4; return t == Wire || t == Lever || t == TorchPow || t == Repeater || t == LampSw || t == Button || t == PlateStone || t == Tnt || t == Piston || t == Comparator || t == Observer || t == Dispenser || t == Note || t == Sensor || t == RailPower || t == RailDetect || All[t].Key == "signal_block"; }
    static bool Joins(Shape s, ushort q) { var t = Sh(q); if (Opaque(q)) return true; return s switch { Shape.Fence => t == Shape.Fence || t == Shape.Gate, Shape.Wall => t == Shape.Wall || t == Shape.Gate, Shape.Pane => t == Shape.Pane || (t == Shape.Cube && Has(q, BF.Glass)) || t == Shape.Wall, _ => false }; }
    /// <summary>Turns a floor box to face: 0 up, 1..4 out of a wall whose support lies towards Facing[m-1], 5 down.</summary>
    static int Mount(Span<Box> o, int n, int m)
    {
        if (m == 0) return n; for (int i = 0; i < n; i++) { ref var b = ref o[i]; if (m == 5) { (b.Y0, b.Y1) = (1 - b.Y1, 1 - b.Y0); continue; } (b.Y0, b.Y1, b.Z0, b.Z1) = (b.Z0, b.Z1, 1 - b.Y1, 1 - b.Y0); }
        if (m is > 0 and < 5) Rot(o, n, m - 1); return n;
    }
    /// <summary>Turns an up-facing box towards Face[f].</summary>
    static Box Orient(Box b, int f) { switch (f) { case 2: return b; case 3: (b.Y0, b.Y1) = (1 - b.Y1, 1 - b.Y0); return b; case 0: (b.X0, b.X1, b.Y0, b.Y1) = (b.Y0, b.Y1, b.X0, b.X1); return b; case 1: (b.X0, b.X1, b.Y0, b.Y1) = (1 - b.Y1, 1 - b.Y0, b.X0, b.X1); return b; case 4: (b.Z0, b.Z1, b.Y0, b.Y1) = (b.Y0, b.Y1, b.Z0, b.Z1); return b; default: (b.Z0, b.Z1, b.Y0, b.Y1) = (1 - b.Y1, 1 - b.Y0, b.Z0, b.Z1); return b; } }
}
