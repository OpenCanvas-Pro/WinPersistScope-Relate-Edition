using System.IO;
using System.Text.Json;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Automation.Peers;
using System.Windows.Automation.Provider;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Shapes;
using System.Windows.Threading;
namespace RelatePreview;
public partial class MainWindow
{
    public async Task QualifyPriorityNavigator(string output,string input)
    {
        Directory.CreateDirectory(System.IO.Path.GetDirectoryName(output)!);var checks=new Dictionary<string,bool>();var states=new List<object>();string? failure=null;
        async Task Settle(){await Task.Delay(130);await Dispatcher.InvokeAsync(()=>{},DispatcherPriority.ContextIdle);UpdateLayout();RefreshLabelPlacement(true);}
        string State()=>JsonSerializer.Serialize(new{graph=graph.GetRawText(),root=exploration.Root,enabled=exploration.Enabled,grants=exploration.Expanded.OrderBy(x=>x,StringComparer.Ordinal),ids=nodeButtons.Keys.OrderBy(x=>x,StringComparer.Ordinal),ghosts=ghostNodes.Keys.OrderBy(x=>x,StringComparer.Ordinal),center=RadialCenter.SelectedItem,layout=GraphLayout.SelectedIndex,scope=GraphMode.SelectedIndex,category=CategoryFilter.SelectedItem});
        async Task Capture(string name){await Settle();states.Add(new{name,ids=visiblePriorityIds.ToArray(),current=currentPriorityId,index=PriorityIndex.Text,selectedNode,root=exploration.Root,depth=exploration.Depth,nodes=nodeButtons.Count,ghosts=ghostNodes.Count,layout=appliedLayout,window=WindowState.ToString(),camera=new{scale=GraphScale.ScaleX,x=GraphTranslate.X,y=GraphTranslate.Y},viewport=new{width=GraphViewport.ActualWidth,height=GraphViewport.ActualHeight},card=new{GuidanceSummary.ActualWidth,GuidanceSummary.ActualHeight},labels=AuditLabels(name)});await CapturePolish(output+"-"+name+".png");}
        void Click(Button button)=>button.RaiseEvent(new RoutedEventArgs(System.Windows.Controls.Primitives.ButtonBase.ClickEvent));
        bool Framed(string id)
        {
            var p=graphPoints[id];double scale=GraphScale.ScaleX;var bounds=new Rect(p.X*scale+GraphTranslate.X-(nodeButtons[id].Width/2+24)*scale,p.Y*scale+GraphTranslate.Y-(nodeButtons[id].Height/2+24)*scale,(nodeButtons[id].Width+48)*scale,(nodeButtons[id].Height+48)*scale);
            var viewport=new Rect(0,0,GraphViewport.ActualWidth,GraphViewport.ActualHeight);
            return viewport.Contains(bounds)&&new[]{GuidanceSummary,GraphToolbar}.Where(x=>x.IsVisible).All(x=>!bounds.IntersectsWith(x.TransformToAncestor((Visual)GraphCanvas.Parent).TransformBounds(new Rect(x.RenderSize))));
        }
        try
        {
            Width=1520;Height=960;ReduceMotion.IsChecked=true;LoadGuidanceVectorPreview(input);await Settle();string original=graph.GetRawText();
            checks["FullThreeUniqueVisiblePriorities"]=visiblePriorityIds.SequenceEqual(new[]{"ADV-CHECK-FALSE","ADV-CHECK-TRUE","E-0002"})&&GuidanceCount.Text.StartsWith("3 visible observations")&&visiblePriorityIds.All(nodeButtons.ContainsKey);
            checks["NoAutoSelectionOnOpening"]=selectedNode is null;
            await Capture("multiple-normal");
            SelectNode("ADV-CHECK-FALSE");string state=State();Click(PriorityPrevious);checks["FirstEndpointClamped"]=selectedNode=="ADV-CHECK-FALSE"&&!PriorityPrevious.IsEnabled&&State()==state;
            var nextPeer=new ButtonAutomationPeer(PriorityNext);var invoke=nextPeer.GetPattern(PatternInterface.Invoke) as IInvokeProvider;invoke!.Invoke();await Settle();
            checks["NativeAutomationInvokeSelectsNext"]=selectedNode=="ADV-CHECK-TRUE"&&currentPriorityId=="ADV-CHECK-TRUE"&&PriorityIndex.Text=="Priority 2 of 3";
            checks["KeyboardControlsAndAccessibleNames"]=new[]{PriorityPrevious,PriorityNext,PriorityFocus}.All(b=>b.IsTabStop&&b.Focusable&&!string.IsNullOrWhiteSpace(AutomationProperties.GetName(b)))&&invoke is not null;
            checks["InspectorRecordedNodeAndSelection"]=Properties.Text.Contains("ADV-CHECK-TRUE")&&Properties.Text.Contains("selection is not evidence")&&InspectorTabs.SelectedIndex==1&&nodeButtons["ADV-CHECK-TRUE"].BorderBrush==Brushes.Gold;
            Click(PriorityNext);Click(PriorityNext);checks["LastEndpointClamped"]=selectedNode=="E-0002"&&!PriorityNext.IsEnabled&&State()==state;
            for(int i=0;i<3;i++){Click(PriorityPrevious);Click(PriorityNext);}checks["RepeatedNavigationNoScopeMutation"]=State()==state;
            var edge=relationshipVisuals.First();edge.Shape.RaiseEvent(new MouseButtonEventArgs(Mouse.PrimaryDevice,0,MouseButton.Left){RoutedEvent=MouseLeftButtonDownEvent});checks["SetupRelationshipSelected"]=selectedRelationshipKey is not null;
            Click(PriorityPrevious);await Settle();checks["PriorityReplacesEdgeSelectionAndCard"]=selectedNode=="ADV-CHECK-TRUE"&&selectedRelationshipKey is null&&hoveredRelationship is null&&relationshipVisuals.All(v=>v.Label.Visibility==Visibility.Collapsed)&&Properties.Text.Contains("ADV-CHECK-TRUE")&&!Properties.Text.Contains("Selected relationship:");
            ClusterMode.SelectedIndex=1;
            for(int window=0;window<2;window++)for(int layout=0;layout<3;layout++)
            {
                WindowState=window==0?WindowState.Normal:WindowState.Maximized;GraphLayout.SelectedIndex=layout;RadialCenter.SelectedItem="ADV-HUB";await Settle();
                SelectNode("E-0002");state=State();var positions=graphPoints.ToDictionary(p=>p.Key,p=>p.Value);var scene=GraphCanvas.Children.Cast<UIElement>().ToArray();
                GraphTranslate.X+=230;GraphTranslate.Y-=110;GraphScale.ScaleX=GraphScale.ScaleY=.2;Click(PriorityFocus);await Settle();string key=$"Focus-{window}-{layout}";
                checks[key+"-FramedWithoutOverlays"]=Framed("E-0002");checks[key+"-LayoutCenterScopeUnchanged"]=State()==state;
                checks[key+"-WorldPointsAndSceneUnchanged"]=positions.All(p=>graphPoints[p.Key]==p.Value)&&scene.SequenceEqual(GraphCanvas.Children.Cast<UIElement>());
                checks[key+"-SensibleZoomAndNoAnimation"]=GraphScale.ScaleX>=.65&&GraphScale.ScaleX<=1.8&&!GraphScale.HasAnimatedProperties&&!GraphTranslate.HasAnimatedProperties;
                checks[key+"-ControlsInsideViewport"]=new Rect(0,0,GraphViewport.ActualWidth,GraphViewport.ActualHeight).Contains(GuidanceSummary.TransformToAncestor((Visual)GraphCanvas.Parent).TransformBounds(new Rect(GuidanceSummary.RenderSize)));
                await Capture(key);
            }
            WindowState=WindowState.Normal;GraphLayout.SelectedIndex=1;ClusterMode.SelectedIndex=0;CategoryFilter.SelectedItem="Source";await Settle();
            checks["ZeroPrioritiesDisabledExplicitState"]=visiblePriorityIds.Length==0&&currentPriorityId is null&&PriorityIndex.Text=="0 of 0"&&!PriorityPrevious.IsEnabled&&!PriorityNext.IsEnabled&&!PriorityFocus.IsEnabled&&GuidanceSummary.IsVisible;
            checks["HiddenPriorityInspectorCleared"]=selectedNode is null&&Properties.Text.Contains("left the displayed scope");
            state=State();Click(PriorityFocus);Click(PriorityNext);checks["ZeroActionsCannotChangeScope"]=State()==state;await Capture("zero-visible");
            CategoryFilter.SelectedItem="PersistenceEntry";await Settle();checks["OnePriorityUniqueAndBounded"]=visiblePriorityIds.SequenceEqual(new[]{"E-0002"})&&PriorityIndex.Text=="Priority 1 of 1"&&!PriorityPrevious.IsEnabled&&!PriorityNext.IsEnabled&&PriorityFocus.IsEnabled;Click(PriorityFocus);await Capture("one-visible");
            CategoryFilter.SelectedIndex=0;DrawGraph();SelectNode("E-0002");RadialCenter.SelectedItem="ADV-HUB";ProgressiveToggle.IsChecked=true;await Settle();
            state=State();Click(PriorityFocus);Click(PriorityNext);await Settle();checks["RootOnlyZeroHopStrictNoReveal"]=State()==state&&exploration.Depth==0&&visiblePriorityIds.SequenceEqual(new[]{"E-0002"})&&nodeButtons.Count==1&&ghostNodes.Count==8;await Capture("progressive-root-only");
            int hops=0;while(exploration.CanAdvance&&hops<10){ExploreNextClick(this,new RoutedEventArgs());await Settle();hops++;state=State();Click(PriorityFocus);checks["ExplicitHop-"+hops+"-NoImplicitReveal"]=State()==state&&visiblePriorityIds.SequenceEqual(new[]{"E-0002"});}
            checks["ExplicitReachabilityExhausted"]=hops==4&&nodeButtons.Count==28;await Capture("progressive-expanded");
            ExploreNodeChoice.SelectedItem="E-0002";ExploreCollapseClick(this,new RoutedEventArgs());await Settle();checks["CollapseReturnsToOneVisiblePriority"]=exploration.Depth==0&&visiblePriorityIds.SequenceEqual(new[]{"E-0002"})&&nodeButtons.Count==1;
            ProgressiveToggle.IsChecked=false;SelectNode("ADV-HUB");ProgressiveToggle.IsChecked=true;await Settle();checks["HiddenConflictGhostsAreNotPriorities"]=visiblePriorityIds.Length==0&&ghostNodes.Count==14;
            ExploreNextClick(this,new RoutedEventArgs());await Settle();checks["ExplicitConflictRevealUpdatesList"]=visiblePriorityIds.SequenceEqual(new[]{"ADV-CHECK-FALSE","ADV-CHECK-TRUE"});Click(PriorityNext);await Settle();checks["NavigatorDoesNotReroot"]=exploration.Root=="ADV-HUB"&&selectedNode=="ADV-CHECK-TRUE";await Capture("progressive-two-conflicts");
            ExploreNodeChoice.SelectedItem="ADV-HUB";ExploreCollapseClick(this,new RoutedEventArgs());await Settle();checks["HiddenCurrentInvalidatesDeterministically"]=visiblePriorityIds.Length==0&&currentPriorityId is null&&selectedNode is null&&!PriorityFocus.IsEnabled;await Capture("progressive-collapsed-zero");
            ProgressiveToggle.IsChecked=false;returnedIds.UnionWith(new[]{"E-0002","ADV-CHECK-FALSE"});GraphMode.SelectedIndex=1;await Settle();checks["FocusScopeBoundsNavigator"]=visiblePriorityIds.SequenceEqual(new[]{"ADV-CHECK-FALSE","E-0002"})&&nodeButtons.Count==2;state=State();Click(PriorityPrevious);Click(PriorityFocus);checks["FocusScopeNotBroadened"]=State()==state;
            GraphMode.SelectedIndex=0;returnedIds.Clear();await Settle();GraphLayout.SelectedIndex=1;SelectNode("E-0002");ReduceMotion.IsChecked=false;state=State();Click(PriorityFocus);await Settle();checks["MotionEnabledFocusStillInstantAndSemanticOnly"]=State()==state&&!GraphTranslate.HasAnimatedProperties&&!GraphScale.HasAnimatedProperties&&Framed("E-0002");ReduceMotion.IsChecked=true;
            Width=1360;Height=860;await Settle();Click(PriorityFocus);await Settle();checks["ResizeThenFocusFramesRealNode"]=Framed("E-0002");
            Width=1100;Height=740;await Settle();GraphScale.ScaleX=GraphScale.ScaleY=1.8;Click(PriorityFocus);await Settle();checks["NarrowViewportReducesZoomToAvoidCard"]=Framed("E-0002")&&GraphScale.ScaleX<1.8;
            checks["SnapshotAndRelationshipIdentitiesUnchanged"]=graph.GetRawText()==original&&relationshipVisuals.Count==47;
        }
        catch(Exception ex){failure=ex.ToString();checks["HarnessCompleted"]=false;}
        File.WriteAllText(output,JsonSerializer.Serialize(new{status=failure is null&&checks.Values.All(x=>x)?"PASS":"FAIL",checks,states,failure,notRun=new[]{"Physical keyboard/mouse and screen-reader review","Multi-monitor/DPI and large-graph performance","Fresh model/bridge investigation or evidence admission"},scope="Actual offline WPF. Programmatic native Button/Automation Invoke, camera and exploration assertions. Conflict and Focus ID contexts are constructed UI test vectors; no new admission."},new JsonSerializerOptions{WriteIndented=true}));
    }
}
