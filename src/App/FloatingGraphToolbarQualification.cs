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
    public async Task QualifyToolbar(string output,string input,string? receiptInput)
    {
        var checks=new Dictionary<string,bool>();var matrix=new List<object>();string? failure=null;
        Directory.CreateDirectory(System.IO.Path.GetDirectoryName(output)!);
        Button[] buttons={ToolbarZoomIn,ToolbarZoomOut,ToolbarFit,ToolbarResetLayout,ToolbarExpand};
        async Task Settle(){await Task.Delay(45);await Dispatcher.InvokeAsync(()=>{},DispatcherPriority.ContextIdle);}
        async Task Invoke(Button b){var peer=UIElementAutomationPeer.CreatePeerForElement(b)??new ButtonAutomationPeer(b);((IInvokeProvider)peer.GetPattern(PatternInterface.Invoke)).Invoke();await Settle();}
        Rect Bounds()=>GraphToolbar.TransformToAncestor(GraphViewport).TransformBounds(new Rect(GraphToolbar.RenderSize));
        bool InsideViewport(){var b=Bounds();return b.Left>=0&&b.Top>=0&&b.Right<=GraphViewport.ActualWidth+.1&&b.Bottom<=GraphViewport.ActualHeight+.1&&b.Width>=50&&b.Height>=50&&buttons.All(button=>button.ActualWidth>=40&&button.ActualHeight>=40);}
        bool FixedAtCorner(){var b=Bounds();return Math.Abs(GraphViewport.ActualWidth-b.Right-17)<1&&Math.Abs(GraphViewport.ActualHeight-b.Bottom-17)<1;}
        bool Same(Point a,Point b)=>(a-b).Length<.01;
        try
        {
            Tabs.SelectedIndex=2;UpdateLayout();await Settle();
            checks["EmptyGraphDisablesAllActions"]=!GraphToolbar.IsEnabled&&buttons.All(b=>!b.IsEnabled);
            checks["EmptyGraphToolbarVisibleAndContained"]=GraphToolbar.IsVisible&&InsideViewport()&&FixedAtCorner();
            await CapturePolish(output+"-empty.png");
            checks["FiveAccessibleNativeButtons"]=buttons.All(b=>b.Focusable&&b.ActualWidth>=40&&b.ActualHeight>=40&&!string.IsNullOrWhiteSpace(AutomationProperties.GetName(b))&&b.ToolTip is string);
            checks["ToolbarOutsideGraphTransform"]=ReferenceEquals(GraphToolbar.Parent,GraphCanvas.Parent)&&!GraphCanvas.IsAncestorOf(GraphToolbar)&&GraphToolbar.RenderTransform.Value.IsIdentity;
            checks["UpperCameraControlsNotDuplicated"]=Descendants(Tabs).OfType<Button>().Where(b=>b.Content is string text&&new[]{"+","−","Fit to View","Reset Layout"}.Contains(text)).Count()==0;
            using var doc=JsonDocument.Parse(File.ReadAllBytes(input));graph=doc.RootElement.GetProperty("graph").Clone();string graphOriginal=graph.GetRawText();
            if(receiptInput is not null)lastRawReceipt=File.ReadAllText(receiptInput);string receiptOriginal=lastRawReceipt;
            RadialCenter.ItemsSource=graph.GetProperty("nodes").EnumerateArray().Select(n=>n.GetProperty("id").GetString()!).OrderBy(x=>x,StringComparer.Ordinal).ToArray();
            CategoryFilter.ItemsSource=new[]{"All categories"}.Concat(graph.GetProperty("nodes").EnumerateArray().SelectMany(n=>n.GetProperty("labels").EnumerateArray().Select(x=>x.GetString()!)).Distinct()).ToArray();CategoryFilter.SelectedIndex=0;
            ReduceMotion.IsChecked=true;DrawGraph();UpdateSessionCards();await Settle();ResetGraph(this,new RoutedEventArgs());
            checks["LoadedGraphEnablesActions"]=GraphToolbar.IsEnabled&&buttons.All(b=>b.IsEnabled);
            checks["Corpus51Nodes47Relationships"]=nodeButtons.Count==51&&graph.GetProperty("edges").GetArrayLength()==47;
            var references=GraphCanvas.Children.Cast<UIElement>().ToArray();var points=graphPoints.ToDictionary(x=>x.Key,x=>x.Value);var controller=graphInteraction;
            Point CenterWorld()=>new((GraphViewport.ActualWidth/2-GraphTranslate.X)/GraphScale.ScaleX,(GraphViewport.ActualHeight/2-GraphTranslate.Y)/GraphScale.ScaleY);
            var worldCenter=CenterWorld();double old=GraphScale.ScaleX;await Invoke(ToolbarZoomIn);checks["ZoomInUsesExistingFactorAndCenter"]=Math.Abs(GraphScale.ScaleX-old*1.2)<.001&&Same(worldCenter,CenterWorld());
            await Invoke(ToolbarZoomOut);checks["ZoomOutReversesZoomAroundSameCenter"]=Math.Abs(GraphScale.ScaleX-old)<.001&&Same(worldCenter,CenterWorld());
            GraphScale.ScaleX=GraphScale.ScaleY=4;await Invoke(ToolbarZoomIn);checks["ZoomUpperLimitPreserved"]=GraphScale.ScaleX==4;
            GraphScale.ScaleX=GraphScale.ScaleY=.08;await Invoke(ToolbarZoomOut);checks["ZoomLowerLimitPreserved"]=GraphScale.ScaleX==.08;
            var fixedBefore=Bounds();GraphTranslate.X+=175;GraphTranslate.Y-=92;await Invoke(ToolbarZoomIn);checks["ToolbarFixedDuringPanAndZoom"]=fixedBefore==Bounds()&&FixedAtCorner();
            ResetGraph(this,new RoutedEventArgs());var expected=(GraphScale.ScaleX,GraphTranslate.X,GraphTranslate.Y);GraphTranslate.X+=50;GraphTranslate.Y+=70;await Invoke(ToolbarFit);checks["FitInvokesExistingCameraOperation"]=expected==(GraphScale.ScaleX,GraphTranslate.X,GraphTranslate.Y);
            checks["ZoomAndFitKeepPositionsVisualsAndController"]=points.All(x=>Same(x.Value,graphPoints[x.Key]))&&references.SequenceEqual(GraphCanvas.Children.Cast<UIElement>())&&ReferenceEquals(controller,graphInteraction);
            checks["ZoomAndFitKeepSnapshotAndReceipt"]=graphOriginal==graph.GetRawText()&&receiptOriginal==lastRawReceipt;
            int downCalls=graphPointerDownCalls;GraphToolbar.RaiseEvent(new MouseButtonEventArgs(Mouse.PrimaryDevice,Environment.TickCount,MouseButton.Left){RoutedEvent=Mouse.PreviewMouseDownEvent});
            await Invoke(ToolbarFit);checks["ToolbarInputDoesNotStartPanOrNodeDrag"]=pan is null&&dragNode is null&&graphPointerDownCalls==downCalls;
            Keyboard.Focus(ToolbarZoomIn);checks["KeyboardFocusVisibleTriggerPresent"]=ToolbarZoomIn.IsKeyboardFocused&&((Border)ToolbarZoomIn.Template.FindName("Surface",ToolbarZoomIn)).BorderBrush==FindResource("Mint");
            ToolbarZoomIn.MoveFocus(new TraversalRequest(FocusNavigationDirection.Next));checks["TabMovesBetweenActions"]=ToolbarZoomOut.IsKeyboardFocused;
            double beforeEnter=GraphScale.ScaleX;ToolbarZoomIn.Focus();ToolbarZoomIn.RaiseEvent(new KeyEventArgs(Keyboard.PrimaryDevice,PresentationSource.FromVisual(this),Environment.TickCount,Key.Enter){RoutedEvent=Keyboard.KeyDownEvent});await Settle();checks["EnterActivatesNativeButton"]=GraphScale.ScaleX>beforeEnter;
            double beforeSpace=GraphScale.ScaleX;ToolbarZoomOut.Focus();ToolbarZoomOut.RaiseEvent(new KeyEventArgs(Keyboard.PrimaryDevice,PresentationSource.FromVisual(this),Environment.TickCount,Key.Space){RoutedEvent=Keyboard.KeyDownEvent});ToolbarZoomOut.RaiseEvent(new KeyEventArgs(Keyboard.PrimaryDevice,PresentationSource.FromVisual(this),Environment.TickCount,Key.Space){RoutedEvent=Keyboard.KeyUpEvent});await Settle();checks["SpaceActivatesNativeButton"]=GraphScale.ScaleX<beforeSpace;
            ToolbarResetLayout.Focus();await Invoke(ToolbarResetLayout);checks["ResetKeepsToolbarKeyboardFocus"]=ToolbarResetLayout.IsKeyboardFocused;
            GraphMode.SelectedIndex=1;await Settle();checks["EmptyVisibleScopeDisablesActions"]=!GraphToolbar.IsEnabled&&nodeButtons.Count==0;GraphMode.SelectedIndex=0;await Settle();checks["RestoredVisibleScopeEnablesActions"]=GraphToolbar.IsEnabled;
            foreach(int mode in new[]{0,1,2})
            {
                RadialCenter.SelectedItem="E-0001";GraphLayout.SelectedIndex=mode;ReduceMotion.IsChecked=mode!=2;DrawGraph();await Settle();await Invoke(ToolbarResetLayout);var canonical=graphPoints.ToDictionary(x=>x.Key,x=>x.Value);SelectNode("E-0001");
                if(mode!=2){var start=graphPoints["E-0001"];BeginNodePointer("E-0001",new Point(100,100),start);MoveNodePointer(new Point(140,120),start+new Vector(40,20),true);EndDraggedNode();checks["ManualDragStillWorksLayout"+mode]=!Same(start,graphPoints["E-0001"]);}
                var oldController=graphInteraction;await Invoke(ToolbarResetLayout);
                checks["ResetLayoutRestoresPositionsAndExistingSelectionBehavior"+mode]=canonical.All(x=>Same(x.Value,graphPoints[x.Key]))&&selectedNode is null&&!RadialFocusButton.IsEnabled;
                checks["ResetLayoutKeepsEvidence"+mode]=graphOriginal==graph.GetRawText()&&receiptOriginal==lastRawReceipt;
                checks["PhysicsScopePreservedLayout"+mode]=mode==0?graphInteraction is not null&&!ReferenceEquals(oldController,graphInteraction):graphInteraction is null;
                await CapturePolish(output+"-layout-"+mode+".png");
            }
            GraphLayout.SelectedIndex=0;ReduceMotion.IsChecked=false;var settleClock=System.Diagnostics.Stopwatch.StartNew();while(graphInteraction!.IsRunning&&settleClock.Elapsed.TotalSeconds<20)await Task.Delay(25);
            checks["OrganicStillConvergesAndStops"]=!graphInteraction!.IsRunning&&graphInteraction.IsConverged;
            ReduceMotion.IsChecked=true;
            foreach(int width in new[]{1520,1024})foreach(bool compact in new[]{false,true})foreach(int panelMode in new[]{0,1,2})foreach(int layout in new[]{0,1,2})
            {
                Width=width;Height=960;if(sidebarCompact!=compact)ToggleSidebar(this,new RoutedEventArgs());
                bool hide=panelMode==1;if(panelHidden!=hide)TogglePanel(this,new RoutedEventArgs());
                if(!hide){var grid=(Grid)Inspector.Parent;UpdateLayout();InspectorWidth.Width=new GridLength(panelMode==2?Math.Min(520,Math.Max(280,grid.ActualWidth-248)):390);}
                RadialCenter.SelectedItem="E-0001";GraphLayout.SelectedIndex=layout;await Settle();
                var bounds=Bounds();bool valid=InsideViewport()&&FixedAtCorner()&&GraphToolbar.IsVisible;
                bool inspectorSafe=panelHidden||GraphToolbar.TransformToAncestor(this).TransformBounds(new Rect(GraphToolbar.RenderSize)).Right<=Inspector.TransformToAncestor(this).TransformBounds(new Rect(Inspector.RenderSize)).Left;
                matrix.Add(new{width,compact,panelMode,layout,valid,inspectorSafe,viewportWidth=GraphViewport.ActualWidth,viewportHeight=GraphViewport.ActualHeight,toolbar=new{bounds.X,bounds.Y,bounds.Width,bounds.Height}});
            }
            checks["ResponsiveMatrixContainedAndInspectorSeparated"]=matrix.All(row=>(bool)row.GetType().GetProperty("valid")!.GetValue(row)!&&(bool)row.GetType().GetProperty("inspectorSafe")!.GetValue(row)!);
            if(panelHidden)TogglePanel(this,new RoutedEventArgs());InspectorWidth.Width=new GridLength(390);if(sidebarCompact)ToggleSidebar(this,new RoutedEventArgs());GraphLayout.SelectedIndex=0;ReduceMotion.IsChecked=true;Width=1024;await Settle();await CapturePolish(output+"-minimum.png");
            Width=1520;Height=960;await Settle();await CapturePolish(output+"-normal.png");SystemCommands.MaximizeWindow(this);await Settle();checks["MaximizedToolbarContained"]=InsideViewport()&&FixedAtCorner();await CapturePolish(output+"-maximized.png");SystemCommands.RestoreWindow(this);await Settle();checks["RestoredToolbarContained"]=InsideViewport()&&FixedAtCorner();
            var viewportChecks=new Dictionary<string,bool>();var viewportMetrics=new Dictionary<string,object>();await QualifyViewportFit(viewportChecks,viewportMetrics,output+"-autofit");checks["ExistingAutoFitRegressionUnchanged"]=viewportChecks.Values.All(x=>x);File.WriteAllText(output+"-autofit.json",JsonSerializer.Serialize(new{checks=viewportChecks,metrics=viewportMetrics},new JsonSerializerOptions{WriteIndented=true}));
            checks["IndicatorsLegendAndInspectorRemainAvailable"]=WorkspaceMetrics.IsVisible&&LayoutNotice.IsVisible&&Inspector.IsVisible&&ReduceMotion.IsVisible&&GraphLayout.IsVisible&&GraphMode.IsVisible&&CategoryFilter.IsVisible;
            var expandedPoints=graphPoints.ToDictionary(x=>x.Key,x=>x.Value);var expandedReferences=GraphCanvas.Children.Cast<UIElement>().ToArray();var expandedController=graphInteraction;var viewportHome=GraphViewport.Parent;int selection=InspectorTabs.SelectedIndex;bool originalPanelHidden=panelHidden,originalSidebar=sidebarCompact;var originalWindowState=WindowState;
            await Invoke(ToolbarExpand);checks["ExpandFillsApplicationClient"]=graphExpanded&&ExpandedGraphSlot.IsAncestorOf(GraphViewport)&&GraphViewport.ActualWidth>Width-80&&GraphViewport.ActualHeight>Height-160;
            checks["ExpandKeepsSceneControllerEvidence"]=expandedReferences.SequenceEqual(GraphCanvas.Children.Cast<UIElement>())&&ReferenceEquals(expandedController,graphInteraction)&&expandedPoints.All(x=>Same(x.Value,graphPoints[x.Key]))&&graphOriginal==graph.GetRawText();
            checks["ExpandedChromeAndKeyboardExitAvailable"]=CaptionControls.IsVisible&&ExpandedGraphReturn.IsVisible&&System.Windows.Shell.WindowChrome.GetWindowChrome(this).CaptionHeight==36&&Tabs.Visibility==Visibility.Collapsed;
            checks["ExpandedToolbarCornerAndRestorationLabel"]=InsideViewport()&&FixedAtCorner()&&AutomationProperties.GetName(ToolbarExpand)=="Restore workspace";
            checks["ExpandedNativeCaptionAndClientHitTest"]=NativeHit(PointToScreen(new Point(Width*.5,18)))==2&&NativeHit(CenterOnScreen(GraphViewport))==1&&NativeHit(CenterOnScreen(CaptionMaximize))==HtMaxButton;
            await CapturePolish(output+"-expanded.png");
            SystemCommands.MaximizeWindow(this);await Settle();checks["ExpandedMaximizeKeepsViewportAndToolbar"]=graphExpanded&&InsideViewport()&&FixedAtCorner()&&GraphViewport.ActualWidth>ActualWidth-80;
            await CapturePolish(output+"-expanded-maximized.png");SystemCommands.RestoreWindow(this);await Settle();checks["ExpandedRestoreKeepsMode"]=graphExpanded&&InsideViewport()&&FixedAtCorner();
            ToolbarExpand.RaiseEvent(new KeyEventArgs(Keyboard.PrimaryDevice,PresentationSource.FromVisual(this),Environment.TickCount,Key.Escape){RoutedEvent=Keyboard.PreviewKeyDownEvent});await Settle();
            checks["EscapeRestoresWorkspace"]=!graphExpanded&&ReferenceEquals(GraphViewport.Parent,viewportHome)&&Tabs.Visibility==Visibility.Visible&&System.Windows.Shell.WindowChrome.GetWindowChrome(this).CaptionHeight==100;
            checks["ExpandRestoreKeepsPanelsSelectionAndWindowState"]=panelHidden==originalPanelHidden&&sidebarCompact==originalSidebar&&InspectorTabs.SelectedIndex==selection&&WindowState==originalWindowState;
            await Invoke(ToolbarExpand);await Invoke(ExpandedGraphReturn);checks["ReturnButtonRestoresWorkspace"]=!graphExpanded&&ReferenceEquals(GraphViewport.Parent,viewportHome);
            await Invoke(ToolbarExpand);await Invoke(ToolbarExpand);checks["ToolbarButtonRestoresExpandedView"]=!graphExpanded&&ReferenceEquals(GraphViewport.Parent,viewportHome);
            await Invoke(ToolbarExpand);Tabs.SelectedIndex=0;await Settle();checks["PageNavigationRestoresExpandedView"]=!graphExpanded&&Tabs.SelectedIndex==0;Tabs.SelectedIndex=2;await Settle();
            Width=1024;Height=700;await Settle();InspectorWidth.Width=new GridLength(Math.Max(280,((Grid)Inspector.Parent).ActualWidth-248));await Settle();checks["CompactToolbarAdaptsWithoutShrinkingTargets"]=InsideViewport()&&FixedAtCorner()&&GraphToolbarActions.Orientation==Orientation.Vertical;
            await CapturePolish(output+"-narrow-vertical.png");Width=1520;Height=960;InspectorWidth.Width=new GridLength(390);await Settle();
            var savedGraph=graph.Clone();graph=default;DrawGraph();checks["EmptyTransitionDisablesToolbar"]=!GraphToolbar.IsEnabled;graph=savedGraph;DrawGraph();checks["ReloadEnablesToolbarWithoutNewHost"]=GraphToolbar.IsEnabled;
            checks["NoAdditionalToolbarTimers"]=typeof(MainWindow).GetFields(System.Reflection.BindingFlags.Instance|System.Reflection.BindingFlags.NonPublic).All(f=>!f.Name.Contains("toolbarTimer",StringComparison.OrdinalIgnoreCase));
            checks["NoToolbarCaptureOrPendingDragAtClose"]=!GraphToolbar.IsMouseCaptureWithin&&dragNode is null&&pan is null;
            await Invoke(ToolbarExpand);var closingController=graphInteraction;Application.Current.ShutdownMode=ShutdownMode.OnExplicitShutdown;Close();await Task.Delay(30);
            checks["IdleCloseDisposesControllerAndHidesToolbar"]=graphClosed&&closingController!.IsDisposed&&!GraphToolbar.IsVisible;
            checks["IdleCloseHasNoPendingViewportCallback"]=viewportFitOperation?.Status!=DispatcherOperationStatus.Pending;checks["ClosingExpandedViewRestoresHostState"]=!graphExpanded&&ExpandedGraphHost.Visibility==Visibility.Collapsed;
        }
        catch(Exception ex){failure=ex.ToString();}
        File.WriteAllText(output,JsonSerializer.Serialize(new{suite="GRAPH-08",baseline="ca845056f8746098521c347d748a2cb7678efdcc",status=failure is null&&checks.Values.All(x=>x)?"PASS_LOCAL_TOOLBAR":"FAIL",checks,responsiveMatrix=matrix,failure,notRun=new[]{"Physical mouse and keyboard review, screen reader and multi-monitor/DPI matrix","New Ollama/Relate calls prohibited; archived graph and receipt used offline"},scope="Native WPF automation/routed-input qualification; no backend or physics modification, no gate promotion"},new JsonSerializerOptions{WriteIndented=true}));
    }
    static IEnumerable<DependencyObject> Descendants(DependencyObject parent)
    {
        for(int i=0;i<VisualTreeHelper.GetChildrenCount(parent);i++){var child=VisualTreeHelper.GetChild(parent,i);yield return child;foreach(var descendant in Descendants(child))yield return descendant;}
    }
}
