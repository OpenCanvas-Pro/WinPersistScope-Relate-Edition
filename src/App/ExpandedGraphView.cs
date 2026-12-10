using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Shell;
namespace RelatePreview;
public partial class MainWindow
{
    bool graphExpanded;
    void UpdateExpansionTooltip()
    {
        var entry=ControlCatalog.Entries.Single(e=>e.Id=="graph.expand");
        ToolbarExpand.ToolTip=ControlsCatalogPanel.Tooltip(entry with{Name=graphExpanded?"Restore workspace":"Expand graph",Description=graphExpanded?"Restore the normal workspace arrangement.":"Expand the graph workspace for a larger investigation area."});
    }
    Panel? explorationStatusHome;int explorationStatusIndex;
    Grid? graphViewportHome;
    int graphViewportHomeIndex;
    double savedCaptionHeight;
    Visibility savedTabsVisibility,savedHeaderVisibility,savedStatusVisibility;
    void ToggleExpandedGraph(object sender,RoutedEventArgs e)=>SetGraphExpanded(!graphExpanded);
    void SetGraphExpanded(bool expanded,bool restoreFocus=true)
    {
        if(expanded==graphExpanded)return;
        var chrome=WindowChrome.GetWindowChrome(this);
        if(expanded)
        {
            graphViewportHome=(Grid)GraphViewport.Parent;graphViewportHomeIndex=graphViewportHome.Children.IndexOf(GraphViewport);
            savedCaptionHeight=chrome.CaptionHeight;chrome.CaptionHeight=36;
            savedTabsVisibility=Tabs.Visibility;savedHeaderVisibility=AppHeader.Visibility;savedStatusVisibility=AppStatusHost.Visibility;
            graphExpanded=true;ExpandedGraphHost.Visibility=Visibility.Visible;
            Tabs.Visibility=Visibility.Collapsed;AppHeader.Visibility=Visibility.Collapsed;AppStatusHost.Visibility=Visibility.Collapsed;
            graphViewportHome.Children.Remove(GraphViewport);ExpandedGraphSlot.Children.Add(GraphViewport);
            explorationStatusHome=(Panel)ProgressiveStatusHost.Parent;explorationStatusIndex=explorationStatusHome.Children.IndexOf(ProgressiveStatusHost);explorationStatusHome.Children.Remove(ProgressiveStatusHost);ExpandedExplorationStatusSlot.Children.Add(ProgressiveStatusHost);
        }
        else
        {
            graphExpanded=false;ExpandedGraphSlot.Children.Remove(GraphViewport);
            graphViewportHome!.Children.Insert(graphViewportHomeIndex,GraphViewport);
            ExpandedExplorationStatusSlot.Children.Remove(ProgressiveStatusHost);explorationStatusHome!.Children.Insert(explorationStatusIndex,ProgressiveStatusHost);
            ExpandedGraphHost.Visibility=Visibility.Collapsed;chrome.CaptionHeight=savedCaptionHeight;
            Tabs.Visibility=savedTabsVisibility;AppHeader.Visibility=savedHeaderVisibility;AppStatusHost.Visibility=savedStatusVisibility;
        }
        GraphExpandGlyph.Data=Geometry.Parse(expanded?
            "M2,6 H6 V2 M2,2 L6,6 M12,2 V6 H16 M16,2 L12,6 M16,12 H12 V16 M16,16 L12,12 M6,16 V12 H2 M2,16 L6,12":
            "M6,2 H2 V6 M2,2 L7,7 M12,2 H16 V6 M16,2 L11,7 M16,12 V16 H12 M16,16 L11,11 M6,16 H2 V12 M2,16 L7,11");
        UpdateExpansionTooltip();
        AutomationProperties.SetName(ToolbarExpand,expanded?"Restore workspace":"Expand graph");
        AutomationProperties.SetHelpText(ToolbarExpand,expanded?"Return the graph to the investigation workspace. Escape also returns.":"Fill the application window with the graph. Press Escape to return to the workspace.");
        UpdateToolbarOrientation();
        if(!graphClosed)
        {
            QueueViewportFit();
            if(restoreFocus)Dispatcher.InvokeAsync(()=>{if(!graphClosed)ToolbarExpand.Focus();},System.Windows.Threading.DispatcherPriority.Loaded);
        }
    }
}
