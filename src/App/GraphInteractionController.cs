using System.Diagnostics;
using System.Windows;
using System.Windows.Threading;
using Microsoft.Msagl.Core.Layout;
using Microsoft.Msagl.Core.Geometry.Curves;
using Microsoft.Msagl.Layout.Incremental;
using MPoint = Microsoft.Msagl.Core.Geometry.Point;
namespace RelatePreview;

// Visual geometry only. No JsonElement, evidence, authority, or model references.
internal sealed class GraphInteractionController : IDisposable
{
    readonly GeometryGraph geometry = new();
    readonly Dictionary<string, Node> nodes = new(StringComparer.Ordinal);
    readonly FastIncrementalLayoutSettings settings = new() { MinorIterations = 1, MaxIterations = 240, AvoidOverlaps = true, RouteEdges = false, Friction = .8, Decay = .9, GravityConstant = .3, DisplacementThreshold = .05 };
    readonly DispatcherTimer timer;
    readonly Action<IReadOnlyDictionary<string, Point>> publish;
    readonly Dictionary<string, Point> display;
    LockPosition? positionLock;
    string? dragged;
    bool disposed, suspended, reduced, finished;
    int steps;
    public int SolverSteps { get; private set; }
    public int Updates { get; private set; }
    public double SolverMilliseconds { get; private set; }
    public double UpdateMilliseconds { get; private set; }
    public double MaxTickMilliseconds { get; private set; }
    public bool IsRunning => timer.IsEnabled;
    public bool IsDisposed => disposed;
    public bool IsConverged => settings.Converged;
    public string StopReason { get; private set; } = "Prepared";
    public event Action<string>? Failed;
    public GraphInteractionController(Dispatcher dispatcher, IReadOnlyDictionary<string, Point> seed, IEnumerable<(string source, string target)> edges, Action<IReadOnlyDictionary<string, Point>> publish)
    {
        this.publish = publish; display = seed.ToDictionary(x => x.Key, x => x.Value, StringComparer.Ordinal);
        foreach (var pair in seed) { var node = new Node(CurveFactory.CreateCircle(46, new MPoint(pair.Value.X, pair.Value.Y)), pair.Key); nodes.Add(pair.Key, node); geometry.Nodes.Add(node); }
        foreach (var edge in edges) geometry.Edges.Add(new Edge(nodes[edge.source], nodes[edge.target]));
        timer = new DispatcherTimer(DispatcherPriority.Background, dispatcher) { Interval = TimeSpan.FromMilliseconds(16) };
        timer.Tick += Tick;
        if (nodes.Count > 0) settings.InitializeLayout(geometry, 2); else finished = true;
    }
    public void SetActivity(bool active, bool reduceMotion)
    {
        if (disposed) return; suspended = !active; reduced = reduceMotion;
        if (suspended || reduced || finished) { timer.Stop(); StopReason = reduced ? "Reduce motion" : suspended ? "Suspended" : StopReason; }
        else timer.Start();
    }
    void Wake() { finished = false; steps = 0; settings.ResetLayout(); if (!suspended && !reduced && !disposed) timer.Start(); }
    public void BeginDrag(string id) { if (disposed || !nodes.ContainsKey(id)) return; dragged = id; settings.ClearConstraints(); positionLock = settings.CreateLock(nodes[id], nodes[id].BoundingBox); Wake(); }
    public void DragTo(Point point)
    {
        if (disposed || dragged is null || !double.IsFinite(point.X) || !double.IsFinite(point.Y)) return;
        var node = nodes[dragged]; node.Center = new MPoint(point.X, point.Y); positionLock!.Bounds = node.BoundingBox;
        display[dragged] = point; publish(display); Updates++;
        if (settings.IsDone) Wake();
    }
    public void EndDrag() { if (disposed || dragged is null) return; dragged = null; positionLock = null; settings.ClearConstraints(); Wake(); }
    void Tick(object? sender, EventArgs e) => Step();
    // Same bounded step used by the offline UI harness, without synthetic frame claims.
    public void Step()
    {
        if (disposed || suspended || reduced || finished) return;
        var tick = Stopwatch.StartNew();
        try
        {
            if (!settings.IsDone && steps < 240) { var solve = Stopwatch.StartNew(); settings.IncrementalRun(geometry); SolverMilliseconds += solve.Elapsed.TotalMilliseconds; SolverSteps++; steps++; }
            double remaining = 0;
            foreach (var pair in nodes)
            {
                var target = new Point(pair.Value.Center.X, pair.Value.Center.Y);
                if (!double.IsFinite(target.X) || !double.IsFinite(target.Y)) throw new InvalidOperationException("Non-finite visual layout position.");
                var delta = target - display[pair.Key]; remaining = Math.Max(remaining, delta.Length);
                if (pair.Key != dragged) display[pair.Key] += delta * Math.Min(.22, 14 / Math.Max(.001, delta.Length));
            }
            var update = Stopwatch.StartNew(); publish(display); UpdateMilliseconds += update.Elapsed.TotalMilliseconds; Updates++;
            if ((settings.IsDone || steps >= 240) && remaining < .25) { finished = true; StopReason = settings.Converged ? "Converged" : "Iteration budget"; timer.Stop(); }
        }
        catch (Exception ex) { timer.Stop(); finished = true; StopReason = "Technical layout failure"; Failed?.Invoke(ex.Message); }
        MaxTickMilliseconds = Math.Max(MaxTickMilliseconds, tick.Elapsed.TotalMilliseconds);
    }
    public void Dispose() { if (disposed) return; disposed = true; timer.Stop(); timer.Tick -= Tick; settings.ClearConstraints(); settings.Uninitialize(); }
}
