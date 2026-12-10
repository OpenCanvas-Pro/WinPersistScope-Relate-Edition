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
    public async Task QualifyGhostFrontier(string output,string input)
    {
        Directory.CreateDirectory(System.IO.Path.GetDirectoryName(output)!);
        var checks=new Dictionary<string,bool>();var states=new List<object>();string? failure=null;
        async Task Settle(){await Task.Delay(110);await Dispatcher.InvokeAsync(()=>{},DispatcherPriority.ContextIdle);UpdateLayout();RefreshLabelPlacement(true);}
        void Audit(string name)
        {
            var active=exploration.Visible();var eligible=exploration.Eligible.ToHashSet(StringComparer.Ordinal);
            var allEdges=graph.GetProperty("edges").EnumerateArray().ToArray();
            var expectedEdges=allEdges.Where(e=>eligible.Contains(e.GetProperty("source").GetString()!)&&eligible.Contains(e.GetProperty("target").GetString()!)
                &&active.Contains(e.GetProperty("source").GetString()!)!=active.Contains(e.GetProperty("target").GetString()!)).ToArray();
            var expected=expectedEdges.SelectMany(e=>new[]{e.GetProperty("source").GetString()!,e.GetProperty("target").GetString()!}).Where(id=>!active.Contains(id)).ToHashSet(StringComparer.Ordinal);
            if(!exploration.Enabled||exploration.Root is null){expected.Clear();expectedEdges=Array.Empty<JsonElement>();}
            checks[name+"-ExactFrontier"]=expected.SetEquals(ghostNodes.Keys)&&expected.SetEquals(ghostPoints.Keys);
            checks[name+"-OriginalDirectedEdges"]=ghostEdges.Select(e=>e.GetRawText()).SequenceEqual(expectedEdges.Select(e=>e.GetRawText()));
            checks[name+"-ActiveOnly"]=active.SetEquals(nodeButtons.Keys)&&active.SetEquals(graphPoints.Keys)&&active.SetEquals(graphLabels.Keys)&&!active.Overlaps(ghostPoints.Keys);
            int activeEdges=allEdges.Count(e=>active.Contains(e.GetProperty("source").GetString()!)&&active.Contains(e.GetProperty("target").GetString()!));
            checks[name+"-CountsExcludeGhosts"]=GraphCanvas.Children.OfType<Shape>().Count(s=>s.Tag is JsonElement)==activeEdges&&(!exploration.Enabled||exploration.Root is null||ExplorationNodes.Text==$"{active.Count}/{eligible.Count} nodes"&&ExplorationRelations.Text==$"{activeEdges}/{eligibleRelations} relations");
            checks[name+"-NoninteractiveUnlabeled"]=!ghostFrontierLayer.IsHitTestVisible&&!ghostFrontierLayer.Focusable&&ghostFrontierLayer.Children.OfType<Button>().Count()==0&&ghostFrontierLayer.Children.OfType<TextBlock>().Count()==0&&ghostNodes.Values.All(c=>!c.IsHitTestVisible&&!c.Focusable&&c.StrokeDashArray.Count>0&&c.Opacity<.8);
            checks[name+"-NoOutsideOrDisconnected"]=ghostNodes.Keys.All(id=>eligible.Contains(id)&&allEdges.Any(e=>(e.GetProperty("source").GetString()==id&&active.Contains(e.GetProperty("target").GetString()!))||(e.GetProperty("target").GetString()==id&&active.Contains(e.GetProperty("source").GetString()!))));
            checks[name+"-FiniteGeometry"]=ghostPoints.Values.All(p=>double.IsFinite(p.X)&&double.IsFinite(p.Y));
            checks[name+"-NoticeAndRemoval"]=GhostFrontierNotice.IsVisible==(ghostNodes.Count>0)&&(ghostNodes.Count>0?GraphCanvas.Children.Contains(ghostFrontierLayer):!GraphCanvas.Children.Contains(ghostFrontierLayer));
            states.Add(new{name,layout=appliedLayout,root=exploration.Root,depth=exploration.Depth,active=active.OrderBy(x=>x,StringComparer.Ordinal).ToArray(),ghost=ghostNodes.Keys.OrderBy(x=>x,StringComparer.Ordinal).ToArray(),activeEdges,ghostEdges=ghostEdges.Length,fullyHidden=eligible.Count-active.Count-ghostNodes.Count,eligible=eligible.Count,viewport=new{width=GraphViewport.ActualWidth,height=GraphViewport.ActualHeight},points=ghostPoints.Select(p=>new{id=p.Key,x=p.Value.X,y=p.Value.Y}).ToArray()});
        }
        async Task Capture(string name){await Settle();ResetGraph(this,new RoutedEventArgs());await Settle();Audit(name);await CapturePolish(output+"-"+name+".png");}
        try
        {
            Width=1520;Height=960;ReduceMotion.IsChecked=true;LoadDynamicPreview(input);await Settle();
            string original=graph.GetRawText(),receipt=lastRawReceipt;var returned=returnedIds.ToArray();var pointers=citedPointers.ToArray();
            await Capture("off");ProgressiveToggle.IsChecked=true;await Capture("no-root");
            GraphLayout.SelectedIndex=1;RadialCenter.SelectedItem="E-0000";ExploreNodeChoice.SelectedItem="E-0000";ExploreStartClick(this,new RoutedEventArgs());ExploreResetClick(this,new RoutedEventArgs());InspectorTabs.SelectedIndex=2;await Capture("radial-zero-hop");
            var firstGhost=ghostNodes.Keys.ToHashSet();checks["ZeroHopHasRealNeighbors"]=nodeButtons.Count==1&&firstGhost.Count==7;
            int fitBefore=viewportFitCount;ExploreNextClick(this,new RoutedEventArgs());await Settle();
            checks["ExpandPromotesOldFrontierOnly"]=firstGhost.All(nodeButtons.ContainsKey)&&!ghostNodes.Keys.Intersect(firstGhost).Any();checks["ExpansionAutomaticallyRefitsCamera"]=viewportFitCount>fitBefore;await Capture("radial-one-hop");
            ExploreNextClick(this,new RoutedEventArgs());await Capture("radial-two-hop");
            var state=JsonSerializer.Serialize(new{root=exploration.Root,depth=exploration.Depth,grants=exploration.Expanded.OrderBy(x=>x).ToArray(),visible=exploration.Visible().OrderBy(x=>x).ToArray()});
            var points=graphPoints.ToDictionary(p=>p.Key,p=>p.Value);var scene=GraphCanvas.Children.Cast<UIElement>().ToArray();
            var timer=Stopwatch.StartNew();for(int i=0;i<200;i++)foreach(var update in graphPositionUpdates)update();timer.Stop();
            checks["PersistentGeometryUpdates"]=scene.SequenceEqual(GraphCanvas.Children.Cast<UIElement>())&&points.All(p=>graphPoints[p.Key]==p.Value)&&state==JsonSerializer.Serialize(new{root=exploration.Root,depth=exploration.Depth,grants=exploration.Expanded.OrderBy(x=>x).ToArray(),visible=exploration.Visible().OrderBy(x=>x).ToArray()});
            states.Add(new{measurement="200 retained geometry update batches",elapsedMs=timer.Elapsed.TotalMilliseconds,meanMs=timer.Elapsed.TotalMilliseconds/200,notFps=true});
            checks["LocalGeometryUpdateBudget"]=timer.Elapsed.TotalMilliseconds/200<50;
            ExploreNodeChoice.SelectedItem="E-0000";ExploreCollapseClick(this,new RoutedEventArgs());await Capture("collapsed");checks["CollapseRestoresFrontier"]=nodeButtons.Count==1&&firstGhost.SetEquals(ghostNodes.Keys);
            ExploreNextClick(this,new RoutedEventArgs());ExploreNodeChoice.SelectedItem="TREF-0000";ExploreNeighborsClick(this,new RoutedEventArgs());await Capture("choice-expansion");
            for(int i=0;i<30&&exploration.CanAdvance;i++)ExploreNextClick(this,new RoutedEventArgs());await Capture("exhausted");checks["ExhaustionNoArtificialFrontier"]=ghostNodes.Count==0&&ExploreSummary.Text.Contains("No more reachable nodes")&&nodeButtons.Count<51;
            ExploreFullClick(this,new RoutedEventArgs());await Capture("full-scope");checks["FullScopeRestored"]=nodeButtons.Count==51&&ghostNodes.Count==0;
            foreach(int layout in new[]{0,1,2}) {
                GraphLayout.SelectedIndex=layout;RadialCenter.SelectedItem="E-0000";ExploreNodeChoice.SelectedItem="E-0000";ExploreStartClick(this,new RoutedEventArgs());await Capture("layout-"+layout);
                checks["SolverActiveOnly-"+layout]=layout!=0?graphInteraction is null:graphInteraction is not null&&graphPoints.Count==nodeButtons.Count;
                if(layout==0){ReduceMotion.IsChecked=false;await Settle();graphInteraction?.Step();Audit("organic-motion");ReduceMotion.IsChecked=true;}
                if(layout<2){string id=nodeButtons.Keys.OrderBy(x=>x).First();var before=graphPoints[id];BeginNodePointer(id,new Point(100,100),before);MoveNodePointer(new Point(125,112),before+new Vector(25,12),true);EndDraggedNode();await Settle();checks["ActiveDragWorks-"+layout]=(graphPoints[id]-before).Length>1;Audit("drag-"+layout);}
                SelectNode("E-0000");checks["SelectionUnchanged-"+layout]=selectedNode=="E-0000"&&Properties.Text.Contains("selection is not evidence");
            }
            SetGraphExpanded(true);await Capture("expanded");checks["ExpandedPreservesContextLayer"]=ghostFrontierLayer.IsDescendantOf(GraphCanvas)&&ReferenceEquals(GraphViewport.Parent,ExpandedGraphSlot);SetGraphExpanded(false);
            Width=1024;if(!sidebarCompact)ToggleSidebar(this,new RoutedEventArgs());await Capture("narrow");checks["ToolbarLabelsInspectorOperational"]=GraphToolbar.IsVisible&&Inspector.IsVisible&&graphLabels.Count==nodeButtons.Count&&ToolbarFit.IsEnabled;
            Width=1520;if(sidebarCompact)ToggleSidebar(this,new RoutedEventArgs());
            ExploreFullClick(this,new RoutedEventArgs());returnedIds.UnionWith(new[]{"E-0000","TREF-0000"});GraphMode.SelectedIndex=1;ExploreNodeChoice.SelectedItem="E-0000";ExploreStartClick(this,new RoutedEventArgs());ExploreResetClick(this,new RoutedEventArgs());await Capture("focus-zero");checks["FocusDoesNotLeak"]=ghostNodes.Keys.SequenceEqual(new[]{"TREF-0000"});
            CategoryFilter.SelectedItem="CheckObservation";await Capture("filtered");checks["ExcludedRootClearsFrontier"]=exploration.Root is null&&ghostNodes.Count==0;
            returnedIds.Clear();foreach(string id in returned)returnedIds.Add(id);GraphMode.SelectedIndex=0;CategoryFilter.SelectedIndex=0;ExploreFullClick(this,new RoutedEventArgs());
            ProgressiveToggle.IsChecked=true;ExploreNodeChoice.SelectedItem="ADV-ORPHAN";ExploreStartClick(this,new RoutedEventArgs());await Capture("isolated");checks["IsolatedNoFrontier"]=nodeButtons.Count==1&&ghostNodes.Count==0;
            checks["OriginalSnapshotReceiptAndEvidence"]=graph.GetRawText()==original&&lastRawReceipt==receipt&&returnedIds.SetEquals(returned)&&citedPointers.SetEquals(pointers);
            JsonElement Edge(string a,string b,string type)=>JsonSerializer.SerializeToElement(new{source=a,target=b,type,props=new{}});
            var fixtures=new[]{Edge("A","B","First"),Edge("A","B","Parallel"),Edge("B","A","Reverse"),Edge("A","A","Loop"),Edge("B","C","Beyond"),Edge("X","Y","Disconnected"),Edge("A","OUT","Excluded")};
            var projected=GhostFrontierProjection.Compute(true,"A",new HashSet<string>{"A"},new HashSet<string>{"A","B","C","X","Y"},fixtures);
            checks["PureParallelReverseLoopBoundary"]=projected.ids.SetEquals(new[]{"B"})&&projected.edges.Length==3&&projected.edges.Select(e=>e.GetRawText()).SequenceEqual(fixtures.Take(3).Select(e=>e.GetRawText()));
            checks["PureOffAndNoRootEmpty"]=GhostFrontierProjection.Compute(false,"A",new HashSet<string>{"A"},new HashSet<string>{"A","B"},fixtures).ids.Count==0&&GhostFrontierProjection.Compute(true,null,new HashSet<string>(),new HashSet<string>{"A","B"},fixtures).ids.Count==0;
            graph=JsonSerializer.SerializeToElement(new{snapshotSha256="GHOST-NEW-SNAPSHOT-CONTROL",nodes=graph.GetProperty("nodes"),edges=graph.GetProperty("edges")});DrawGraph();await Settle();checks["SnapshotInvalidatesFrontier"]=exploration.Root is null&&ghostNodes.Count==0;
        }
        catch(Exception ex){failure=ex.ToString();}
        File.WriteAllText(output,JsonSerializer.Serialize(new{suite="GRAPH-03-VISUAL-02",status=failure is null&&checks.Values.All(x=>x)?"PASS_LOCAL_GHOST_FRONTIER":"FAIL",checks,states,failure,notRun=new[]{"Physical input and human visual approval","Screen reader, multiple monitors and DPI matrix","Large production corpus performance; no FPS claim","Real Guided/Relate/Ollama calls; no gate promotion"}},new JsonSerializerOptions{WriteIndented=true}));
    }
}