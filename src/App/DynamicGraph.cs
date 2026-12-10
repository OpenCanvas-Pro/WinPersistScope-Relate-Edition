using System.ComponentModel;
using System.Text.Json;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
namespace RelatePreview;
public partial class MainWindow
{
    bool offlineGraphPreview;
    public void LoadDynamicPreview(string input)
    {
        offlineGraphPreview=true; ClearGuidanceContext();
        using var data=JsonDocument.Parse(System.IO.File.ReadAllBytes(input));graph=data.RootElement.GetProperty("graph").Clone();
        RadialCenter.ItemsSource=graph.GetProperty("nodes").EnumerateArray().Select(n=>n.GetProperty("id").GetString()!).OrderBy(x=>x).ToArray();
        CategoryFilter.ItemsSource=new[]{"All categories"}.Concat(graph.GetProperty("nodes").EnumerateArray().SelectMany(n=>n.GetProperty("labels").EnumerateArray().Select(l=>l.GetString()!)).Distinct()).ToArray();CategoryFilter.SelectedIndex=0;
        Tabs.SelectedIndex=2;DrawGraph();UpdateSessionCards();UpdateLayout();ResetGraph(this,new RoutedEventArgs());
        Status.Text="Offline graph interaction preview · archived graph · no bridge or model operations enabled.";
    }
    GraphInteractionController? graphInteraction;
    readonly List<Action> graphPositionUpdates = new();
    string? dragNode;
    Point dragStart; Vector dragOffset;
    bool draggingNode, suppressNodeClick;
    long visualGeneration;
    bool graphClosed;
    void InitializeDynamicGraph()
    {
        InitializeNodeRadialMenu();
        GraphCanvas.AddHandler(Mouse.PreviewMouseDownEvent,new MouseButtonEventHandler(GraphPointerDown),true);
        GraphCanvas.AddHandler(Mouse.PreviewMouseMoveEvent,new MouseEventHandler((_,e)=>{if(dragNode is not null)MoveDraggedNode(e);}),true);
        GraphCanvas.AddHandler(Mouse.PreviewMouseUpEvent,new MouseButtonEventHandler((_,e)=>{if(dragNode is not null && e.ChangedButton==MouseButton.Left){EndDraggedNode(true);e.Handled=true;}}),true);
        StateChanged += (_,_)=>RefreshDynamicActivity();
        Closed += (_,_)=>{viewportFitOperation?.Abort();graphClosed=true;StopProductEvidencePulse();StopDynamicGraph();SystemParameters.StaticPropertyChanged-=WindowsMotionChanged;};
        SystemParameters.StaticPropertyChanged+=WindowsMotionChanged;
        GraphCanvas.LostMouseCapture+=(_,e)=>{if(e.OriginalSource==GraphCanvas && !GraphCanvas.IsMouseCaptured)EndDraggedNode();};
    }
    void WindowsMotionChanged(object? sender, PropertyChangedEventArgs e) { if(e.PropertyName==nameof(SystemParameters.ClientAreaAnimation)) Dispatcher.InvokeAsync(RefreshDynamicActivity); }
    bool updatingMotionPreference, rememberedReduceMotion; int motionLayout;
    void MotionPreferenceChanged(object sender,RoutedEventArgs e)
    {
        if(ReduceMotion?.IsChecked==true)StopProductEvidencePulse();
        if(!updatingMotionPreference)rememberedReduceMotion=ReduceMotion?.IsChecked==true;
        RefreshDynamicActivity();
    }
    void ConfigureMotionForLayout()
    {
        if(ReduceMotion is null || GraphLayout is null)return;
        int next=GraphLayout.SelectedIndex;updatingMotionPreference=true;
        try
        {
            if(next!=0)
            {
                if(motionLayout==0)rememberedReduceMotion=ReduceMotion.IsChecked==true;
                ReduceMotion.IsChecked=rememberedReduceMotion;ReduceMotion.IsEnabled=false;
                ReduceMotion.ToolTip=next==1?"Unavailable in Radial: node positions have no physics simulation; manual dragging remains available. Your Organic motion preference is preserved.":"Unavailable in Hierarchical: node positions are always static. Your Organic motion preference is preserved.";
            }
            else
            {
                ReduceMotion.IsEnabled=true;if(motionLayout!=0)ReduceMotion.IsChecked=rememberedReduceMotion;
                ReduceMotion.ToolTip="Pause Organic node physics for manual positioning. Priority halos continue when Windows animations are enabled.";
            }
            motionLayout=next;
        }finally{updatingMotionPreference=false;}
        RefreshDynamicActivity();
    }
    void RefreshDynamicActivity() { RefreshGuidanceMotion(); graphInteraction?.SetActivity(!graphClosed && Tabs.SelectedIndex==2 && WindowState!=WindowState.Minimized, ReduceMotion?.IsChecked==true || !SystemParameters.ClientAreaAnimation); }
    void StopDynamicGraph() { RefreshGuidanceMotion(true); visualGeneration++; EndDraggedNode(); graphInteraction?.Dispose(); graphInteraction=null; }
    void StartDynamicGraph(JsonElement[] edges)
    {
        if(GraphLayout.SelectedIndex!=0 || graphPoints.Count==0) return;
        long generation=visualGeneration;
        graphInteraction=new GraphInteractionController(Dispatcher,graphPoints,edges.Select(e=>(e.GetProperty("source").GetString()!,e.GetProperty("target").GetString()!)),positions=>{
            if(graphClosed || generation!=visualGeneration) return;
            foreach(var p in positions) graphPoints[p.Key]=p.Value;
            foreach(var update in graphPositionUpdates) update();
            RefreshVisualBounds();
        });
        graphInteraction.Failed+=message=>LayoutNotice.Text="Organic motion stopped: "+message+" Evidence is unchanged.";
        RefreshDynamicActivity();
    }
    void RefreshVisualBounds() { if(graphPoints.Count==0)return; var p=graphPoints.Values; visibleBounds=new Rect(p.Min(x=>x.X)-100,p.Min(x=>x.Y)-100,p.Max(x=>x.X)-p.Min(x=>x.X)+200,p.Max(x=>x.Y)-p.Min(x=>x.Y)+220); RefreshGraphLabelsDuringMotion(); }
    void WireNodeDrag(Button button,string id) => button.Tag=id;
    int graphPointerDownCalls; string? graphPointerSource; bool lastNodeCaptureResult;
    void GraphPointerDown(object sender,MouseButtonEventArgs e)
    {
        graphPointerDownCalls++;graphPointerSource=e.OriginalSource?.GetType().Name;
        if(GraphLayout.SelectedIndex is not (0 or 1) || e.ChangedButton!=MouseButton.Left)return;
        DependencyObject? element=e.OriginalSource as DependencyObject;
        while(element is not null && element!=GraphCanvas)
        {
            if(element is Button button && button.Tag is string id && nodeButtons.TryGetValue(id,out var node) && ReferenceEquals(button,node))
            {
                BeginNodePointer(id,e.GetPosition(this),e.GetPosition(GraphCanvas));
                e.Handled=true;return;
            }
            element=System.Windows.Media.VisualTreeHelper.GetParent(element);
        }
    }
    void BeginNodePointer(string id,Point windowPoint,Point canvasPoint)
    {
        CloseNodeMenu();EndDraggedNode();
        nodeButtons[id].Focus();
        dragNode=id;dragStart=windowPoint;dragOffset=graphPoints[id]-canvasPoint;
        draggingNode=false;suppressNodeClick=false;pan=null;
        graphInteraction?.SetActivity(false,ReduceMotion.IsChecked==true || !SystemParameters.ClientAreaAnimation);
        lastNodeCaptureResult=GraphCanvas.CaptureMouse();
    }
    bool MoveNodePointer(Point windowPoint,Point canvasPoint,bool leftPressed)
    {
        if(dragNode is null)return false;
        if(!leftPressed)return true; // Synchronization moves may report released; up/capture-loss owns termination.
        if(!draggingNode && (windowPoint-dragStart).Length<4)return true;
        if(!draggingNode){draggingNode=true;suppressNodeClick=true;graphInteraction?.BeginDrag(dragNode);RefreshDynamicActivity();}
        var target=canvasPoint+dragOffset;
        if(GraphLayout.SelectedIndex==0)graphInteraction?.DragTo(target);
        else if(GraphLayout.SelectedIndex==1 && dragNode is not null && double.IsFinite(target.X) && double.IsFinite(target.Y))
        {
            graphPoints[dragNode]=target;foreach(var update in graphPositionUpdates)update();RefreshVisualBounds();
            LayoutNotice.Text="Radial · manual visual adjustment · Reset Layout restores the rings. Evidence and relationships are unchanged.";
        }
        return true;
    }
    bool MoveDraggedNode(MouseEventArgs e)
    {
        bool handled=MoveNodePointer(e.GetPosition(this),e.GetPosition(GraphCanvas),e.LeftButton==MouseButtonState.Pressed);
        if(handled)e.Handled=true;return handled;
    }
    void EndDraggedNode(bool selectClick=false)
    {
        if(dragNode is null)return;
        string id=dragNode;bool wasDrag=draggingNode;dragNode=null;draggingNode=false;
        if(wasDrag)graphInteraction?.EndDrag();
        if(GraphCanvas.IsMouseCaptured)GraphCanvas.ReleaseMouseCapture();
        if(selectClick&&!wasDrag&&nodeButtons.ContainsKey(id))SelectNode(id);
        RefreshDynamicActivity();FlushDeferredViewportFit();QueueLabels();
        if(wasDrag)Dispatcher.InvokeAsync(()=>suppressNodeClick=false,System.Windows.Threading.DispatcherPriority.Input);
    }
}
