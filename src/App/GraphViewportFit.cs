using System.Windows;
using System.Windows.Threading;
namespace RelatePreview;
public partial class MainWindow
{
    DispatcherOperation? viewportFitOperation;
    bool viewportFitDeferred;
    int viewportFitCount;
    Rect ProgressiveViewportBounds()
    {
        // Read current displayed geometry, never cached bounds or hidden snapshot nodes.
        var bounds=Rect.Empty;
        foreach(var pair in nodeButtons)
        {
            var point=graphPoints[pair.Key];double radius=pair.Value.Width/2+22;
            bounds.Union(new Rect(point.X-radius,point.Y-radius,radius*2,radius*2));
        }
        foreach(var pair in ghostNodes)
        {
            var point=ghostPoints[pair.Key];double radius=pair.Value.Width/2+22;
            bounds.Union(new Rect(point.X-radius,point.Y-radius,radius*2,radius*2));
        }
        foreach(var loop in GraphCanvas.Children.OfType<System.Windows.Shapes.Path>().Where(p=>p.Tag is System.Text.Json.JsonElement&&p.Data is not null))
        {
            var rect=loop.RenderTransform.TransformBounds(loop.Data.Bounds);rect.Inflate(12,12);bounds.Union(rect);
        }
        return bounds.IsEmpty?new Rect(0,0,950,760):bounds;
    }
    void GraphViewportSizeChanged(object sender,SizeChangedEventArgs e)
    {
        if(!e.WidthChanged&&!e.HeightChanged)return;
        QueueViewportFit();
    }
    void QueueViewportFit()
    {
        if(graphClosed || GraphCanvas is null || Tabs is null || Tabs.SelectedIndex!=2 || graph.ValueKind!=System.Text.Json.JsonValueKind.Object)return;
        if(viewportFitOperation?.Status==DispatcherOperationStatus.Pending)return;
        // Measure/arrange and native maximize insets must settle before reading ActualWidth/Height.
        viewportFitOperation=Dispatcher.InvokeAsync(()=>{
            viewportFitOperation=null;
            if(graphClosed || WindowState==WindowState.Minimized || Tabs.SelectedIndex!=2 || nodeButtons.Count==0 || GraphViewport.ActualWidth<=0 || GraphViewport.ActualHeight<=0)return;
            if(dragNode is not null || pan is not null){viewportFitDeferred=true;return;}
            viewportFitDeferred=false;ResetGraph(this,new RoutedEventArgs());viewportFitCount++;
        },DispatcherPriority.Loaded);
    }
    void FlushDeferredViewportFit() { if(viewportFitDeferred && dragNode is null && pan is null)QueueViewportFit(); }
}
