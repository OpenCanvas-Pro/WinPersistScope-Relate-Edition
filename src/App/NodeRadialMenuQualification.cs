using System.IO;
using System.Text.Json;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Automation.Peers;
using System.Windows.Automation.Provider;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Threading;
namespace RelatePreview;
public partial class MainWindow
{
    public async Task QualifyNodeMenu(string output,string input)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(output)!);var checks=new Dictionary<string,bool>();var states=new List<object>();string? failure=null;
        async Task Settle(){await Task.Delay(150);await Dispatcher.InvokeAsync(()=>{},DispatcherPriority.ContextIdle);UpdateLayout();RefreshLabelPlacement(true);}
        string State()=>JsonSerializer.Serialize(new{raw=graph.GetRawText(),selectedNode,edge=selectedRelationshipKey,properties=Properties.Text,root=exploration.Root,enabled=exploration.Enabled,grants=exploration.Expanded.OrderBy(x=>x),visible=nodeButtons.Keys.OrderBy(x=>x),center=RadialCenter.SelectedItem,layout=GraphLayout.SelectedIndex});
        void Right(UIElement element)=>element.RaiseEvent(new MouseButtonEventArgs(Mouse.PrimaryDevice,Environment.TickCount,MouseButton.Right){RoutedEvent=Mouse.PreviewMouseDownEvent});
        void Click(Button button)=>button.RaiseEvent(new RoutedEventArgs(System.Windows.Controls.Primitives.ButtonBase.ClickEvent));
        async Task Capture(string name){await Settle();states.Add(new{name,target=nodeMenuContext?.Id,bounds=NodeMenuExclusion().ToString(),nodeMenuLeader.Visibility,root=exploration.Root,depth=exploration.Depth,nodes=nodeButtons.Count,ghosts=ghostNodes.Count,selectedNode,layout=GraphLayout.SelectedIndex,background=graphBackgroundIndex,window=WindowState.ToString()});await CapturePolish(output+"-"+name+".png");}
        try
        {
            Width=1520;Height=960;ReduceMotion.IsChecked=true;LoadGuidanceVectorPreview(input);await Settle();string original=graph.GetRawText();
            SelectNode("E-0002");string state=State();Right(nodeButtons["E-0000"]);await Settle();
            checks["RightOpensActualTargetWithoutSelectionInspectorScopeChanges"]=nodeMenuContext?.Id=="E-0000"&&State()==state&&!GraphCanvas.IsMouseCaptured;
            Right(nodeButtons["ADV-CHECK-FALSE"]);checks["RightRetargetsWithoutSelecting"]=nodeMenuContext?.Id=="ADV-CHECK-FALSE"&&State()==state;
            Right(GraphCanvas);checks["RightEmptyClosesWithoutCapture"]=nodeMenuContext is null&&!GraphCanvas.IsMouseCaptured;
            var node=nodeButtons["E-0002"];node.Focus();checks["ShiftF10FocusedRealNode"]=TryOpenNodeMenuKey(node,Key.F10,ModifierKeys.Shift)&&nodeMenuRoot.IsKeyboardFocusWithin;
            checks["FiveNativeNamedFocusableButtons"]=nodeMenuButtons.Count==5&&nodeMenuButtons.Values.All(b=>b.Focusable&&b.IsTabStop&&!string.IsNullOrWhiteSpace(AutomationProperties.GetName(b)));
            nodeMenuButtons["focus"].RaiseEvent(new KeyEventArgs(Keyboard.PrimaryDevice,PresentationSource.FromVisual(this)!,0,Key.Right){RoutedEvent=Keyboard.PreviewKeyDownEvent});checks["ArrowKeyboardNavigation"]=nodeMenuButtons["connections"].IsKeyboardFocused;
            nodeMenuButtons["connections"].RaiseEvent(new KeyEventArgs(Keyboard.PrimaryDevice,PresentationSource.FromVisual(this)!,0,Key.Escape){RoutedEvent=Keyboard.PreviewKeyDownEvent});checks["EscapeClosesRestoresNodeFocus"]=nodeMenuContext is null&&node.IsKeyboardFocused;
            checks["AppsKeyOpens"]=TryOpenNodeMenuKey(node,Key.Apps,ModifierKeys.None);CloseNodeMenu();
            OpenNodeMenu("E-0000",false);var edge=relationshipVisuals.First();edge.Shape.RaiseEvent(new MouseButtonEventArgs(Mouse.PrimaryDevice,0,MouseButton.Left){RoutedEvent=MouseLeftButtonDownEvent});
            state=State();OpenNodeMenu("E-0000",false);checks["OpeningPreservesSelectedRelationship"]=State()==state&&selectedRelationshipKey==edge.Key;
            var world=graphPoints.ToDictionary(p=>p.Key,p=>p.Value);ExecuteNodeMenuAction("focus");await Settle();checks["FocusCameraOnlyPreservesEdgeInspectorWorldCenterLayoutScope"]=State()==state&&world.All(p=>graphPoints[p.Key]==p.Value)&&nodeMenuContext is null&&!GraphTranslate.HasAnimatedProperties;
            for(int layout=0;layout<3;layout++)
            {
                GraphLayout.SelectedIndex=layout;await Settle();SelectNode("E-0002");FocusVisibleGraphNode("E-0002");await Settle();
                foreach(var pair in new[]{(id:"E-0000",color:0,label:"regular"),(id:"E-0002",color:1,label:"review"),(id:"ADV-CHECK-FALSE",color:2,label:"conflict")})
                {
                    ChooseGraphBackground(pair.color);FocusVisibleGraphNode(pair.id);await Settle();state=State();Right(nodeButtons[pair.id]);await Settle();
                    checks[$"{layout}-{pair.label}-PresentationOnly"]=nodeMenuContext?.Id==pair.id&&State()==state&&nodeMenuRoot.Visibility==Visibility.Visible&&!nodeMenuButtons["collapse"].IsEnabled&&nodeMenuButtons["expand"].IsEnabled;
                    checks[$"{layout}-{pair.label}-InsideViewport"]=new Rect(0,0,GraphViewport.ActualWidth,GraphViewport.ActualHeight).Contains(NodeMenuExclusion());
                    var center=nodeMenuRoot.TransformToAncestor(GraphViewport).Transform(new Point(120,120));var hit=GraphViewport.InputHitTest(center) as DependencyObject;
                    checks[$"{layout}-{pair.label}-HoleDoesNotInterceptNode"]=RealNodeAncestor(hit)?.Tag as string==pair.id;
                    await Capture($"{layout}-{pair.label}");CloseNodeMenu();
                }
                OpenNodeMenu("E-0002",false);await Settle();double previousScale=GraphScale.ScaleX;double size=NodeMenuExclusion().Width;GraphScale.ScaleX=GraphScale.ScaleY=.25;GraphTranslate.X+=30;UpdateGraphLabels();await Settle();checks[$"{layout}-PanZoomMenuScalesWithGraph"]=Math.Abs(NodeMenuExclusion().Width-size*.25/previousScale)<.01&&nodeMenuContext?.Id=="E-0002";
                foreach(var corner in new[]{new Point(5,5),new Point(GraphViewport.ActualWidth-5,5),new Point(5,GraphViewport.ActualHeight-5),new Point(GraphViewport.ActualWidth-5,GraphViewport.ActualHeight-5)})
                {
                    var p=graphPoints["E-0002"];GraphTranslate.X=corner.X-p.X*GraphScale.ScaleX;GraphTranslate.Y=corner.Y-p.Y*GraphScale.ScaleY;UpdateGraphLabels();await Settle();checks[$"{layout}-Boundary-{corner}"]=new Rect(0,0,GraphViewport.ActualWidth,GraphViewport.ActualHeight).Contains(NodeMenuExclusion())&&nodeMenuLeader.Visibility==Visibility.Visible;
                }
                if(layout==1)await Capture("boundary-repositioned");
                DrawGraph();checks[$"{layout}-RebuildInvalidates"]=nodeMenuContext is null;
            }
            GraphLayout.SelectedIndex=1;await Settle();OpenNodeMenu("E-0002",false);CategoryFilter.SelectedItem="Source";await Settle();checks["FilterClosesMenu"]=nodeMenuContext is null;CategoryFilter.SelectedIndex=0;await Settle();
            OpenNodeMenu("E-0002",false);GraphLayout.SelectedIndex=0;await Settle();checks["LayoutClosesMenu"]=nodeMenuContext is null;
            for(int layout=0;layout<2;layout++)
            {
                GraphLayout.SelectedIndex=layout;await Settle();var p=graphPoints["E-0002"];OpenNodeMenu("E-0002",false);BeginNodePointer("E-0002",new Point(50,50),graphPoints["E-0002"]);checks[$"{layout}-DragStartsClosesMenu"]=nodeMenuContext is null;MoveNodePointer(new Point(90,80),p+new Vector(40,30),true);EndDraggedNode(false);checks[$"{layout}-LeftDragMovesActualNode"]=graphPoints["E-0002"]!=p;
                BeginNodePointer("E-0002",new Point(50,50),graphPoints["E-0002"]);EndDraggedNode(true);checks[$"{layout}-LeftClickSelectsInspectorNoMenu"]=selectedNode=="E-0002"&&InspectorTabs.SelectedIndex==1&&nodeMenuContext is null;
            }
            GraphLayout.SelectedIndex=1;await Settle();OpenNodeMenu("E-0002",false);ExecuteNodeMenuAction("connections");await Settle();
            var actual=relationshipVisuals.Where(v=>v.Record.GetProperty("source").GetString()=="E-0002"||v.Record.GetProperty("target").GetString()=="E-0002").ToArray();
            checks["ConnectionsShowsOnlyStoredVisibleRecords"]=selectedNode=="E-0002"&&PropertyFields.Children.OfType<Button>().Count()==actual.Length&&Properties.Text.Contains("Visible incoming: "+actual.Count(v=>v.Record.GetProperty("target").GetString()=="E-0002"))&&Properties.Text.Contains("Visible outgoing: "+actual.Count(v=>v.Record.GetProperty("source").GetString()=="E-0002"));
            await Capture("connections-visible");Click(PropertyFields.Children.OfType<Button>().First());checks["ConnectionButtonReusesRelationshipInspectorSelection"]=selectedRelationshipKey==actual[0].Key&&Properties.Text.Contains(actual[0].Record.GetProperty("type").GetString()!);
            SelectNode("E-0000");OpenNodeMenu("E-0002",false);ExecuteNodeMenuAction("expand");await Settle();checks["StartHereExplicitRootOnlyZeroHopCenterSync"]=exploration.Enabled&&exploration.Root=="E-0002"&&exploration.Depth==0&&nodeButtons.Count==1&&ghostNodes.Count==8&&(string?)RadialCenter.SelectedItem=="E-0002";OpenNodeMenu("E-0002",false);await Capture("zero-hop");
            checks["GhostCannotOpenMenu"]=!OpenNodeMenu(ghostNodes.Keys.First(),false)&&ghostNodes.Values.All(g=>!g.IsHitTestVisible);
            OpenNodeMenu("E-0002",false);checks["RootOnlyCollapseDisabledWithExplanation"]=!nodeMenuButtons["collapse"].IsEnabled&&nodeMenuButtons["collapse"].ToolTip.ToString()!.Contains("unavailable");ExecuteNodeMenuAction("connections");checks["EmptyPartialScopeExplicitNotSourceAbsence"]=Properties.Text.Contains("Partial scope")&&Properties.Text.Contains("No relationships are visible")&&PropertyFields.Children.OfType<Button>().Count()==0&&nodeButtons.Count==1;
            OpenNodeMenu("E-0002",false);var peer=new ButtonAutomationPeer(nodeMenuButtons["expand"]);((IInvokeProvider)peer.GetPattern(PatternInterface.Invoke)).Invoke();await Settle();checks["NativeAutomationExpandOneExplicitNeighborGrant"]=exploration.Root=="E-0002"&&exploration.Expanded.SetEquals(new[]{"E-0002"})&&nodeButtons.Count==9;OpenNodeMenu("E-0002",false);checks["ExpandedRootCollapseEnabledExpandDisabled"]=nodeMenuButtons["collapse"].IsEnabled&&!nodeMenuButtons["expand"].IsEnabled;await Capture("expanded");
            string branch=nodeButtons.Keys.First(id=>id!="E-0002"&&exploration.HiddenNeighbors(id,exploration.Visible())>0);OpenNodeMenu(branch,false);ExecuteNodeMenuAction("expand");await Settle();checks["ExpandOtherNodePreservesRootAndExistingGrant"]=exploration.Root=="E-0002"&&exploration.Expanded.Contains("E-0002")&&exploration.Expanded.Contains(branch);OpenNodeMenu(branch,false);ExecuteNodeMenuAction("collapse");await Settle();checks["CollapseTargetPreservesOtherGrant"]=exploration.Expanded.SetEquals(new[]{"E-0002"})&&nodeButtons.Count==9;
            OpenNodeMenu("E-0002",false);ExecuteNodeMenuAction("collapse");await Settle();checks["CollapseRootExpansionReturnsZeroHop"]=nodeButtons.Count==1&&exploration.Root=="E-0002"&&exploration.Depth==0;
            OpenNodeMenu("E-0002",false);checks["FullGraphEnabledAtZeroHops"]=nodeMenuButtons["full"].IsEnabled;await Capture("five-actions-zero-hop");
            var fullPeer=new ButtonAutomationPeer(nodeMenuButtons["full"]);((IInvokeProvider)fullPeer.GetPattern(PatternInterface.Invoke)).Invoke();await Settle();
            checks["FullGraphNativeInvokeExitsProgressiveRestoresAllEligibleNodes"]=ProgressiveToggle.IsChecked==false&&!exploration.Enabled&&nodeButtons.Count==51&&relationshipVisuals.Count==47&&ghostNodes.Count==0&&nodeMenuContext is null;
            OpenNodeMenu("E-0002",false);checks["FullGraphDisabledWhenAlreadyFull"]=!nodeMenuButtons["full"].IsEnabled&&!ExecuteNodeMenuAction("full");await Capture("five-actions-full-graph");CloseNodeMenu();
            CategoryFilter.SelectedItem="PersistenceEntry";await Settle();OpenNodeMenu("E-0002",false);ExecuteNodeMenuAction("expand");await Settle();string beforeFullRaw=graph.GetRawText();var beforeFullCenter=RadialCenter.SelectedItem;int beforeFullLayout=GraphLayout.SelectedIndex;
            OpenNodeMenu("E-0002",false);ExecuteNodeMenuAction("full");await Settle();
            checks["FullGraphPreservesCategoryLayoutCenterAndStoredRecords"]=CategoryFilter.SelectedItem as string=="PersistenceEntry"&&nodeButtons.Count==3&&GraphLayout.SelectedIndex==beforeFullLayout&&Equals(RadialCenter.SelectedItem,beforeFullCenter)&&graph.GetRawText()==beforeFullRaw;
            CategoryFilter.SelectedIndex=0;await Settle();OpenNodeMenu("E-0002",false);ExecuteNodeMenuAction("expand");await Settle();
            OpenNodeMenu("E-0002",false);ExecuteNodeMenuAction("expand");await Settle();checks["SetupExpandedBeforeFullGraph"]=nodeButtons.Count==9;
            OpenNodeMenu("E-0002",false);ExecuteNodeMenuAction("full");await Settle();checks["FullGraphWorksAfterExplicitExpansion"]=nodeButtons.Count==51&&!exploration.Enabled&&exploration.Expanded.Count==0;
            OpenNodeMenu("E-0002",false);ExecuteNodeMenuAction("expand");await Settle();
            OpenNodeMenu("E-0002",false);var saved=graph;using(var doc=JsonDocument.Parse(original.Replace("\"E-0000\"","\"REPLACED-UI-VECTOR\"")))graph=doc.RootElement.Clone();checks["SameClaimedSnapshotChangedBytesFailsClosed"]=!ExecuteNodeMenuAction("expand")&&nodeMenuContext is null;graph=saved;
            OpenNodeMenu("E-0002",false);exploration.Expand("E-0002");checks["StaleScopeCommandFailsClosed"]=!ExecuteNodeMenuAction("expand")&&nodeMenuContext is null;DrawGraph();await Settle();
            ProgressiveToggle.IsChecked=false;await Settle();OpenNodeMenu("E-0002",false);WindowState=WindowState.Minimized;await Settle();checks["MinimizeClosesMenu"]=nodeMenuContext is null;WindowState=WindowState.Maximized;await Settle();ChooseGraphBackground(2);FocusVisibleGraphNode("ADV-CHECK-FALSE");OpenNodeMenu("ADV-CHECK-FALSE",true);await Capture("maximized-conflict");
            CloseNodeMenu();Click(PriorityNext);checks["PriorityNavigatorStillSelectsRealVisibleNode"]=selectedNode is not null&&nodeButtons.ContainsKey(selectedNode)&&visiblePriorityIds.Contains(selectedNode);
            checks["ReduceMotionStillPausesPhysicsOnly"]=ReduceMotion.IsChecked==true&&nodeButtons["ADV-CHECK-FALSE"].Background==FindResource("GuidanceConflictBody");
            OpenNodeMenu("E-0002",false);GraphToolbar.RaiseEvent(new MouseButtonEventArgs(Mouse.PrimaryDevice,0,MouseButton.Left){RoutedEvent=Mouse.PreviewMouseDownEvent});checks["OutsideClickClosesWithoutConsumingCommand"]=nodeMenuContext is null;
            OpenNodeMenu("E-0002",false);GraphScale.ScaleX=GraphScale.ScaleY=4;UpdateGraphLabels();await Settle();checks["HighZoomMenuFitsViewportAndContainsTargetBody"]=new Rect(0,0,GraphViewport.ActualWidth,GraphViewport.ActualHeight).Contains(NodeMenuExclusion())&&((ScaleTransform)nodeMenuRoot.RenderTransform).ScaleX*60>=nodeButtons["E-0002"].Width*GraphScale.ScaleX/2;
            foreach(double zoom in new[]{.08,.25,1d,2d,4d})
            {
                GraphScale.ScaleX=GraphScale.ScaleY=zoom;var worldPoint=graphPoints["E-0002"];double fit=Math.Min((nodeButtons["E-0002"].Width/2+16)/60*zoom,Math.Min((GraphViewport.ActualWidth-16)/240,(GraphViewport.ActualHeight-16)/268));
                var center=new Point(GraphViewport.ActualWidth/2,8+120*fit+(GraphViewport.ActualHeight-16-268*fit)/2);
                GraphTranslate.X=center.X-worldPoint.X*zoom;GraphTranslate.Y=center.Y-worldPoint.Y*zoom;UpdateGraphLabels();await Settle();
                var actualCenter=nodeMenuRoot.TransformToAncestor((Visual)GraphCanvas.Parent).Transform(new Point(120,120));
                states.Add(new{name="zoom-measure-"+zoom,expected=center,actual=actualCenter,error=(actualCenter-center).Length,expectedScale=fit,actualScale=((ScaleTransform)nodeMenuRoot.RenderTransform).ScaleX});
                checks["Zoom-"+zoom+"-CenteredAndProportional"]=Math.Abs(((ScaleTransform)nodeMenuRoot.RenderTransform).ScaleX-fit)<.001&&(actualCenter-center).Length<1.5&&nodeMenuLeader.Visibility==Visibility.Collapsed;
                await Capture("zoom-"+zoom.ToString(System.Globalization.CultureInfo.InvariantCulture));
            }
            CloseNodeMenu();GraphLayout.SelectedIndex=0;await Settle();ReduceMotion.IsChecked=false;OpenNodeMenu("E-0002",false);await Task.Delay(500);await Settle();var moving=graphPoints["E-0002"];var linked=nodeMenuLeader.X1;states.Add(new{name="motion-measure",target=nodeMenuContext?.Id,linked,expected=moving.X*GraphScale.ScaleX+GraphTranslate.X,scale=GraphScale.ScaleX,scope=NodeMenuScope()});checks["OrganicMotionMenuTracksActualNode"]=Math.Abs(linked-(moving.X*GraphScale.ScaleX+GraphTranslate.X))<.01&&nodeMenuContext?.Id=="E-0002";ReduceMotion.IsChecked=true;CloseNodeMenu();
            checks["OriginalSnapshotTopologyAndIdentitiesUnchanged"]=graph.GetRawText()==original&&nodeButtons.Count==51&&relationshipVisuals.Count==47;
            // Supplemental directed multigraph is a UI-only fixture, never admitted evidence.
            ClearGuidanceContext();graph=JsonSerializer.SerializeToElement(new{snapshotSha256="GRAPH04-MULTIGRAPH-UI-TEST",nodes=new[]{"A","B","C"}.Select(id=>new{id,labels=new[]{"Fixture"},props=new{name=id}}),edges=new[]{("A","B","ONE"),("A","B","TWO"),("B","A","BACK"),("A","A","LOOP")}.Select(e=>new{source=e.Item1,target=e.Item2,type=e.Item3,props=new{}})});
            RadialCenter.ItemsSource=new[]{"A","B","C"};RadialCenter.SelectedItem="A";layoutSnapshot=null;DrawGraph();await Settle();string fixture=graph.GetRawText();ShowNodeConnections("A");
            checks["ConnectionsPreservesParallelReciprocalSelfLoopRecords"]=PropertyFields.Children.OfType<Button>().Count()==4&&Properties.Text.Contains("Visible incoming: 2 · Visible outgoing: 3");
            var oldButton=PropertyFields.Children.OfType<Button>().First();ShowNodeConnections("C");checks["DisconnectedVisibleEmptyDoesNotAssertSourceAbsence"]=PropertyFields.Children.OfType<Button>().Count()==0&&Properties.Text.Contains("does not imply no relationships exist");
            ShowNodeConnections("A");DrawGraph();checks["ConnectionViewInvalidatedOnRebuild"]=!showingNodeConnections&&Properties.Text.Contains("invalidated");await Settle();GraphMode.SelectedIndex=1;await Settle();string guarded=Properties.Text;Click(oldButton);checks["OldConnectionButtonCannotActAfterScopeChanges"]=Properties.Text==guarded;
            checks["SupplementalGraphUnchanged"]=graph.GetRawText()==fixture;
        }
        catch(Exception ex){failure=ex.ToString();checks["HarnessCompleted"]=false;}
        File.WriteAllText(output,JsonSerializer.Serialize(new{status=failure is null&&checks.Values.All(x=>x)?"PASS":"FAIL",checks,states,failure,notRun=new[]{"Physical mouse/keyboard, screen reader and maintainer visual approval","Multi-monitor DPI, tiny viewport, very large graphs and prolonged physics","Fresh bridge/model/database execution and evidence admission"},scope="Actual offline WPF. Routed events, native Automation Invoke, geometry hit tests and UI state assertions. Constructed conflict vector is not fresh evidence."},new JsonSerializerOptions{WriteIndented=true}));
    }
}
