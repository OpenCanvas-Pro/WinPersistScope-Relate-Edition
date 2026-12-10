using System.Text.Json;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
namespace RelatePreview;
public partial class MainWindow
{
    ProductEvidenceScope? productEvidence;
    bool productViewTransition, preservingAgentWorkspace;
    string lastGuidedState="Not run",lastNlpState="Not run";
    void PreserveAgentWorkspace(Action action)
    {
        int mode=SmithModes.SelectedIndex,inspector=InspectorTabs.SelectedIndex;bool previous=preservingAgentWorkspace;preservingAgentWorkspace=true;
        try{action();}finally{InspectorTabs.SelectedIndex=inspector;SmithModes.SelectedIndex=mode;preservingAgentWorkspace=previous;}
    }
    sealed record ProductView(string Snapshot,int Mode,object? Category,int Layout,object? Center,int Groups,string? Selected,bool Progressive,string? Root,string[] Expanded,Dictionary<string,Point> Points,string? LayoutKey,double Scale,double X,double Y);
    ProductView? productView;
    string activeProductPlan="";
    bool ProductRelationshipAdmitted(string key) => productEvidence is not null && graph.ValueKind==JsonValueKind.Object && productEvidence.Snapshot==graph.GetProperty("snapshotSha256").GetString() && productEvidence.RelationshipKeys.Contains(key);
    bool CurrentProductSnapshot(string snapshot)
    {
        if(offlineGraphPreview||graphClosed||busy||importing||NaturalLanguage.IsWorking||graph.ValueKind!=JsonValueKind.Object||graph.GetProperty("snapshotSha256").GetString()!=snapshot)return false;
        try{return JsonElement.DeepEquals(ReadQualifiedActiveNlGraph(),graph);}
        catch(Exception e) when(e is System.IO.IOException or UnauthorizedAccessException or JsonException or InvalidOperationException or ArgumentException or KeyNotFoundException){return false;}
    }
    void RefreshProductHighlights()
    {
        if(graph.ValueKind!=JsonValueKind.Object)return;
        foreach(var node in graph.GetProperty("nodes").EnumerateArray())
        {
            string id=node.GetProperty("id").GetString()!;
            if(!nodeButtons.TryGetValue(id,out var button))continue;
            bool doc=node.GetProperty("props").TryGetProperty("source_pointer",out var pointer)&&citedPointers.Contains(pointer.GetString()??"");
            var guidance=GuidanceFor(node);
            if(guidance.Conflict||guidance.Review){button.Background=(Brush)FindResource(guidance.Conflict?"GuidanceConflictBody":"GuidanceReviewBody");button.Foreground=(Brush)FindResource("GuidanceNodeInk");continue;}
            button.Background=returnedIds.Contains(id)?Brushes.LightGreen:doc?Brushes.LightBlue:NodeContextBrush(node);
            button.Foreground=returnedIds.Contains(id)||doc?Brushes.Black:Brushes.White;
        }
        foreach(var visual in relationshipVisuals)
        {
            bool doc=visual.Record.GetProperty("props").TryGetProperty("source_pointer",out var pointer)&&citedPointers.Contains(pointer.GetString()??"");
            bool linked=ProductRelationshipAdmitted(visual.Key)||doc;
            visual.BaseBrush=CanvasEdgeBrush(linked);visual.BaseWidth=linked?3:1.6;
        }
        RefreshRelationshipPresentation();UpdateGraphLabels();UpdateProductRestoreStatus();
    }
    void BeginProductInvestigation()
    {
        if(productView is not null||GraphMode.SelectedIndex==1)RestoreProductView();
        bool previousGuidance=guidanceConflicts.Count>0;guidanceConflicts.Clear();guidanceSnapshot=null;
        productEvidence=null;activeProductPlan="";returnedIds.Clear();citedPointers.Clear();if(previousGuidance)DrawGraph();RefreshProductHighlights();
        Status.Text="No answer evidence selected. Context edges are not answer evidence. Revisit earlier evidence through its conversation actions.";
    }
    int lastSmithMode;
    void RestoreSmithMode()
    {
        bool saved=preservingAgentWorkspace;preservingAgentWorkspace=true;
        try{SmithModes.SelectedIndex=lastSmithMode;}finally{preservingAgentWorkspace=saved;}
    }
    void SmithModeChanged(object sender,SelectionChangedEventArgs e)
    {
        if(preservingAgentWorkspace||e.OriginalSource!=SmithModes||e.Source!=SmithModes||NaturalLanguage is null||GraphCanvas is null)return;
        // WPF reselects the first nested TabItem while reattaching, before Loaded.
        // This is not a new user mode choice; keep the remembered session selection.
        if(!SmithModes.IsLoaded){Dispatcher.InvokeAsync(RestoreSmithMode,System.Windows.Threading.DispatcherPriority.Loaded);return;}
        if(InspectorTabs.SelectedIndex!=0){RestoreSmithMode();return;}
        if(NaturalLanguage.IsWorking||NaturalLanguage.HasPendingSubmission){RestoreSmithMode();return;}
        if(SmithModes.SelectedIndex is not (0 or 1))return;
        lastSmithMode=SmithModes.SelectedIndex;
        NaturalLanguage.LeaveMode();BeginProductInvestigation();investigationState=SmithModes.SelectedIndex==1?"SMITH · "+lastNlpState:"Guided · "+lastGuidedState;UpdateSessionCards();
    }
    bool ProductViewIsScoped()=>!graphClosed&&graph.ValueKind==JsonValueKind.Object&&(GraphMode.SelectedIndex==1||CategoryFilter.SelectedIndex>0||exploration.Enabled);
    Rect ProductScopeExclusion()
    {
        if(ProductScopeActions?.IsVisible!=true||ProductScopeActions.ActualWidth<=0||ProductScopeActions.ActualHeight<=0)return Rect.Empty;
        var bounds=ProductScopeActions.TransformToAncestor((Visual)GraphLabelsLayer.Parent).TransformBounds(new Rect(ProductScopeActions.RenderSize));bounds.Inflate(6,6);return bounds;
    }
    void UpdateProductRestoreStatus()
    {
        if(ProductRestoreView is null)return;
        bool scoped=ProductViewIsScoped();
        ProductScopeActions.Visibility=ProductRestoreView.Visibility=scoped?Visibility.Visible:Visibility.Collapsed;
        ProductRestoreView.Content=productView is null?"Back to full graph":"Restore view";
        NaturalLanguage?.RefreshEvidenceVisibility();
        if(ProductScopeCount is not null)ProductScopeCount.Text=graph.ValueKind==JsonValueKind.Object?$"Scoped view · {nodeButtons.Count}/{graph.GetProperty("nodes").GetArrayLength()} nodes visible":"";
    }
    void RestoreProductViewClick(object sender,RoutedEventArgs e)=>RestoreProductView();
    void RestoreProductView()=>PreserveAgentWorkspace(RestoreProductViewCore);
    void RestoreProductViewCore()
    {
        var saved=productView;productView=null;
        if(graph.ValueKind!=JsonValueKind.Object)return;
        if(saved is not null&&saved.Snapshot!=graph.GetProperty("snapshotSha256").GetString()){Status.Text="Previous view belongs to another snapshot; restore refused.";return;}
        productViewTransition=true;
        try
        {
            ProgressiveToggle.IsChecked=false;exploration.Enabled=false;
            GraphMode.SelectedIndex=saved?.Mode??0;
            CategoryFilter.SelectedItem=saved?.Category??CategoryFilter.Items[0];
            if(saved is not null){GraphLayout.SelectedIndex=saved.Layout;RadialCenter.SelectedItem=saved.Center;ClusterMode.SelectedIndex=saved.Groups;}
            DrawGraph();
            if(saved is not null)
            {
                exploration.RestoreState(saved.Root,saved.Expanded);exploration.Enabled=saved.Progressive;ProgressiveToggle.IsChecked=saved.Progressive;
                graphPoints=saved.Points.ToDictionary(p=>p.Key,p=>p.Value);layoutSnapshot=saved.LayoutKey;
                DrawGraph();
                foreach(var p in saved.Points)if(graphPoints.ContainsKey(p.Key))graphPoints[p.Key]=p.Value;
                foreach(var update in graphPositionUpdates)update();
                viewportFitOperation?.Abort();viewportFitOperation=null;
                if(saved.Selected is not null&&nodeButtons.ContainsKey(saved.Selected)){int inspector=InspectorTabs.SelectedIndex;SelectNode(saved.Selected);InspectorTabs.SelectedIndex=inspector;}
                GraphScale.ScaleX=GraphScale.ScaleY=saved.Scale;GraphTranslate.X=saved.X;GraphTranslate.Y=saved.Y;UpdateGraphLabels();
            }
            else
            {
                // Direct menu/radial focus has no saved camera. Fit the rebuilt full
                // scene just as FilterChanged does; the old isolated-node camera
                // can place every restored node outside the visible canvas.
                UpdateLayout();ResetGraph(this,new RoutedEventArgs());
            }
        }
        finally{productViewTransition=false;UpdateProductRestoreStatus();}
        Status.Text=saved is null?"Full graph restored and fitted; selected evidence highlights retained.":"Previous graph view restored; selected evidence highlights retained.";
    }
    internal void ApplyProductEvidence(JsonElement result,string action,bool offlineTest=false)=>PreserveAgentWorkspace(()=>ApplyProductEvidenceCore(result,action,offlineTest));
    void ApplyProductEvidenceCore(JsonElement result,string action,bool offlineTest)
    {
        string snapshot=result.GetProperty("snapshot").GetProperty("snapshot_sha256").GetString()!;
        if(!offlineTest&&!CurrentProductSnapshot(snapshot))throw new InvalidOperationException("Evidence snapshot is stale or unavailable.");
        if(action=="restore"){RestoreProductView();return;}
        var scope=ProductEvidenceScope.From(result,graph);
        string plan=result.TryGetProperty("planId",out var id)?id.GetString()!:result.GetRawText();
        bool previousGuidance=guidanceConflicts.Count>0;guidanceConflicts.Clear();guidanceSnapshot=null;
        productEvidence=scope;activeProductPlan=plan;returnedIds.Clear();returnedIds.UnionWith(scope.Nodes);citedPointers.Clear();if(previousGuidance)DrawGraph();
        if(action=="focus")
        {
            productView??=new ProductView(snapshot,GraphMode.SelectedIndex,CategoryFilter.SelectedItem,GraphLayout.SelectedIndex,RadialCenter.SelectedItem,ClusterMode.SelectedIndex,selectedNode,exploration.Enabled,exploration.Root,exploration.Expanded.ToArray(),new(graphPoints),layoutSnapshot,GraphScale.ScaleX,GraphTranslate.X,GraphTranslate.Y);
            productViewTransition=true;
            try {ProgressiveToggle.IsChecked=false;exploration.Enabled=false;CategoryFilter.SelectedIndex=0;GraphMode.SelectedIndex=1;DrawGraph();UpdateLayout();ResetGraph(this,new RoutedEventArgs());}
            finally{productViewTransition=false;}
        }
        RefreshProductHighlights();
        var visibility=EvidenceVisibility.Evaluate(result,graph,nodeButtons.Keys,relationshipVisuals.Select(v=>v.Key));
        if(action is "highlight" or "center" && !visibility.HighlightEnabled){Status.Text=visibility.Message;NaturalLanguage.RefreshEvidenceVisibility();return;}
        if(action=="highlight")PulseProductEvidence(scope.Nodes);
        if(action=="center")
        {
            var points=scope.Nodes.Where(graphPoints.ContainsKey).Where(nodeButtons.ContainsKey).Select(n=>graphPoints[n]).ToArray();
            if(points.Length>0){GraphTranslate.X=GraphViewport.ActualWidth/2-points.Average(p=>p.X)*GraphScale.ScaleX;GraphTranslate.Y=GraphViewport.ActualHeight/2-points.Average(p=>p.Y)*GraphScale.ScaleY;UpdateGraphLabels();}
        }
        Status.Text=$"Selected answer evidence ({(plan.Length>12?plan[..12]:plan)}) · {visibility.VisibleNodes}/{scope.Nodes.Count} answer nodes and {visibility.VisibleRelationships}/{scope.RelationshipKeys.Count} exact answer relationships visible · {nodeButtons.Count}/{graph.GetProperty("nodes").GetArrayLength()} nodes visible. Context edges are not answer evidence.";
    }
    void InitializeNaturalLanguage()
    {
        ProductScopeActions.SizeChanged+=(_,_)=>QueueLabels();
        NaturalLanguage.Initialize(root,profile,python);
        SmithModes.Loaded+=(_,_)=>RestoreSmithMode();
        InspectorTabs.SelectionChanged+=(_,e)=>{if(e.Source==InspectorTabs&&InspectorTabs.SelectedIndex==0)RestoreSmithMode();};
        NaturalLanguage.PresentationIdentity=()=>graphClosed?null:graph.ValueKind==JsonValueKind.Object?graph.GetRawText():"NO_DATASET";
        NaturalLanguage.CanUseModel=()=>!localAi.IsBusy&&!localAi.CompletionUncertain;
        InitializeLocalAiPreparation();
        NaturalLanguage.SetBinding(SmithSpeaker.ReducedMotionProperty,new System.Windows.Data.Binding("IsChecked"){Source=ReduceMotion});
        NaturalLanguage.ResolveEvidenceVisibility=result=>{
            var view=EvidenceVisibility.Evaluate(result,graph,nodeButtons.Keys,relationshipVisuals.Select(v=>v.Key));
            if(view.State is "NONE" or "UNAVAILABLE")return view;
            return CurrentProductSnapshot(result.GetProperty("snapshot").GetProperty("snapshot_sha256").GetString()!)?view:EvidenceVisibility.Unavailable();
        };
        NaturalLanguage.CanStart=()=>!busy&&!importing&&!blocked&&!offlineGraphPreview&&!graphClosed;
        NaturalLanguage.InvestigationStarted+=()=>PreserveAgentWorkspace(BeginProductInvestigation);
        NaturalLanguage.OutcomeChanged+=value=>{lastNlpState=value;investigationState="SMITH · "+value;UpdateSessionCards();};
        NaturalLanguage.MotionReduced=()=>ReduceMotion.IsChecked==true||!SystemParameters.ClientAreaAnimation;
        NaturalLanguage.SemanticReferenceIds=()=>{
            if(graph.ValueKind!=JsonValueKind.Object||offlineGraphPreview||graphClosed)return Array.Empty<string>();
            if(!JsonElement.DeepEquals(ReadQualifiedActiveNlGraph(),graph))throw new InvalidOperationException("SEMANTIC_BINDING_INVALID");
            return graph.GetProperty("nodes").EnumerateArray().Select(n=>n.GetProperty("id").GetString()!).ToArray();
        };
        // The existing qualified G02 adapter attests the known projection contract.
        // This does not infer schema identity from arbitrary dataset metadata.
        NaturalLanguage.ResolveSchemaDefinition=question=>{
            if(!NaturalLanguage.SchemaAwarenessCandidate||offlineGraphPreview||graphClosed)return null;
            try{var admitted=ReadQualifiedActiveNlState();if(!JsonElement.DeepEquals(admitted.GetProperty("graph"),graph))return null;var ids=graph.GetProperty("nodes").EnumerateArray().Select(n=>n.GetProperty("id").GetString()!);var meaning=NaturalLanguage.CompositionalLanguageCandidate?CompositionalLanguage.Evaluate(question,ids):NaturalLanguage.LanguageUsabilityCandidate?LanguageUsability.Evaluate(question,ids):SchemaSemanticAwareness.Evaluate(question,ids);var capture=new SchemaDefinitionCapture(SchemaSemanticAwareness.SchemaId,admitted.GetProperty("snapshot"),admitted.GetProperty("graph"));return NaturalLanguage.CompositionalLanguageCandidate?CompositionalLanguage.ResolveSchema(question,capture,JsonSerializer.SerializeToElement(meaning)):NaturalLanguage.LanguageUsabilityCandidate?LanguageUsability.ResolveSchema(question,capture,JsonSerializer.SerializeToElement(meaning)):SchemaSemanticAwareness.Resolve(question,capture,JsonSerializer.SerializeToElement(meaning));}
            catch(Exception e) when(e is System.IO.IOException or UnauthorizedAccessException or JsonException or InvalidOperationException or ArgumentException or KeyNotFoundException){return null;}
        };
        NaturalLanguage.ResolveDerivedView=question=>{
            if(graph.ValueKind!=JsonValueKind.Object||offlineGraphPreview||graphClosed)return null;
            try{
                if(!JsonElement.DeepEquals(ReadQualifiedActiveNlGraph(),graph))return null;
                var ids=graph.GetProperty("nodes").EnumerateArray().Select(n=>n.GetProperty("id").GetString()!);var admittedMeaning=NaturalLanguage.CompositionalLanguageCandidate?CompositionalLanguage.Evaluate(question,ids):NaturalLanguage.LanguageUsabilityCandidate?LanguageUsability.Evaluate(question,ids):SemanticIntentAdmission.Evaluate(question,ids);
                if(GraphContextResolver.IsFamily((string)admittedMeaning["requestedAnswerFamily"]!))
                {
                    var admitted=ReadQualifiedActiveNlState();if(!JsonElement.DeepEquals(admitted.GetProperty("graph"),graph))return null;
                    var priorities=CaptureVisiblePriorityItems();
                    if((string)admittedMeaning["requestedAnswerFamily"]! == "GRAPH_PRIORITIES")
                    {
                        var expected=graph.GetProperty("nodes").EnumerateArray().Where(n=>nodeButtons.ContainsKey(n.GetProperty("id").GetString()!)).Where(n=>{var state=GuidanceFor(n);return state.Review||state.Conflict;}).Select(n=>n.GetProperty("id").GetString()!).OrderBy(id=>id,StringComparer.Ordinal).ToArray();
                        if(!expected.SequenceEqual(priorities.Select(p=>p.Id)))return null;
                    }
                    if((string)admittedMeaning["requestedAnswerFamily"]! == "GRAPH_PRIORITIES"&&(prioritySnapshot!=graph.GetProperty("snapshotSha256").GetString()||priorities.Any(item=>{var n=graph.GetProperty("nodes").EnumerateArray().Single(n=>n.GetProperty("id").GetString()==item.Id);var actual=GuidanceFor(n);return actual.Review!=item.Review||actual.Conflict!=item.Conflict;})))return null;
                    var capture=new GraphContextCapture(admitted.GetProperty("snapshot"),admitted.GetProperty("graph"),DerivedViewContext.Hash(NodeMenuScope()),nodeButtons.Keys.OrderBy(id=>id,StringComparer.Ordinal).ToArray(),priorities);return NaturalLanguage.CompositionalLanguageCandidate?CompositionalLanguage.ResolveGraph(question,capture,JsonSerializer.SerializeToElement(admittedMeaning)):NaturalLanguage.LanguageUsabilityCandidate?LanguageUsability.ResolveGraph(question,capture,JsonSerializer.SerializeToElement(admittedMeaning)):GraphContextResolver.Resolve(question,capture,JsonSerializer.SerializeToElement(admittedMeaning));
                }
                return DerivedViewContext.Resolve(question,graph.GetProperty("snapshotSha256").GetString()!,NodeMenuScope(),ClusterMode.SelectedIndex,graph.GetProperty("nodes").EnumerateArray().ToArray(),clusterVisible,clusterEdges,clusterGroups,clusterPartial,selectedNode,JsonSerializer.SerializeToElement(SemanticIntentAdmission.Evaluate(question,graph.GetProperty("nodes").EnumerateArray().Select(n=>n.GetProperty("id").GetString()!))));
            }catch(Exception e) when(e is System.IO.IOException or UnauthorizedAccessException or JsonException or InvalidOperationException or ArgumentException or KeyNotFoundException){return null;}
        };
        NaturalLanguage.BusyChanged+=()=>{Availability();NaturalLanguage.RefreshEvidenceVisibility();};
        NaturalLanguage.NavigateEntity+=(id,snapshot)=>{
            if(!CurrentProductSnapshot(snapshot)){Status.Text="Evidence snapshot is stale or unavailable; navigation refused.";return;}
            if(!nodeButtons.ContainsKey(id)){Status.Text="Evidence node is hidden by a visual filter. Use Focus or adjust the filter explicitly.";return;}
            PreserveAgentWorkspace(()=>{SelectNode(id);FocusVisibleGraphNode(id);InspectorTabs.SelectedIndex=0;});
        };
        NaturalLanguage.EvidenceAction+=(result,action)=>{try{ApplyProductEvidence(result,action);}catch(Exception e) when(e is JsonException or InvalidOperationException or KeyNotFoundException){Status.Text="Evidence action refused: "+e.Message;}};
    }
}
