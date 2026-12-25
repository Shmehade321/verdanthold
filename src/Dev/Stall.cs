using Godot;
namespace Verdanthold;
/// <summary>Development aid: prints which part of a slow frame took the time.</summary>
public sealed partial class Stall : Node
{
    long a, b, c; static double Ms(long x, long y) => (y - x) * 1000.0 / System.Diagnostics.Stopwatch.Frequency; static long Now => System.Diagnostics.Stopwatch.GetTimestamp();
    public override void _Ready() { ProcessPriority = -10000; RenderingServer.FramePreDraw += () => b = Now; RenderingServer.FramePostDraw += () => { c = Now; if (Ms(a, c) > 60) GD.Print($"SLOW start-predraw {Ms(a, b):0} draw {Ms(b, c):0} at {Time.GetTicksMsec()}"); }; }
    public override void _Process(double dt) { var n = Now; if (c != 0 && Ms(c, n) > 60) GD.Print($"SLOW postdraw-next {Ms(c, n):0} at {Time.GetTicksMsec()}"); a = n; }
}
