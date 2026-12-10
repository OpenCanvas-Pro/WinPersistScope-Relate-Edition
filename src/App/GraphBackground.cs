using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Shapes;
namespace RelatePreview;
public partial class MainWindow
{
    internal const int DefaultGraphBackgroundIndex=2;
    int graphBackgroundIndex=DefaultGraphBackgroundIndex;
    bool LightGraphBackground=>graphBackgroundIndex==1;
    readonly string[] graphBackgroundNames={"Identity teal","White","Black"};
    Brush SurfaceBrush(int index)=>index==1?Brushes.White:index==2?Brushes.Black:(Brush)FindResource("GraphSurface");
    Brush CanvasLabelBrush=>LightGraphBackground?Brushes.DarkSlateGray:Brushes.LightCyan;
    static readonly Brush LightCanvasSelection=new SolidColorBrush(Color.FromRgb(128,88,0));
    Brush CanvasSelectionBrush=>LightGraphBackground?LightCanvasSelection:Brushes.Gold;
    Brush CanvasHoverBrush=>LightGraphBackground?Brushes.Teal:(Brush)FindResource("Mint");
    Brush CanvasEdgeBrush(bool documentary)=>LightGraphBackground?(documentary?Brushes.SteelBlue:Brushes.DarkSlateGray):(documentary?Brushes.DeepSkyBlue:Brushes.SlateGray);
    Brush CanvasGhostBrush=>LightGraphBackground?Brushes.DarkSlateGray:new SolidColorBrush(Color.FromRgb(153,196,208));
    Rect BackgroundPickerExclusion()
    {
        if(GraphBackgroundPicker is null||!GraphBackgroundPicker.IsVisible)return Rect.Empty;
        var bounds=GraphBackgroundPicker.TransformToAncestor((Visual)GraphCanvas.Parent).TransformBounds(new Rect(GraphBackgroundPicker.RenderSize));bounds.Inflate(5,5);return bounds;
    }
    void ToggleGraphBackground(object sender,RoutedEventArgs e)
    {
        BackgroundOptions.Visibility=BackgroundOptions.Visibility==Visibility.Visible?Visibility.Collapsed:Visibility.Visible;
        if(BackgroundOptions.Visibility==Visibility.Visible)
        {
            BackgroundOptions.Children.Clear();
            for(int index=0;index<3;index++)if(index!=graphBackgroundIndex)
            {
                int choice=index;var button=new Button{Width=28,Height=28,Margin=new Thickness(0,4,0,0),Background=SurfaceBrush(index),BorderBrush=(Brush)FindResource("Muted"),BorderThickness=new Thickness(1),Style=(Style)FindResource("GraphBackgroundSwatch"),ToolTip=graphBackgroundNames[index]};
                AutomationProperties.SetName(button,"Use "+graphBackgroundNames[index]+" graph background");button.Click+=(_,_)=>ChooseGraphBackground(choice);BackgroundOptions.Children.Add(button);
            }
        }
        AutomationProperties.SetHelpText(BackgroundCurrent,"Current graph background: "+graphBackgroundNames[graphBackgroundIndex]+". Press to "+(BackgroundOptions.Visibility==Visibility.Visible?"close":"open")+" background colors.");QueueLabels();
    }
    void ChooseGraphBackground(int index)
    {
        if(index<0||index>2)return;
        graphBackgroundIndex=index;GraphViewport.Background=SurfaceBrush(index);BackgroundCurrent.Background=SurfaceBrush(index);
        BackgroundCurrent.ToolTip="Graph background: "+graphBackgroundNames[index];AutomationProperties.SetName(BackgroundCurrent,"Graph background: "+graphBackgroundNames[index]+". Choose background color.");
        BackgroundOptions.Visibility=Visibility.Collapsed;AutomationProperties.SetHelpText(BackgroundCurrent,"Current graph background: "+graphBackgroundNames[index]+". Press to open background colors.");BackgroundCurrent.Focus();StyleGraphBackground();UpdateGraphLabels();
    }
    void BackgroundPickerKeyDown(object sender,KeyEventArgs e)
    {
        if(e.Key!=Key.Escape)return;BackgroundOptions.Visibility=Visibility.Collapsed;AutomationProperties.SetHelpText(BackgroundCurrent,"Current graph background: "+graphBackgroundNames[graphBackgroundIndex]+". Press to open background colors.");BackgroundCurrent.Focus();QueueLabels();e.Handled=true;
    }
    void BackgroundPickerSizeChanged(object sender,SizeChangedEventArgs e)=>QueueLabels();
    void StyleGraphBackground()
    {
        if(GraphViewport is null)return;
        GraphViewport.Background=SurfaceBrush(graphBackgroundIndex);
        GhostFrontierNotice.Foreground=LightGraphBackground?Brushes.DarkSlateGray:(Brush)FindResource("Muted");GraphEmpty.Foreground=GhostFrontierNotice.Foreground;
        if(DatasetGraphEmpty is not null)foreach(var text in DatasetGraphEmpty.Children.OfType<TextBlock>())text.Foreground=LightGraphBackground?Brushes.DarkSlateGray:(Brush)FindResource(text.FontSize>=40?"Mint":text.FontWeight==FontWeights.SemiBold?"Ink":"Muted");
        if(DatasetEmptyGraphIcon is not null)
        {
            var accent=LightGraphBackground?Brushes.DarkSlateGray:(Brush)FindResource("Mint");
            foreach(var shape in DatasetEmptyGraphIcon.Children.OfType<System.Windows.Shapes.Shape>())
            {
                shape.Stroke=accent;
                if(shape is Ellipse)shape.Fill=SurfaceBrush(graphBackgroundIndex);
            }
        }
        foreach(var leader in labelLeaders.Values)leader.Stroke=LightGraphBackground?Brushes.DarkSlateGray:(Brush)FindResource("Muted");
        foreach(var v in relationshipVisuals)
        {
            bool linked=ProductRelationshipAdmitted(v.Key)||(v.Record.GetProperty("props").TryGetProperty("source_pointer",out var pointer)&&citedPointers.Contains(pointer.GetString()??""));v.BaseBrush=CanvasEdgeBrush(linked);
        }
        foreach(var node in ghostNodes.Values){node.Stroke=CanvasGhostBrush;node.Opacity=LightGraphBackground?.85:.64;}
        foreach(var line in ghostFrontierLayer.Children.OfType<Line>()){line.Stroke=CanvasGhostBrush;line.Opacity=LightGraphBackground?.75:.44;}
        foreach(var curve in ghostFrontierLayer.Children.OfType<System.Windows.Shapes.Path>()){curve.Stroke=CanvasGhostBrush;curve.Opacity=LightGraphBackground?.75:.44;}
        foreach(var arrow in ghostFrontierLayer.Children.OfType<Polygon>()){arrow.Fill=CanvasGhostBrush;arrow.Opacity=LightGraphBackground?.8:.5;}
        RefreshRelationshipPresentation();
    }
}
