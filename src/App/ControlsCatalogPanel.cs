using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Media;
namespace RelatePreview;

public sealed class ControlsCatalogPanel : UserControl
{
    internal readonly TextBox Search=new(){Margin=new Thickness(0,8,12,8),MinWidth=160,VerticalContentAlignment=VerticalAlignment.Center};
    internal readonly ComboBox Category=new(){MinWidth=190,Margin=new Thickness(0,8,0,8)};
    internal readonly TextBlock Count=new(){Margin=new Thickness(0,6,0,12)};
    readonly StackPanel groups=new();
    public ControlsCatalogPanel()
    {
        var grid=new Grid{Margin=new Thickness(4,14,4,0)};grid.RowDefinitions.Add(new(){Height=GridLength.Auto});grid.RowDefinitions.Add(new(){Height=new GridLength(1,GridUnitType.Star)});
        var top=new StackPanel();var heading=new StackPanel{Orientation=Orientation.Horizontal};var keyboard=Label("\uE765",21);keyboard.FontFamily=new FontFamily("Segoe MDL2 Assets");keyboard.Width=24;keyboard.Margin=new Thickness(0,3,10,3);keyboard.VerticalAlignment=VerticalAlignment.Center;heading.Children.Add(keyboard);heading.Children.Add(Label("Controls & Shortcuts",20,true));top.Children.Add(heading);
        top.Children.Add(Label("Discover commands, understand their purpose and navigate your investigation.",13));
        var filters=new Grid();filters.ColumnDefinitions.Add(new(){Width=new GridLength(1,GridUnitType.Star)});filters.ColumnDefinitions.Add(new(){Width=GridLength.Auto});
        Search.ToolTip="Search commands, descriptions, categories, shortcuts and mouse gestures";AutomationProperties.SetName(Search,"Search commands");AutomationProperties.SetHelpText(Search,"Filters this read-only catalog; never executes commands.");
        // Native overlaid placeholder remains visible until typing, without placing prompt text in the query.
        var searchHost=new Grid();searchHost.Children.Add(Search);var placeholder=Label("Search commands…",13);placeholder.Margin=new Thickness(12,0,20,0);placeholder.VerticalAlignment=VerticalAlignment.Center;placeholder.IsHitTestVisible=false;searchHost.Children.Add(placeholder);
        Search.TextChanged+=(_,_)=>{placeholder.Visibility=Search.Text.Length==0?Visibility.Visible:Visibility.Collapsed;Refresh();};
        Category.ItemsSource=new[]{"All categories"}.Concat(ControlCatalog.Entries.Select(e=>e.Category).Distinct()).ToArray();Category.SelectedIndex=0;AutomationProperties.SetName(Category,"Command category");Category.SelectionChanged+=(_,_)=>Refresh();
        filters.Children.Add(searchHost);Grid.SetColumn(Category,1);filters.Children.Add(Category);top.Children.Add(filters);top.Children.Add(Count);grid.Children.Add(top);
        var scroll=new ScrollViewer{VerticalScrollBarVisibility=ScrollBarVisibility.Auto,HorizontalScrollBarVisibility=ScrollBarVisibility.Disabled,Content=groups};Grid.SetRow(scroll,1);grid.Children.Add(scroll);Content=grid;Refresh();
    }
    static TextBlock Label(string text,double size=13,bool strong=false)
    {
        var label=new TextBlock{Text=text,TextWrapping=TextWrapping.Wrap,FontSize=size,FontWeight=strong?FontWeights.SemiBold:FontWeights.Normal,Margin=new Thickness(0,3,0,3)};label.SetResourceReference(TextBlock.ForegroundProperty,strong?"Ink":"Muted");return label;
    }
    internal void Refresh()
    {
        var matches=ControlCatalog.Filter(Search.Text,Category.SelectedItem as string??"All categories").ToArray();Count.Text=$"{matches.Length} of {ControlCatalog.Entries.Count} commands · fixed bindings and current controls";groups.Children.Clear();
        if(matches.Length==0)groups.Children.Add(Label("No matching commands.",16,true));
        foreach(var group in matches.GroupBy(e=>e.Category))
        {
            var stack=new StackPanel();var heading=Label(group.Key,14,true);heading.SetResourceReference(TextBlock.ForegroundProperty,"Mint");stack.Children.Add(heading);
            foreach(var entry in group)
            {
                var row=new Grid{Margin=new Thickness(0,10,0,10)};row.ColumnDefinitions.Add(new(){Width=new GridLength(28)});row.ColumnDefinitions.Add(new(){Width=new GridLength(1,GridUnitType.Star)});row.ColumnDefinitions.Add(new(){Width=GridLength.Auto});
                var icon=Label(entry.Icon,17);icon.SetResourceReference(TextBlock.ForegroundProperty,"Mint");row.Children.Add(icon);
                var text=new StackPanel{Margin=new Thickness(0,0,16,0)};text.Children.Add(Label(entry.Name,14,true));text.Children.Add(Label(entry.Description));text.Children.Add(Label(entry.Context+" · "+entry.Interaction,11));Grid.SetColumn(text,1);row.Children.Add(text);
                var gestures=new StackPanel{VerticalAlignment=VerticalAlignment.Center,MaxWidth=180};
                if(entry.Keyboard.Length>0){var cap=new Border{CornerRadius=new CornerRadius(5),BorderThickness=new Thickness(1),Padding=new Thickness(10,6,10,6),Child=Label(entry.Keyboard,12,true)};cap.SetResourceReference(Border.BackgroundProperty,"Sidebar");cap.SetResourceReference(Border.BorderBrushProperty,"Line");gestures.Children.Add(cap);}
                else gestures.Children.Add(Label(entry.Interaction is "Mouse gesture" or "Text input"?"Not applicable":"Unassigned",11));
                if(entry.Mouse.Length>0)gestures.Children.Add(Label("Mouse · "+entry.Mouse,11));Grid.SetColumn(gestures,2);row.Children.Add(gestures);
                if(entry.Availability.Length>0)row.ToolTip=entry.Availability;AutomationProperties.SetName(row,entry.Name);stack.Children.Add(row);
                var line=new Border{Height=1};line.SetResourceReference(Border.BackgroundProperty,"Line");stack.Children.Add(line);
            }
            var card=new Border{Padding=new Thickness(18),Margin=new Thickness(0,0,0,12),CornerRadius=new CornerRadius(9),Child=stack};card.SetResourceReference(Border.BackgroundProperty,"Panel");groups.Children.Add(card);
        }
        groups.Children.Add(Label("Keyboard shortcuts depend on the active view and keyboard focus. For graph shortcuts, focus the graph canvas first. This catalog is provided for reference.",12));
    }
    internal static ToolTip Tooltip(ControlDescription entry)
    {
        var panel=new StackPanel{MaxWidth=330};panel.Children.Add(Label(entry.Name+(entry.Keyboard.Length>0?"   [ "+entry.Keyboard+" ]":""),14,true));panel.Children.Add(Label(entry.Description));panel.Children.Add(Label(entry.Context+(entry.Availability.Length>0?" · "+entry.Availability:""),11));var tip=new ToolTip{Content=panel};tip.SetResourceReference(Control.BackgroundProperty,"Sidebar");tip.SetResourceReference(Control.BorderBrushProperty,"Line");tip.SetResourceReference(Control.ForegroundProperty,"Ink");return tip;
    }
}
