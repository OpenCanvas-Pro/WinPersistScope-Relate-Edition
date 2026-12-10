using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
namespace RelatePreview;
public partial class MainWindow
{
    void FocusVisibleGraphNode(string id)
    {
        if(!nodeButtons.TryGetValue(id,out var button)||!graphPoints.TryGetValue(id,out var point))return;
        UpdateLayout();
        double width=GraphViewport.ActualWidth,height=GraphViewport.ActualHeight;if(width<80||height<80)return;
        // A deliberate one-shot camera action. Never re-layout, re-root, expand, or animate the graph.
        viewportFitOperation?.Abort();viewportFitOperation=null;viewportFitDeferred=false;
        double maximum=Math.Min(1.8,Math.Min((width-32)/(button.Width+52),(height-32)/(button.Height+52)));
        double scale=Math.Min(maximum,Math.Clamp(GraphScale.ScaleX,.65,1.8));scale=Math.Max(.08,scale);
        double radius=(button.Width/2+26)*scale;
        var occupied=new List<Rect>();
        foreach(var overlay in new FrameworkElement[]{GuidanceSummary,GraphToolbar,GhostFrontierNotice,GraphBackgroundPicker,ProductScopeActions})
            if(overlay.IsVisible){var bounds=overlay.TransformToAncestor((Visual)GraphCanvas.Parent).TransformBounds(new Rect(overlay.RenderSize));bounds.Inflate(8,8);occupied.Add(bounds);}
        var viewport=new Rect(8,8,width-16,height-16);var middle=new Point(width/2,height/2);
        var candidates=(from x in new[]{.5,.35,.65,.2,.8} from y in new[]{.5,.35,.65,.2,.8} select new Point(width*x,height*y)).OrderBy(p=>(p-middle).LengthSquared).ToArray();
        Point target=middle;
        for(int attempt=0;attempt<16;attempt++)
        {
            radius=(button.Width/2+26)*scale;
            var safe=candidates.Where(p=>{var bounds=new Rect(p.X-radius,p.Y-radius,2*radius,2*radius);return viewport.Contains(bounds)&&!occupied.Any(r=>r.IntersectsWith(bounds));}).ToArray();
            if(safe.Length>0){target=safe[0];break;}
            scale=Math.Max(.08,scale*.85);
        }
        GraphScale.ScaleX=GraphScale.ScaleY=scale;
        GraphTranslate.X=target.X-point.X*scale;GraphTranslate.Y=target.Y-point.Y*scale;UpdateGraphLabels();
    }
}
