using System.IO;
using System.Diagnostics;
using System.Text.Json;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Shapes;
using Microsoft.Msagl.Core.Layout;
using Microsoft.Msagl.Core.Geometry.Curves;
using Microsoft.Msagl.Layout.MDS;
using Microsoft.Msagl.Miscellaneous;
namespace RelatePreview;

public partial class MainWindow
{
    bool sidebarCompact, panelHidden; JsonElement prerequisite; string? layoutSnapshot, selectedNode; Dictionary<string, Point> graphPoints = new(); double layoutMs; Rect visibleBounds; string lastRawReceipt = ""; string investigationState = "Not run";
    readonly string[] pageNames = { "Overview", "Datasets", "Investigation Workspace", "Evidence Explorer", "Settings", "About" };
    readonly string[] pageIcons = { "\uE80F", "\uE8B7", "\uE8D4", "\uE9D9", "\uE713", "\uE946" };
    void InitializeWorkspace() { CategoryFilter.ItemsSource = new[] { "All categories" }; CategoryFilter.SelectedIndex = 0; RenderNavigation(); UpdateSessionCards(); }
    GridLength savedInspectorWidth = new GridLength(390);
    void TogglePanel(object sender, RoutedEventArgs e) { if (!panelHidden) savedInspectorWidth = InspectorWidth.Width; panelHidden = !panelHidden; Inspector.Visibility = panelHidden ? Visibility.Collapsed : Visibility.Visible; InspectorWidth.MinWidth = panelHidden ? 0 : 280; InspectorWidth.Width = panelHidden ? new GridLength(0) : savedInspectorWidth; Dispatcher.InvokeAsync(() => ResetGraph(this, new RoutedEventArgs())); }
    void GoSettings(object sender, RoutedEventArgs e) => Tabs.SelectedIndex = 4;
    void GoDatasets(object sender, RoutedEventArgs e) => Tabs.SelectedIndex = 1;
    void GoWorkspace(object sender, RoutedEventArgs e) => Tabs.SelectedIndex = 2;
    void PageChanged(object sender, SelectionChangedEventArgs e) { if (e.Source == Tabs) {RefreshDynamicActivity();RefreshD002Presentation();} if (e.Source == Tabs && GraphCanvas is not null && Tabs.SelectedIndex == 2) Dispatcher.InvokeAsync(() => ResetGraph(this, new RoutedEventArgs())); }
    void FilterChanged(object sender, SelectionChangedEventArgs e) { if (!productViewTransition && GraphCanvas is not null && CategoryFilter is not null) { DrawGraph(); Dispatcher.InvokeAsync(() => ResetGraph(this, new RoutedEventArgs())); } }
    void ResetLayout(object sender, RoutedEventArgs e) { layoutSnapshot = null; selectedNode = null; RadialFocusButton.IsEnabled = false; DrawGraph(); ResetGraph(sender, e); }
    void UpdateSessionCards()
    {
        if (ReadyState is null) return;
        bool checkedNow = prerequisite.ValueKind == JsonValueKind.Object; bool hasGraph = graph.ValueKind == JsonValueKind.Object; bool ready = checkedNow && prerequisite.GetProperty("ready").GetBoolean();
        EngineSummary.Text = checkedNow ? (ready ? "Local engines: verified at last check" : "Local engines: attention required") : "Local engines: not checked";
        RelateState.Text = checkedNow ? prerequisite.GetProperty("versions").GetProperty("relate").GetString() : "Not checked";
        // Preflight only exposes an aggregate readiness flag. Do not invent per-engine success.
        AiState.Text = checkedNow ? (ready ? "Verified at last check" : "See diagnostics / not confirmed") : "Not checked";
        DatasetState.Text = hasGraph ? "Imported and verified" : "Bundled / not imported"; GraphState.Text = hasGraph ? $"{graph.GetProperty("nodes").GetArrayLength()} nodes · {graph.GetProperty("edges").GetArrayLength()} relationships" : "Not built";
        ReadyState.Text = blocked ? "Blocked · stop unconfirmed" : busy ? "Operation in progress" : hasGraph ? "Guided available · Relate checked on execution" : "Preparation required";
        PreparationState.Text = $"1 · Environment: {(checkedNow ? "observed; see Settings" : "not checked")}\n2 · Model: {(ready ? "verified at last check" : "not confirmed; prepare manually")}\n3 · Dataset: {(hasGraph ? "imported" : "not imported")}\n4 · Graph: {(hasGraph ? "verified snapshot" : "not built")}\n5 · Investigation: {ReadyState.Text}";
        DatasetIntegrity.Text = hasGraph ? "Manifest and source bytes verified for active snapshot" : checkedNow && prerequisite.GetProperty("pinsVerified").GetBoolean() ? "Frozen source pins verified at last check / import pending" : "Manifest integrity: not checked for an active import";
        WorkspaceMetrics.Text = hasGraph ? $"Nodes {graph.GetProperty("nodes").GetArrayLength()}  ·  Relationships {graph.GetProperty("edges").GetArrayLength()}  ·  Contracts {Questions.Items.Count}  ·  Snapshot verified  ·  Investigation {investigationState}" : "Nodes —  ·  Relationships —  ·  Contracts " + Questions.Items.Count + "  ·  No active snapshot";
        RefreshPolishedState();UpdateIntegratedSessionCards();RefreshD002Presentation(); if(offlineGraphPreview) { InvestigateButton.IsEnabled=false; ImportButton.IsEnabled=false; CheckButton.IsEnabled=false; SettingsCheckButton.IsEnabled=false; }
    }
    void ShowPrerequisites(JsonElement result) { prerequisite = result.Clone(); EngineDetails.Text = "Observed local versions\n" + JsonSerializer.Serialize(result.GetProperty("versions"), new JsonSerializerOptions { WriteIndented = true }) + "\n\nPython bridge dependencies: import succeeded to obtain this preflight receipt; no separate dependency inventory attestation.\nSource pins verified: " + result.GetProperty("pinsVerified").GetBoolean() + "\nAggregate operational readiness: " + result.GetProperty("ready").GetBoolean() + "\nModel check: legacy Gemma 3 profile. Deterministic guided investigation does not use this model. SMITH uses separately pinned Gemma 4. A true aggregate readiness includes the backend model digest check; a false value does not identify which engine failed.\n\nDiagnostics\n" + result.GetProperty("pending").GetRawText(); UpdateSessionCards(); }
    void ShowReceipt(JsonElement result)
    {
        ModelDetails.Text = "Investigation participation / provenance\n" + JsonSerializer.Serialize(result.GetProperty("provenance").GetProperty("model"), new JsonSerializerOptions { WriteIndented = true });
        ShowAgentBlocks(result); RawReceiptExpander.IsEnabled = true; ExplorerEmpty.Visibility = Visibility.Collapsed; EvidenceText.Text = lastRawReceipt; EvidenceSections.Children.Clear(); SupportingLinks.Children.Clear();
        void Section(string title, JsonElement data) { var box = new Expander { Header = title, Foreground = (Brush)FindResource("Ink"), Margin = new Thickness(0, 0, 0, 10), IsExpanded = title == "Investigation Summary" || title == "Retrieved Evidence" }; box.Content = title == "Investigation Summary" ? FieldCard("ADMITTED SEMANTIC RESULT", data.GetProperty("semanticState").GetString() + "\n\n" + data.GetProperty("text").GetString()) : DescribeFields(data); EvidenceSections.Children.Add(box); }
        Section("Investigation Summary", result.GetProperty("rendered")); Section("Selected Contract", result.GetProperty("intent")); Section("Investigation Authorization · receipt metadata", result.GetProperty("authorization")); Section("Model Participation", result.GetProperty("selectionTrace")); Section("Executed Actions", result.GetProperty("executedActions")); Section("Retrieved Evidence", result.GetProperty("evidence")); Section("Provenance", result.GetProperty("provenance")); Section("Integrity Verification", result.GetProperty("attestation")); Section("Semantic Decision", result.GetProperty("terminal")); Section("Transport Status", lastResponse.GetProperty("transport"));
        foreach (var n in graph.GetProperty("nodes").EnumerateArray())
        {
            var id = n.GetProperty("id").GetString()!; var linked = n.GetProperty("props").TryGetProperty("source_pointer", out var pointer) && citedPointers.Contains(pointer.GetString() ?? ""); if (!returnedIds.Contains(id) && !linked) continue;
            var button = new Button { Content = "↗  Inspect " + id, ToolTip = returnedIds.Contains(id) ? "ID retrieved in admitted rows" : "Linked by a retrieved documentary pointer", HorizontalContentAlignment = HorizontalAlignment.Left, Margin = new Thickness(0, 4, 0, 0), Padding = new Thickness(14), BorderBrush = (Brush)FindResource("Line"), Background = (Brush)FindResource("Selected") };
            button.Click += (_, _) => { Tabs.SelectedIndex = 2; GraphMode.SelectedIndex = 1; CategoryFilter.SelectedIndex = 0; DrawGraph(); SelectNode(id); ResetGraph(this, new RoutedEventArgs()); }; SupportingLinks.Children.Add(button);
        }
    }

