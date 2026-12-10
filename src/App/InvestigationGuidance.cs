using System.Text.Json;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Media;
using System.Globalization;
namespace RelatePreview;

public partial class MainWindow
{
    bool guidanceVectorPreview;
    readonly HashSet<string> guidanceConflicts = new(StringComparer.Ordinal);
    readonly HashSet<string> guidanceVisible = new(StringComparer.Ordinal);
    readonly Dictionary<string, (bool Review, bool Conflict)> guidanceVisualStates = new(StringComparer.Ordinal);
    string? guidanceSnapshot;
    (bool Review, bool Conflict) GuidanceFor(JsonElement node)
    {
        bool review = node.GetProperty("props").TryGetProperty("review_level", out var level)
            && level.ValueKind == JsonValueKind.String && level.GetString() == "Review";
        bool conflict = graph.ValueKind == JsonValueKind.Object && guidanceSnapshot == graph.GetProperty("snapshotSha256").GetString()
            && guidanceConflicts.Contains(node.GetProperty("id").GetString()!);
        conflict |= graph.ValueKind == JsonValueKind.Object && recordedOpposingSnapshot == graph.GetProperty("snapshotSha256").GetString() && recordedOpposingChecks.Contains(node.GetProperty("id").GetString()!);
        return (review, conflict);
    }
    string GuidanceDescription(JsonElement node)
    {
        var state = GuidanceFor(node);
        bool admittedConflict = graph.ValueKind == JsonValueKind.Object && guidanceSnapshot == graph.GetProperty("snapshotSha256").GetString() && guidanceConflicts.Contains(node.GetProperty("id").GetString()!);
        return (state.Review ? "\n! Recorded review priority; not a malware verdict." : "")
            + (state.Conflict ? (guidanceVectorPreview ? "\n≠ UI test vector: conflicting observations; no admission attestation or conclusion." : admittedConflict ? "\n≠ Conflicting admitted observations; no conclusion inferred." : "\n≠ Opposing recorded observations in the active snapshot; structural context, no fresh S07 admission.") : "");
    }
    // Per-question admission and snapshot-derived annotations have different lifetimes.
    // A new question clears only its admission; graph replacement clears both.
    void ClearInvestigationGuidance() { guidanceConflicts.Clear(); guidanceSnapshot = null; }
    void ClearGuidanceContext() { ClearInvestigationGuidance(); recordedOpposingChecks.Clear(); recordedOpposingSnapshot = null; }
    // Called only after the existing host validation and rendered snapshot/contract binding checks.
    void AdmitGuidanceContext(JsonElement result)
    {
        ClearInvestigationGuidance();
        var rendered = result.GetProperty("rendered");
        if (rendered.GetProperty("semanticState").GetString() != "CONFLICTED"
            || rendered.GetProperty("contractId").GetString() != "S07"
            || rendered.GetProperty("snapshotSha256").GetString() != graph.GetProperty("snapshotSha256").GetString()) return;
        var ids = new HashSet<string>(StringComparer.Ordinal);
        foreach (var action in result.GetProperty("executedActions").EnumerateArray())
        {
            if (!action.TryGetProperty("templateId", out var template) || template.GetString() != "S07_conflicting_observations"
                || action.GetProperty("status").GetString() != "VERIFIED") continue;
            var rows = action.GetProperty("rows").EnumerateArray().ToArray();
            if (rows.Length != 2 || !rows.Select(row => row.GetProperty("status").GetString()).ToHashSet()
                .SetEquals(new[] { "ObservedTrue", "ObservedFalse" })) continue;
            foreach (var row in rows)
            {
                string id = row.GetProperty("check_id").GetString()!;
                string pointer = row.GetProperty("pointer").GetString()!;
                // Match both the original identity and documentary source; never use all returned IDs.
                if (graph.GetProperty("nodes").EnumerateArray().Any(n => n.GetProperty("id").GetString() == id
                    && n.GetProperty("props").TryGetProperty("source_pointer", out var p) && p.GetString() == pointer)) ids.Add(id);
            }
        }
        guidanceSnapshot = rendered.GetProperty("snapshotSha256").GetString();
        if (ids.Count == 2) guidanceConflicts.UnionWith(ids);
    }
    public void LoadGuidanceVectorPreview(string input)
    {
        LoadDynamicPreview(input);
        guidanceVectorPreview = true;
        // Same constructed receipt as the offline qualification; never a production admission.
        var vector = JsonSerializer.SerializeToElement(new {
            rendered = new { semanticState = "CONFLICTED", contractId = "S07", snapshotSha256 = graph.GetProperty("snapshotSha256").GetString() },
            executedActions = new[] { new { templateId = "S07_conflicting_observations", status = "VERIFIED", rows = new[] {
                new { check_id = "ADV-CHECK-TRUE", pointer = "/G02/Checks/TRUE", status = "ObservedTrue" },
                new { check_id = "ADV-CHECK-FALSE", pointer = "/G02/Checks/FALSE", status = "ObservedFalse" }
            } } }
        });
        AdmitGuidanceContext(vector);
        GraphLayout.SelectedIndex = 1;
        RadialCenter.SelectedItem = "ADV-HUB";
        DrawGraph(); UpdateLayout(); ResetGraph(this, new RoutedEventArgs());
        Title = "WinPersistScope — UI TEST VECTOR | Conflict display preview";
        Status.Text = "UI TEST VECTOR · constructed conflict context · no fresh admission attestation · bridge and model operations disabled.";
    }
    Brush PriorityNodeBorder(string id)=>guidanceVisualStates.TryGetValue(id,out var state)
        ?(Brush)FindResource(state.Conflict?"GuidanceCoralNeon":"GuidanceAmberNeon"):IntegratedVariant&&!returnedIds.Contains(id)?new SolidColorBrush(Color.FromRgb(182,165,235)):Brushes.LightSlateGray;
    void ApplyNodeBorder(string id,Button button)
    {
        bool selected=selectedNode==id;
        button.BorderBrush=selected?Brushes.Gold:PriorityNodeBorder(id);
        button.BorderThickness=new Thickness(selected?4:guidanceVisualStates.ContainsKey(id)?3:1);
    }
    void RefreshGuidanceMotion(bool stop=false)
    {
        RefreshRelationshipTargetMotion(stop);
        if(GraphCanvas is null)return;
        bool active=!stop&&!graphClosed&&Tabs.SelectedIndex==2&&WindowState!=WindowState.Minimized&&SystemParameters.ClientAreaAnimation;
        foreach(var halo in GraphCanvas.Children.OfType<System.Windows.Shapes.Ellipse>().Where(h=>h.Tag is string t&&t.StartsWith("Guidance:")))
        {
            var scale=halo.RenderTransform as ScaleTransform;
            if(!active){halo.BeginAnimation(OpacityProperty,null);scale?.BeginAnimation(ScaleTransform.ScaleXProperty,null);scale?.BeginAnimation(ScaleTransform.ScaleYProperty,null);continue;}
            if(halo.HasAnimatedProperties)continue;
            double baseline=(double)halo.GetAnimationBaseValue(OpacityProperty);
            halo.BeginAnimation(OpacityProperty,new System.Windows.Media.Animation.DoubleAnimation(baseline*.18,baseline,TimeSpan.FromSeconds(.85))
            {AutoReverse=true,RepeatBehavior=System.Windows.Media.Animation.RepeatBehavior.Forever,EasingFunction=new System.Windows.Media.Animation.SineEase{EasingMode=System.Windows.Media.Animation.EasingMode.EaseInOut}});
            var expansion=new System.Windows.Media.Animation.DoubleAnimation(.82,1,TimeSpan.FromSeconds(.85))
            {AutoReverse=true,RepeatBehavior=System.Windows.Media.Animation.RepeatBehavior.Forever,EasingFunction=new System.Windows.Media.Animation.SineEase{EasingMode=System.Windows.Media.Animation.EasingMode.EaseInOut}};
            scale?.BeginAnimation(ScaleTransform.ScaleXProperty,expansion);scale?.BeginAnimation(ScaleTransform.ScaleYProperty,expansion);
        }
    }
    void UpdateGuidanceNodeText(string id, Button button, double scale)
    {
        if (!guidanceVisualStates.TryGetValue(id, out var state))
        {
            button.Content = scale >= .65 && id.Length <= 8 ? id : "";
            return;
        }
        string symbol = state.Conflict ? (state.Review ? "≠ !" : "≠") : "!";
        string combined = symbol + " " + id;
        // Measure the complete string in the existing circle; never squeeze or resize identities.
        var measured = new FormattedText(combined, CultureInfo.CurrentUICulture, FlowDirection.LeftToRight,
            new Typeface(button.FontFamily, FontStyles.Normal, FontWeights.SemiBold, FontStretches.Normal),
            10, button.Foreground, VisualTreeHelper.GetDpi(this).PixelsPerDip);
        bool fits = scale >= .65 && measured.WidthIncludingTrailingWhitespace <= button.Width * .76 - 10;
        button.Content = fits ? combined : symbol;
        button.FontSize = fits ? 10 : 22;
        button.FontWeight = FontWeights.SemiBold;
    }
    void UpdateGuidanceSummary()
    {
        if (GuidanceSummary is null) return;
        int count = guidanceVisible.Count;
        GuidanceSummary.Visibility = graph.ValueKind == JsonValueKind.Object ? Visibility.Visible : Visibility.Collapsed;
        GuidanceCount.Text = $"{count} visible observation{(count == 1 ? "" : "s")} require{(count == 1 ? "s" : "")} attention";
        GuidanceCategories.Inlines.Clear();
        if (guidanceVisualStates.Values.Any(state => state.Review))
            GuidanceCategories.Inlines.Add(new Run("! Review priority") { Foreground = (Brush)FindResource("GuidanceAmber") });
        if (guidanceVisualStates.Values.Any(state => state.Conflict))
            GuidanceCategories.Inlines.Add(new Run((GuidanceCategories.Inlines.Count > 0 ? "   " : "") + "≠ Conflict") { Foreground = (Brush)FindResource("GuidanceCoral") });
        AutomationProperties.SetName(GuidanceSummary, "Investigation Priorities. " + GuidanceCount.Text);
    }
}
