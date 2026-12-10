using System.Text.Json;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Shapes;
namespace RelatePreview;

public partial class MainWindow
{
    async System.Threading.Tasks.Task CapturePolish(string path) { System.IO.Directory.CreateDirectory(System.IO.Path.GetDirectoryName(path)!); UpdateLayout(); await Dispatcher.InvokeAsync(() => { }, System.Windows.Threading.DispatcherPriority.Render); var bitmap = new System.Windows.Media.Imaging.RenderTargetBitmap((int)ActualWidth, (int)ActualHeight, 96, 96, PixelFormats.Pbgra32); bitmap.Render(this); var encoder = new System.Windows.Media.Imaging.PngBitmapEncoder(); encoder.Frames.Add(System.Windows.Media.Imaging.BitmapFrame.Create(bitmap)); using var stream = System.IO.File.Create(path); encoder.Save(stream); }
    Brush NodeContextBrush(JsonElement n) { if(IntegratedVariant)return new SolidColorBrush(Color.FromRgb(136,120,195)); string label = n.GetProperty("labels")[0].GetString() ?? ""; return new SolidColorBrush(label == "PersistenceEntry" ? Color.FromRgb(73, 108, 130) : label.Contains("Check", StringComparison.Ordinal) ? Color.FromRgb(49, 73, 91) : label.Contains("Source", StringComparison.Ordinal) ? Color.FromRgb(66, 87, 102) : Color.FromRgb(69, 95, 112)); }
    void RenderNavigation()
    {
        for (int i = 0; i < Tabs.Items.Count; i++)
        {
            var item = (TabItem)Tabs.Items[i]; item.Style = (Style)FindResource("NavigationItem"); item.Padding = sidebarCompact ? new Thickness(0) : new Thickness(7, 6, 7, 6); item.HorizontalContentAlignment = HorizontalAlignment.Stretch;
            // TabItem content alignment also controls the selected page. Center only the navigation header.
            var header = new Grid { VerticalAlignment = VerticalAlignment.Center, HorizontalAlignment = sidebarCompact ? HorizontalAlignment.Center : HorizontalAlignment.Stretch }; header.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(40) }); if (!sidebarCompact) header.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            var icon = new TextBlock { Text = pageIcons[i], Tag = "NavIcon", FontFamily = new FontFamily("Segoe MDL2 Assets"), FontSize = 19, Width = 24, Height = 24, TextAlignment = TextAlignment.Center, TextWrapping = TextWrapping.NoWrap, HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center }; if(i==2)
            {
                var graphIcon=new System.Windows.Shapes.Path{Tag="NavGraphIcon",Width=24,Height=24,Stretch=Stretch.Uniform,StrokeThickness=1.35,StrokeStartLineCap=PenLineCap.Round,StrokeEndLineCap=PenLineCap.Round,StrokeLineJoin=PenLineJoin.Round,HorizontalAlignment=HorizontalAlignment.Center,VerticalAlignment=VerticalAlignment.Center,Data=Geometry.Parse("M6,7 L12,3 L19,7 L18,17 L8,20 L3,13 Z M6,7 L14,11 L19,7 M14,11 L18,17 M14,11 L8,20 M3,13 L14,11 M12,3 L14,11 M8,20 L6,7 M8,7 A2,2 0 1 1 4,7 A2,2 0 1 1 8,7 M14,3 A2,2 0 1 1 10,3 A2,2 0 1 1 14,3 M21,7 A2,2 0 1 1 17,7 A2,2 0 1 1 21,7 M20,17 A2,2 0 1 1 16,17 A2,2 0 1 1 20,17 M10,20 A2,2 0 1 1 6,20 A2,2 0 1 1 10,20 M5,13 A2,2 0 1 1 1,13 A2,2 0 1 1 5,13 M16,11 A2,2 0 1 1 12,11 A2,2 0 1 1 16,11")};
                graphIcon.SetBinding(System.Windows.Shapes.Shape.StrokeProperty,new Binding("Foreground"){Source=item});header.Children.Add(graphIcon);
            }
            else{icon.SetBinding(TextBlock.ForegroundProperty, new Binding("Foreground") { Source = item });header.Children.Add(icon);}
            if (!sidebarCompact) { var label = new TextBlock { Text = pageNames[i], FontSize = 13, TextWrapping = TextWrapping.NoWrap, VerticalAlignment = VerticalAlignment.Center }; label.SetBinding(TextBlock.ForegroundProperty, new Binding("Foreground") { Source = item }); Grid.SetColumn(label, 1); header.Children.Add(label); }
            item.Header = header; item.ToolTip = null; header.ToolTip = pageNames[i]; System.Windows.Automation.AutomationProperties.SetName(item, pageNames[i]);
        }
    }
    void ToggleSidebar(object sender, RoutedEventArgs e)
    {
        sidebarCompact = !sidebarCompact; Tabs.ApplyTemplate(); if (Tabs.Template.FindName("Sidebar", Tabs) is Border sidebar) sidebar.Width = sidebarCompact ? 80 : 260;
        if (Tabs.Template.FindName("NavFooter", Tabs) is TextBlock footer) footer.Visibility = sidebarCompact ? Visibility.Collapsed : Visibility.Visible;
        RenderNavigation(); Dispatcher.InvokeAsync(() => ResetGraph(this, new RoutedEventArgs()));
    }
    public async System.Threading.Tasks.Task QualifyNavigation(string output)
    {
        var observations=new System.Collections.Generic.List<object>();bool pass=true;string? failure=null;
        try{
            for(int mode=0;mode<2;mode++){
                if(sidebarCompact!=(mode==1))ToggleSidebar(this,new RoutedEventArgs());
                for(int page=0;page<6;page++){
                    Tabs.SelectedIndex=page;UpdateLayout();await Dispatcher.InvokeAsync(()=>{},System.Windows.Threading.DispatcherPriority.Render);
                    bool valid=NavigationGeometryValid();var selected=(TabItem)Tabs.Items[page];selected.ApplyTemplate();var surface=(Border)selected.Template.FindName("NavSurface",selected);
                    var bounds=surface.TransformToAncestor(selected).TransformBounds(new Rect(surface.RenderSize));var clip=VisualTreeHelper.GetClip(selected);bool fullSurface=bounds.Top>=0&&bounds.Bottom<=selected.ActualHeight+.5&&surface.ActualHeight>=44&&(clip is null||clip.Bounds.Contains(bounds));
                    pass&=valid&&fullSurface;observations.Add(new{mode=mode==1?"compact":"expanded",page=pageNames[page],geometryValid=valid,fullSurfaceVisible=fullSurface,itemHeight=selected.ActualHeight,surfaceHeight=surface.ActualHeight,surfaceTop=bounds.Top,surfaceBottom=bounds.Bottom,logoCenterX=HeaderLogo.TransformToAncestor(this).TransformBounds(new Rect(HeaderLogo.RenderSize)).X+HeaderLogo.ActualWidth/2});
                    await CapturePolish(output+"-"+mode+"-"+page+".png");
                }
            }
        }catch(Exception ex){pass=false;failure=ex.ToString();}
        System.IO.File.WriteAllText(output,JsonSerializer.Serialize(new{status=pass?"PASS_LOCAL_NAVIGATION":"FAIL",observations,failure,scope="UI only; no bridge, model or graph operation; current physical DPI only"},new JsonSerializerOptions{WriteIndented=true}));
    }
    object NavigationMetrics(){var sidebar=(Border)Tabs.Template.FindName("Sidebar",Tabs);var items=Tabs.Items.Cast<TabItem>().Select(item=>{var icon=(TextBlock)((Grid)item.Header).Children[0];var rect=icon.TransformToAncestor(sidebar).TransformBounds(new Rect(icon.RenderSize));return new{page=item.ToolTip,iconLeft=rect.Left,iconRight=rect.Right,iconCenter=rect.X+rect.Width/2,iconWidth=rect.Width,hitWidth=item.ActualWidth,hitHeight=item.ActualHeight};}).ToArray();var toggle=(Button)Tabs.Template.FindName("NavToggle",Tabs);var bounds=toggle.TransformToAncestor(sidebar).TransformBounds(new Rect(toggle.RenderSize));return new{sidebarWidth=sidebar.ActualWidth,items,toggleCenter=bounds.X+bounds.Width/2,unit="WPF device-independent pixels"};}
    bool NavigationGeometryValid()
    {
        Tabs.ApplyTemplate(); UpdateLayout(); var sidebar = (Border)Tabs.Template.FindName("Sidebar", Tabs); double? center = null;
        foreach (TabItem item in Tabs.Items) { var icon = (FrameworkElement)((Grid)item.Header).Children[0]; var rect = icon.TransformToAncestor(sidebar).TransformBounds(new Rect(icon.RenderSize)); if (rect.Left < 0 || rect.Right > sidebar.ActualWidth || rect.Width < 24 || item.ActualHeight < 46) return false;var hit=item.TransformToAncestor(sidebar).TransformBounds(new Rect(item.RenderSize));if(hit.Left<0||hit.Right>sidebar.ActualWidth||hit.Width<48)return false; if (center.HasValue && Math.Abs(rect.X + rect.Width / 2 - center.Value) > .5) return false; center = rect.X + rect.Width / 2; if (sidebarCompact && Math.Abs(center.Value - sidebar.ActualWidth / 2) > .5) return false; }
        var toggle = (Button)Tabs.Template.FindName("NavToggle", Tabs); var t = toggle.TransformToAncestor(sidebar).TransformBounds(new Rect(toggle.RenderSize)); var logo=HeaderLogo.TransformToAncestor(this).TransformBounds(new Rect(HeaderLogo.RenderSize));var origin=sidebar.TransformToAncestor(this).Transform(new Point());return center.HasValue && Math.Abs(t.X + t.Width / 2 - center.Value) <= .5 && Math.Abs(logo.X+logo.Width/2-origin.X-center.Value)<=.5;
    }
    void NextStepClick(object sender, RoutedEventArgs e) { if(integrationPaths is not null){if(datasetCoordinator?.Current is null)GoDatasets(sender,e);else GoWorkspace(sender,e);return;} if (graph.ValueKind == JsonValueKind.Object) GoWorkspace(sender,e); else if (prerequisite.ValueKind != JsonValueKind.Object) CheckClick(sender, e); else if (!prerequisite.GetProperty("ready").GetBoolean()) GoSettings(sender, e); else if (graph.ValueKind != JsonValueKind.Object) GoDatasets(sender, e); else GoWorkspace(sender, e); }
    void RefreshPolishedState()
    {
        if (NextStep is null) return; bool observed = prerequisite.ValueKind == JsonValueKind.Object; bool ready = observed && prerequisite.GetProperty("ready").GetBoolean(); bool imported = graph.ValueKind == JsonValueKind.Object;
        NextStep.Text = blocked ? "Resolve the unconfirmed stop before continuing" : imported ? "Run guided investigation without Ollama, or use optional local AI" : !observed ? "Check your local environment" : !ready ? "Review local engine diagnostics" : !imported ? "Import the synthetic evidence dataset" : "Investigate a supported question";
        NextAction.Content = imported ? "Open Investigation Workspace →" : !observed ? "Check environment →" : !ready ? "Open engine settings →" : !imported ? "Open Datasets →" : "Open Investigation Workspace →"; NextAction.IsEnabled = !busy && !blocked;
        PreparationSteps.Children.Clear(); var stepTitles = new[] { "Local environment", "Optional AI model", "Sample dataset", "Evidence graph", "Guided investigation" }; var stepStates = new[] { observed ? "Observed · see Settings" : "Not checked", ready ? "Verified in last environment check" : "Not confirmed", imported ? "Imported and validated" : "Not imported", imported ? "Snapshot verified" : "Not built", ReadyState.Text };
        for (int index = 0; index < 5; index++) { var row = new Grid(); row.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(36) }); row.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) }); row.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) }); row.Children.Add(new TextBlock { Text = (index + 1).ToString("00"), Foreground = (Brush)FindResource("Mint"), FontWeight = FontWeights.SemiBold }); var label = new TextBlock { Text = stepTitles[index], FontWeight = FontWeights.SemiBold }; Grid.SetColumn(label, 1); row.Children.Add(label); var state = new TextBlock { Text = stepStates[index], Foreground = (Brush)FindResource("Muted"), TextWrapping = TextWrapping.Wrap }; Grid.SetColumn(state, 2); row.Children.Add(state); PreparationSteps.Children.Add(new Border { Child = row, Background = (Brush)FindResource("Sidebar"), CornerRadius = new CornerRadius(7), Padding = new Thickness(12), Margin = new Thickness(0, 0, 0, 6) }); }
        RelateState.Foreground = (Brush)FindResource(observed ? "Mint" : "Muted"); AiState.Foreground = (Brush)FindResource(ready ? "Mint" : "Muted"); DatasetState.Foreground = (Brush)FindResource(imported ? "Mint" : "Muted"); GraphState.Foreground = (Brush)FindResource(imported ? "Mint" : "Muted");
        EnvironmentState.Text = observed ? (ready ? "Verified at last check" : "Attention required") : ("Not checked in this session"); DiagnosticSummary.Text = observed ? string.Join("\n", prerequisite.GetProperty("pending").EnumerateArray().Select(x => x.GetString())) : "Check the environment to obtain diagnostics.";
        if(environmentObservation is not null)RenderReadiness();
        else if (observed) { VersionFields.Children.Clear(); foreach (var v in prerequisite.GetProperty("versions").EnumerateObject()) VersionFields.Children.Add(FieldCard(v.Name, v.Value.GetString() ?? "Not observed")); }
    }
    Border FieldCard(string title, string text, Brush? accent = null)
    {
        var stack = new StackPanel(); stack.Children.Add(new SelectableText { Text = title, Foreground = accent ?? (Brush)FindResource("Muted"), FontSize = 11, FontWeight = FontWeights.SemiBold, Margin = new Thickness(0, 0, 0, 8) }); stack.Children.Add(new SelectableText { Text = text, Foreground = (Brush)FindResource("Ink"), FontSize = 14, TextWrapping = TextWrapping.Wrap }); return new Border { Child = stack, Background = (Brush)FindResource("Sidebar"), CornerRadius = new CornerRadius(8), Padding = new Thickness(14), Margin = new Thickness(0, 0, 0, 10), BorderBrush = (Brush)FindResource("Line"), BorderThickness = new Thickness(1) };
    }
    void ShowAgentBlocks(JsonElement result)
    {
        AgentBlocks.Children.Clear(); var rendered = result.GetProperty("rendered"); string state = rendered.GetProperty("semanticState").GetString()!;
        AgentBlocks.Children.Add(FieldCard("SEMANTIC STATE", state, state == "CONFLICTED" ? Brushes.Salmon : (Brush)FindResource("Mint")));
        AgentBlocks.Children.Add(FieldCard("FINDINGS · EVIDENCE RENDERER", rendered.GetProperty("text").GetString()!));
        AgentBlocks.Children.Add(FieldCard("LIMITATIONS", "Evidence is limited to the admitted synthetic snapshot. Conflicts, abstentions and truncation remain as stated in the findings. No malware verdict."));
        AgentBlocks.Children.Add(FieldCard("SUPPORTING EVIDENCE", result.GetProperty("evidence").GetArrayLength() + " receipt entries. Open the linked records below or inspect the full receipt in Evidence Explorer."));
        AgentBlocks.Children.Add(FieldCard("INVESTIGATION ORIGIN", result.GetProperty("rendered").GetProperty("origin").GetString() == "ScriptedControl" ? "Deterministic canonical templates · no model call. G03 supervised stopping; conclusions were rendered from admitted rows." : "Ollama selected permitted actions. G03 supervised stopping. Conclusions were rendered deterministically from admitted rows."));
    }
    void ShowStructuredProperties(JsonElement data, string context)
    {
        PropertyFields.Children.Clear(); PropertyFields.Children.Add(FieldCard("SELECTION CONTEXT", context)); PropertyFields.Children.Add(DescribeFields(data));
    }
    double NodeDiameter(JsonElement n) { var labels = n.GetProperty("labels").EnumerateArray().Select(x => x.GetString()).ToArray(); return labels.Contains("PersistenceEntry") ? 66 : labels.Contains("Source") ? 58 : labels.Contains("AdversarialCheck") ? 54 : 48; }
    string NodeLabel(JsonElement n) { var id = n.GetProperty("id").GetString()!; if (n.GetProperty("props").TryGetProperty("name", out var name) && name.ValueKind == JsonValueKind.String) return name.GetString()!; return id.Length > 22 ? id[..19] + "…" : id; }
    void DrawObservationMarkers(JsonElement n, Point point)
    {
        string id = n.GetProperty("id").GetString()!;
        var state = GuidanceFor(n);
        if (!state.Review && !state.Conflict) return;
        guidanceVisible.Add(id);
        guidanceVisualStates[id] = state;
        var button = nodeButtons[id];
        button.Background = (Brush)FindResource(state.Conflict ? "GuidanceConflictBody" : "GuidanceReviewBody");
        button.Foreground = (Brush)FindResource("GuidanceNodeInk");
        var brush = (Brush)FindResource(state.Conflict ? "GuidanceCoral" : "GuidanceAmber");
        ApplyNodeBorder(id,button);
        double diameter = NodeDiameter(n);
        // Non-interactive decorations reuse node-position callbacks; opacity and concentric scale pulse within the existing outer extent.
        foreach (var ring in new[] { (extra: 14d, opacity: .95d, thickness: 3d), (extra: 28d, opacity: .60d, thickness: 2.5d) })
        {
            var halo = new Ellipse { Tag = "Guidance:" + id, Width = diameter + ring.extra, Height = diameter + ring.extra,
                Stroke = brush, StrokeThickness = ring.thickness, Opacity = ring.opacity,
                IsHitTestVisible = false, Focusable = false, RenderTransformOrigin=new Point(.5,.5), RenderTransform=new ScaleTransform(1,1),
                Effect=new System.Windows.Media.Effects.DropShadowEffect{Color=((SolidColorBrush)brush).Color,BlurRadius=12,ShadowDepth=0,Opacity=.85} };
            Canvas.SetLeft(halo, point.X - halo.Width / 2); Canvas.SetTop(halo, point.Y - halo.Height / 2);
            GraphCanvas.Children.Add(halo);
        }
        RefreshGuidanceMotion();
    }
    void ZoomIn(object sender, RoutedEventArgs e) => ZoomAt(1.2, null);
    void ZoomOut(object sender, RoutedEventArgs e) => ZoomAt(1 / 1.2, null);
    void ZoomAt(double factor, Point? anchor)
    {
        var viewport = (Border)((Grid)GraphCanvas.Parent).Parent; var p = anchor ?? new Point(viewport.ActualWidth / 2, viewport.ActualHeight / 2); double old = GraphScale.ScaleX, next = Math.Clamp(old * factor, .08, 4); double ratio = next / old; GraphTranslate.X = p.X - (p.X - GraphTranslate.X) * ratio; GraphTranslate.Y = p.Y - (p.Y - GraphTranslate.Y) * ratio; GraphScale.ScaleX = GraphScale.ScaleY = next; UpdateGraphLabels();
    }
}