    FrameworkElement DescribeFields(JsonElement data, int depth = 0)
    {
        if (data.ValueKind is not (JsonValueKind.Object or JsonValueKind.Array)) return new SelectableText { Text = data.ValueKind == JsonValueKind.String ? data.GetString() : data.GetRawText(), TextWrapping = TextWrapping.Wrap, Foreground = (Brush)FindResource("Ink"), Margin = new Thickness(0, 4, 0, 8) };
        var stack = new StackPanel { Margin = new Thickness(depth == 0 ? 12 : 16, 8, 8, 8) };
        if (data.ValueKind == JsonValueKind.Object) foreach (var field in data.EnumerateObject()) { stack.Children.Add(new SelectableText { Text = field.Name, Foreground = (Brush)FindResource("Muted"), FontSize = 12, Margin = new Thickness(0, 8, 0, 0) }); stack.Children.Add(DescribeFields(field.Value, depth + 1)); }
        else { int index = 0; foreach (var item in data.EnumerateArray()) { stack.Children.Add(new SelectableText { Text = "Item " + (++index), Foreground = (Brush)FindResource("Mint"), FontSize = 12 }); stack.Children.Add(DescribeFields(item, depth + 1)); } if (index == 0) stack.Children.Add(new SelectableText { Text = "None recorded", Foreground = (Brush)FindResource("Muted") }); }
        return stack;
    }
    void UpdateGraphLabels()
    {
        double scale=Math.Max(.01,GraphScale.ScaleX);
        foreach(var pair in nodeButtons)UpdateGuidanceNodeText(pair.Key,pair.Value,scale);
        RefreshLabelPlacement(true);
    }
    void SelectNode(string id) { NaturalLanguage?.InvalidateDerivedView(); showingNodeConnections=false;CloseNodeMenu(); ClearRelationshipSelection(); selectedNode = id; RadialFocusButton.IsEnabled = true; foreach (var item in nodeButtons) { ApplyNodeBorder(item.Key,item.Value); } UpdateGraphLabels(); if (nodeButtons.TryGetValue(id, out var button)) { button.BorderBrush = Brushes.Gold; button.BorderThickness = new Thickness(4); } var node = graph.GetProperty("nodes").EnumerateArray().First(n => n.GetProperty("id").GetString() == id); Properties.Text = (returnedIds.Contains(id) ? "Node ID retrieved in admitted rows" : node.GetProperty("props").TryGetProperty("source_pointer", out var p) && citedPointers.Contains(p.GetString() ?? "") ? "Documentary pointer linked to retrieved evidence" : "Structural context") + "\nSelected by user · selection is not evidence\nSnapshot SHA-256: " + graph.GetProperty("snapshotSha256").GetString() + "\n" + JsonSerializer.Serialize(node, new JsonSerializerOptions { WriteIndented = true }); Properties.Text += GuidanceDescription(node); ShowStructuredProperties(node, Properties.Text.Split("Snapshot SHA-256:")[0]); if(!preservingAgentWorkspace)InspectorTabs.SelectedIndex = 1;if(exploration.Enabled){ExploreNodeChoice.SelectedItem=id;UpdateExplorationControls();} RefreshPriorityNavigator(); }
    void DrawGraph()
    {
        StopProductEvidencePulse(); var clock = Stopwatch.StartNew(); InvalidateNodeConnections();CloseNodeMenu(); StopDynamicGraph(); ClearRelationshipVisuals(); radialEdgeVisuals.Clear(); ClearGraphClusters(); guidanceVisible.Clear(); guidanceVisualStates.Clear(); UpdateGuidanceSummary(); graphPositionUpdates.Clear(); ClearGhostFrontier(); GraphCanvas.Children.Clear(); nodeButtons.Clear(); ResetGraphLabels(); if (graph.ValueKind != JsonValueKind.Object) { UpdateGraphToolbarState(); if (GraphEmpty is not null) GraphEmpty.Visibility = Visibility.Visible; RefreshPriorityNavigator(); RefreshD002Presentation(); return; }
        GraphEmpty.Visibility = Visibility.Collapsed;ProgressiveToggle.IsEnabled=true;
        var nodes = graph.GetProperty("nodes").EnumerateArray().ToArray(); var edges = graph.GetProperty("edges").EnumerateArray().ToArray();
        string category = CategoryFilter.SelectedItem as string ?? "All categories"; bool focus = GraphMode.SelectedIndex == 1;
        bool Documentary(JsonElement n) => n.GetProperty("props").TryGetProperty("source_pointer", out var p) && citedPointers.Contains(p.GetString() ?? "");
        var eligible = nodes.Where(n => (category == "All categories" || n.GetProperty("labels").EnumerateArray().Any(l => l.GetString() == category)) && (!focus || returnedIds.Contains(n.GetProperty("id").GetString()!) || Documentary(n))).ToArray(); var eligibleIDs = eligible.Select(n => n.GetProperty("id").GetString()!).ToHashSet(StringComparer.Ordinal);
        var eligibleEdges=edges.Where(e=>eligibleIDs.Contains(e.GetProperty("source").GetString()!)&&eligibleIDs.Contains(e.GetProperty("target").GetString()!)).ToArray();
        var visible=ApplyExploration(eligible,eligibleEdges,nodes.Length);SynchronizeExplorationCenter(eligibleIDs);var ids=visible.Select(n=>n.GetProperty("id").GetString()!).ToHashSet(StringComparer.Ordinal);
        var visibleEdges = edges.Where(e => ids.Contains(e.GetProperty("source").GetString()!) && ids.Contains(e.GetProperty("target").GetString()!)).ToArray();
        var points = exploration.Enabled?ExplorationLayout(visible,visibleEdges):LayoutGraph(visible, visibleEdges);
        if (visible.Length == 0) { GraphEmpty.Text = exploration.Enabled&&exploration.Root is null?"Choose a real eligible node in Explore to start progressive exploration.":focus ? "No graph elements are linked to the retrieved evidence under this filter." : "No nodes match this visual filter."; GraphEmpty.Visibility = Visibility.Visible; visibleBounds = new Rect(0, 0, 950, 760); } else { var p = visible.Select(n => points[n.GetProperty("id").GetString()!]).ToArray(); visibleBounds = new Rect(p.Min(x => x.X) - 70, p.Min(x => x.Y) - 70, p.Max(x => x.X) - p.Min(x => x.X) + 140, p.Max(x => x.Y) - p.Min(x => x.Y) + 160); }
        if (visible.Length == 0) { ReconcileRelationshipSelection(); RefreshPriorityNavigator(); GraphCounts.Text = $"0/{nodes.Length} nodes · 0/{edges.Length} relations"; UpdateGraphToolbarState(); ExplorationSelectionHidden();UpdateExplorationControls();return; }
        GraphCanvas.Width = Math.Max(950, points.Values.Max(p => p.X) + 100); GraphCanvas.Height = Math.Max(760, points.Values.Max(p => p.Y) + 120);
        var multiplicities = new Dictionary<(string, string), int>();
        var radialTotals=GraphLayout.SelectedIndex==1?visibleEdges.GroupBy(e=>RadialBezierGeometry.Pair(e.GetProperty("source").GetString()!,e.GetProperty("target").GetString()!)).ToDictionary(g=>g.Key,g=>g.Count()):new Dictionary<(string,string),int>();
        var radialDiameters=visible.ToDictionary(n=>n.GetProperty("id").GetString()!,NodeDiameter,StringComparer.Ordinal);
        foreach (var e in visibleEdges)
        {
            string source = e.GetProperty("source").GetString()!, target = e.GetProperty("target").GetString()!; var a = points[source]; var b = points[target]; var data = e.Clone(); bool linked = e.GetProperty("props").TryGetProperty("source_pointer", out var p) && citedPointers.Contains(p.GetString() ?? ""); var brush = CanvasEdgeBrush(linked); var direction = b - a; double distance = direction.Length;
            void Inspect(object sender, MouseButtonEventArgs args) { bool answerLinked = sender is Shape evidenceShape && relationshipVisuals.Any(v => ReferenceEquals(v.Shape, evidenceShape) && ProductRelationshipAdmitted(v.Key)); if (sender is Shape shape) shape.Stroke = Brushes.Gold; Properties.Text = (answerLinked ? "Exact relationship in admitted SMITH answer" : linked ? "Documentary pointer linked to retrieved evidence" : "Structural context; not asserted as a returned relationship identity") + "\nSelected by user\nSnapshot SHA-256: " + graph.GetProperty("snapshotSha256").GetString() + "\n" + JsonSerializer.Serialize(data, new JsonSerializerOptions { WriteIndented = true }); ShowStructuredProperties(data, answerLinked ? "Exact relationship in admitted SMITH answer" : linked ? "Documentary pointer linked to retrieved evidence" : "Structural relationship selected by user"); InspectorTabs.SelectedIndex = 1; args.Handled = true; }
            var key = string.CompareOrdinal(source, target) <= 0 ? (source, target) : (target, source); multiplicities.TryGetValue(key, out int ordinal); multiplicities[key] = ordinal + 1;
            if(GraphLayout.SelectedIndex==1&&source!=target)
            {
                AddRadialEdge(source,target,ordinal,radialTotals[key],radialDiameters,brush,linked?3:1.6,data,e.GetProperty("type").GetString()+" · "+source+" → "+target,Inspect);
                continue;
            }
            if (distance < .001) { var loop = new System.Windows.Shapes.Path { Tag = data, Data = Geometry.Parse(FormattableString.Invariant($"M {a.X} {a.Y - 24} C {a.X - 65} {a.Y - 115} {a.X + 65} {a.Y - 115} {a.X + 20} {a.Y - 20}")), Stroke = brush, StrokeThickness = linked ? 3 : 2, ToolTip = e.GetProperty("type").GetString() }; loop.MouseLeftButtonDown += Inspect; GraphCanvas.Children.Add(loop); var loopArrow=new Polygon { Fill = brush, Points = new PointCollection { new(a.X + 20, a.Y - 20), new(a.X + 20, a.Y - 32), new(a.X + 31, a.Y - 27) }, IsHitTestVisible = false }; GraphCanvas.Children.Add(loopArrow); var loopShift=new TranslateTransform(); loop.RenderTransform=loopShift; loopArrow.RenderTransform=loopShift; RegisterRelationship(loop,loopArrow,data); graphPositionUpdates.Add(()=>{loopShift.X=graphPoints[source].X-a.X;loopShift.Y=graphPoints[source].Y-a.Y;}); continue; }
            direction.Normalize(); var normal = new Vector(-direction.Y, direction.X); double offset = ordinal == 0 ? 0 : (ordinal % 2 == 1 ? 1 : -1) * ((ordinal + 1) / 2) * 12; if (string.CompareOrdinal(source, target) > 0) offset = -offset; var start = a + direction * (NodeDiameter(nodes.First(n => n.GetProperty("id").GetString() == source)) / 2) + normal * offset; var end = b - direction * (NodeDiameter(nodes.First(n => n.GetProperty("id").GetString() == target)) / 2) + normal * offset;
            var line = new Line { Tag = data, X1 = start.X, Y1 = start.Y, X2 = end.X, Y2 = end.Y, Stroke = brush, StrokeThickness = linked ? 3 : 1.6, ToolTip = e.GetProperty("type").GetString() + " · " + source + " → " + target }; line.MouseLeftButtonDown += Inspect; GraphCanvas.Children.Add(line); var arrow = new Polygon { Fill = brush, IsHitTestVisible = false, Points = new PointCollection { end, end - direction * 11 + normal * 5, end - direction * 11 - normal * 5 } }; GraphCanvas.Children.Add(arrow); RegisterRelationship(line,arrow,data);
            double sourceRadius=NodeDiameter(nodes.First(n=>n.GetProperty("id").GetString()==source))/2, targetRadius=NodeDiameter(nodes.First(n=>n.GetProperty("id").GetString()==target))/2;
            graphPositionUpdates.Add(() => { var from=graphPoints[source]; var to=graphPoints[target]; var d=to-from; if(d.Length<.001) return; d.Normalize(); var norm=new Vector(-d.Y,d.X); var first=from+d*sourceRadius+norm*offset; var last=to-d*targetRadius+norm*offset; line.X1=first.X; line.Y1=first.Y; line.X2=last.X; line.Y2=last.Y; arrow.Points[0]=last; arrow.Points[1]=last-d*11+norm*5; arrow.Points[2]=last-d*11-norm*5; });
        }
        foreach (var n in visible)
        {
            string id = n.GetProperty("id").GetString()!; Point p = points[id]; bool doc = Documentary(n); var button = new Button { Content = id.Length > 13 ? id[..10] + "…" : id, FontSize = 10, Width = NodeDiameter(n), Height = NodeDiameter(n), Padding = new Thickness(2), Foreground = returnedIds.Contains(id) || doc ? Brushes.Black : Brushes.White, Background = returnedIds.Contains(id) ? Brushes.LightGreen : doc ? Brushes.LightBlue : NodeContextBrush(n), BorderBrush = selectedNode == id ? Brushes.Gold : IntegratedVariant && !returnedIds.Contains(id) && !doc ? new SolidColorBrush(Color.FromRgb(182,165,235)) : Brushes.LightSlateGray, BorderThickness = new Thickness(selectedNode == id ? 4 : 1), ToolTip = id + "\n" + string.Join(", ", n.GetProperty("labels").EnumerateArray().Select(l => l.GetString())), Style = (Style)FindResource("GraphNode") }; button.Click += (_, _) => { if (!suppressNodeClick) SelectNode(id); }; WireNodeDrag(button, id); Canvas.SetLeft(button, p.X - NodeDiameter(n) / 2); Canvas.SetTop(button, p.Y - NodeDiameter(n) / 2); GraphCanvas.Children.Add(button); nodeButtons[id] = button;
            CreateGraphLabel(n,visibleEdges);int markerStart=GraphCanvas.Children.Count;DrawObservationMarkers(n,p);
            button.ToolTip=id+"\n"+NodeLabel(n)+"\n"+string.Join(", ",n.GetProperty("labels").EnumerateArray().Select(l=>l.GetString()))+GuidanceDescription(n);
            System.Windows.Automation.AutomationProperties.SetHelpText(button, GuidanceDescription(n).Trim());
            var markers=GraphCanvas.Children.Cast<UIElement>().Skip(markerStart).OfType<FrameworkElement>().Select(m=>(element:m,x:Canvas.GetLeft(m)-p.X,y:Canvas.GetTop(m)-p.Y)).ToArray();
            graphPositionUpdates.Add(()=>{var at=graphPoints[id];Canvas.SetLeft(button,at.X-button.Width/2);Canvas.SetTop(button,at.Y-button.Height/2);foreach(var m in markers){Canvas.SetLeft(m.element,at.X+m.x);Canvas.SetTop(m.element,at.Y+m.y);}});
        }
        graphPositionUpdates.Add(RefreshRelationshipPresentation);
        ReconcileRelationshipSelection();
        DrawGhostFrontier(eligible,eligibleEdges,ids); UpdateGuidanceSummary(); RefreshPriorityNavigator();
        PrepareGraphClusters(visible,visibleEdges,exploration.Enabled || focus || category != "All categories" || visible.Length != nodes.Length);StyleGraphBackground();
        GraphCounts.Text = $"{visible.Length}/{nodes.Length} nodes · {visibleEdges.Length}/{edges.Length} relations"; graphCreationMs = clock.Elapsed.TotalMilliseconds; UpdateGraphLabels(); StartDynamicGraph(visibleEdges); UpdateGraphToolbarState();ExplorationSelectionHidden();UpdateExplorationControls();
    }
    void ResetGraph(object sender, RoutedEventArgs e) { if (GraphCanvas is null) return; var border = (Border)((Grid)GraphCanvas.Parent).Parent; if (border.ActualWidth <= 0 || border.ActualHeight <= 0) return; var b = exploration.Enabled ? ProgressiveViewportBounds() : visibleBounds.IsEmpty || visibleBounds.Width == 0 ? new Rect(0, 0, 950, 760) : visibleBounds; if(!exploration.Enabled)b=IncludeGhostBounds(b); if (!exploration.Enabled && appliedLayout == "Radial" && RadialCenter.SelectedItem is string root && nodeButtons.ContainsKey(root) && graphPoints.TryGetValue(root, out var center)) { double rx = Math.Max(100, Math.Max(Math.Abs(b.Left - center.X), Math.Abs(b.Right - center.X))), ry = Math.Max(100, Math.Max(Math.Abs(b.Top - center.Y), Math.Abs(b.Bottom - center.Y))); b = new Rect(center.X - rx, center.Y - ry, 2 * rx, 2 * ry); } var scale = Math.Min(1.8, Math.Min(Math.Max(1, border.ActualWidth - 80) / b.Width, Math.Max(1, border.ActualHeight - 70) / b.Height)); GraphScale.ScaleX = GraphScale.ScaleY = scale; GraphTranslate.X = (border.ActualWidth - b.Width * scale) / 2 - b.X * scale; GraphTranslate.Y = (border.ActualHeight - b.Height * scale) / 2 - b.Y * scale; UpdateGraphLabels(); }
}
