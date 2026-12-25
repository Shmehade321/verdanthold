using Godot;
namespace Verdanthold;

/// <summary>Places everything that has a front from all four sides, the way a player does, and checks where the front ends up.</summary>
public sealed partial class Probe
{
    static readonly Vector3[] Sides = { new(0, 0, 1), new(1, 0, 0), new(0, 0, -1), new(-1, 0, 0) };
    async Task FacingAll()
    {
        var o = await Area(10); var c = o + new Vector3I(8, 0, 8); var mid = (Vector3)c + new Vector3(.5f, 0, .5f); G.Rot = 0; string S(Vector3 v) => v.Z > .5f ? "south" : v.X > .5f ? "east" : v.Z < -.5f ? "north" : "west";
        // blocks: which way the state points, compared with the way the player looks (1 away from the player, -1 towards)
        int Dir(ushort b, Vector3 look) { int st = b & 15; Vector3 v = Blocks.Sh(b) switch { Shape.Piston or Shape.Machine => Blocks.Face[st & 7], _ => Blocks.Facing[st & 3] }; return (int)MathF.Round(v.Dot(look)); }
        string bad = ""; int n = 0;
        foreach (var d in Blocks.All.Where(x => x != null && x.Shape is Shape.Stairs or Shape.Door or Shape.Gate or Shape.Trapdoor or Shape.Repeater or Shape.Piston or Shape.Machine))
        {
            int want = d.Shape is Shape.Door or Shape.Piston || d.Shape == Shape.Machine && d.Id != Blocks.Observer && d.Id != Blocks.Hopper ? -1 : 1;
            foreach (var s in Sides) { var eye = mid + s * 4 + Vector3.Up * 1.7f; await Click(eye, mid, false, d.Key); ushort b = W.Get(c); int got = b >> 4 == d.Id ? Dir(b, -s) : 0; if (got != want) bad += $"{d.Key} from the {S(s)} ({got}) "; W.Set(c + Vector3I.Up, 0, false); W.Set(c, 0, false); n++; }
        }
        Check($"{n} blocks face the player's way", bad == "" && n > 40, bad.Length > 700 ? bad[..700] : bad);
        // furniture: the front has to look back at the player
        bad = ""; n = 0; int wrong = 0;
        foreach (var d in FurnDefs.All.Where(x => x.Mount != Mount.Wall))
        {
            string w = ""; foreach (var s in Sides) { int had = G.Furn.Live.Count(); bool hang = d.Mount == Mount.Ceiling; for (int x = 0; hang && x < 9; x++) W.Set(c + new Vector3I(x % 3 - 1, 5, x / 3 - 1), B("brick"), false); var at = hang ? mid + Vector3.Up * 5 : mid; var eye = mid + s * (hang ? 3 : 5) + Vector3.Up * 2.2f; G.Furn.Get(d.Key, true); await Click(eye, at, false, "f:" + d.Key); for (int x = 0; hang && x < 9; x++) W.Set(c + new Vector3I(x % 3 - 1, 5, x / 3 - 1), 0, false); G.Hud.CloseAll(); n++; if (G.Furn.Live.Count() != had + 1) { w += S(s) + ":none "; continue; } var f = G.Furn.Live.Last(); if (Front(f).Dot(s) < .9f) w += S(s) + " "; G.Furn.Remove(f); }
            if (w != "") { wrong++; bad += $"{d.Key} [{w.Trim()}] "; }
        }
        // the garden table set lies along its own Z, so its long side must run left to right for the player
        foreach (var s in Sides) { await Click(mid + s * 5 + Vector3.Up * 2.2f, mid, false, "f:outdoor_table_chair_set_01"); var t = G.Furn.Live.Last(); var b = Furniture.Bounds(FurnDefs.ByKey[t.Type], t.Pos, t.Rot).Size; if (s.X != 0 ? b.Z <= b.X : b.X <= b.Z) bad += $"garden table sideways from the {S(s)} "; G.Furn.Remove(t); }
        Check($"{n} furniture placements face the player", bad == "", $"{wrong} pieces wrong: " + (bad.Length > 700 ? bad[..700] : bad));
        // turning, and what remembers it
        async Task<FurnItem> Put(string k, Vector3 s, Vector3? at = null) { await Click((at ?? mid) + s * 5 + Vector3.Up * 2.2f, at ?? mid, false, "f:" + k); var f = G.Furn.Live.Last(); G.Furn.Remove(f); return f; }
        var f0 = await Put("ArmChair_01", Sides[1]); G.Rot = 2; var f1 = await Put("ArmChair_01", Sides[1]); var f2 = await Put("ArmChair_01", Sides[1]); var f3 = await Put("Sofa_01", Sides[1]);
        Check("turning adds to the direction and stays for the same piece", (f1.Rot - f0.Rot & 15) == 2 && f2.Rot == f1.Rot, $"{f0.Rot} {f1.Rot} {f2.Rot}"); Check("another piece starts straight", Front(f3).Dot(Sides[1]) > .9f, $"{f3.Rot}");
        // turned with a new kind in hand before anything is in reach
        await Put("Ottoman_01", Sides[1]); G.Hot[0] = "f:GreenChair_01"; G.P.Position += Vector3.Up * 30; G.P.Pitch = 1; await Frames(4); G.TurnHeld(2); await Frames(2); var f4 = await Put("GreenChair_01", Sides[1]); Check("turning before aiming is kept", (f4.Rot - f0.Rot & 15) == 2, $"{f0.Rot} {f4.Rot}");
        // against a wall, seen at an angle
        for (int x = 2; x < 15; x++) for (int y = 0; y < 3; y++) W.Set(o + new Vector3I(x, y, 4), B("brick"), false); var wall = (Vector3)o + new Vector3(8.5f, .6f, 5); await Click(wall + new Vector3(4, 1.2f, 2.5f), wall, false, "f:GothicCabinet_01"); var g = G.Furn.Live.Last(); Check("a cabinet stands with its back to the wall", Front(g).Dot(Vector3.Back) > .9f && g.Pos.Z > o.Z + 5, $"{g.Rot} {g.Pos}");
        // a copy of it, picked from an angle, stands the same way on the same wall
        var side = wall + new Vector3(4, 1.2f, 1.2f); G.Hot[0] = null; Face(side, Furniture.Bounds(FurnDefs.ByKey[g.Type], g.Pos, g.Rot).GetCenter()); await Frames(4); G.Look = G.Cast(G.P.Eye, G.P.Look, 8); bool hit = G.Look.Furn == g; G.PickNow(); G.Furn.Remove(g); await Click(wall + new Vector3(4, 1.2f, 2.5f), wall, false, "f:GothicCabinet_01"); var g2 = G.Furn.Live.Last(); G.Furn.Remove(g2); Check("a copy stands the same way on the same wall", hit && g2 != g && g2.Rot == g.Rot, $"{hit} {g.Rot} {g2.Rot}");
        // another kind held while looking at nothing also ends the turn
        await Put("ArmChair_01", Sides[1]); G.Rot = 4; G.Hot[0] = "f:Sofa_01"; G.P.Position += Vector3.Up * 30; G.P.Pitch = 1; await Frames(4); var f5 = await Put("ArmChair_01", Sides[1]); Check("holding another piece ends the turn", f5.Rot == f0.Rot, $"{f0.Rot} {f5.Rot}");
        // picking a turned piece gives the same turn back
        var old = G.Furn.Place("ArmChair_01", mid, 3); G.Hot[0] = null; Face(mid + Sides[1] * 3 + Vector3.Up * 1.4f, mid + Vector3.Up * .4f); await Frames(4); G.Look = G.Cast(G.P.Eye, G.P.Look, 8); G.PickNow(); G.Furn.Remove(old); var again = await Put("ArmChair_01", Sides[1]); Check("picking keeps the turn of the piece", again.Rot == 3, $"{again.Rot}");
    }
    static Vector3 Front(FurnItem f) => new Basis(Vector3.Up, (f.Rot - FurnDefs.ByKey[f.Type].Front) * Mathf.Pi / 8) * Vector3.Back;
    /// <summary>Puts a small garden down by hand from one side (0 to 3) and takes the player's view of it.</summary>
    async Task Garden(int side)
    {
        G.Hud.Clean = false; G.Hud.Visible = true; gy = W.TopSolid(0, 0); var o = await Area(11); await Settle(); G.Sky.Hour = 11; foreach (var f in G.Furn.Live.ToArray()) G.Furn.Remove(f); var s = Sides[side]; var r = Vector3.Up.Cross(s); var mid = (Vector3)o + new Vector3(8.5f, 0, 8.5f); var eye = mid + s * 4.6f + Vector3.Up * 1.9f;
        foreach (var (k, x, z) in new[] { ("f:outdoor_table_chair_set_01", 0f, 1.2f), ("f:ArmChair_01", -2.2f, .2f), ("f:sign_post_oak", 2.2f, .4f), ("f:garden_gnome", 1.4f, 1.8f), ("f:painted_wooden_cabinet", -1.6f, -1.4f), ("f:Television_01", 1.6f, -1f), ("brick_stairs", 0f, -1.6f) }) { if (k[0] == 'f') G.Furn.Get(k[2..], true); await Click(eye, mid + r * x + s * z, false, k); G.Hud.CloseAll(); }
        G.Hud.Clean = true; G.Hud.Visible = false; G.Hot[0] = null; Face(eye + s * .8f, mid + Vector3.Up * .3f); await Settle(3); await Shot("garden" + side);
    }
    /// <summary>Photographs furniture from its front, right, back and left, to see which models have another side there. Takes part of a name, or nothing for all.</summary>
    async Task Fronts(string which)
    {
        G.Hud.Clean = true; G.Hud.Visible = false; G.Hot[0] = null; gy = W.TopSolid(0, 0); var o = await Area(10); await Settle(); var mid = (Vector3)o + new Vector3(8.5f, 0, 8.5f); G.Sky.Hour = 11; var names = which.Split(',');
        foreach (var d in FurnDefs.All.Where(x => x.Mount == Mount.Floor && names.Any(n => x.Key.Contains(n))))
        {
            G.Furn.Get(d.Key, true); var all = Image.CreateEmpty(800, 200, false, Image.Format.Rgb8);
            for (int k = 0; k < 4; k++) { var f = G.Furn.Place(d.Key, mid, (16 - k * 4) % 16 + d.Front); f.Rot %= 16; G.Furn.Remove(f); f = G.Furn.Place(d.Key, mid, f.Rot); var bb = Furniture.Bounds(d, mid, f.Rot); float r = Math.Max(Math.Max(bb.Size.X, bb.Size.Z), bb.Size.Y * 1.2f) * .75f + .15f; Face(new(bb.GetCenter().X + r * .2f, bb.GetCenter().Y + r * .5f, bb.End.Z + r), bb.GetCenter()); await Frames(4); await ToSignal(RenderingServer.Singleton, RenderingServer.SignalName.FramePostDraw); var im = GetViewport().GetTexture().GetImage(); im.Convert(Image.Format.Rgb8); int h = im.GetHeight() * 3 / 4; im = im.GetRegion(new((im.GetWidth() - h) / 2, (im.GetHeight() - h) / 2, h, h)); im.Resize(200, 200, Image.Interpolation.Lanczos); all.BlitRect(im, new(0, 0, 200, 200), new(k * 200, 0)); G.Furn.Remove(f); }
            all.SaveJpg($"{outDir}/{d.Key}.jpg", .88f);
        }
    }
}
