using System.Diagnostics;
using System.IO;
using System.Text.Json;
using System.Windows;
using System.Windows.Controls;
using Microsoft.Msagl.Core.Layout;
using Microsoft.Msagl.Core.Geometry.Curves;
using Microsoft.Msagl.Layout.MDS;
using Microsoft.Msagl.Layout.Layered;
using Microsoft.Msagl.Miscellaneous;
namespace RelatePreview;

public partial class MainWindow
{
    string appliedLayout = "Organic"; readonly Dictionary<string, int> radialHops = new(StringComparer.Ordinal);
    bool choosingRadialCenter;
    void LayoutChanged(object sender, SelectionChangedEventArgs e)
    {
        if(choosingRadialCenter||productViewTransition)return;
        if(ReferenceEquals(sender,RadialCenter))automaticRadialCenter=null;
        ConfigureMotionForLayout();
        if(GraphCanvas is null || GraphLayout is null || RadialCenter is null || graph.ValueKind!=JsonValueKind.Object)return;
        if(ReferenceEquals(sender,GraphLayout) && GraphLayout.SelectedIndex==1 && RadialCenter.SelectedItem is null && nodeButtons.Count>0)
        {
            string center=exploration.Enabled&&exploration.Root is string root&&nodeButtons.ContainsKey(root)?root:selectedNode is not null && nodeButtons.ContainsKey(selectedNode)?selectedNode:
                graph.GetProperty("nodes").EnumerateArray().Where(n=>nodeButtons.ContainsKey(n.GetProperty("id").GetString()!))
                .OrderByDescending(n=>n.GetProperty("labels").EnumerateArray().Any(l=>l.GetString()=="PersistenceEntry"))
                .ThenBy(n=>n.GetProperty("id").GetString(),StringComparer.Ordinal).First().GetProperty("id").GetString()!;
            choosingRadialCenter=true;try{automaticRadialCenter=center;RadialCenter.SelectedItem=center;}finally{choosingRadialCenter=false;}
        }
        layoutSnapshot=null;
        try{DrawGraph();Dispatcher.InvokeAsync(()=>ResetGraph(this,new RoutedEventArgs()),System.Windows.Threading.DispatcherPriority.Loaded);}
        catch(Exception){LayoutNotice.Text="Layout unavailable. Choose Organic to retry; investigation evidence is unchanged.";GraphEmpty.Text="Graph presentation could not be computed.";GraphEmpty.Visibility=Visibility.Visible;}
    }
    void FocusSelectedRadially(object sender, RoutedEventArgs e)
    {
        if (selectedNode is null || graph.ValueKind != JsonValueKind.Object) return;
        RadialCenter.SelectedItem = selectedNode; GraphLayout.SelectedIndex = 1;
        bool admitted = returnedIds.Contains(selectedNode) || graph.GetProperty("nodes").EnumerateArray().Any(n => n.GetProperty("id").GetString() == selectedNode && n.GetProperty("props").TryGetProperty("source_pointer", out var p) && citedPointers.Contains(p.GetString() ?? ""));
        GraphMode.SelectedIndex = admitted ? 1 : 0; layoutSnapshot = null; DrawGraph(); ResetGraph(this, new RoutedEventArgs());
        Status.Text = admitted ? "Radial investigation focus: selected real node centered. Only admitted evidence links are displayed." : "Radial full graph: selected structural node centered. Selection does not create evidence.";
    }
    Dictionary<string, Point> MsaglPositions(JsonElement[] nodes, JsonElement[] edges, bool hierarchical, bool packComponents = true)
    {
        if (hierarchical && packComponents)
        {
            var adjacency = nodes.ToDictionary(n => n.GetProperty("id").GetString()!, _ => new HashSet<string>(StringComparer.Ordinal), StringComparer.Ordinal); foreach (var e in edges) { string a = e.GetProperty("source").GetString()!, b = e.GetProperty("target").GetString()!; adjacency[a].Add(b); adjacency[b].Add(a); }
            var unseen = adjacency.Keys.ToHashSet(StringComparer.Ordinal); var components = new List<HashSet<string>>(); while (unseen.Count > 0) { string first = unseen.OrderBy(x => x, StringComparer.Ordinal).First(); var ids = new HashSet<string>(StringComparer.Ordinal) { first }; var queue = new Queue<string>(); queue.Enqueue(first); unseen.Remove(first); while (queue.TryDequeue(out var id)) foreach (var other in adjacency[id]) if (unseen.Remove(other)) { ids.Add(other); queue.Enqueue(other); } components.Add(ids); }
            if (components.Count > 1) { var pieces = components.OrderByDescending(c => c.Count).ThenBy(c => c.OrderBy(x => x, StringComparer.Ordinal).First(), StringComparer.Ordinal).Select(c => MsaglPositions(nodes.Where(n => c.Contains(n.GetProperty("id").GetString()!)).ToArray(), edges.Where(e => c.Contains(e.GetProperty("source").GetString()!)).ToArray(), true, false)).ToArray(); double width = Math.Max(pieces.Max(p => p.Values.Max(v => v.X) + 100), Math.Sqrt(pieces.Sum(p => (p.Values.Max(v => v.X) + 100) * (p.Values.Max(v => v.Y) + 100))) * 1.3); var packed = new Dictionary<string, Point>(StringComparer.Ordinal); double x = 0, y = 0, rowHeight = 0; foreach (var piece in pieces) { double w = piece.Values.Max(p => p.X) + 100, h = piece.Values.Max(p => p.Y) + 100; if (x > 0 && x + w > width) { x = 0; y += rowHeight + 120; rowHeight = 0; } foreach (var point in piece) packed[point.Key] = new Point(point.Value.X + x, point.Value.Y + y); x += w + 120; rowHeight = Math.Max(rowHeight, h); } return packed; }
        }
        var geometry = new GeometryGraph(); var lookup = new Dictionary<string, Node>(StringComparer.Ordinal);
        foreach (var n in nodes.OrderBy(n => n.GetProperty("id").GetString(), StringComparer.Ordinal)) { var id = n.GetProperty("id").GetString()!; var node = new Node(CurveFactory.CreateCircle(44, new Microsoft.Msagl.Core.Geometry.Point()), id); geometry.Nodes.Add(node); lookup.Add(id, node); }
        foreach (var e in edges) geometry.Edges.Add(new Edge(lookup[e.GetProperty("source").GetString()!], lookup[e.GetProperty("target").GetString()!]));
        if (hierarchical) LayoutHelpers.CalculateLayout(geometry, new SugiyamaLayoutSettings { LayerSeparation = 150, NodeSeparation = 35, AspectRatio = 1.35, PackingAspectRatio = 1.35 }, null); else LayoutHelpers.CalculateLayout(geometry, new MdsLayoutSettings(), null);
        if (lookup.Values.Any(n => !double.IsFinite(n.Center.X) || !double.IsFinite(n.Center.Y))) throw new IOException("Graph layout did not produce finite positions.");
        double minX = lookup.Values.Min(n => n.Center.X), minY = lookup.Values.Min(n => n.Center.Y), maxY = lookup.Values.Max(n => n.Center.Y);
        return lookup.ToDictionary(x => x.Key, x => new Point(x.Value.Center.X - minX + 100, hierarchical ? maxY - x.Value.Center.Y + 100 : x.Value.Center.Y - minY + 100), StringComparer.Ordinal);
    }
    Dictionary<string, Point> LayoutGraph(JsonElement[] nodes, JsonElement[] edges)
    {
        var result = new Dictionary<string, Point>(StringComparer.Ordinal); if (nodes.Length == 0) { LayoutNotice.Text = "No nodes in the current scope."; return result; }
        int mode = GraphLayout.SelectedIndex; string? center = RadialCenter.SelectedItem as string; string key = graph.GetProperty("snapshotSha256").GetString() + "|" + mode + "|" + center + "|" + string.Join("\n", nodes.Select(n => n.GetProperty("id").GetString()).OrderBy(x => x, StringComparer.Ordinal)); if (layoutSnapshot == key) return graphPoints;
        var timer = Stopwatch.StartNew(); radialHops.Clear();
        if (mode == 1 && center is not null && nodes.Any(n => n.GetProperty("id").GetString() == center))
        {
            var diameters=nodes.ToDictionary(n=>n.GetProperty("id").GetString()!,NodeDiameter,StringComparer.Ordinal);
            var links=edges.Select(e=>(a:e.GetProperty("source").GetString()!,b:e.GetProperty("target").GetString()!)).ToArray();
            double labelWidth=0;
            foreach(var n in nodes.Where(n=>n.GetProperty("id").GetString()==center||returnedIds.Contains(n.GetProperty("id").GetString()!)))
            {var measure=new TextBlock{Text=NodeLabel(n),FontSize=12,MaxWidth=220};measure.Measure(new Size(220,double.PositiveInfinity));labelWidth=Math.Max(labelWidth,measure.DesiredSize.Width);}
            var radial=RadialLayoutEngine.Compute(diameters,links,center,labelWidth);result=radial.Points;foreach(var h in radial.Hops)radialHops[h.Key]=h.Value;
            var detached=nodes.Where(n=>!radialHops.ContainsKey(n.GetProperty("id").GetString()!)).ToArray();
            if(detached.Length>0)foreach(var p in PackRadialContext(detached,edges,result))result[p.Key]=p.Value;
            double minX = result.Values.Min(p => p.X), minY = result.Values.Min(p => p.Y); result = result.ToDictionary(x => x.Key, x => new Point(x.Value.X - minX + 100, x.Value.Y - minY + 100), StringComparer.Ordinal);
            appliedLayout = "Radial"; LayoutNotice.Text = $"Radial · center {center} · rings = undirected hops in displayed scope · {detached.Length} disconnected nodes placed separately. Stored arrows unchanged.";
        }
        else
        {
            result = MsaglPositions(nodes, edges, mode == 2); appliedLayout = mode == 2 ? "Hierarchical" : "Organic";
            LayoutNotice.Text = mode == 1 ? (center is null ? "Radial pending: choose a real center node. Organic positions shown." : "Radial center is hidden by scope/filter. Choose a visible center. Organic positions shown.") : mode == 2 ? "Hierarchical · direction preserved; layers do not assert causality. Cycles remain visible." : "Organic · global exploration";
        }
        if (mode == 0 && layoutSnapshot is not null && layoutSnapshot.StartsWith(graph.GetProperty("snapshotSha256").GetString()+"|0|", StringComparison.Ordinal)) foreach(var id in result.Keys.ToArray()) if(graphPoints.TryGetValue(id,out var old)) result[id]=old;
        graphPoints = result; layoutSnapshot = key; layoutMs = timer.Elapsed.TotalMilliseconds; return result;
    }
    async System.Threading.Tasks.Task QualifyLayouts(Dictionary<string, bool> checks, string output)
    {
        string original = graph.GetRawText(); CategoryFilter.SelectedIndex = 0;
        bool EdgesExact() { var visibleIDs = nodeButtons.Keys.ToHashSet(StringComparer.Ordinal); var expected = graph.GetProperty("edges").EnumerateArray().Where(e => visibleIDs.Contains(e.GetProperty("source").GetString()!) && visibleIDs.Contains(e.GetProperty("target").GetString()!)).Select(e => e.GetRawText()).OrderBy(x => x, StringComparer.Ordinal); var drawn = GraphCanvas.Children.OfType<System.Windows.Shapes.Shape>().Where(e => e.Tag is JsonElement).Select(e => ((JsonElement)e.Tag).GetRawText()).OrderBy(x => x, StringComparer.Ordinal); return expected.SequenceEqual(drawn); }
        for (int scope = 0; scope < 2; scope++) for (int layout = 0; layout < 3; layout++)
        {
            GraphMode.SelectedIndex = scope; RadialCenter.SelectedItem = scope == 0 ? "ADV-HUB" : "ADV-CHECK-TRUE"; GraphLayout.SelectedIndex = layout; layoutSnapshot = null; DrawGraph(); UpdateLayout(); ResetGraph(this, new RoutedEventArgs());
            checks[$"Layout{layout}Scope{scope}PreservesNodeIDs"] = nodeButtons.Keys.ToHashSet(StringComparer.Ordinal).SetEquals(scope == 0 ? graph.GetProperty("nodes").EnumerateArray().Select(n => n.GetProperty("id").GetString()!) : returnedIds); checks[$"Layout{layout}Scope{scope}PreservesEdges"] = EdgesExact(); checks[$"Layout{layout}Scope{scope}FinitePositions"] = graphPoints.Values.All(p => double.IsFinite(p.X) && double.IsFinite(p.Y)); checks[$"Layout{layout}Scope{scope}EvidenceUnchanged"] = original == graph.GetRawText() && returnedIds.SetEquals(new[] { "ADV-CHECK-TRUE", "ADV-CHECK-FALSE" });
            if (layout == 1) { var root = (string)RadialCenter.SelectedItem; var center = graphPoints[root]; var viewport = (Border)((Grid)GraphCanvas.Parent).Parent; checks[$"RadialRootCenteredScope{scope}"] = Math.Abs(center.X * GraphScale.ScaleX + GraphTranslate.X - viewport.ActualWidth / 2) < .5 && Math.Abs(center.Y * GraphScale.ScaleY + GraphTranslate.Y - viewport.ActualHeight / 2) < .5; checks[$"RadialOnlyRealNeighborsScope{scope}"] = radialHops.Where(x => x.Value == 1).All(x => graph.GetProperty("edges").EnumerateArray().Any(e => (e.GetProperty("source").GetString() == root && e.GetProperty("target").GetString() == x.Key) || (e.GetProperty("target").GetString() == root && e.GetProperty("source").GetString() == x.Key))); }
            await CapturePolish(output + $"-layout-{layout}-scope-{scope}.png");
        }
        GraphMode.SelectedIndex = 0; GraphLayout.SelectedIndex = 1; RadialCenter.SelectedItem = "ADV-HUB"; CategoryFilter.SelectedItem = "AdversarialCheck"; checks["HiddenRadialCenterExplicit"] = LayoutNotice.Text.Contains("hidden") && appliedLayout == "Organic"; CategoryFilter.SelectedIndex = 0; RadialCenter.SelectedIndex = -1; checks["MissingRadialCenterExplicit"] = LayoutNotice.Text.Contains("choose a real center") && appliedLayout == "Organic";
        RadialCenter.SelectedItem = "ADV-CHECK-TRUE"; GraphMode.SelectedIndex = 1; GraphLayout.SelectedIndex = 1; DrawGraph(); var before = graphPoints.ToDictionary(x => x.Key, x => x.Value); layoutSnapshot = null; DrawGraph(); checks["RadialDeterministic"] = before.All(x => graphPoints[x.Key] == x.Value);
        GraphLayout.SelectedIndex = 0; GraphMode.SelectedIndex = 0; RadialCenter.SelectedIndex = -1; DrawGraph(); ResetGraph(this, new RoutedEventArgs());
    }

}
