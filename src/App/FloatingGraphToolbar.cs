namespace RelatePreview;
public partial class MainWindow
{
    bool toolbarInitialized;
    void GraphToolbarLoaded(object sender,System.Windows.RoutedEventArgs e)
    {
        if(!toolbarInitialized)
        {
            toolbarInitialized=true;
            GraphViewport.SizeChanged+=(_,_)=>UpdateToolbarOrientation();
            Tabs.SelectionChanged+=(_,change)=>{if(change.Source==Tabs && graphExpanded && Tabs.SelectedIndex!=2)SetGraphExpanded(false);};
            Closed+=(_,_)=>{if(graphExpanded)SetGraphExpanded(false,false);};
        }
        UpdateToolbarOrientation();
    }
    void UpdateToolbarOrientation()
    {
        if(GraphToolbarActions is not null)GraphToolbarActions.Orientation=GraphViewport.ActualWidth<270?System.Windows.Controls.Orientation.Vertical:System.Windows.Controls.Orientation.Horizontal;
    }
    void UpdateGraphToolbarState()
    {
        UpdateProductRestoreStatus();
        if(GraphToolbar is not null)GraphToolbar.IsEnabled=!graphClosed && nodeButtons.Count>0;
    }
}
