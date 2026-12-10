using System.IO;
using System.Text.Json;
using System.Windows;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Shapes;
using System.Windows.Threading;
namespace RelatePreview;
public partial class MainWindow
{
    public async Task QualifyRelationshipContext(string output,string input)
    {
        Directory.CreateDirectory(System.IO.Path.GetDirectoryName(output)!);var checks=new Dictionary<string,bool>();var states=new List<object>();string? failure=null;
        async Task Settle(){await Task.Delay(130);await Dispatcher.InvokeAsync(()=>{},DispatcherPriority.ContextIdle);UpdateLayout();RefreshLabelPlacement(true);}
        void Click(RelationshipVisual v)=>v.Shape.RaiseEvent(new MouseButtonEventArgs(Mouse.PrimaryDevice,0,MouseButton.Left){RoutedEvent=MouseLeftButtonDownEvent});
        bool Exact()=>relationshipVisuals.Select(v=>v.Record.GetRawText()).OrderBy(x=>x).SequenceEqual(GraphCanvas.Children.OfType<Shape>().Where(s=>s.Tag is JsonElement).Select(s=>((JsonElement)s.Tag).GetRawText()).OrderBy(x=>x));
        async Task Capture(string name){await Settle();states.Add(new{name,selected=selectedRelationshipKey,visibleLabels=relationshipVisuals.Count(v=>v.Label.Visibility==Visibility.Visible),relationships=relationshipVisuals.Select(v=>new{v.Key,record=v.Record.GetRawText(),anchor=RelationshipAnchor(v),visible=v.Label.Visibility.ToString(),label=v.Text.Text,left=double.IsFinite(System.Windows.Controls.Canvas.GetLeft(v.Label))?(double?)System.Windows.Controls.Canvas.GetLeft(v.Label):null,top=double.IsFinite(System.Windows.Controls.Canvas.GetTop(v.Label))?(double?)System.Windows.Controls.Canvas.GetTop(v.Label):null}).ToArray()});await CapturePolish(output+"-"+name+".png");}
        try
        {
            Width=1520;Height=960;ReduceMotion.IsChecked=true;LoadDynamicPreview(input);await Settle();var real=graph.Clone();string original=graph.GetRawText();
            for(int layout=0;layout<3;layout++)
            {
                ClearRelationshipSelection();GraphLayout.SelectedIndex=layout;RadialCenter.SelectedItem="E-0002";DrawGraph();ResetGraph(this,new RoutedEventArgs());await Settle();string name=new[]{"Organic","Radial","Hierarchical"}[layout];
                checks[name+"-DefaultUncluttered"]=relationshipVisuals.Count==47&&relationshipVisuals.All(v=>v.Label.Visibility==Visibility.Collapsed&&v.Shape.Stroke==v.BaseBrush);
                checks[name+"-RecordsExact"]=Exact()&&graph.GetRawText()==original;
                await Capture(name+"-default");
                var v=relationshipVisuals.OrderByDescending(v=>RelationshipGeometry(v).Bounds.Width+RelationshipGeometry(v).Bounds.Height).First(v=>!RelationshipNearNode(RelationshipAnchor(v)));HoverRelationship(v);await Settle();
                checks[name+"-HoverStyleAndStoredText"]=v.Shape.Stroke==FindResource("Mint")&&v.Text.Text==v.Record.GetProperty("type").GetString()+"\n"+v.Record.GetProperty("source").GetString()+" → "+v.Record.GetProperty("target").GetString()&&v.Label.Visibility==Visibility.Visible;
                checks[name+"-ConstantScreenHitWidth"]=Math.Abs(v.Hit.StrokeThickness*GraphScale.ScaleX-12)<.001||v.BaseWidth*GraphScale.ScaleX>12;
                checks[name+"-NearestEdgeResolver"]=ReferenceEquals(ResolveRelationship(RelationshipAnchor(v)),v);
                checks[name+"-ActualWidenedGeometryHit"]=v.Hit.Data.StrokeContains(new Pen(Brushes.Black,v.Hit.StrokeThickness),RelationshipAnchor(v));
                checks[name+"-LabelsNonInteractive"]=!RelationshipLabelsLayer.IsHitTestVisible&&relationshipVisuals.All(x=>!x.Label.IsHitTestVisible);
                string sourceId=v.Record.GetProperty("source").GetString()!;
                checks[name+"-NodeInteractionExclusion"]=RelationshipNearNode(graphPoints[sourceId]);
                DependencyObject? target=GraphCanvas.InputHitTest(graphPoints[sourceId]) as DependencyObject;
                while(target is not null&&target is not System.Windows.Controls.Button)target=VisualTreeHelper.GetParent(target);
                checks[name+"-NodeWinsNativeHitTest"]=ReferenceEquals(target,nodeButtons[sourceId]);
                if(layout==1){var r=radialEdgeVisuals.Single(r=>r.Path==v.Shape);var chord=new Point((r.Current.Start.X+r.Current.End.X)/2,(r.Current.Start.Y+r.Current.End.Y)/2);checks["RadialAnchorOnCurveNotChord"]=(RelationshipAnchor(v)-chord).Length>1;}
                await Capture(name+"-hover");Click(v);HoverRelationship(null);await Settle();
                checks[name+"-SelectedPersistentAndInspector"]=selectedRelationshipKey==v.Key&&v.Shape.Stroke==Brushes.Gold&&v.Label.Visibility==Visibility.Visible&&InspectorTabs.SelectedIndex==1&&Properties.Text.Contains(v.Record.GetProperty("type").GetString()!)&&Properties.Text.Contains("not evidence admission");
                var other=relationshipVisuals.First(x=>x!=v);HoverRelationship(other);await Settle();checks[name+"-SelectedDistinctFromHover"]=v.Shape.Stroke==Brushes.Gold&&other.Shape.Stroke==FindResource("Mint")&&v.Label.Visibility==Visibility.Collapsed&&relationshipVisuals.Count(x=>x.Label.Visibility==Visibility.Visible)<=1;
                checks[name+"-NativeDuplicateTooltipDisabled"]=relationshipVisuals.All(x=>!System.Windows.Controls.ToolTipService.GetIsEnabled(x.Shape)&&!System.Windows.Controls.ToolTipService.GetIsEnabled(x.Hit));
                await Capture(name+"-single-hover-over-selection");
                HoverRelationship(null);await Settle();checks[name+"-SelectedCardReturnsAfterHover"]=v.Label.Visibility==Visibility.Visible&&other.Label.Visibility==Visibility.Collapsed;
                Click(v);await Settle();checks[name+"-SecondClickDeselects"]=selectedRelationshipKey is null&&v.Shape.Stroke==FindResource("Mint")&&Properties.Text.StartsWith("No relationship selected.");
                HoverRelationship(null);await Settle();checks[name+"-DeselectedLeavesNoStaticCard"]=relationshipVisuals.All(x=>x.Label.Visibility==Visibility.Collapsed)&&v.Shape.Stroke==v.BaseBrush;
                await Capture(name+"-deselected");Click(v);HoverRelationship(null);await Capture(name+"-selected");
                string key=v.Key;var anchor=RelationshipAnchor(v);string node=v.Record.GetProperty("source").GetString()!;var before=graphPoints[node];graphPoints[node]=before+new Vector(36,24);foreach(var update in graphPositionUpdates)update();await Settle();
                checks[name+"-RetainedDragAndAnchor"]=relationshipVisuals.Contains(v)&&(RelationshipAnchor(v)-anchor).Length>1&&selectedRelationshipKey==key;
                GraphTranslate.X+=32;GraphTranslate.Y-=19;ZoomAt(1.15,null);await Settle();checks[name+"-CameraKeepsSelectionAndText"]=selectedRelationshipKey==key&&v.Text.Text.Contains(" → ");
                ResetLayout(this,new RoutedEventArgs());await Settle();checks[name+"-ResetLayoutPreservesSelection"]=selectedRelationshipKey==key&&relationshipVisuals.Single(x=>x.Key==key).Shape.Stroke==Brushes.Gold;
                SelectNode("E-0002");checks[name+"-NodeSelectionClearsEdge"]=selectedRelationshipKey is null&&relationshipVisuals.All(x=>x.Shape.Stroke==x.BaseBrush);
            }
            GraphLayout.SelectedIndex=1;ClearRelationshipSelection();SelectNode("E-0002");ProgressiveToggle.IsChecked=true;await Settle();checks["RootOnlyHasNoInteractiveGhostRelationships"]=relationshipVisuals.Count==0&&RelationshipLabelsLayer.Children.Count==0&&ghostFrontierLayer.Children.OfType<Line>().All(l=>!l.IsHitTestVisible);
            ExploreNextClick(this,new RoutedEventArgs());await Settle();checks["ExpandedOnlyActiveRelationships"]=relationshipVisuals.Count==8&&relationshipVisuals.All(v=>nodeButtons.ContainsKey(v.Record.GetProperty("source").GetString()!)&&nodeButtons.ContainsKey(v.Record.GetProperty("target").GetString()!));
            var active=relationshipVisuals[0];Click(active);ExploreResetClick(this,new RoutedEventArgs());await Settle();checks["HiddenSelectionClears"]=selectedRelationshipKey is null&&relationshipVisuals.Count==0;
            ProgressiveToggle.IsChecked=false;LoadGuidanceVectorPreview(input);ClusterMode.SelectedIndex=1;await Settle();checks["GuidanceAndClustersPreserved"]=guidanceVisible.Count==3&&clusterGroups.Sum(g=>g.Members.Length)==51&&Exact();await Capture("Radial-guidance-clusters");
            checks["OriginalGraphUnchanged"]=graph.GetRawText()==original;
            ClusterMode.SelectedIndex=0;ClearGuidanceContext();
            graph=JsonSerializer.SerializeToElement(new{snapshotSha256="EDGE01-MULTIGRAPH-UI-TEST",nodes=new[]{"A","B","C"}.Select(id=>new{id,labels=new[]{"Fixture"},props=new{name=id}}),edges=new[]{("A","B","ONE"),("A","B","TWO"),("B","A","BACK"),("A","A","LOOP"),("B","C","NEXT")}.Select(e=>new{source=e.Item1,target=e.Item2,type=e.Item3,props=new{}})});
            RadialCenter.ItemsSource=new[]{"A","B","C"};RadialCenter.SelectedItem="A";layoutSnapshot=null;DrawGraph();await Settle();string fixture=graph.GetRawText();
            foreach(var v in relationshipVisuals.ToArray())
            {
                string type=v.Record.GetProperty("type").GetString()!;HoverRelationship(v);Click(v);HoverRelationship(null);await Settle();checks["Multigraph-"+type+"-NearestPath"]=ReferenceEquals(ResolveRelationship(RelationshipAnchor(v)),v);
                checks["Multigraph-"+type+"-DistinctIdentityInspector"]=selectedRelationshipKey==v.Key&&Properties.Text.Contains(type)&&v.Text.Text.StartsWith(type)&&Exact();
            }
            checks["ParallelReciprocalPathsDistinct"]=relationshipVisuals.Where(v=>v.Record.GetProperty("type").GetString()!="LOOP").Select(v=>RelationshipGeometry(v).ToString()).Distinct().Count()==4;
            var loop=relationshipVisuals.Single(v=>v.Record.GetProperty("type").GetString()=="LOOP");ClearRelationshipSelection();Click(loop);var loopAnchor=RelationshipAnchor(loop);graphPoints["A"]+=new Vector(44,22);foreach(var update in graphPositionUpdates)update();await Settle();checks["LoopAnchorFollowsTranslation"]=(RelationshipAnchor(loop)-loopAnchor-new Vector(44,22)).Length<.01;
            checks["FixtureUnmutated"]=graph.GetRawText()==fixture;
            string selected=loop.Key;GraphLayout.SelectedIndex=0;await Settle();checks["LayoutSwitchKeepsStoredSelection"]=selectedRelationshipKey==selected&&relationshipVisuals.Single(v=>v.Key==selected).Shape.Stroke==Brushes.Gold;
            selectedRelationshipKey=null;citedPointers.Add("/edge01-ui-test");var linked=JsonSerializer.SerializeToElement(new{snapshotSha256="EDGE01-DOCUMENTARY-UI-TEST",nodes=graph.GetProperty("nodes"),edges=new[]{new{source="A",target="B",type="DOCUMENTARY_TEST",props=new{source_pointer="/edge01-ui-test"}}}});graph=linked;layoutSnapshot=null;DrawGraph();await Settle();var documentary=relationshipVisuals.Single();HoverRelationship(documentary);HoverRelationship(null);checks["DocumentaryBaseStyleRestored"]=documentary.Shape.Stroke==Brushes.DeepSkyBlue&&documentary.Shape.StrokeThickness==3;
        }
        catch(Exception ex){failure=ex.ToString();checks["HarnessCompleted"]=false;}
        File.WriteAllText(output,JsonSerializer.Serialize(new{status=failure is null&&checks.Values.All(x=>x)?"PASS":"FAIL",checks,states,failure,notRun=new[]{"Physical pointer targeting and assistive technology review","Multi-monitor DPI and large-graph performance","Fresh model/bridge investigation or evidence admission"},scope="Offline real WPF, routed selection events and native geometry hit tests. Supplemental multigraph and documentary/conflict overlays are UI test vectors only."},new JsonSerializerOptions{WriteIndented=true}));
    }
}
