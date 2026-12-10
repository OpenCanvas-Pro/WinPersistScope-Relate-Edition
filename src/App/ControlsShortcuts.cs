using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Media;
namespace RelatePreview;
public partial class MainWindow
{
    void InitializeControlsShortcuts()
    {
        GraphViewport.Focusable=true;AutomationProperties.SetName(GraphViewport,"Evidence graph canvas");AutomationProperties.SetHelpText(GraphViewport,"Focus here for graph navigation shortcuts. See Settings, Controls and Shortcuts.");
        GraphViewport.GotKeyboardFocus+=(_,_)=>GraphViewport.SetResourceReference(Border.BorderBrushProperty,"Mint");
        GraphViewport.LostKeyboardFocus+=(_,_)=>{if(!GraphViewport.IsKeyboardFocusWithin)GraphViewport.SetResourceReference(Border.BorderBrushProperty,"Line");};
        GraphViewport.MouseDown+=(_,e)=>{if(e.OriginalSource==GraphCanvas||e.OriginalSource==GraphViewport)GraphViewport.Focus();};
        UpdateExpansionTooltip();
        Loaded+=(_,_)=>{if(FindCatalogControl("NavToggle") is FrameworkElement toggle)toggle.ToolTip=ControlsCatalogPanel.Tooltip(ControlCatalog.Entries.Single(e=>e.Id=="app.sidebar"));};
        KeyDown+=(_,e)=>{if(!e.Handled&&DispatchGraphKey(e.Key,Keyboard.Modifiers,e.OriginalSource as DependencyObject,e.IsRepeat))e.Handled=true;};
        foreach(var entry in ControlCatalog.Entries.Where(e=>e.Control.Length>0))
            if(FindCatalogControl(entry.Control) is FrameworkElement control){control.ToolTip=ControlsCatalogPanel.Tooltip(entry);AutomationProperties.SetName(control,entry.Name);AutomationProperties.SetHelpText(control,entry.Description);}
        UpdateExpansionTooltip();
    }
    internal FrameworkElement? FindCatalogControl(string name)=>FindName(name) as FrameworkElement??Tabs.Template?.FindName(name,Tabs) as FrameworkElement;
    static DependencyObject? InputParent(DependencyObject item)=>item is Visual||item is System.Windows.Media.Media3D.Visual3D?VisualTreeHelper.GetParent(item):LogicalTreeHelper.GetParent(item);
    internal bool DispatchGraphKey(Key key,ModifierKeys modifiers,DependencyObject? source,bool repeat=false)
    {
        string? id=ControlCatalog.GraphKey(key,modifiers);if(id is null||source is null||Tabs.SelectedIndex!=2||!IsEnabled||graphClosed)return false;
        if(Window.GetWindow(source) is Window owner&&owner!=this)return false;
        if(Application.Current?.Windows.OfType<Window>().Any(w=>w!=this&&w.IsVisible&&w.IsActive)==true)return false;
        bool inside=false;
        for(var cursor=source;cursor is not null;cursor=InputParent(cursor))
        {
            if(cursor is TextBoxBase or PasswordBox or ComboBox or MenuBase)return false;
            if(cursor==GraphViewport)inside=true;
        }
        if(!inside&&id!="graph.expand")return false;
        if(nodeMenuContext is not null||BackgroundOptions.Visibility==Visibility.Visible||Mouse.Captured is not null)return false;
        // No transport, evidence admission or authorization methods are reachable from this dispatcher.
        if(id=="graph.expand") {if(repeat||!ToolbarExpand.IsEnabled)return false;ToolbarExpand.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));GraphViewport.Focus();return true;}
        if(id=="graph.restore")
        {
            if(repeat||busy||importing||NaturalLanguage.IsWorking)return false;
            if(graphExpanded){SetGraphExpanded(false);return true;}
            if(!ProductViewIsScoped()||!ProductRestoreView.IsEnabled)return false;
            ProductRestoreView.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));return true;
        }
        var target=id switch{"graph.zoom-in"=>ToolbarZoomIn,"graph.zoom-out"=>ToolbarZoomOut,"graph.fit"=>ToolbarFit,"graph.reset"=>ToolbarResetLayout,_=>null};
        if(target?.IsEnabled!=true||GraphToolbar.IsEnabled!=true||repeat&&id=="graph.reset")return false;
        target.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));return true;
    }
}
