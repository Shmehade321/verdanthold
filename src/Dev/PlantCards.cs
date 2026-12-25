using Godot;
namespace Verdanthold;

/// <summary>Build step: photographs scanned plants from the side into transparent cards.</summary>
public static class PlantCards
{
    public static async Task Run(Node host, string raw, string outDir, string only = null)
    {
        foreach (var dir in System.IO.Directory.GetDirectories(raw))
        {
            var id = System.IO.Path.GetFileName(dir); if (!Blocks.ByKey.TryGetValue(id, out var bd) && id != "grass_bermuda_01" || bd != null && bd.Shape != Shape.Cross) continue; if (only != null && !id.Contains(only)) continue; var doc = new GltfDocument(); var st = new GltfState(); if (doc.AppendFromFile($"{dir}/{id}.gltf", st) != Error.Ok) { GD.PrintErr("gltf ", id); continue; } var root = doc.GenerateScene(st); var ms = root.FindChildren("*", "MeshInstance3D", true, false).Cast<MeshInstance3D>().ToList(); if (ms.Count == 0) continue;
            var pick = ms.OrderByDescending(m => m.GetAabb().Size.Y * Mathf.Min(1.5f, m.GetAabb().Size.X / Mathf.Max(.01f, m.GetAabb().Size.Y))).First();
            var vp = new SubViewport { Size = new(1024, 1024), TransparentBg = true, OwnWorld3D = true, RenderTargetUpdateMode = SubViewport.UpdateMode.Always, Msaa3D = Viewport.Msaa.Msaa8X }; host.AddChild(vp); var mi = new MeshInstance3D { Mesh = pick.Mesh }; vp.AddChild(mi); for (int s = 0; s < mi.Mesh.GetSurfaceCount(); s++) { var m = (pick.GetActiveMaterial(s) ?? mi.Mesh.SurfaceGetMaterial(s)) as StandardMaterial3D; if (m == null) continue; m = (StandardMaterial3D)m.Duplicate(); var af = $"{dir}/textures/{id}_alpha.jpg"; if (!System.IO.File.Exists(af)) af = af[..^3] + "png"; if (System.IO.File.Exists(af)) { var im0 = m.AlbedoTexture.GetImage(); im0.Convert(Image.Format.Rgba8); var al = Image.LoadFromFile(af); al.Convert(Image.Format.L8); if (al.GetSize() != im0.GetSize()) al.Resize(im0.GetWidth(), im0.GetHeight()); im0.ClearMipmaps(); var d0 = im0.GetData(); var d1 = al.GetData(); for (int q = 0; q < d1.Length; q++) d0[q * 4 + 3] = d1[q]; m.AlbedoTexture = ImageTexture.CreateFromImage(Image.CreateFromData(im0.GetWidth(), im0.GetHeight(), false, Image.Format.Rgba8, d0)); m.Transparency = BaseMaterial3D.TransparencyEnum.AlphaScissor; m.AlphaScissorThreshold = .5f; } m.CullMode = BaseMaterial3D.CullModeEnum.Disabled; m.MetallicSpecular = 0; mi.SetSurfaceOverrideMaterial(s, m); }
            var bb = mi.Mesh.GetAabb(); float size = Mathf.Max(bb.Size.Y, bb.Size.X) * 1.04f; var c = bb.GetCenter(); var cam = new Camera3D { Projection = Camera3D.ProjectionType.Orthogonal, Size = size, Near = .01f, Far = 50 }; vp.AddChild(cam); cam.LookAtFromPosition(new Vector3(c.X, bb.Position.Y + size * .5f, c.Z) + new Vector3(0, 0, 20), new Vector3(c.X, bb.Position.Y + size * .5f, c.Z)); cam.Current = true;
            var env = new Godot.Environment { BackgroundMode = Godot.Environment.BGMode.Color, BackgroundColor = Colors.Black, AmbientLightSource = Godot.Environment.AmbientSource.Color, AmbientLightColor = Colors.White, AmbientLightEnergy = .8f }; cam.Environment = env; var sun = new DirectionalLight3D { LightEnergy = .55f, RotationDegrees = new(-60, 30, 0) }; vp.AddChild(sun);
            for (int i = 0; i < 4; i++) await host.ToSignal(host.GetTree(), SceneTree.SignalName.ProcessFrame); var im = vp.GetTexture().GetImage(); im.Convert(Image.Format.Rgba8); im.Resize(512, 512, Image.Interpolation.Lanczos); im.FixAlphaEdges(); im.SavePng($"{outDir}/plant_{id}.png"); GD.Print($"CARD {id} meshes {ms.Count} size {bb.Size}"); vp.QueueFree(); root.Free();
        }
    }
}
