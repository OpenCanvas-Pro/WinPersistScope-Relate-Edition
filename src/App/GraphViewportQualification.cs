using System.Windows;
using System.Windows.Threading;
using System.Windows.Controls;
namespace RelatePreview;
public partial class MainWindow
{
    async Task QualifyViewportFit(Dictionary<string,bool> checks,Dictionary<string,object> metrics,string output)
    {
        async Task Settle(){await Task.Delay(150);await Dispatcher.InvokeAsync(()=>{},DispatcherPriority.ContextIdle);}
        (double scale,double x,double y) Camera()=>(GraphScale.ScaleX,GraphTranslate.X,GraphTranslate.Y);
        bool Same((double scale,double x,double y) a,(double scale,double x,double y) b)=>Math.Abs(a.scale-b.scale)<.001&&Math.Abs(a.x-b.x)<.1&&Math.Abs(a.y-b.y)<.1;
        bool MatchesManualFit(){var automatic=Camera();ResetGraph(this,new RoutedEventArgs());return Same(automatic,Camera());}
        WindowState=WindowState.Normal;GraphLayout.SelectedIndex=0;ReduceMotion.IsChecked=true;SelectNode("E-0001");await Settle();ResetGraph(this,new RoutedEventArgs());
        var normalCamera=Camera();double normalWidth=GraphViewport.ActualWidth,normalHeight=GraphViewport.ActualHeight;
        var points=graphPoints.ToDictionary(x=>x.Key,x=>x.Value);var elements=GraphCanvas.Children.Cast<UIElement>().ToArray();var controller=graphInteraction;string snapshot=graph.GetRawText();int count=viewportFitCount;
        await CapturePolish(output+"-viewport-normal.png");
        SystemCommands.MaximizeWindow(this);await Settle();
        checks["MaximizeAutomaticallyRefitsViewport"]=viewportFitCount>count&&MatchesManualFit();
        metrics["viewportMaximized"]=new{width=GraphViewport.ActualWidth,height=GraphViewport.ActualHeight,scale=GraphScale.ScaleX,autoFits=viewportFitCount};
        await CapturePolish(output+"-viewport-maximized.png");
        count=viewportFitCount;SystemCommands.RestoreWindow(this);await Settle();
        checks["RestoreAutomaticallyRefitsViewport"]=viewportFitCount>count&&MatchesManualFit();
        checks["RestoreReturnsToNormalCamera"]=Math.Abs(normalWidth-GraphViewport.ActualWidth)<.1&&Math.Abs(normalHeight-GraphViewport.ActualHeight)<.1&&Same(normalCamera,Camera());
        await CapturePolish(output+"-viewport-restored.png");
        count=viewportFitCount;double oldWidth=Width,oldHeight=Height;Width=Math.Max(MinWidth,oldWidth-180);Height=Math.Max(MinHeight,oldHeight-80);await Settle();
        checks["ManualResizeAutomaticallyRefits"]=viewportFitCount>count&&MatchesManualFit();Width=oldWidth;Height=oldHeight;await Settle();
        var inspectorWidth=InspectorWidth.Width;count=viewportFitCount;InspectorWidth.Width=new GridLength(520);await Settle();checks["InspectorResizeAutomaticallyRefits"]=viewportFitCount>count&&MatchesManualFit();InspectorWidth.Width=inspectorWidth;await Settle();
        checks["ViewportFitKeepsPositionsAndVisualReferences"]=points.All(x=>x.Value==graphPoints[x.Key])&&elements.SequenceEqual(GraphCanvas.Children.Cast<UIElement>());
        checks["ViewportFitKeepsSelectionAndEvidence"]=selectedNode=="E-0001"&&snapshot==graph.GetRawText();
        checks["ViewportFitDoesNotRestartSolver"]=ReferenceEquals(controller,graphInteraction)&&!graphInteraction!.IsRunning;
        count=viewportFitCount;await Task.Delay(200);checks["NoContinuousRefitWhenSizeStable"]=count==viewportFitCount;
        // Changing camera for selection alone is still prohibited.
        GraphScale.ScaleX=GraphScale.ScaleY=.7;GraphTranslate.X=21;GraphTranslate.Y=43;var manual=Camera();SelectNode("E-0000");await Settle();checks["SelectionStillPreservesManualCamera"]=Same(manual,Camera());ResetGraph(this,new RoutedEventArgs());
        metrics["viewportNormal"]=new{width=normalWidth,height=normalHeight,scale=normalCamera.scale};
    }
}
