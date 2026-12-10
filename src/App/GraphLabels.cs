using System.Diagnostics;
using System.Text.Json;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Shapes;
using System.Windows.Threading;
namespace RelatePreview;
public partial class MainWindow
{
    readonly GraphLabelPlacementEngine labelEngine=new();
    readonly Dictionary<string,TextBlock> graphLabels=new(StringComparer.Ordinal);
    readonly Dictionary<string,string> compactLabelText=new(StringComparer.Ordinal);
    readonly Dictionary<string,Line> labelLeaders=new(StringComparer.Ordinal);
    readonly Dictionary<string,Size> measuredLabels=new(StringComparer.Ordinal);
    readonly Dictionary<string,int> visibleDegrees=new(StringComparer.Ordinal);
    readonly HashSet<string> documentaryLabelIds=new(StringComparer.Ordinal);
    readonly Dictionary<string,LabelPlacement> labelPlacements=new(StringComparer.Ordinal);
    DispatcherOperation? labelOperation;
    bool labelInitialized,labelClosed,finalMotionPass;
    long labelGeneration,lastLabelSolve;
    int fullLabelPasses,anchorLabelPasses;
    double labelSolveMs,labelSolveMaxMs;
    void GraphLabelsLoaded(object sender,RoutedEventArgs e)
    {
        if(!labelInitialized)
        {
            labelInitialized=true;
            GraphScale.Changed+=(_,_)=>QueueLabels();GraphTranslate.Changed+=(_,_)=>QueueLabels();
            GraphViewport.SizeChanged+=(_,_)=>QueueLabels();GraphToolbar.SizeChanged+=(_,_)=>QueueLabels();
            DpiChanged+=(_,_)=>{measuredLabels.Clear();QueueLabels();};
            Closed+=(_,_)=>{labelClosed=true;labelGeneration++;labelOperation?.Abort();};
        }
        QueueLabels();
    }
    void ResetGraphLabels()
    {
        labelGeneration++;labelOperation?.Abort();labelOperation=null;labelPlacements.Clear();measuredLabels.Clear();graphLabels.Clear();compactLabelText.Clear();labelLeaders.Clear();visibleDegrees.Clear();documentaryLabelIds.Clear();GraphLabelsLayer.Children.Clear();
    }
    void CreateGraphLabel(JsonElement node,JsonElement[] edges)
    {
        string id=node.GetProperty("id").GetString()!;
        var label=new TextBlock {Text=NodeLabel(node),Tag=id,FontSize=12,MaxWidth=220,TextTrimming=TextTrimming.CharacterEllipsis,TextWrapping=TextWrapping.NoWrap,Foreground=Brushes.LightCyan,IsHitTestVisible=false};
        var leader=new Line {Stroke=(Brush)FindResource("Muted"),StrokeThickness=1,Opacity=.45,StrokeDashArray=new DoubleCollection{2,2},IsHitTestVisible=false};
        GraphLabelsLayer.Children.Add(leader);GraphLabelsLayer.Children.Add(label);graphLabels.Add(id,label);compactLabelText[id]=label.Text;labelLeaders.Add(id,leader);
        visibleDegrees[id]=edges.Count(e=>e.GetProperty("source").GetString()==id||e.GetProperty("target").GetString()==id);
        if(node.GetProperty("props").TryGetProperty("source_pointer",out var pointer)&&citedPointers.Contains(pointer.GetString()??""))documentaryLabelIds.Add(id);
    }
    void QueueLabels(bool afterMotion=false)
    {
        if(labelClosed || graphClosed || GraphLabelsLayer is null)return;
        finalMotionPass|=afterMotion&&graphInteraction?.IsRunning==true;
        if(labelOperation?.Status==DispatcherOperationStatus.Pending)return;
        long generation=labelGeneration;
        labelOperation=Dispatcher.InvokeAsync(()=>{
            labelOperation=null;if(labelClosed||graphClosed||generation!=labelGeneration)return;
            bool final=finalMotionPass&&graphInteraction is not null&&!graphInteraction.IsRunning;
            if(!afterMotion || final || Stopwatch.GetElapsedTime(lastLabelSolve).TotalMilliseconds>=130)RefreshLabelPlacement(true);
            finalMotionPass=false;
        },DispatcherPriority.Background);
    }
    void RefreshGraphLabelsDuringMotion()
    {
        if(labelClosed||graphClosed||graphLabels.Count==0)return;
        RefreshLabelPlacement(false);QueueLabels(true);
    }
    LabelNode[] LabelInputs()
    {
        double scale=GraphScale.ScaleX;
        return graphLabels.Select(pair=>{
            var text=pair.Value;bool sparse=nodeButtons.Count<=6;string caption=sparse?pair.Key:compactLabelText[pair.Key];double available=sparse?Math.Clamp(GraphViewport.ActualWidth*(nodeButtons.Count<=2?.8:.4),220,440):220;
            if(text.Text!=caption||text.MaxWidth!=available){text.Text=caption;text.MaxWidth=available;measuredLabels.Remove(pair.Key);}
            bool selected=pair.Key==selectedNode;var weight=selected?FontWeights.SemiBold:FontWeights.Normal;
            if(text.FontWeight!=weight){text.FontWeight=weight;measuredLabels.Remove(pair.Key);}
            text.Foreground=selected?CanvasSelectionBrush:CanvasLabelBrush;
            if(!measuredLabels.TryGetValue(pair.Key,out var size)) {var visibility=text.Visibility;text.Visibility=Visibility.Visible;text.Width=double.NaN;text.Height=double.NaN;text.Measure(new Size(text.MaxWidth,double.PositiveInfinity));size=new Size(Math.Ceiling(text.DesiredSize.Width),Math.Ceiling(text.DesiredSize.Height));measuredLabels[pair.Key]=size;text.Width=size.Width;text.Height=size.Height;text.Visibility=visibility;}
            var p=graphPoints[pair.Key];int degree=visibleDegrees.GetValueOrDefault(pair.Key);int priority=selected?0:pair.Key==dragNode?1:returnedIds.Contains(pair.Key)||guidanceVisible.Contains(pair.Key)?2:documentaryLabelIds.Contains(pair.Key)?3:4;
            return new LabelNode(pair.Key,new Point(p.X*scale+GraphTranslate.X,p.Y*scale+GraphTranslate.Y),(nodeButtons[pair.Key].Width/2+(guidanceVisible.Contains(pair.Key)?14:0))*scale,size,priority,degree);
        }).ToArray();
    }
    Rect LabelViewport()=>new(4,4,Math.Max(0,GraphLabelsLayer.ActualWidth-8),Math.Max(0,GraphLabelsLayer.ActualHeight-8));
    Rect ToolbarLabelExclusion()
    {
        if(!GraphToolbar.IsVisible)return Rect.Empty;
        var rect=GraphToolbar.TransformToAncestor((Grid)GraphLabelsLayer.Parent).TransformBounds(new Rect(GraphToolbar.RenderSize));rect.Inflate(5,5);return rect;
    }
    void RefreshLabelPlacement(bool full)
    {
        if(labelClosed || graphLabels.Count==0 || GraphLabelsLayer.ActualWidth<10 || GraphLabelsLayer.ActualHeight<10)return;
        if(full){labelOperation?.Abort();labelOperation=null;lastLabelSolve=Stopwatch.GetTimestamp();fullLabelPasses++;}else anchorLabelPasses++;
        UpdateNodeMenuPosition();var clock=Stopwatch.StartNew();var inputs=LabelInputs();var exclusion=ToolbarLabelExclusion();
        var edges=RenderedEdgeLabelSegments();
        var exclusions = new List<Rect>();var scoped=ProductScopeExclusion();if(!scoped.IsEmpty)exclusions.Add(scoped); if(!exclusion.IsEmpty) exclusions.Add(exclusion);var menu=NodeMenuExclusion();if(!menu.IsEmpty)exclusions.Add(menu);var backgroundPicker=BackgroundPickerExclusion();if(!backgroundPicker.IsEmpty)exclusions.Add(backgroundPicker);
        if(GuidanceSummary.IsVisible) { var bounds=GuidanceSummary.TransformToAncestor(GraphLabelsLayer.Parent as Visual ?? GraphLabelsLayer).TransformBounds(new Rect(GuidanceSummary.RenderSize)); bounds.Inflate(6,6); exclusions.Add(bounds); }
        var next=labelEngine.Place(inputs,LabelViewport(),exclusions,full?edges:Array.Empty<LabelSegment>(),labelPlacements,GraphScale.ScaleX,full);
        labelPlacements.Clear();foreach(var pair in next)labelPlacements[pair.Key]=pair.Value;
        foreach(var node in inputs)
        {
            var label=graphLabels[node.Id];var placement=next[node.Id];var leader=labelLeaders[node.Id];label.Visibility=placement.Visible?Visibility.Visible:Visibility.Collapsed;
            leader.Visibility=placement.Visible&&placement.Slot!=0?Visibility.Visible:Visibility.Collapsed;
            if(!placement.Visible)continue;
            Canvas.SetLeft(label,placement.Bounds.Left);Canvas.SetTop(label,placement.Bounds.Top);
            var rect=placement.Bounds;var end=new Point(Math.Clamp(node.Center.X,rect.Left,rect.Right),Math.Clamp(node.Center.Y,rect.Top,rect.Bottom));var direction=end-node.Center;if(direction.Length>.001)direction.Normalize();var start=node.Center+direction*node.Radius;
            leader.X1=start.X;leader.Y1=start.Y;leader.X2=end.X;leader.Y2=end.Y;
        }
        PlaceClusterLabels();RefreshRelationshipPresentation();
        if(full){labelSolveMs+=clock.Elapsed.TotalMilliseconds;labelSolveMaxMs=Math.Max(labelSolveMaxMs,clock.Elapsed.TotalMilliseconds);}
    }
}
