using System.Diagnostics;
using System.IO;
using System.Text.Json;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Shapes;
namespace RelatePreview;
public partial class MainWindow
{
    public async Task QualifyDynamic(string output,string input,string? receiptInput)
    {
        var checks=new Dictionary<string,bool>();var metrics=new Dictionary<string,object>();string? failure=null;
        Directory.CreateDirectory(System.IO.Path.GetDirectoryName(output)!);
        try
        {
            using var data=JsonDocument.Parse(File.ReadAllBytes(input));graph=data.RootElement.GetProperty("graph").Clone();if(receiptInput is not null){lastRawReceipt=File.ReadAllText(receiptInput);using var archived=JsonDocument.Parse(lastRawReceipt);checks["ArchivedReceiptMatchesSnapshot"]=archived.RootElement.GetProperty("response").GetProperty("result").GetProperty("rendered").GetProperty("snapshotSha256").GetString()==graph.GetProperty("snapshotSha256").GetString();}
            string original=graph.GetRawText(),receipt=lastRawReceipt;
            Tabs.SelectedIndex=2;UpdateLayout();UpdateSessionCards();ReduceMotion.IsChecked=true;
            RadialCenter.ItemsSource=graph.GetProperty("nodes").EnumerateArray().Select(n=>n.GetProperty("id").GetString()!).OrderBy(x=>x).ToArray();CategoryFilter.ItemsSource=new[]{"All categories"}.Concat(graph.GetProperty("nodes").EnumerateArray().SelectMany(n=>n.GetProperty("labels").EnumerateArray().Select(l=>l.GetString()!)).Distinct()).ToArray();CategoryFilter.SelectedIndex=0;
            var watch=Stopwatch.StartNew();DrawGraph();metrics["initialStaticSeedAndSceneMs"]=watch.Elapsed.TotalMilliseconds;
            checks["Corpus51Nodes47Edges"]=nodeButtons.Count==51&&graph.GetProperty("edges").GetArrayLength()==47;
            var exactEdges=graph.GetProperty("edges").EnumerateArray().Select(e=>e.GetRawText()).OrderBy(x=>x).ToArray();
            bool EdgesExact()=>GraphCanvas.Children.OfType<Shape>().Where(x=>x.Tag is JsonElement).Select(x=>((JsonElement)x.Tag).GetRawText()).OrderBy(x=>x).SequenceEqual(exactEdges);
            checks["DirectedMultigraphAndEdgePropertiesExact"]=EdgesExact();
            var references=GraphCanvas.Children.Cast<UIElement>().ToArray();var before=graphPoints.ToDictionary(x=>x.Key,x=>x.Value);
            ResetGraph(this,new RoutedEventArgs());var camera=(GraphScale.ScaleX,GraphTranslate.X,GraphTranslate.Y);var controller=graphInteraction;
            watch.Restart();SelectNode("E-0000");metrics["selectionMs"]=watch.Elapsed.TotalMilliseconds;checks["SelectionKeepsVisualReferences"]=references.SequenceEqual(GraphCanvas.Children.Cast<UIElement>());checks["SelectionKeepsController"]=ReferenceEquals(controller,graphInteraction);checks["SelectionKeepsCamera"]=camera==(GraphScale.ScaleX,GraphTranslate.X,GraphTranslate.Y);checks["PropertiesSelection"]=Properties.Text.Contains("E-0000");
            checks["ReduceMotionStopsTimer"]=!graphInteraction!.IsRunning;
            var process=Process.GetCurrentProcess();var cpu=process.TotalProcessorTime;var elapsed=Stopwatch.StartNew();int rendering=0;EventHandler renderingHandler=(_,_)=>rendering++;CompositionTarget.Rendering+=renderingHandler;
            ReduceMotion.IsChecked=false;
            while(graphInteraction!.IsRunning && elapsed.Elapsed.TotalSeconds<20)await Task.Delay(20);
            CompositionTarget.Rendering-=renderingHandler;process.Refresh();
            metrics["dynamic"]=new{elapsedMs=elapsed.Elapsed.TotalMilliseconds,cpuMs=(process.TotalProcessorTime-cpu).TotalMilliseconds,solverSteps=graphInteraction.SolverSteps,sceneUpdates=graphInteraction.Updates,solverMs=graphInteraction.SolverMilliseconds,updateMs=graphInteraction.UpdateMilliseconds,maxTickMs=graphInteraction.MaxTickMilliseconds,compositionCallbacks=rendering,callbackRate=rendering/elapsed.Elapsed.TotalSeconds,privateBytes=process.PrivateMemorySize64,workingSetBytes=process.WorkingSet64,stopReason=graphInteraction.StopReason,converged=graphInteraction.IsConverged};
            checks["SettlesAndStopsTimer"]=!graphInteraction.IsRunning;checks["FinitePositions"]=graphPoints.Values.All(p=>double.IsFinite(p.X)&&double.IsFinite(p.Y));checks["OrganicMovesFromMds"]=before.Any(p=>(p.Value-graphPoints[p.Key]).Length>.1);checks["FramesKeepVisualReferences"]=references.SequenceEqual(GraphCanvas.Children.Cast<UIElement>());checks["EdgesUnchangedAfterMotion"]=EdgesExact();
            var settledNodes=graph.GetProperty("nodes").EnumerateArray().ToArray();int overlaps=0;
            for(int i=0;i<settledNodes.Length;i++)for(int j=i+1;j<settledNodes.Length;j++){var a=settledNodes[i];var b=settledNodes[j];if((graphPoints[a.GetProperty("id").GetString()!]-graphPoints[b.GetProperty("id").GetString()!]).Length<(NodeDiameter(a)+NodeDiameter(b))/2-.5)overlaps++;}
            checks["NoNodeOverlapAfterSettling"]=overlaps==0;metrics["settledOverlaps"]=overlaps;
            int updates=graphInteraction.Updates;cpu=process.TotalProcessorTime;await Task.Delay(400);metrics["idleCpu400ms"]=(process.TotalProcessorTime-cpu).TotalMilliseconds;checks["IdleHasZeroSceneUpdates"]=updates==graphInteraction.Updates;
            await Task.Delay(500);process.Refresh();cpu=process.TotalProcessorTime;await Task.Delay(1000);process.Refresh();metrics["idleCpuAfterWarmup1000ms"]=(process.TotalProcessorTime-cpu).TotalMilliseconds;checks["IdleStillHasZeroSceneUpdates"]=updates==graphInteraction.Updates;
            var at=graphPoints["E-0000"];var neighborBefore=graphPoints.ToDictionary(x=>x.Key,x=>x.Value);graphInteraction.BeginDrag("E-0000");graphInteraction.DragTo(at+new Vector(180,120));
            for(int i=0;i<12;i++)graphInteraction.Step();checks["NeighborsReactDuringDrag"]=graphPoints.Any(p=>p.Key!="E-0000"&&(p.Value-neighborBefore[p.Key]).Length>.05);checks["DraggedNodePinned"]=graphPoints["E-0000"]==at+new Vector(180,120);
            RefreshLabelPlacement(true);var movedLabel=graphLabels["E-0000"];
            checks["LabelTracksNode"]=(!labelPlacements["E-0000"].Visible && movedLabel.Visibility==Visibility.Collapsed && new[]{"Zoom policy","Outside viewport","No collision-free space"}.Contains(labelPlacements["E-0000"].Reason)) || (labelPlacements["E-0000"].Bounds==GraphLabelPlacementEngine.Candidate(LabelInputs().Single(n=>n.Id=="E-0000"),labelPlacements["E-0000"].Slot));
            checks["ArrowEndpointsFinite"]=GraphCanvas.Children.OfType<Polygon>().SelectMany(x=>x.Points).All(p=>double.IsFinite(p.X)&&double.IsFinite(p.Y));
            checks["MarkersTrackNodes"]=GraphCanvas.Children.OfType<Ellipse>().Where(x=>(x.Tag as string??"").StartsWith("Review:")).All(x=>{var id=((string)x.Tag)[7..];var node=graph.GetProperty("nodes").EnumerateArray().First(n=>n.GetProperty("id").GetString()==id);return Math.Abs(Canvas.GetLeft(x)-(graphPoints[id].X+NodeDiameter(node)/2-10))<.01;});
            checks["NodeAndLabelUpdatedTogether"]=Math.Abs(Canvas.GetLeft(nodeButtons["E-0000"])+nodeButtons["E-0000"].Width/2-graphPoints["E-0000"].X)<.01;
            graphInteraction.EndDrag();await CapturePolish(output+"-organic.png");
            foreach(double zoom in new[]{.25,1.0,2.5}){GraphScale.ScaleX=GraphScale.ScaleY=zoom;GraphTranslate.X=37;GraphTranslate.Y=-23;var point=new Point(300,200);var screen=GraphCanvas.TransformToAncestor(this).Transform(point);var roundTrip=TransformToDescendant(GraphCanvas).Transform(screen);checks["CoordinateRoundTripZoom"+zoom]= (point-roundTrip).Length<.001;}
            WindowState=WindowState.Minimized;await Task.Delay(30);checks["MinimizedSuspends"]=!graphInteraction.IsRunning;WindowState=WindowState.Normal;
            Tabs.SelectedIndex=0;checks["LeavingWorkspaceSuspends"]=!graphInteraction.IsRunning;Tabs.SelectedIndex=2;checks["ReturningWorkspaceResumes"]=graphInteraction.IsRunning;
            ReduceMotion.IsChecked=true;var reducedPoints=graphPoints.ToDictionary(x=>x.Key,x=>x.Value);await Task.Delay(60);checks["ReducedMotionKeepsPositions"]=reducedPoints.All(x=>x.Value==graphPoints[x.Key]);
            var old=graphInteraction;GraphLayout.SelectedIndex=2;checks["LayoutSwitchDisposesOldCycle"]=old.IsDisposed&&graphInteraction is null;checks["HierarchicalHasNoPhysics"]=appliedLayout=="Hierarchical";await CapturePolish(output+"-hierarchical.png");
            RadialCenter.SelectedItem="ADV-HUB";GraphLayout.SelectedIndex=1;checks["RadialHasNoPhysics"]=graphInteraction is null&&appliedLayout=="Radial";await CapturePolish(output+"-radial.png");
            GraphLayout.SelectedIndex=0;checks["OrganicRestoresController"]=graphInteraction is not null;
            returnedIds.Add("ADV-CHECK-TRUE");returnedIds.Add("ADV-CHECK-FALSE");GraphMode.SelectedIndex=1;checks["FocusContainsOnlyAdmittedIds"]=nodeButtons.Keys.ToHashSet().SetEquals(returnedIds);CategoryFilter.SelectedItem="AdversarialCheck";checks["FilterCompatible"]=nodeButtons.Count==2;GraphMode.SelectedIndex=0;CategoryFilter.SelectedIndex=0;
            checks["SnapshotAndReceiptBytesUnchanged"]=original==graph.GetRawText()&&receipt==lastRawReceipt;
            old=graphInteraction;DrawGraph();checks["RedrawDisposesOldGeneration"]=old!.IsDisposed&&!old.IsRunning;
            var pointsBeforeOldStep=graphPoints.ToDictionary(x=>x.Key,x=>x.Value);old.Step();checks["OldGenerationCannotUpdateNewScene"]=pointsBeforeOldStep.All(x=>x.Value==graphPoints[x.Key]);
            old=graphInteraction;StopDynamicGraph();checks["CancellationDisposesTimer"]=old!.IsDisposed&&!old.IsRunning;var finalPoints=graphPoints.ToDictionary(x=>x.Key,x=>x.Value);old.Step();checks["DisposedCycleCannotPublish"]=finalPoints.All(x=>x.Value==graphPoints[x.Key]);
            GraphLayout.SelectedIndex=0;ReduceMotion.IsChecked=true;DrawGraph();UpdateLayout();
            string dragId="E-0000";var initial=graphPoints[dragId];var pointerDown=new System.Windows.Input.MouseButtonEventArgs(System.Windows.Input.Mouse.PrimaryDevice,Environment.TickCount,System.Windows.Input.MouseButton.Left){RoutedEvent=System.Windows.Input.Mouse.PreviewMouseDownEvent};
            nodeButtons[dragId].RaiseEvent(pointerDown);
            metrics["pointerRoute"]=new{graphPointerDownCalls,graphPointerSource,lastNodeCaptureResult,dragNode,captured=GraphCanvas.IsMouseCaptured,mode=GraphLayout.SelectedIndex,tag=nodeButtons[dragId].Tag,enabled=GraphCanvas.IsEnabled,visible=GraphCanvas.IsVisible};
            checks["PointerDownHandledBeforeButtonCapture"]=pointerDown.Handled&&GraphCanvas.IsMouseCaptured&&dragNode==dragId;
            var cursorCanvas=initial-dragOffset;bool directMove=MoveNodePointer(dragStart+new Vector(40,20),cursorCanvas+new Vector(40,20),true);
            checks["FirstHeldMoveDragsWithoutPriorClick"]=directMove&&draggingNode&&(graphPoints[dragId]-(initial+new Vector(40,20))).Length<.01;
            GraphUp(GraphCanvas,new System.Windows.Input.MouseButtonEventArgs(System.Windows.Input.Mouse.PrimaryDevice,Environment.TickCount,System.Windows.Input.MouseButton.Left));
            checks["PointerUpReleasesCapture"]=dragNode is null&&!GraphCanvas.IsMouseCaptured;
            BeginNodePointer(dragId,new Point(100,100),graphPoints[dragId]);GraphCanvas.ReleaseMouseCapture();checks["CaptureLossClearsDrag"]=dragNode is null&&!draggingNode;
            BeginNodePointer(dragId,new Point(100,100),graphPoints[dragId]);int oldSteps=graphInteraction!.SolverSteps;MoveNodePointer(new Point(101,101),graphPoints[dragId],true);EndDraggedNode(true);checks["ClickSelectsWithoutDragging"]=selectedNode==dragId&&!draggingNode&&graphInteraction.SolverSteps==oldSteps;
            foreach(var centerId in new[]{"E-0001","CHK-0001-0"})
            {
                RadialCenter.SelectedItem=centerId;GraphLayout.SelectedIndex=1;DrawGraph();UpdateLayout();ResetGraph(this,new RoutedEventArgs());
                var radialPositions=graphPoints.ToDictionary(x=>x.Key,x=>x.Value);var rootPoint=graphPoints[centerId];
                checks["RadialRingDistances-"+centerId]=radialHops.Where(x=>x.Value>0).GroupBy(x=>x.Value).All(g=>g.Select(x=>(graphPoints[x.Key]-rootPoint).Length).Max()-g.Select(x=>(graphPoints[x.Key]-rootPoint).Length).Min()<.01);
                var viewport=(Border)((System.Windows.Controls.Grid)GraphCanvas.Parent).Parent;
                checks["RadialCameraCentersRoot-"+centerId]=Math.Abs(rootPoint.X*GraphScale.ScaleX+GraphTranslate.X-viewport.ActualWidth/2)<.01&&Math.Abs(rootPoint.Y*GraphScale.ScaleY+GraphTranslate.Y-viewport.ActualHeight/2)<.01;
                ReduceMotion.IsChecked=false;ReduceMotion.IsChecked=true;await Task.Delay(50);checks["ReduceMotionDoesNotDistortRadial-"+centerId]=graphInteraction is null&&radialPositions.All(x=>graphPoints[x.Key]==x.Value);
                GraphLayout.SelectedIndex=0;ReduceMotion.IsChecked=true;GraphLayout.SelectedIndex=1;checks["RadialRoundTripExact-"+centerId]=radialPositions.All(x=>(graphPoints[x.Key]-x.Value).Length<.01);
                await CapturePolish(output+"-radial-fix-"+centerId+".png");
            }
            GraphLayout.SelectedIndex=0;
            GraphLayout.SelectedIndex=0;ReduceMotion.IsChecked=true;SelectNode("E-0001");RadialCenter.SelectedIndex=-1;
            var organicBeforeRadial=graphPoints.ToDictionary(x=>x.Key,x=>x.Value);GraphLayout.SelectedIndex=1;
            checks["RadialAutoChoosesSelectedVisibleCenter"]=RadialCenter.SelectedItem as string=="E-0001"&&appliedLayout=="Radial";
            checks["RadialChangesPositionsWithReduceMotion"]=organicBeforeRadial.Any(x=>(graphPoints[x.Key]-x.Value).Length>.1);
            checks["RadialNoOrganicSimulation"]=graphInteraction is null;
            var radialBase=graphPoints.ToDictionary(x=>x.Key,x=>x.Value);var radialSnapshot=graph.GetRawText();
            var manualDown=new System.Windows.Input.MouseButtonEventArgs(System.Windows.Input.Mouse.PrimaryDevice,Environment.TickCount,System.Windows.Input.MouseButton.Left){RoutedEvent=System.Windows.Input.Mouse.PreviewMouseDownEvent};nodeButtons["E-0001"].RaiseEvent(manualDown);
            var radialCursor=radialBase["E-0001"]-dragOffset;MoveNodePointer(dragStart+new Vector(50,25),radialCursor+new Vector(50,25),true);EndDraggedNode();
            checks["RadialNodeCanBeDraggedWithReduceMotion"]=manualDown.Handled&&(graphPoints["E-0001"]-(radialBase["E-0001"]+new Vector(50,25))).Length<.01;
            checks["RadialDragKeepsOtherNodesStatic"]=radialBase.Where(x=>x.Key!="E-0001").All(x=>x.Value==graphPoints[x.Key]);
            checks["RadialDragKeepsEvidenceAndSelection"]=radialSnapshot==graph.GetRawText()&&selectedNode=="E-0001"&&graphInteraction is null;
            checks["RadialDragUpdatesLinkedVisuals"]=Math.Abs(Canvas.GetLeft(nodeButtons["E-0001"])+nodeButtons["E-0001"].Width/2-graphPoints["E-0001"].X)<.01;
            ResetLayout(this,new RoutedEventArgs());checks["RadialResetRestoresCanonicalRings"]=radialBase.All(x=>(graphPoints[x.Key]-x.Value).Length<.01);
            await CapturePolish(output+"-radial-autocenter.png");
            checks["RadialDisablesMotionControlWithoutSolver"]=!ReduceMotion.IsEnabled&&graphInteraction is null;
            GraphLayout.SelectedIndex=2;checks["HierarchicalDisablesMotionControlWithoutSolver"]=!ReduceMotion.IsEnabled&&graphInteraction is null;
            await CapturePolish(output+"-hierarchical-controls.png");
            GraphLayout.SelectedIndex=0;checks["OrganicRestoresMotionPreference"]=ReduceMotion.IsEnabled&&ReduceMotion.IsChecked==true;
            RadialCenter.SelectedIndex=-1;selectedNode=null;GraphLayout.SelectedIndex=1;checks["RadialAutoChoosesRealDefaultWithoutSelection"]=RadialCenter.SelectedItem is string defaultCenter&&nodeButtons.ContainsKey(defaultCenter)&&appliedLayout=="Radial";
            GraphLayout.SelectedIndex=0;
            await QualifyViewportFit(checks,metrics,output);
            var realGraph=graph.Clone();var syntheticNodes=graph.GetProperty("nodes").EnumerateArray().Take(2).ToArray();string firstId=syntheticNodes[0].GetProperty("id").GetString()!,secondId=syntheticNodes[1].GetProperty("id").GetString()!;
            graph=JsonSerializer.SerializeToElement(new { snapshotSha256="GRAPH01-SYNTHETIC-MULTIEDGE-LOOP",nodes=syntheticNodes,edges=new[]{new {source=firstId,target=secondId,type="SYNTHETIC",props=new {test=1}},new {source=firstId,target=secondId,type="SYNTHETIC",props=new {test=2}},new {source=firstId,target=firstId,type="SYNTHETIC_LOOP",props=new {test=3}}}});
            returnedIds.Clear();CategoryFilter.SelectedIndex=0;GraphMode.SelectedIndex=0;layoutSnapshot=null;DrawGraph();checks["SyntheticParallelAndLoopMultiplicity"]=GraphCanvas.Children.OfType<Shape>().Count(x=>x.Tag is JsonElement)==3;
            var loopPath=GraphCanvas.Children.OfType<System.Windows.Shapes.Path>().Single(p=>p.Tag is JsonElement);var loopStart=graphPoints[firstId];var oldChildren=GraphCanvas.Children.Cast<UIElement>().ToArray();graphInteraction!.BeginDrag(firstId);graphInteraction.DragTo(loopStart+new Vector(90,40));
            checks["SelfLoopTracksDraggedNode"]=loopPath.RenderTransform is TranslateTransform shift&&Math.Abs(shift.X-90)<.01&&Math.Abs(shift.Y-40)<.01;
            var parallel=GraphCanvas.Children.OfType<Line>().ToArray();checks["ParallelEdgesRemainDistinct"]=parallel.Length==2&&(Math.Abs(parallel[0].X1-parallel[1].X1)>.01||Math.Abs(parallel[0].Y1-parallel[1].Y1)>.01);
            checks["SyntheticSceneReferencesPersist"]=oldChildren.SequenceEqual(GraphCanvas.Children.Cast<UIElement>());graphInteraction.EndDrag();StopDynamicGraph();graph=realGraph;
            metrics["environment"]=new{os=Environment.OSVersion.ToString(),runtime=Environment.Version.ToString(),logicalProcessors=Environment.ProcessorCount,dpi=VisualTreeHelper.GetDpi(this),windowsAnimations=SystemParameters.ClientAreaAnimation};
        }catch(Exception ex){failure=ex.ToString();}
        File.WriteAllText(output,JsonSerializer.Serialize(new{status=failure is null&&checks.Values.All(x=>x)?"PASS_LOCAL_DYNAMIC":"FAIL",checks,metrics,failure,notRun=new[]{"Ollama inference prohibited for this activity","Physical pointer dragging and capture-loss on real hardware","Actual presented FPS / GPU pipeline / independent accessibility and multi-monitor matrix"},scope="Offline UI harness against archived real Relate graph; no bridge or model operation; no gate promotion"},new JsonSerializerOptions{WriteIndented=true}));
    }
}
