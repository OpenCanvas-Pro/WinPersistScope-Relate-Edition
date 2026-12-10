using System.Windows;
using System.Windows.Controls;
namespace RelatePreview;

public partial class MainWindow
{
    // Presentation only: all measurements are WPF DIPs, never physical display claims.
    void InitializeCheckpointDLayout()
    {
        OverviewCards.SizeChanged+=(_,_)=>OverviewCards.Columns=OverviewCards.ActualWidth>=1080?3:OverviewCards.ActualWidth>=650?2:1;
        SizeChanged+=(_,_)=>UpdateCheckpointDLayout();
        Loaded+=(_,_)=>UpdateCheckpointDLayout();
        GraphViewport.SizeChanged+=(_,_)=>Dispatcher.InvokeAsync(()=>ResetGraph(this,new RoutedEventArgs()));
        // The containing mode/page focus adorner must not outline the whole answer region.
        // Retain keyboard navigation; interactive child controls keep their own visible focus indicators.
        SmithModes.FocusVisualStyle=null;
        NaturalLanguage.FocusVisualStyle=null;
    }
    void UpdateCheckpointDLayout()
    {
        if(ActualWidth<=0)return;
        if(ActualWidth<1200&&!sidebarCompact)ToggleSidebar(this,new RoutedEventArgs());
        if(!panelHidden)InspectorWidth.Width=new GridLength(Math.Clamp(ActualWidth*.28,320,600));
        if(HeaderIndicators is not null)HeaderIndicators.Visibility=ActualWidth<1100?Visibility.Collapsed:Visibility.Visible;
    }
}
