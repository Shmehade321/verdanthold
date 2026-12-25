namespace Verdanthold;

/// <summary>Background workers that always take the most urgent job. Lower numbers run first.</summary>
public sealed class Jobs : IDisposable
{
    readonly PriorityQueue<Action, float> q = new(); readonly object lk = new(); readonly List<Thread> threads = new(); bool stop; public int Active; public readonly int Count; public volatile string LastError;
    public Jobs() { Count = Math.Clamp(Environment.ProcessorCount / 2 - 1, 1, 8); for (int i = 0; i < Count; i++) { var t = new Thread(Run, 4 << 20) { IsBackground = true, Priority = ThreadPriority.BelowNormal, Name = "world" + i }; threads.Add(t); t.Start(); } }
    public void Add(float pri, Action a) { lock (lk) { q.Enqueue(a, pri); Monitor.Pulse(lk); } }
    public int Waiting { get { lock (lk) return q.Count; } }
    void Run() { while (true) { Action a; lock (lk) { while (q.Count == 0 && !stop) Monitor.Wait(lk); if (stop) return; a = q.Dequeue(); Active++; } try { a(); } catch (Exception e) { LastError = e.ToString(); Godot.GD.PrintErr("JOB ERROR ", e); } lock (lk) Active--; } }
    public void Dispose() { lock (lk) { stop = true; q.Clear(); Monitor.PulseAll(lk); } foreach (var t in threads) t.Join(3000); }
}
