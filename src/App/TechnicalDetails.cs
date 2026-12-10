using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
namespace RelatePreview;

// Presentation-only action. It never serializes, changes or executes its content.
internal static class TechnicalDetails
{
    internal static void Attach(Expander expander,StackPanel body,Button? save=null)
    {
        var actions=new Grid{Margin=new Thickness(0,8,0,4)};
        actions.ColumnDefinitions.Add(new(){Width=new GridLength(1,GridUnitType.Star)});
        actions.ColumnDefinitions.Add(new(){Width=GridLength.Auto});
        var collapse=new Button{Content="⌃ Collapse details",HorizontalAlignment=HorizontalAlignment.Left,Padding=new Thickness(10,6,10,6)};
        AutomationProperties.SetName(collapse,"Collapse "+expander.Header);
        collapse.Click+=(_,_)=>Collapse(expander);
        actions.Children.Add(collapse);
        if(save is not null){body.Children.Remove(save);Grid.SetColumn(save,1);actions.Children.Add(save);}
        body.Children.Add(actions);
    }
    internal static void Collapse(Expander expander)
    {
        expander.IsExpanded=false;
        expander.BringIntoView();
        // Focus the actual header toggle; this preserves normal Tab/Shift+Tab behavior.
        expander.ApplyTemplate();
        if(expander.Template?.FindName("HeaderSite",expander) is UIElement header)header.Focus();else expander.Focus();
    }
}
