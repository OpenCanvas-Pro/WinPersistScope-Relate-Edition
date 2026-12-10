using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Shapes;
namespace RelatePreview;
public static class PolishVisuals
{
    public static TextBlock Text(string text,double size=14,bool strong=false,string color="Ink")
    {var label=new TextBlock{Text=text,FontSize=size,FontWeight=strong?FontWeights.SemiBold:FontWeights.Normal,TextWrapping=TextWrapping.Wrap,Margin=new Thickness(0,3,0,3)};label.SetResourceReference(TextBlock.ForegroundProperty,color);return label;}
    public static string StatusKind(string state)=>state=="READY"?"READY":state is "NOT_INSTALLED" or "INSTALLED_NOT_RUNNING" or "VERSION_INCOMPATIBLE" or "MODEL_NOT_AVAILABLE" or "MODEL_IDENTITY_MISMATCH" or "CHECK_FAILED"?"ACTION":"UNVERIFIED";
    public static Brush StatusBrush(string state)=>new SolidColorBrush((Color)ColorConverter.ConvertFromString(StatusKind(state) switch{"READY"=>"#15D66B","ACTION"=>"#FF707D",_=>"#FFCA66"}));
    public static FrameworkElement StatusIcon(string state)
    {
        var canvas=new Canvas{Width=24,Height=24,IsHitTestVisible=false};Brush brush=StatusBrush(state);
        canvas.Children.Add(new Ellipse{Width=20,Height=20,Margin=new Thickness(2),Stroke=brush,StrokeThickness=1.8});
        canvas.Children.Add(new Path{Data=Geometry.Parse(state=="READY"?"M7,12 L10,15 L17,8":"M12,7 L12,13 M12,16 L12,17"),Stroke=brush,StrokeThickness=1.8,StrokeStartLineCap=PenLineCap.Round,StrokeEndLineCap=PenLineCap.Round});
        AutomationProperties.SetName(canvas,state.Replace('_',' '));return canvas;
    }
    public static FrameworkElement ComponentIcon(string id)
    {
        string path=id switch{
            "python"=>"M3,5 L21,5 L21,19 L3,19 Z M6,9 L9,12 L6,15 M12,15 L17,15",
            "relate"=>"M4,6 C4,2 20,2 20,6 C20,10 4,10 4,6 Z M4,6 L4,18 C4,22 20,22 20,18 L20,6 M4,12 C4,16 20,16 20,12",
            "ollama"=>"M3,4 L21,4 L21,10 L3,10 Z M3,14 L21,14 L21,20 L3,20 Z M6,7 L8,7 M6,17 L8,17",
            _=>"M7,4 L17,4 L20,7 L20,17 L17,20 L7,20 L4,17 L4,7 Z M9,8 L9,16 M15,8 L15,16 M9,12 L15,12 M1,9 L4,9 M20,9 L23,9 M1,15 L4,15 M20,15 L23,15"};
        var icon=new Path{Width=24,Height=24,Data=Geometry.Parse(path),StrokeThickness=1.4,StrokeStartLineCap=PenLineCap.Round,StrokeEndLineCap=PenLineCap.Round,Stretch=Stretch.Uniform,IsHitTestVisible=false};icon.SetResourceReference(Shape.StrokeProperty,"Muted");return icon;
    }
    public static FrameworkElement Metrics(EvidenceMetric[] metrics)
    {
        var panel=new ResponsiveColumnsPanel{MaximumColumns=Math.Max(1,Math.Min(3,metrics.Length)),MinimumColumnWidth=92,Gap=6,Margin=new Thickness(0,7,0,7)};
        foreach(var metric in metrics)
        {
            var body=new StackPanel();body.Children.Add(Text(metric.Value,22,true,"Mint"));body.Children.Add(Text(metric.Label,11,false,"Muted"));
            var card=new Border{Child=body,Padding=new Thickness(5,5,5,5),BorderThickness=new Thickness(1,0,0,0)};card.SetResourceReference(Border.BorderBrushProperty,"Line");AutomationProperties.SetName(card,metric.Label+": "+metric.Value);panel.Children.Add(card);
        }
        return panel;
    }
}
