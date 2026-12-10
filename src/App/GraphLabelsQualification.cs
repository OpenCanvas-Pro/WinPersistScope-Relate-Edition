using System.Diagnostics;
using System.IO;
using System.Text.Json;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Shapes;
using System.Windows.Threading;
namespace RelatePreview;
public partial class MainWindow
{
    sealed record LabelAudit(string Case,int Total,int Shown,int ZoomHidden,int OutsideHidden,int SpaceHidden,int Relocated,int TextCollisions,int NodeCollisions,int ToolbarCollisions,int Clipped,int SampledEdgeSegmentCrossings,object[] Rectangles);
    static bool PositiveIntersection(Rect a,Rect b){var overlap=Rect.Intersect(a,b);return !overlap.IsEmpty&&overlap.Width>.05&&overlap.Height>.05;}
    static bool SegmentCrossesRect(Point a,Point b,Rect r)
    {
        double lo=0,hi=1,dx=b.X-a.X,dy=b.Y-a.Y;double[] p={-dx,dx,-dy,dy},q={a.X-r.Left,r.Right-a.X,a.Y-r.Top,r.Bottom-a.Y};
        for(int i=0;i<4;i++){if(Math.Abs(p[i])<.0001){if(q[i]<0)return false;}else{double t=q[i]/p[i];if(p[i]<0)lo=Math.Max(lo,t);else hi=Math.Min(hi,t);if(lo>hi)return false;}}return true;
    }
    LabelAudit AuditLabels(string name)
    {
        UpdateLayout();var shown=graphLabels.Where(x=>x.Value.Visibility==Visibility.Visible).Select(x=>(id:x.Key,rect:x.Value.TransformToAncestor(GraphLabelsLayer).TransformBounds(new Rect(x.Value.RenderSize)))).ToArray();var inputs=LabelInputs();int texts=0,nodes=0,toolbar=0,clipped=0,edges=0;var reserved=ToolbarLabelExclusion();
        for(int i=0;i<shown.Length;i++)
        {
            for(int j=i+1;j<shown.Length;j++)if(PositiveIntersection(shown[i].rect,shown[j].rect))texts++;
            nodes+=inputs.Count(n=>GraphLabelPlacementEngine.TouchesNode(shown[i].rect,n));
            if(!reserved.IsEmpty&&PositiveIntersection(shown[i].rect,reserved))toolbar++;
            if(!new Rect(GraphLabelsLayer.RenderSize).Contains(shown[i].rect))clipped++;
            foreach(var segment in RenderedEdgeLabelSegments())if(SegmentCrossesRect(segment.Start,segment.End,shown[i].rect))edges++;
        }
        return new(name,graphLabels.Count,shown.Length,labelPlacements.Count(x=>!x.Value.Visible&&x.Value.Reason=="Zoom policy"),labelPlacements.Count(x=>!x.Value.Visible&&x.Value.Reason=="Outside viewport"),labelPlacements.Count(x=>!x.Value.Visible&&x.Value.Reason=="No collision-free space"),labelPlacements.Count(x=>x.Value.Visible&&x.Value.Slot!=0),texts,nodes,toolbar,clipped,edges,shown.Select(x=>(object)new{id=x.id,x=x.rect.X,y=x.rect.Y,width=x.rect.Width,height=x.rect.Height}).ToArray());
    }
    public async Task QualifyLabels(string output,string input,string? receiptInput,string? beforeState)
    {
        var checks=new Dictionary<string,bool>();var audits=new List<LabelAudit>();var metrics=new Dictionary<string,object>();string? failure=null;
        Directory.CreateDirectory(System.IO.Path.GetDirectoryName(output)!);
        async Task Settle(){await Task.Delay(70);await Dispatcher.InvokeAsync(()=>{},DispatcherPriority.ContextIdle);RefreshLabelPlacement(true);UpdateLayout();}
        void Audit(string name){var a=AuditLabels(name);audits.Add(a);checks[name+"-NoTextNodeToolbarOrViewportCollision"]=a.TextCollisions==0&&a.NodeCollisions==0&&a.ToolbarCollisions==0&&a.Clipped==0;}
        try
        {
            ReduceMotion.IsChecked=true;LoadDynamicPreview(input);if(receiptInput is not null)lastRawReceipt=File.ReadAllText(receiptInput);string original=graph.GetRawText(),receipt=lastRawReceipt;
            await Settle();SelectNode("E-0002");await Settle();ResetGraph(this,new RoutedEventArgs());await Settle();
            checks["Corpus51Nodes47Edges"]=nodeButtons.Count==51&&graph.GetProperty("edges").GetArrayLength()==47;
            checks["ScreenLayerIsNoninteractiveAndUntransformed"]=!GraphLabelsLayer.IsHitTestVisible&&GraphLabelsLayer.RenderTransform.Value.IsIdentity&&ReferenceEquals(GraphLabelsLayer.Parent,GraphCanvas.Parent);
            if(beforeState is not null)
            {
                using var before=JsonDocument.Parse(File.ReadAllText(beforeState));var state=before.RootElement;
                checks["BeforeAfterCanonicalPointsMatch"]=graphPoints.All(x=>{var p=state.GetProperty("points").GetProperty(x.Key);return (x.Value-new Point(p.GetProperty("x").GetDouble(),p.GetProperty("y").GetDouble())).Length<.001;});
                checks["BeforeAfterWindowDimensionsMatch"]=Math.Abs(ActualWidth-state.GetProperty("width").GetDouble())<.01&&Math.Abs(ActualHeight-state.GetProperty("height").GetDouble())<.01;
                GraphScale.ScaleX=GraphScale.ScaleY=state.GetProperty("scale").GetDouble();GraphTranslate.X=state.GetProperty("x").GetDouble();GraphTranslate.Y=state.GetProperty("y").GetDouble();await Settle();
                metrics["pairedCamera"]=new{scale=GraphScale.ScaleX,x=GraphTranslate.X,y=GraphTranslate.Y};
                await CapturePolish(output+"-after-matched.png");
            }
            Audit("G02-normal");
            var scene=GraphCanvas.Children.Cast<UIElement>().ToArray();var labels=GraphLabelsLayer.Children.Cast<UIElement>().ToArray();var points=graphPoints.ToDictionary(x=>x.Key,x=>x.Value);var controller=graphInteraction;
            var stable=labelPlacements.ToDictionary(x=>x.Key,x=>x.Value);for(int i=0;i<6;i++)RefreshLabelPlacement(true);checks["DeterministicStablePlacement"]=stable.All(x=>x.Value==labelPlacements[x.Key]);
            checks["RepeatedLabelPassesDoNotMoveNodesOrRebuildScene"]=points.All(x=>x.Value==graphPoints[x.Key])&&scene.SequenceEqual(GraphCanvas.Children.Cast<UIElement>())&&labels.SequenceEqual(GraphLabelsLayer.Children.Cast<UIElement>())&&ReferenceEquals(controller,graphInteraction);
            checks["SelectedLabelVisibleAndNotEvidenceClassification"]=graphLabels["E-0002"].Visibility==Visibility.Visible&&graphLabels["E-0002"].Foreground==System.Windows.Media.Brushes.Gold&&!returnedIds.Contains("E-0002");
            checks["OriginalNameAndIdAvailableInTooltipAndProperties"]=((string)nodeButtons["E-0002"].ToolTip).Contains("E-0002")&&((string)nodeButtons["E-0002"].ToolTip).Contains("SyntheticRunOnce")&&Properties.Text.Contains("E-0002");
            foreach(double zoom in new[]{.08,.4,1.0,4.0})
            {
                ZoomAt(zoom/GraphScale.ScaleX,null);await Settle();Audit("Zoom-"+zoom.ToString(System.Globalization.CultureInfo.InvariantCulture));checks["BoundedFontAndWidthZoom"+zoom]=graphLabels.Values.All(t=>t.FontSize==12&&t.Width<=220&&t.Height<=30);
            }
            ResetGraph(this,new RoutedEventArgs());await Settle();foreach(var delta in new[]{new Vector(100,80),new Vector(-250,-170)}){GraphTranslate.X+=delta.X;GraphTranslate.Y+=delta.Y;await Settle();Audit("Pan-"+delta.X);}
            ResetGraph(this,new RoutedEventArgs());await Settle();checks["CameraChangesKeepSceneReferences"]=scene.SequenceEqual(GraphCanvas.Children.Cast<UIElement>())&&labels.SequenceEqual(GraphLabelsLayer.Children.Cast<UIElement>());
            returnedIds.Add("ADV-CHECK-TRUE");returnedIds.Add("ADV-CHECK-FALSE");citedPointers.Add("/Findings/2/Reasons/0");DrawGraph();await Settle();checks["EvidencePrioritiesObservedOnly"]=LabelInputs().Single(n=>n.Id=="ADV-CHECK-TRUE").Priority==2;
            foreach(int mode in new[]{0,1,2})
            {
                RadialCenter.SelectedItem="E-0002";GraphLayout.SelectedIndex=mode;SelectNode("E-0002");await Settle();var before=graphPoints.ToDictionary(x=>x.Key,x=>x.Value);RefreshLabelPlacement(true);checks["LayoutCoordinatesPreserved-"+mode]=before.All(x=>x.Value==graphPoints[x.Key]);Audit("Layout-"+mode);await CapturePolish(output+"-layout-"+mode+".png");
                if(mode==1){var start=graphPoints["E-0002"];BeginNodePointer("E-0002",new Point(100,100),start);MoveNodePointer(new Point(150,125),start+new Vector(50,25),true);EndDraggedNode();await Settle();Audit("Radial-drag");checks["RadialLabelUpdateHasNoPhysics"]=graphInteraction is null;ResetLayout(this,new RoutedEventArgs());await Settle();Audit("Radial-reset");}
                if(mode==2)checks["HierarchicalHasNoPhysics"]=graphInteraction is null;
            }
            GraphLayout.SelectedIndex=0;ReduceMotion.IsChecked=false;await Task.Delay(120);int fullStart=fullLabelPasses,anchorStart=anchorLabelPasses;var liveController=graphInteraction;var liveScene=GraphCanvas.Children.Cast<UIElement>().ToArray();var liveLabels=GraphLabelsLayer.Children.Cast<UIElement>().ToArray();
            SelectNode("E-0002");var drag=graphPoints["E-0002"];BeginNodePointer("E-0002",new Point(100,100),drag);MoveNodePointer(new Point(150,130),drag+new Vector(50,30),true);await Settle();checks["DraggedSelectedLabelPerceptible"]=graphLabels["E-0002"].Visibility==Visibility.Visible;EndDraggedNode();
            var clock=Stopwatch.StartNew();while(graphInteraction!.IsRunning&&clock.Elapsed.TotalSeconds<20)await Task.Delay(25);await Settle();
            metrics["motion"]=new{fullPasses=fullLabelPasses-fullStart,anchorPasses=anchorLabelPasses-anchorStart,elapsedMs=clock.Elapsed.TotalMilliseconds,solverSteps=graphInteraction.SolverSteps,stopReason=graphInteraction.StopReason,converged=graphInteraction.IsConverged};
            checks["FullCollisionStrategyNotRunEveryMotionTick"]=fullLabelPasses-fullStart<anchorLabelPasses-anchorStart;
            checks["MotionKeepsSceneAndLabelReferences"]=liveScene.SequenceEqual(GraphCanvas.Children.Cast<UIElement>())&&liveLabels.SequenceEqual(GraphLabelsLayer.Children.Cast<UIElement>())&&ReferenceEquals(liveController,graphInteraction);
            checks["OrganicStillStabilizes"]=!graphInteraction.IsRunning&&new[]{"Converged","Iteration budget"}.Contains(graphInteraction.StopReason);Audit("Organic-settled");ReduceMotion.IsChecked=true;
            foreach(int width in new[]{1520,1024})foreach(bool compact in new[]{false,true})foreach(int panel in new[]{0,1,2})
            {
                Width=width;Height=960;if(sidebarCompact!=compact)ToggleSidebar(this,new RoutedEventArgs());if(panelHidden!=(panel==1))TogglePanel(this,new RoutedEventArgs());await Settle();if(!panelHidden){InspectorWidth.Width=new GridLength(panel==2?Math.Min(520,Math.Max(280,((Grid)Inspector.Parent).ActualWidth-248)):390);await Settle();}Audit($"Viewport-{width}-{compact}-{panel}");
            }
            Width=1520;Height=960;if(sidebarCompact)ToggleSidebar(this,new RoutedEventArgs());if(panelHidden)TogglePanel(this,new RoutedEventArgs());InspectorWidth.Width=new GridLength(390);await Settle();
            var preExpanded=graphPoints.ToDictionary(x=>x.Key,x=>x.Value);SetGraphExpanded(true);await Settle();Audit("Expanded");checks["ExpandedKeepsCoordinatesAndCurrentViewport"]=preExpanded.All(x=>x.Value==graphPoints[x.Key])&&ReferenceEquals(GraphLabelsLayer.Parent,GraphCanvas.Parent);await CapturePolish(output+"-expanded.png");SetGraphExpanded(false);await Settle();Audit("Restored");
            SystemCommands.MaximizeWindow(this);await Settle();Audit("Maximized");await CapturePolish(output+"-maximized.png");SystemCommands.RestoreWindow(this);await Settle();
            checks["SnapshotIdsRelationsReceiptUnchanged"]=graph.GetRawText()==original&&lastRawReceipt==receipt;
            var real=graph.Clone();var originalNames=new[]{"Very long similar persistence observation number 0001 with original details","Very long similar persistence observation number 0002 with original details","Isolated contextual entry"};
            graph=JsonSerializer.SerializeToElement(new{snapshotSha256="LABEL-QUAL-SYNTHETIC",nodes=originalNames.Select((name,i)=>new{id="LABEL-"+i,labels=new[]{"SyntheticLabelFixture"},props=new{name}}).ToArray(),edges=new[]{new{source="LABEL-0",target="LABEL-1",type="PARALLEL",props=new{ordinal=0}},new{source="LABEL-0",target="LABEL-1",type="PARALLEL",props=new{ordinal=1}},new{source="LABEL-0",target="LABEL-0",type="LOOP",props=new{ordinal=2}}}});returnedIds.Clear();citedPointers.Clear();layoutSnapshot=null;DrawGraph();await Settle();ResetGraph(this,new RoutedEventArgs());await Settle();Audit("Synthetic-long-similar-parallel-loop-isolated");
            checks["LongNamesPreservedInTextAndTooltips"]=Enumerable.Range(0,3).All(i=>graphLabels["LABEL-"+i].Text==originalNames[i]&&((string)nodeButtons["LABEL-"+i].ToolTip).Contains(originalNames[i]));
            checks["LoopsAndParallelEdgesStillDrawn"]=GraphCanvas.Children.OfType<Shape>().Count(x=>x.Tag is JsonElement)==3;
            Size Measure(string value){var text=new TextBlock{Text=value,FontSize=12,FontFamily=FontFamily};text.Measure(new Size(220,double.PositiveInfinity));return new Size(Math.Ceiling(text.DesiredSize.Width),Math.Ceiling(text.DesiredSize.Height));}
            checks["WpfMeasurementDistinguishesEqualLengthStrings"]=Measure("WWWWWWWW").Width>Measure("iiiiiiii").Width;
            var dense=new[]{new LabelNode("selected",new Point(140,100),18,Measure("Selected observation"),0,4),new LabelNode("returned",new Point(175,110),18,Measure("Returned observation"),2,3),new LabelNode("context",new Point(200,130),18,Measure("Contextual observation"),4,1)};
            var pure=labelEngine.Place(dense,new Rect(0,0,500,300),new[]{new Rect(350,220,140,70)},Array.Empty<LabelSegment>(),new Dictionary<string,LabelPlacement>(),1,true);
            checks["MeasuredDenseFixtureKeepsSelectedAndAvoidsCollisions"]=pure["selected"].Visible&&pure.Where(x=>x.Value.Visible).All(x=>dense.All(n=>!GraphLabelPlacementEngine.TouchesNode(x.Value.Bounds,n)));
            graph=real;layoutSnapshot=null;DrawGraph();await Settle();var oldGeneration=labelGeneration;QueueLabels();DrawGraph();await Settle();checks["NewGenerationRejectsStaleLabelCallbacks"]=labelGeneration>oldGeneration&&graphLabels.Keys.ToHashSet().SetEquals(nodeButtons.Keys);
            metrics["placement"]=new{fullPasses=fullLabelPasses,anchorPasses=anchorLabelPasses,totalMs=labelSolveMs,maxMs=labelSolveMaxMs,averageMs=labelSolveMs/Math.Max(1,fullLabelPasses),dpi=VisualTreeHelper.GetDpi(this),fontDip=12,maxWidthDip=220};
            Application.Current.ShutdownMode=ShutdownMode.OnExplicitShutdown;QueueLabels();Close();await Task.Delay(30);checks["CloseInvalidatesLabelCallbacks"]=labelClosed&&labelOperation?.Status!=DispatcherOperationStatus.Pending;
        }catch(Exception ex){failure=ex.ToString();}
        File.WriteAllText(output,JsonSerializer.Serialize(new{suite="GRAPH-LABEL-01",status=failure is null&&checks.Values.All(x=>x)?"PASS_LOCAL_LABELS":"FAIL",checks,audits,metrics,failure,notRun=new[]{"Physical multiple-monitor/DPI/accessibility matrix and physical dragging review","Presented FPS not measured","Real inference and fresh database attestations not run"},scope="Offline WPF rendered rectangles and measured-text engine qualification; archived graph/receipt only; no gate promotion"},new JsonSerializerOptions{WriteIndented=true}));
    }
}
