using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Shapes;
using System.Windows.Threading;
namespace RelatePreview;
public partial class MainWindow
{
    readonly List<Ellipse> productPulseHalos=new();
    readonly List<Action> productPulseUpdates=new();
    DispatcherTimer? productPulseStop;
    void StopProductEvidencePulse()
    {
        productPulseStop?.Stop();productPulseStop=null;
        foreach(var halo in productPulseHalos){halo.BeginAnimation(OpacityProperty,null);((ScaleTransform)halo.RenderTransform).BeginAnimation(ScaleTransform.ScaleXProperty,null);((ScaleTransform)halo.RenderTransform).BeginAnimation(ScaleTransform.ScaleYProperty,null);GraphCanvas.Children.Remove(halo);}
        foreach(var update in productPulseUpdates)graphPositionUpdates.Remove(update);
        productPulseHalos.Clear();productPulseUpdates.Clear();
    }
    void PulseProductEvidence(IEnumerable<string> admitted)
    {
        StopProductEvidencePulse();bool reduced=ReduceMotion.IsChecked==true||!SystemParameters.ClientAreaAnimation;
        foreach(string id in admitted.Where(nodeButtons.ContainsKey))
        {
            var node=nodeButtons[id];var halo=new Ellipse{Tag="AdmittedEvidencePulse:"+id,Width=node.Width+38,Height=node.Height+38,Stroke=Brushes.LightGreen,StrokeThickness=2.5,Fill=null,Opacity=.8,IsHitTestVisible=false,RenderTransformOrigin=new Point(.5,.5),RenderTransform=new ScaleTransform(1,1)};
            void Position(){if(graphPoints.TryGetValue(id,out var point)){Canvas.SetLeft(halo,point.X-halo.Width/2);Canvas.SetTop(halo,point.Y-halo.Height/2);}}
            Position();GraphCanvas.Children.Add(halo);productPulseHalos.Add(halo);productPulseUpdates.Add(Position);graphPositionUpdates.Add(Position);
            if(!reduced)
            {
                var growth=new DoubleAnimation(1,1.45,TimeSpan.FromSeconds(.65)){RepeatBehavior=new RepeatBehavior(3)};
                var fade=new DoubleAnimation(.8,0,TimeSpan.FromSeconds(.65)){RepeatBehavior=new RepeatBehavior(3)};
                ((ScaleTransform)halo.RenderTransform).BeginAnimation(ScaleTransform.ScaleXProperty,growth);((ScaleTransform)halo.RenderTransform).BeginAnimation(ScaleTransform.ScaleYProperty,growth);halo.BeginAnimation(OpacityProperty,fade);
            }
        }
        if(productPulseHalos.Count==0)return;
        productPulseStop=new DispatcherTimer{Interval=TimeSpan.FromSeconds(reduced?1.5:2.0)};productPulseStop.Tick+=(_,_)=>StopProductEvidencePulse();productPulseStop.Start();
    }
}
