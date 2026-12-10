using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
namespace RelatePreview;

// Output text supports native mouse/keyboard selection and Copy, while remaining immutable.
public sealed class SelectableText : TextBox
{
    public SelectableText()
    {
        Style = null; ContextMenu=ReadOnlyCopyMenu.Create(this);
        IsReadOnly = true;
        IsReadOnlyCaretVisible = true;
        AcceptsReturn = true;
        TextWrapping = TextWrapping.Wrap;
        Background = Brushes.Transparent;
        BorderThickness = new Thickness(0);
        Padding = new Thickness(0);
        MinHeight = 0;
        HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled;
        VerticalScrollBarVisibility = ScrollBarVisibility.Disabled;
        SetResourceReference(ForegroundProperty, "Ink");
    }
}

public static class ReadOnlyCopyMenu
{
    public static ContextMenu Create(System.Windows.Controls.Primitives.TextBoxBase text)
    {
        var menu=new ContextMenu();menu.Items.Add(new MenuItem{Header="Copy",Command=System.Windows.Input.ApplicationCommands.Copy,CommandTarget=text});menu.Items.Add(new MenuItem{Header="Select all",Command=System.Windows.Input.ApplicationCommands.SelectAll,CommandTarget=text});
        var all=new MenuItem{Header="Copy all"};all.Click+=(_,_)=>{text.SelectAll();text.Copy();};menu.Items.Add(all);return menu;
    }
}
