using Desktop.Domain;
using System.Diagnostics;
using System.IO;
using System.Reflection;
using System.Text;
using System.Text.Json;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Shapes;
namespace RelatePreview;

public sealed record CatalogQuestion(string Id, string QuestionText) { public string Question => QuestionText; }
public partial class MainWindow : Window
{
    readonly string root, python, catalogSha; string profile; readonly SharedReportSession reportSession = new();
    JsonElement graph, lastImport, lastResponse; double graphCreationMs; bool busy, blocked; Process? child; CancellationTokenSource? cancel;
    readonly Dictionary<string, Button> nodeButtons = new(); Point? pan; readonly HashSet<string> returnedIds = new(), citedPointers = new();
    public MainWindow(string root, string profile, string python)
    {
        InitializeComponent(); InitializeWindowChrome(); PreviewKeyDown += (_, e) => { if (Keyboard.Modifiers == ModifierKeys.Control && e.Key >= Key.D1 && e.Key <= Key.D6) { Tabs.SelectedIndex = (int)e.Key - (int)Key.D1; e.Handled = true; } }; this.root = System.IO.Path.GetFullPath(root); this.profile = System.IO.Path.GetFullPath(profile); this.python = python; VerifiedS03Archive.Initialize(this.root); InitializeNaturalLanguage();
        using var stream = Assembly.GetExecutingAssembly().GetManifestResourceStream("CanonicalCatalog")!;
        using var catalogBytes = new MemoryStream(); stream.CopyTo(catalogBytes); catalogSha = Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(catalogBytes.ToArray())).ToLowerInvariant();
        using var catalog = JsonDocument.Parse(catalogBytes.ToArray());
        Questions.ItemsSource = catalog.RootElement.GetProperty("entries").EnumerateArray().Select(e => new CatalogQuestion(e.GetProperty("contractId").GetString()!, e.GetProperty("questionEn").GetString()!)).ToList(); Questions.SelectedIndex = 0; InitializeWorkspace(); InitializeDynamicGraph(); InitializeControlsShortcuts(); InitializeInformationCopy(); InitializeAbout(); InitializeCheckpointDLayout(); InitializeD002Presentation(); InitializeMI6Presentation();
        foreach(var text in new System.Windows.Controls.Primitives.TextBoxBase[]{Properties,EvidenceText,Answer})text.ContextMenu=ReadOnlyCopyMenu.Create(text);
        Closing += (_, _) => { if (busy) { cancel?.Cancel(); try { child?.Kill(true); } catch (InvalidOperationException) { } BlockSession(); } };
    }
    void Availability() { CheckButton.IsEnabled = !localAi.IsBusy && !busy && !importing && NaturalLanguage?.IsWorking != true; SettingsCheckButton.IsEnabled = !localAi.IsBusy && !busy && !importing && NaturalLanguage?.IsWorking != true; Questions.IsEnabled = !busy && !importing && NaturalLanguage?.IsWorking != true; ImportButton.IsEnabled = !localAi.IsBusy && !busy && !importing && NaturalLanguage?.IsWorking != true && !blocked; InvestigateButton.IsEnabled = !busy && !importing && NaturalLanguage?.IsWorking != true && !blocked && !offlineGraphPreview && !graphClosed && graph.ValueKind == JsonValueKind.Object; CancelButton.IsEnabled = busy; UpdateSessionCards(); UpdateIntegratedAvailability(); }
    void BlockSession()
    {
        blocked = true;
        try { using var p = JsonDocument.Parse(File.ReadAllBytes(profile)); var work = System.IO.Path.GetFullPath(p.RootElement.GetProperty("workRoot").GetString()!); var allowed = System.IO.Path.GetFullPath(integrationPaths?.State??System.IO.Path.Combine(root, ".local")) + System.IO.Path.DirectorySeparatorChar; if (work.StartsWith(allowed, StringComparison.OrdinalIgnoreCase)) { Directory.CreateDirectory(work); File.WriteAllText(System.IO.Path.Combine(work, "blocked.json"), "{\"reason\":\"WPF stop not independently confirmed; explicit review required\"}"); } } catch (IOException) { } catch (JsonException) { }
    }
    async Task<JsonElement> InvokeHost(string operation, string? contract = null)
    {
        if(integrationPaths is not null && (operation=="import_corpus" || (operation=="investigate_guided"&&!IntegratedGuidedAvailable)))throw new InvalidOperationException("Operation is unavailable for this bundled dataset.");
        if(activatingDataset)throw new InvalidOperationException("Dataset activation is in progress.");
        if (offlineGraphPreview) throw new InvalidOperationException("Offline graph interaction preview: bridge and model operations are disabled.");
        if (busy || NaturalLanguage.IsWorking) throw new InvalidOperationException("Another operation is running.");
        if (blocked && operation != "preflight") throw new InvalidOperationException("Session blocked: stop not confirmed.");
        busy = true; Availability(); cancel = new CancellationTokenSource(TimeSpan.FromSeconds(480));
        string requestId = Guid.NewGuid().ToString("N");
        var info = new ProcessStartInfo(integrationPaths?.WorkspacePython??python) { UseShellExecute = false, RedirectStandardInput = true, RedirectStandardOutput = true, RedirectStandardError = true, CreateNoWindow = true, WorkingDirectory = root };
        if(integrationPaths is not null)integrationPaths.Configure(info,datasetCoordinator!.Current!.Generation);
        if (System.IO.Path.GetFileNameWithoutExtension(python).Equals("py", StringComparison.OrdinalIgnoreCase)) info.ArgumentList.Add("-3.14");
        foreach (var arg in new[] { "-B", System.IO.Path.Combine(root, "relate-preview", "bridge", operation == "investigate_guided" ? "product_guided_host.py" : "windows_host.py"), "--profile", profile }) info.ArgumentList.Add(arg);
        info.Environment["PYTHONUTF8"] = "1";
        try
        {
            child = Process.Start(info) ?? throw new IOException("Could not start the local bridge.");
            var streamFailure = new TaskCompletionSource<Exception>(TaskCreationOptions.RunContinuationsAsynchronously);
            async Task<byte[]> ReadBounded(Stream stream, int maximum)
            { try { using var data = new MemoryStream(); var buffer = new byte[4096]; int count; while ((count = await stream.ReadAsync(buffer, cancel.Token)) > 0) { if (data.Length + count > maximum) throw new IOException("Bridge stream limit exceeded."); data.Write(buffer, 0, count); } return data.ToArray(); } catch (Exception failure) { streamFailure.TrySetResult(failure); throw; } }
            var output = ReadBounded(child.StandardOutput.BaseStream, 1048576); var errors = ReadBounded(child.StandardError.BaseStream, 65536);
            var request = JsonSerializer.Serialize(new { requestId, operation, contractId = contract });
            await child.StandardInput.WriteAsync(request); child.StandardInput.Close();
            var wait = child.WaitForExitAsync(cancel.Token); if (await Task.WhenAny(wait, streamFailure.Task) == streamFailure.Task) throw await streamFailure.Task;
            await wait; var bytes = await output; _ = await errors;
            if (child.ExitCode != 0) throw new IOException("The host process exited with code " + child.ExitCode);
            using var doc = JsonDocument.Parse(new UTF8Encoding(false, true).GetString(bytes), new JsonDocumentOptions { MaxDepth = 32 });
            var envelope = doc.RootElement;
            if (envelope.GetProperty("protocol").GetString() != "wps.relate.windows-host/0.1") throw new IOException("Unexpected host protocol.");
            lastRawReceipt = new UTF8Encoding(false, true).GetString(bytes);
            var response = envelope.GetProperty("response");
            if (response.GetProperty("protocol").GetString() != (operation == "investigate_guided" ? "wps.relate.product-guided/1" : "wps.relate.bridge/0.2") || response.GetProperty("requestId").GetString() != requestId || response.GetProperty("operation").GetString() != operation) throw new IOException("Bridge response binding mismatch.");
            lastResponse = envelope.Clone();
            if (response.GetProperty("status").GetString() != "COMPLETE")
            { if (response.GetProperty("status").GetString() == "STOP_UNCONFIRMED") blocked = true; throw new IOException("Technical bridge state: " + response.GetProperty("status").GetString() + " / " + response.GetProperty("error").GetProperty("code").GetString()); }
            lastResponse = envelope.Clone(); return response.GetProperty("result").Clone();
        }
        catch (System.ComponentModel.Win32Exception ex) { throw new IOException("Python launcher unavailable. Check prerequisites in First Run.", ex); }
        catch (Exception ex) when (ex is OperationCanceledException or IOException or JsonException or DecoderFallbackException)
        {
            if (child is { HasExited: false }) { try { child.Kill(true); child.WaitForExit(5000); } catch (InvalidOperationException) { } BlockSession(); }
            if (ex is OperationCanceledException) { BlockSession(); throw new IOException("Operation cancelled or timed out. Stop not confirmed; session blocked.", ex); }
            throw;
        }
        finally { child?.Dispose(); child = null; cancel.Dispose(); cancel = null; busy = false; Availability(); }
    }
    async Task Check()
    {
        await CheckEnvironment();
    }
    async Task ImportCore()
    {
        if(integrationPaths is not null)throw new InvalidOperationException("Bundled datasets are activated without rebuilding.");
        using var stream = Assembly.GetExecutingAssembly().GetManifestResourceStream("SyntheticSample")!;
        if (stream.Length > 1048576) throw new IOException("Bundled sample exceeds limit.");
        using var bytes = new MemoryStream(); await stream.CopyToAsync(bytes); var sampleBytes = bytes.ToArray(); var validated = new ReportValidator().LoadFromBytes(sampleBytes);
        if (!validated.Success || validated.Sha256?.ToLowerInvariant() != "7756891474be4e4f5aafb16bdf99266fccd4d3a2707030ddd6450c4e395e6171") throw new IOException("Bundled synthetic sample failed validation.");
        Status.Text = "Sample bytes validated. Building a new graph; internal worker progress is not streamed."; ImportDetails.Text = "Sample validated · graph construction and final integrity checks running…";
        var result = await InvokeHost("import_corpus"); var next = result.GetProperty("graph");
        if (result.GetProperty("catalogSha256").GetString() != catalogSha || next.GetProperty("snapshotSha256").GetString() != result.GetProperty("snapshotSha256").GetString()) throw new IOException("Graph snapshot binding mismatch.");
        if (!reportSession.Import(sampleBytes).Success) throw new IOException("Validated sample could not be activated.");
        ClearGuidanceContext(); graph = next.Clone(); InitializeRecordedOpposingContext(graph); RadialCenter.ItemsSource = graph.GetProperty("nodes").EnumerateArray().Select(n => n.GetProperty("id").GetString()!).OrderBy(x => x, StringComparer.Ordinal).ToArray(); RadialCenter.SelectedIndex = -1; RadialFocusButton.IsEnabled = false; investigationState = "Not run"; layoutSnapshot = null; selectedNode = null; CategoryFilter.ItemsSource = new[] { "All categories" }.Concat(graph.GetProperty("nodes").EnumerateArray().SelectMany(n => n.GetProperty("labels").EnumerateArray().Select(l => l.GetString()!)).Distinct().OrderBy(x => x)).ToArray(); CategoryFilter.SelectedIndex = 0; GraphMode.SelectedIndex = 0; Properties.Text = "Select a node or relationship in this new snapshot."; lastImport = result.Clone(); returnedIds.Clear(); citedPointers.Clear(); DrawGraph(); UpdateLayout(); ResetGraph(this, new RoutedEventArgs()); Availability();
        ImportDetails.Text = $"Snapshot {result.GetProperty("snapshotId").GetString()}\n{result.GetProperty("nodes").GetInt32()} real nodes / {result.GetProperty("edges").GetInt32()} relationships. Source SHA-256: {validated.Sha256}.\nGraph constructed and verified; no Windows audit executed.";
        Status.Text = "Graph ready. Choose a Guided Investigation question."; Answer.Text = "No investigation result yet."; EvidenceText.Text = ""; EvidenceSections.Children.Clear(); SupportingLinks.Children.Clear(); ExplorerEmpty.Visibility = Visibility.Visible; RawReceiptExpander.IsEnabled = false; AgentBlocks.Children.Clear(); Tabs.SelectedIndex = 2; UpdateSessionCards();
    }
    async Task Investigate()
    {
        if(integrationPaths is not null&&!IntegratedGuidedAvailable)throw new InvalidOperationException("Guided investigation is available only on admitted G02.");
        if (Questions.SelectedItem is not CatalogQuestion q) throw new IOException("Choose a canonical question.");
        SmithModes.SelectedIndex = 0;
        BeginProductInvestigation(); ClearInvestigationGuidance(); returnedIds.Clear(); citedPointers.Clear(); DrawGraph(); GuidedQuestionNotice.Visibility=Visibility.Visible;UserQuestion.Text = q.Question; lastGuidedState="Running"; investigationState = "Guided · Running"; UpdateSessionCards(); InspectorTabs.SelectedIndex = 0; Answer.Text = "Investigation running; no conclusion published yet."; EvidenceText.Text = ""; EvidenceSections.Children.Clear(); SupportingLinks.Children.Clear(); ExplorerEmpty.Visibility = Visibility.Visible; RawReceiptExpander.IsEnabled = false; AgentBlocks.Children.Clear();
        Status.Text = "Running deterministic read-only templates for " + q.Id + "…";
        var result = await InvokeHost("investigate_guided", q.Id); var rendered = result.GetProperty("rendered");
        if (result.GetProperty("authorization").GetProperty("binding").GetProperty("catalogSha256").GetString() != catalogSha) throw new IOException("Canonical catalog binding mismatch.");
        if (rendered.GetProperty("snapshotSha256").GetString() != graph.GetProperty("snapshotSha256").GetString() || rendered.GetProperty("contractId").GetString() != q.Id) throw new IOException("Rendered evidence binding mismatch.");
        foreach (var action in result.GetProperty("executedActions").EnumerateArray()) foreach (var row in action.GetProperty("rows").EnumerateArray()) foreach (var field in row.EnumerateObject())
            if (field.Value.ValueKind == JsonValueKind.String) { var v = field.Value.GetString()!; if (field.Name.EndsWith("_id", StringComparison.Ordinal) || field.Name == "end_id") returnedIds.Add(v); if (field.Name.Contains("pointer", StringComparison.Ordinal) && v.StartsWith('/')) citedPointers.Add(v); }
        Answer.Text = "Investigation Result\n\nSemantic State\n" + rendered.GetProperty("semanticState").GetString() + "\n\nFindings\n" + rendered.GetProperty("text").GetString() + "\n\nLimitations\nEvidence scope is limited to the admitted synthetic snapshot. Specific conflicts, abstentions and truncation remain as stated above. No malware verdict.\n\nSupporting Evidence\n" + result.GetProperty("evidence").GetArrayLength() + " receipt entries. Inspect linked elements below or use Evidence Explorer.\n\nInvestigation Origin\nDeterministic canonical template sequence; no model call. G03 supervised the semantic stop. The Evidence Renderer produced the deterministic conclusion from admitted rows.";
        AdmitGuidanceContext(result); lastGuidedState=rendered.GetProperty("semanticState").GetString()!; investigationState = "Guided · "+lastGuidedState; ShowReceipt(result); DrawGraph(); UpdateSessionCards(); Status.Text = "Investigation complete. Evidence verified; no malware verdict produced.";
    }
    async void CheckClick(object sender, RoutedEventArgs e) { try { await Check(); } catch (Exception ex) { prerequisite = default; UpdateSessionCards(); EngineDetails.Text = "Environment check failed: " + ex.Message; Status.Text = ex.Message; } }
    async void ImportClick(object sender, RoutedEventArgs e) { try { await Import(); } catch (Exception ex) { Status.Text = "Import was not admitted by this window; no failed result is published. " + ex.Message; } }
    async void InvestigateClick(object sender, RoutedEventArgs e) { try { await Investigate(); } catch (Exception ex) { lastGuidedState="Technical failure"; investigationState = "Guided · "+lastGuidedState; UpdateSessionCards(); Answer.Text = "No conclusion published. Technical failure: " + ex.Message; AgentBlocks.Children.Clear(); AgentBlocks.Children.Add(FieldCard("TECHNICAL FAILURE", Answer.Text, Brushes.Salmon)); Status.Text = ex.Message; } }
    void CancelClick(object sender, RoutedEventArgs e) {if(activatingDataset)datasetCancellation?.Cancel();else cancel?.Cancel();}
    void GraphWheel(object sender, MouseWheelEventArgs e) { ZoomAt(e.Delta > 0 ? 1.12 : 1 / 1.12, e.GetPosition((Border)((Grid)GraphCanvas.Parent).Parent)); e.Handled = true; }
    void GraphDown(object sender, MouseButtonEventArgs e) { if (e.OriginalSource == GraphCanvas) { pan = e.GetPosition(this); GraphCanvas.CaptureMouse(); } }
    void GraphMove(object sender, MouseEventArgs e) { if (MoveDraggedNode(e)) return; if (pan is Point before && e.LeftButton == MouseButtonState.Pressed) { var now = e.GetPosition(this); GraphTranslate.X += now.X - before.X; GraphTranslate.Y += now.Y - before.Y; pan = now; } }
    void GraphUp(object sender, MouseButtonEventArgs e) { EndDraggedNode(e.ChangedButton==MouseButton.Left); pan = null; GraphCanvas.ReleaseMouseCapture(); FlushDeferredViewportFit(); }
    public async Task Qualify(string output)
    {
        var checks = new Dictionary<string, bool>(); string? failure = null;
        try
        {
            checks["EmptyReceiptHasGuidance"] = ExplorerEmpty.Visibility == Visibility.Visible && !RawReceiptExpander.IsEnabled; await CapturePolish(output + "-empty-overview.png"); Tabs.SelectedIndex = 3; await CapturePolish(output + "-empty-explorer.png"); Tabs.SelectedIndex = 0;
            await Check(); checks["PrerequisitesResponse"] = true; await Import(); checks["RealGraph51Nodes47Edges"] = graph.GetProperty("nodes").GetArrayLength() == 51 && graph.GetProperty("edges").GetArrayLength() == 47;
            checks["BundledSampleValidated"] = reportSession.Current?.Success == true; Questions.SelectedIndex = 0; await Investigate(); checks["RealGuidedResultBound"] = Answer.Text.Contains("SUPPORTED_LIMITED") && lastResponse.GetProperty("transport").GetProperty("exitCode").GetInt32() == 0;
            checks["GraphBackedByActualSnapshot"] = graph.GetProperty("snapshotSha256").GetString() == lastResponse.GetProperty("response").GetProperty("result").GetProperty("rendered").GetProperty("snapshotSha256").GetString();
            checks["OnlyRecoveredEvidenceHighlighted"] = citedPointers.Count == 2 && returnedIds.Count == 0; checks["NoConflictColorWithoutConflictedResult"] = !GraphCanvas.Children.OfType<Ellipse>().Any(x => (x.Tag as string ?? "").StartsWith("Conflict:")); Tabs.SelectedIndex = 2; UpdateLayout(); ResetGraph(this, new RoutedEventArgs()); await CapturePolish(output + "-S01-documentary.png"); SelectNode("E-0000"); FocusSelectedRadially(this, new RoutedEventArgs()); UpdateLayout(); ResetGraph(this, new RoutedEventArgs()); InspectorTabs.SelectedIndex = 0; checks["RadialInvestigationFocusAction"] = appliedLayout == "Radial" && GraphMode.SelectedIndex == 1 && RadialCenter.SelectedItem as string == "E-0000"; await CapturePolish(output + "-radial-S01.png"); GraphLayout.SelectedIndex = 0; GraphMode.SelectedIndex = 0; RadialCenter.SelectedIndex = -1;
            Questions.SelectedIndex = 6; await Investigate(); checks["ConflictPreserved"] = Answer.Text.Contains("CONFLICTED") && Answer.Text.Contains("ObservedTrue") && Answer.Text.Contains("ObservedFalse");
            checks["ReturnedNodeIDsHighlighted"] = returnedIds.SetEquals(new[] { "ADV-CHECK-TRUE", "ADV-CHECK-FALSE" }) && nodeButtons["ADV-CHECK-TRUE"].Background == Brushes.LightGreen;
            Tabs.SelectedIndex = 2; UpdateLayout(); nodeButtons["E-0000"].RaiseEvent(new RoutedEventArgs(Button.ClickEvent)); checks["NodePropertiesSelectable"] = Properties.Text.Contains("E-0000");
            var relationship = GraphCanvas.Children.OfType<Line>().First(); relationship.RaiseEvent(new MouseButtonEventArgs(Mouse.PrimaryDevice, Environment.TickCount, MouseButton.Left) { RoutedEvent = UIElement.MouseLeftButtonDownEvent }); checks["RelationshipPropertiesSelectable"] = Properties.Text.Contains("\"source\"") && Properties.Text.Contains("\"target\""); await CapturePolish(output + "-properties.png");
            var wheel = new MouseWheelEventArgs(Mouse.PrimaryDevice, Environment.TickCount, 120) { RoutedEvent = Mouse.MouseWheelEvent }; var beforeScale = GraphScale.ScaleX; GraphWheel(GraphCanvas, wheel); checks["ZoomHandler"] = GraphScale.ScaleX > beforeScale;
            GraphTranslate.X = 60; ResetGraph(this, new RoutedEventArgs()); checks["ResetNavigation"] = double.IsFinite(GraphTranslate.X) && GraphScale.ScaleX > 0 && GraphScale.ScaleX <= 1.8;
            checks["SixPagesAndNoNaturalLanguageRoute"] = Tabs.Items.Count == 6;
            checks["StructuredReceiptSections"] = EvidenceSections.Children.Count == 10; checks["RawHostReceiptPreserved"] = JsonDocument.Parse(EvidenceText.Text).RootElement.GetProperty("protocol").GetString() == "wps.relate.windows-host/0.1";
            ToggleSidebar(this, new RoutedEventArgs()); checks["CompactSidebar"] = sidebarCompact; ToggleSidebar(this, new RoutedEventArgs()); TogglePanel(this, new RoutedEventArgs()); checks["CollapsibleInspector"] = panelHidden; TogglePanel(this, new RoutedEventArgs()); GraphMode.SelectedIndex = 1; checks["FocusExcludesContext"] = nodeButtons.Keys.All(id => returnedIds.Contains(id) || graph.GetProperty("nodes").EnumerateArray().Any(n => n.GetProperty("id").GetString() == id && n.GetProperty("props").TryGetProperty("source_pointer", out var p) && citedPointers.Contains(p.GetString() ?? ""))); GraphMode.SelectedIndex = 0; CategoryFilter.SelectedItem = "AdversarialCheck"; checks["CategoryFilter"] = nodeButtons.Count == 2; CategoryFilter.SelectedIndex = 0;
            var expectedEdges = graph.GetProperty("edges").EnumerateArray().Select(e => e.GetRawText()).OrderBy(x => x, StringComparer.Ordinal).ToArray();
            var renderedEdges = GraphCanvas.Children.OfType<Shape>().Where(shape => shape.Tag is JsonElement).Select(shape => ((JsonElement)shape.Tag).GetRawText()).OrderBy(x => x, StringComparer.Ordinal).ToArray();
            checks["GraphEdgeIdentityAndMultiplicityPreserved"] = expectedEdges.SequenceEqual(renderedEdges); checks["AllSnapshotNodeIDsPresent"] = nodeButtons.Keys.ToHashSet().SetEquals(graph.GetProperty("nodes").EnumerateArray().Select(n => n.GetProperty("id").GetString()!));
            var previousWidth = InspectorWidth.Width; InspectorWidth.Width = new GridLength(320); UpdateLayout(); checks["InspectorResize"] = Inspector.ActualWidth >= 280 && Inspector.ActualWidth <= 322; InspectorWidth.Width = previousWidth;
            Directory.CreateDirectory(System.IO.Path.GetDirectoryName(System.IO.Path.GetFullPath(output))!);
            async Task Screenshot(string suffix) { UpdateLayout(); await Dispatcher.InvokeAsync(() => { }, System.Windows.Threading.DispatcherPriority.Render); var bitmap = new RenderTargetBitmap((int)ActualWidth, (int)ActualHeight, 96, 96, PixelFormats.Pbgra32); bitmap.Render(this); var encoder = new PngBitmapEncoder(); encoder.Frames.Add(BitmapFrame.Create(bitmap)); using var png = File.Create(output + suffix + ".png"); encoder.Save(png); }
            Tabs.SelectedIndex = 2; InspectorTabs.SelectedIndex = 0; ResetGraph(this, new RoutedEventArgs()); await Screenshot(""); await Screenshot("-workspace-agent");
            ToggleSidebar(this, new RoutedEventArgs()); UpdateLayout(); checks["CompactIconsNotClippedAndCentered"] = NavigationGeometryValid(); var compactNavigationMetrics = NavigationMetrics(); await Screenshot("-compact-sidebar");
            for (int nav = 0; nav < 6; nav++) { Tabs.SelectedIndex = nav; UpdateLayout(); if (!NavigationGeometryValid()) checks["CompactIconsNotClippedAndCentered"] = false; }
            Tabs.SelectedIndex = 2; Width = 1100; UpdateLayout(); checks["CompactGeometryAt1100"] = NavigationGeometryValid(); await Screenshot("-compact-1100"); Width = 1520; ToggleSidebar(this, new RoutedEventArgs()); UpdateLayout(); checks["ExpandedIconAndToggleAlignment"] = NavigationGeometryValid(); System.IO.File.WriteAllText(output + ".navigation.json", JsonSerializer.Serialize(new { compact = compactNavigationMetrics, expanded = NavigationMetrics() }, new JsonSerializerOptions { WriteIndented = true }));
            checks["RepeatedSidebarGeometry"] = true; for (int cycle = 0; cycle < 4; cycle++) { ToggleSidebar(this, new RoutedEventArgs()); UpdateLayout(); if (!NavigationGeometryValid()) checks["RepeatedSidebarGeometry"] = false; }
            checks["RecordedReviewMarker"] = GraphCanvas.Children.OfType<Ellipse>().Any(x => x.Tag as string == "Review:E-0002"); checks["ConflictMarkersMatchRetrievedIDs"] = GraphCanvas.Children.OfType<Ellipse>().Where(x => (x.Tag as string ?? "").StartsWith("Conflict:")).Select(x => ((string)x.Tag)[9..]).ToHashSet().SetEquals(returnedIds);
            checks["AdmittedRawReceiptAvailable"] = RawReceiptExpander.IsEnabled; checks["StructuredAgentBlocks"] = AgentBlocks.Children.Count == 5; checks["StructuredProperties"] = PropertyFields.Children.Count >= 2;
            double zoomStart = GraphScale.ScaleX; ZoomIn(this, new RoutedEventArgs()); checks["ZoomButtons"] = GraphScale.ScaleX > zoomStart; ZoomOut(this, new RoutedEventArgs()); ResetGraph(this, new RoutedEventArgs());

            GraphMode.SelectedIndex = 1; await Screenshot("-investigation-focus"); GraphMode.SelectedIndex = 0;
            for (int index = 0; index < 6; index++) { Tabs.SelectedIndex = index; await Screenshot("-page-" + index); }
            Tabs.SelectedIndex = 2; Width = 1100; Height = 780; UpdateLayout(); ResetGraph(this, new RoutedEventArgs()); checks["NarrowLayoutUsable"] = ((Grid)GraphCanvas.Parent).ActualWidth >= 240 && Inspector.ActualWidth >= 280; await Screenshot("-1100x780"); Width = 1520; Height = 960;
            await QualifyLayouts(checks, output); InspectorTabs.SelectedIndex = 0; Questions.Focus(); checks["QuestionKeyboardFocus"] = Questions.IsKeyboardFocusWithin;

        }
        catch (Exception ex) { failure = ex.ToString(); }
        Directory.CreateDirectory(System.IO.Path.GetDirectoryName(System.IO.Path.GetFullPath(output))!); File.WriteAllText(output, JsonSerializer.Serialize(new { protocol = "wps.relate.wpf.vertical.qualification/0.1", status = failure is null && checks.Values.All(x => x) ? "PASS_LOCAL_VERTICAL" : "FAIL", checks, failure, lastHostObservation = lastResponse.ValueKind == JsonValueKind.Object ? lastResponse.GetProperty("transport").Clone() : (JsonElement?)null, environment = new { osArchitecture = System.Runtime.InteropServices.RuntimeInformation.OSArchitecture.ToString(), processArchitecture = System.Runtime.InteropServices.RuntimeInformation.ProcessArchitecture.ToString(), elevated = new System.Security.Principal.WindowsPrincipal(System.Security.Principal.WindowsIdentity.GetCurrent()).IsInRole(System.Security.Principal.WindowsBuiltInRole.Administrator) }, metrics = new { graphVisualCreationMs = graphCreationMs, graphLayoutMs = layoutMs, wpfProcessPeakWorkingSetBytes = Process.GetCurrentProcess().PeakWorkingSet64, scope = "Single local run; visual creation excludes composition; Python/Ollama memory excluded" }, limitations = new[] { "Programmatic WPF event/control checks, not independent human or clean-VM qualification", "Offline networking not independently instrumented in this run", "Licenses and distributable runtime bundle pending" } }, new JsonSerializerOptions { WriteIndented = true }));
    }
}
