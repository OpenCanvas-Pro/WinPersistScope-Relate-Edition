using System.Diagnostics;
using System.IO;
using System.Text.Json;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Shapes;
using System.Windows.Threading;
namespace RelatePreview;
public partial class MainWindow
{
    public async Task QualifyRadialCurves(string output,string input,string? before)
    {
        Directory.CreateDirectory(System.IO.Path.GetDirectoryName(output)!);var checks=new Dictionary<string,bool>();var states=new List<object>();string? failure=null;
        async Task Settle(){await Task.Delay(130);await Dispatcher.InvokeAsync(()=>{},DispatcherPriority.ContextIdle);UpdateLayout();RefreshLabelPlacement(true);}
        string Curves()=>JsonSerializer.Serialize(radialEdgeVisuals.Select(v=>new{record=((JsonElement)v.Path.Tag).GetRawText(),v.Current.Visible,v.Current.Start,v.Current.Control,v.Current.End,v.Current.Tangent,samples=v.Current.Samples}));
        bool ExactEdges(){var ids=nodeButtons.Keys.ToHashSet(StringComparer.Ordinal);return graph.GetProperty("edges").EnumerateArray().Where(e=>ids.Contains(e.GetProperty("source").GetString()!)&&ids.Contains(e.GetProperty("target").GetString()!)).Select(e=>e.GetRawText()).OrderBy(x=>x,StringComparer.Ordinal).SequenceEqual(GraphCanvas.Children.OfType<Shape>().Where(s=>s.Tag is JsonElement).Select(s=>((JsonElement)s.Tag).GetRawText()).OrderBy(x=>x,StringComparer.Ordinal));}
        void Audit(string name)
        {
            checks[name+"-OriginalEdgeRecordsExact"]=ExactEdges();
            checks[name+"-GeometryAndTangent"]=radialEdgeVisuals.All(v=>!v.Current.Visible||v.Current.Samples.All(p=>double.IsFinite(p.X)&&double.IsFinite(p.Y))&&Math.Abs(v.Current.Tangent.Length-1)<1e-8&&Vector.Multiply(v.Current.End-v.Current.Control,v.Current.Tangent)>0);
            checks[name+"-CircularEndpoints"]=radialEdgeVisuals.All(v=>{if(!v.Current.Visible)return true;var e=(JsonElement)v.Path.Tag;string a=e.GetProperty("source").GetString()!,b=e.GetProperty("target").GetString()!;return Math.Abs((v.Current.Start-graphPoints[a]).Length-nodeButtons[a].Width/2)<1e-6&&Math.Abs((v.Current.End-graphPoints[b]).Length-nodeButtons[b].Width/2)<1e-6;});
            checks[name+"-ArrowTangency"]=radialEdgeVisuals.All(v=>{if(!v.Current.Visible)return true;var middle=new Point((v.Arrow.Points[1].X+v.Arrow.Points[2].X)/2,(v.Arrow.Points[1].Y+v.Arrow.Points[2].Y)/2);var d=v.Arrow.Points[0]-middle;d.Normalize();return Vector.Multiply(d,v.Current.Tangent)>1-1e-8;});
            checks[name+"-SampleBudget"]=radialEdgeVisuals.All(v=>v.Current.Samples.Length==(v.Current.Visible?13:0))&&RenderedEdgeLabelSegments().Length==GraphCanvas.Children.OfType<Line>().Count()+radialEdgeVisuals.Count(v=>v.Current.Visible)*12;
            var labels=AuditLabels(name);checks[name+"-NodeLabelSafety"]=labels.TextCollisions==0&&labels.NodeCollisions==0&&labels.ToolbarCollisions==0&&labels.Clipped==0;
            states.Add(new{name,camera=new{scale=GraphScale.ScaleX,x=GraphTranslate.X,y=GraphTranslate.Y},viewport=new{width=GraphViewport.ActualWidth,height=GraphViewport.ActualHeight},layout=appliedLayout,selectedMode=GraphLayout.SelectedIndex,nodes=nodeButtons.Count,curves=radialEdgeVisuals.Count,hiddenCurveGeometry=radialEdgeVisuals.Count(v=>!v.Current.Visible),straightEdges=GraphCanvas.Children.OfType<Line>().Count(),samples=RenderedEdgeLabelSegments().Length,labels,geometry=radialEdgeVisuals.Select(v=>new{record=((JsonElement)v.Path.Tag).GetRawText(),v.Current.Visible,v.Current.Start,v.Current.Control,v.Current.End}).ToArray()});
        }
        async Task Capture(string name){await Settle();Audit(name);await CapturePolish(output+"-"+name+".png");}
        try
        {
            for(int i=0;i<12;i++)
            {
                double angle=i*Math.PI/6;var a=new Point(-15.25,12.75);var b=a+new Vector(Math.Cos(angle)*240,Math.Sin(angle)*240);
                var curve=RadialBezierGeometry.Build("A","B",a,b,33,24,0,1);
                checks["Pure-"+i+"-FiniteAndBoundary"]=curve.Visible&&curve.Samples.Length==13&&Math.Abs((curve.Start-a).Length-33)<1e-6&&Math.Abs((curve.End-b).Length-24)<1e-6;
                checks["Pure-"+i+"-NoEndpointBodyCrossing"]=curve.Samples.All(p=>(p-a).Length>=33-1e-6&&(p-b).Length>=24-1e-6);
                checks["Pure-"+i+"-Deterministic"]=JsonSerializer.Serialize(curve)==JsonSerializer.Serialize(RadialBezierGeometry.Build("A","B",a,b,33,24,0,1));
            }
            var parallel=Enumerable.Range(0,6).Select(i=>RadialBezierGeometry.Build("A","B",new Point(),new Point(220,0),24,24,i,6)).ToArray();
            checks["ParallelLanesDistinct"]=parallel.All(c=>c.Visible)&&parallel.Select(c=>c.Control).Distinct().Count()==6;
            var reverse=RadialBezierGeometry.Build("B","A",new Point(220,0),new Point(),24,24,1,2);var forward=RadialBezierGeometry.Build("A","B",new Point(),new Point(220,0),24,24,0,2);
            checks["ReciprocalLanesAndDirection"]=forward.Control.Y*reverse.Control.Y<0&&forward.Tangent.X>0&&reverse.Tangent.X<0;
            foreach(double distance in new[]{0d,.001,20,47,50,52,65,100})
            {
                var curve=RadialBezierGeometry.Build("A","B",new Point(),new Point(distance,0),24,24,0,1);
                checks["CloseOrOverlapping-"+distance.ToString(System.Globalization.CultureInfo.InvariantCulture)]=double.IsFinite(curve.Start.X)&&double.IsFinite(curve.End.Y)&&(distance<=50?!curve.Visible:curve.Visible&&curve.Arrow.All(p=>double.IsFinite(p.X)&&double.IsFinite(p.Y)));
            }
            checks["OverflowDistanceSafe"]=!RadialBezierGeometry.Build("A","B",new Point(double.MaxValue,0),new Point(-double.MaxValue,0),24,24,0,1).Visible;
            checks["InvalidRadiusSafe"]=!RadialBezierGeometry.Build("A","B",new Point(),new Point(200,0),-1,24,0,1).Visible;
            checks["NonFiniteInputSafe"]=!RadialBezierGeometry.Build("A","B",new Point(double.NaN,0),new Point(200,0),24,24,0,1).Visible;
            var defaultCurve=RadialBezierGeometry.Build("A","B",new Point(),new Point(240,0),24,24,0,1);var obstacle=new CurveObstacle(defaultCurve.Samples[6],8);
            var routed=RadialBezierGeometry.Build("A","B",new Point(),new Point(240,0),24,24,0,1,new[]{obstacle});
            checks["BoundedMirrorChoiceAvoidsKnownObstacle"]=RadialBezierGeometry.Hits(defaultCurve,new[]{obstacle})>0&&RadialBezierGeometry.Hits(routed,new[]{obstacle})==0;
            Width=1520;Height=960;ReduceMotion.IsChecked=true;LoadDynamicPreview(input);await Settle();var real=graph.Clone();string original=graph.GetRawText();
            checks["OrganicRetainsStraightEdges"]=radialEdgeVisuals.Count==0&&GraphCanvas.Children.OfType<Line>().Count()==47;await Capture("organic-straight");
            GraphLayout.SelectedIndex=2;await Capture("hierarchical-straight");checks["HierarchicalRetainsStraightEdges"]=radialEdgeVisuals.Count==0&&GraphCanvas.Children.OfType<Line>().Count()==47;
            GraphLayout.SelectedIndex=1;RadialCenter.SelectedItem="E-0000";await Settle();ResetGraph(this,new RoutedEventArgs());await Capture("radial-full");
            checks["RadialUsesNativeQuadraticPaths"]=radialEdgeVisuals.Count==47&&GraphCanvas.Children.OfType<Line>().Count()==0&&radialEdgeVisuals.All(v=>v.Path.Data is PathGeometry p&&p.Figures.Count==1&&p.Figures[0].Segments[0] is QuadraticBezierSegment);
            checks["ArchivedGraphAllCurvesVisible"]=radialEdgeVisuals.All(v=>v.Current.Visible);
            string seedCurves=Curves();var seed=graphPoints.ToDictionary(p=>p.Key,p=>p.Value);DrawGraph();await Settle();checks["RedrawDeterministic"]=seedCurves==Curves();
            if(before is not null)
            {
                using var archived=JsonDocument.Parse(File.ReadAllBytes(before));var baseline=archived.RootElement.GetProperty("metrics").EnumerateArray().Single(m=>m.GetProperty("name").GetString()=="E-0000");
                checks["BaselinePointsUnchanged"]=graphPoints.All(p=>{var old=baseline.GetProperty("points").GetProperty(p.Key);return (p.Value-new Point(old.GetProperty("x").GetDouble(),old.GetProperty("y").GetDouble())).Length<1e-6;});
                checks["BaselineViewportMatched"]=Math.Abs(baseline.GetProperty("viewport").GetProperty("width").GetDouble()-GraphViewport.ActualWidth)<.1&&Math.Abs(baseline.GetProperty("viewport").GetProperty("height").GetDouble()-GraphViewport.ActualHeight)<.1;
            }
            SelectNode("E-0000");await Capture("radial-selected-node");
            var references=GraphCanvas.Children.Cast<UIElement>().ToArray();var geometryReferences=radialEdgeVisuals.Select(v=>v.Path.Data).ToArray();var from=graphPoints["E-0000"];
            BeginNodePointer("E-0000",new Point(100,100),from);MoveNodePointer(new Point(170,140),from+new Vector(70,40),true);EndDraggedNode();await Settle();
            checks["DragRetainsVisualsAndGeometry"]=references.SequenceEqual(GraphCanvas.Children.Cast<UIElement>())&&geometryReferences.SequenceEqual(radialEdgeVisuals.Select(v=>v.Path.Data))&&graphPoints["E-0000"]!=from;
            await Capture("radial-after-drag");ResetLayout(this,new RoutedEventArgs());await Settle();checks["ResetLayoutRestoresCurvesAndPoints"]=seedCurves==Curves()&&seed.All(p=>graphPoints[p.Key]==p.Value);
            var hit=radialEdgeVisuals[0];var record=(JsonElement)hit.Path.Tag;hit.Path.RaiseEvent(new MouseButtonEventArgs(Mouse.PrimaryDevice,Environment.TickCount,MouseButton.Left){RoutedEvent=UIElement.MouseLeftButtonDownEvent});
            checks["RelationshipSelectionAndInspector"]=hit.Path.Stroke==Brushes.Gold&&Properties.Text.Contains(record.GetProperty("source").GetString()!)&&Properties.Text.Contains(record.GetProperty("target").GetString()!)&&Properties.Text.Contains("Selected by user")&&InspectorTabs.SelectedIndex==1;
            checks["NativeCurveStrokeHitTest"]=hit.Path.Data.StrokeContains(new Pen(hit.Path.Stroke,hit.Path.StrokeThickness+1),hit.Current.Samples[6]);
            checks["ExistingTooltipAndArrowNoninteractive"]=hit.Path.ToolTip.ToString()!.Contains("→")&&!hit.Arrow.IsHitTestVisible;
            var evidenceEdge=radialEdgeVisuals.First(v=>((JsonElement)v.Path.Tag).GetProperty("props").TryGetProperty("source_pointer",out _));string pointer=((JsonElement)evidenceEdge.Path.Tag).GetProperty("props").GetProperty("source_pointer").GetString()!;
            ClearRelationshipSelection();citedPointers.Add(pointer);DrawGraph();await Settle();checks["DocumentaryStylePreserved"]=radialEdgeVisuals.Any(v=>((JsonElement)v.Path.Tag).GetProperty("props").TryGetProperty("source_pointer",out var p)&&p.GetString()==pointer&&v.Path.Stroke==Brushes.DeepSkyBlue&&v.Path.StrokeThickness==3);citedPointers.Clear();
            var linkedIds=graph.GetProperty("edges").EnumerateArray().Where(e=>e.GetProperty("source").GetString()=="E-0000"||e.GetProperty("target").GetString()=="E-0000").Select(e=>e.GetProperty("source").GetString()=="E-0000"?e.GetProperty("target").GetString()!:e.GetProperty("source").GetString()!).Distinct().Take(3).Append("E-0000").ToHashSet(StringComparer.Ordinal);
            returnedIds.UnionWith(linkedIds);GraphMode.SelectedIndex=1;Status.Text="UI TEST VECTOR · injected focus IDs for UI qualification · no fresh admitted retrieval.";await Settle();ResetGraph(this,new RoutedEventArgs());await Capture("radial-focus-ui-vector");checks["FocusDoesNotBroadenScope"]=nodeButtons.Keys.ToHashSet().SetEquals(linkedIds)&&ExactEdges();
            GraphMode.SelectedIndex=0;returnedIds.Clear();DrawGraph();SelectNode("E-0000");ProgressiveToggle.IsChecked=true;await Settle();checks["RootOnlyAndGhostStraightRendering"]=nodeButtons.Count==1&&exploration.Depth==0&&radialEdgeVisuals.Count==0&&ghostFrontierLayer.Children.OfType<Line>().All(l=>l.StrokeDashArray.Count>0&&!l.IsHitTestVisible);await Capture("progressive-root-only");
            ExploreNextClick(this,new RoutedEventArgs());await Settle();checks["OneHopCurvesDoNotRevealGhosts"]=nodeButtons.Count>1&&radialEdgeVisuals.Count>0&&!nodeButtons.Keys.Intersect(ghostNodes.Keys).Any();await Capture("progressive-one-hop");ExploreResetClick(this,new RoutedEventArgs());await Settle();checks["ResetReturnsToRootOnly"]=nodeButtons.Count==1&&radialEdgeVisuals.Count==0;
            ProgressiveToggle.IsChecked=false;LoadGuidanceVectorPreview(input);ClusterMode.SelectedIndex=1;SelectNode("E-0002");await Settle();ResetGraph(this,new RoutedEventArgs());await Capture("normal-guidance-clusters-ui-vector");checks["ApprovedGuidanceAndGroupsPreserved"]=guidanceVisible.Count==3&&nodeButtons["E-0002"].Background==FindResource("GuidanceReviewBody")&&nodeButtons["ADV-CHECK-FALSE"].Background==FindResource("GuidanceConflictBody")&&nodeButtons["E-0002"].BorderBrush==Brushes.Gold&&clusterGroups.Sum(g=>g.Members.Length)==51;
            ClusterMode.SelectedIndex=0;
            var current=radialEdgeVisuals[0];record=(JsonElement)current.Path.Tag;string source=record.GetProperty("source").GetString()!,target=record.GetProperty("target").GetString()!;var targetPoint=graphPoints[target];var samePath=current.Path;graphPoints[target]=graphPoints[source];foreach(var update in graphPositionUpdates)update();
            checks["OverlappingBodiesSafelySuppressGeometryOnly"]=!current.Current.Visible&&current.Path.Visibility==Visibility.Collapsed&&ExactEdges();graphPoints[target]=targetPoint;foreach(var update in graphPositionUpdates)update();checks["SeparationRestoresSameCurveVisual"]=ReferenceEquals(samePath,current.Path)&&current.Current.Visible;
            checks["OriginalSnapshotAndRecordsUnchanged"]=graph.GetRawText()==original;
            // Supplemental multigraph fixture; never imported/admitted as evidence.
            graph=JsonSerializer.SerializeToElement(new{snapshotSha256="RADIAL03-MULTIGRAPH-TEST",nodes=new[]{"A","B","C"}.Select(id=>new{id,labels=new[]{"Fixture"},props=new{name=id}}).ToArray(),edges=new[]{("A","B","ONE"),("A","B","TWO"),("B","A","BACK"),("A","A","LOOP"),("B","C","NEXT")}.Select(e=>new{source=e.Item1,target=e.Item2,type=e.Item3,props=new{}}).ToArray()});
            RadialCenter.ItemsSource=new[]{"A","B","C"};RadialCenter.SelectedItem="A";layoutSnapshot=null;DrawGraph();await Settle();
            checks["MultigraphMultiplicityAndSelfLoopPreserved"]=radialEdgeVisuals.Count==4&&GraphCanvas.Children.OfType<System.Windows.Shapes.Path>().Count(p=>p.Tag is JsonElement)==5&&ExactEdges();Audit("multigraph-fixture");
            var loop=GraphCanvas.Children.OfType<System.Windows.Shapes.Path>().Single(p=>p.Tag is JsonElement e&&e.GetProperty("source").GetString()==e.GetProperty("target").GetString());var originalLoop=loop.RenderTransform.Value;from=graphPoints["A"];BeginNodePointer("A",new Point(100,100),from);MoveNodePointer(new Point(140,120),from+new Vector(40,20),true);EndDraggedNode();await Settle();checks["SelfLoopAndCurvesTrackDrag"]=loop.RenderTransform.Value!=originalLoop&&ReferenceEquals(loop,GraphCanvas.Children.OfType<System.Windows.Shapes.Path>().Single(p=>p.Tag is JsonElement e&&e.GetProperty("type").GetString()=="LOOP"));Audit("multigraph-after-drag");
            graph=real;ClearGuidanceContext();RadialCenter.ItemsSource=real.GetProperty("nodes").EnumerateArray().Select(n=>n.GetProperty("id").GetString()!).ToArray();RadialCenter.SelectedItem="E-0000";layoutSnapshot=null;DrawGraph();await Settle();
            var timer=Stopwatch.StartNew();for(int i=0;i<60;i++)foreach(var update in graphPositionUpdates)update();timer.Stop();states.Add(new{measurement="60 retained position-update batches",totalMs=timer.Elapsed.TotalMilliseconds,averageMs=timer.Elapsed.TotalMilliseconds/60,notFps=true});
        }catch(Exception ex){failure=ex.ToString();checks["HarnessCompleted"]=false;}
        File.WriteAllText(output,JsonSerializer.Serialize(new{status=failure is null&&checks.Values.All(x=>x)?"PASS":"FAIL",checks,states,failure,notRun=new[]{"Physical pointer/keyboard/accessibility and multi-monitor DPI review","Presented FPS/GPU and arbitrarily large graphs","Fresh admitted Focus/conflict investigation and bridge/model execution"},scope="Offline real WPF and pure quadratic geometry. Focus IDs/documentary pointers/conflict context are explicitly test overlays, not new host admission. Ghost frontier remains straight/dashed."},new JsonSerializerOptions{WriteIndented=true}));
    }
}
