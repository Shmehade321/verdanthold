using System.Runtime.InteropServices;
namespace Verdanthold;

/// <summary>Hands memory that loading used, and play does not, back to Windows.</summary>
public static class Tidy
{
    [DllImport("kernel32")] static extern nint GetCurrentProcess(); [DllImport("kernel32")] static extern bool SetProcessWorkingSetSize(nint h, nint a, nint b);
    static readonly double[] at = { 6, 45 }; static int next; static double t;
    public static void Restart() { next = 0; t = 0; }
    public static void Tick(double dt) { if (next >= at.Length || (t += dt) < at[next]) return; next++; Task.Run(Run); }
    public static void Run() { GC.Collect(2, GCCollectionMode.Optimized, false); if (OperatingSystem.IsWindows()) SetProcessWorkingSetSize(GetCurrentProcess(), -1, -1); }
}
