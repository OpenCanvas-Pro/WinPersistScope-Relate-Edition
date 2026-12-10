using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Data;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Media;
namespace RelatePreview;

// Keep informational TextBlocks and their bindings. Allocate one native read-only
// editor only while the user selects text; never replace executable controls.
public static class InformationCopy
{
    static readonly DependencyProperty AttachedProperty=DependencyProperty.RegisterAttached("Attached",typeof(bool),typeof(InformationCopy),new PropertyMetadata(false));
    static SelectionAdorner? active;
    static bool registered;
    internal static void Register()
    {
        if(registered)return;registered=true;
        EventManager.RegisterClassHandler(typeof(TextBlock),FrameworkElement.LoadedEvent,new RoutedEventHandler((sender,_)=>{if(sender is TextBlock text&&Window.GetWindow(text) is MainWindow)Attach(text);}));
    }
    internal static bool Eligible(TextBlock text)
    {
        if(text.Inlines.OfType<Hyperlink>().Any())return false; // Preserve native link activation and keyboard focus.
        // Template-generated informational data may be copied; executable ancestors remain excluded.
        for(DependencyObject? p=text;p is not null;p=VisualTreeHelper.GetParent(p))
        {
            if(p is ButtonBase or ComboBox or ListBox or MenuBase or ToolTip or TextBoxBase)return false;
            if(p is Canvas)return false; // Graph labels copy through the existing inspector.
            if(p is FrameworkElement f&&f.Name is "AppHeader" or "CaptionControls")return false;
            if(p is TabItem tab&&tab.Header is FrameworkElement header&&(header==text||header.IsAncestorOf(text)))return false;
            if(p is ContentPresenter presenter&&presenter.ContentSource=="Header")return false;
        }
        return true;
    }
    internal static void AttachTree(DependencyObject root)
    {
        if(root is TextBlock text)Attach(text);
        for(int i=0;i<VisualTreeHelper.GetChildrenCount(root);i++)AttachTree(VisualTreeHelper.GetChild(root,i));
    }
    internal static void Attach(TextBlock text)
    {
        if((bool)text.GetValue(AttachedProperty)||text.ContextMenu is not null||!Eligible(text))return;text.SetValue(AttachedProperty,true);
        var menu=new ContextMenu();var copy=new MenuItem{Header="Copy text"};copy.Click+=(_,_)=>{string value=ReadableText(text);if(value.Length>0)Clipboard.SetText(value);};menu.Items.Add(copy);
        var select=new MenuItem{Header="Select text"};select.Click+=(_,_)=>Begin(text,new Point(),true);menu.Items.Add(select);text.ContextMenu=menu;
        text.PreviewMouseLeftButtonDown+=(_,e)=>{Begin(text,e.GetPosition(text),false);e.Handled=true;};
        text.Unloaded+=(_,_)=>{if(active?.Owner==text)active.Close();};
    }
    internal static string ReadableText(TextBlock text)=>text.Inlines.OfType<InlineUIContainer>().Any()?string.Concat(text.Inlines.OfType<Run>().Select(run=>run.Text)):text.Text;
    sealed class VisibleText(TextBlock owner):IValueConverter
    {
        public object Convert(object value,Type targetType,object parameter,System.Globalization.CultureInfo culture)=>ReadableText(owner);
        public object ConvertBack(object value,Type targetType,object parameter,System.Globalization.CultureInfo culture)=>throw new NotSupportedException();
    }
    internal static TextBox? Begin(TextBlock owner,Point point,bool all)
    {
        active?.Close();var layer=AdornerLayer.GetAdornerLayer(owner);if(layer is null)return null;
        var a=new SelectionAdorner(owner,layer);active=a;layer.Add(a);a.Measure(owner.RenderSize);a.Arrange(new Rect(owner.RenderSize));a.UpdateLayout();a.Editor.Focus();
        int index=a.Editor.GetCharacterIndexFromPoint(point,true);a.Anchor=Math.Max(0,index);if(all)a.Editor.SelectAll();else {a.Editor.Select(a.Anchor,0);owner.CaptureMouse();}
        return a.Editor;
    }
    sealed class SelectionAdorner:Adorner
    {
        internal readonly TextBlock Owner;internal readonly TextBox Editor;internal int Anchor;
        readonly AdornerLayer layer;readonly MouseEventHandler move;readonly MouseButtonEventHandler up;
        internal SelectionAdorner(TextBlock owner,AdornerLayer layer):base(owner)
        {
            Owner=owner;this.layer=layer;
            Editor=new SelectableText{FontFamily=owner.FontFamily,FontSize=owner.FontSize,FontWeight=owner.FontWeight,FontStyle=owner.FontStyle,FontStretch=owner.FontStretch,TextWrapping=owner.TextWrapping,Padding=owner.Padding,Foreground=Brushes.Transparent,SelectionTextBrush=Brushes.Transparent,SelectionBrush=new SolidColorBrush(Color.FromArgb(80,125,248,225)),CaretBrush=owner.Foreground,TextAlignment=owner.TextAlignment,FlowDirection=owner.FlowDirection,IsReadOnly=true};
            Editor.SetBinding(TextBox.TextProperty,new Binding(nameof(TextBlock.Text)){Source=owner,Mode=BindingMode.OneWay,Converter=new VisibleText(owner)});AddVisualChild(Editor);AddLogicalChild(Editor); // Original glyphs stay visible: native TextBox content metrics must not replace TextBlock layout.
            move=(_,e)=>{if(!owner.IsMouseCaptured)return;int end=Math.Max(0,Editor.GetCharacterIndexFromPoint(e.GetPosition(owner),true));Editor.Select(Math.Min(Anchor,end),Math.Abs(end-Anchor));};
            up=(_,_)=>owner.ReleaseMouseCapture();owner.PreviewMouseMove+=move;owner.PreviewMouseLeftButtonUp+=up;
            Editor.LostKeyboardFocus+=(_,_)=>Editor.Dispatcher.InvokeAsync(()=>{if(!Editor.IsKeyboardFocusWithin&&Editor.ContextMenu?.IsOpen!=true)Close();});
            var menu=new ContextMenu();menu.Items.Add(new MenuItem{Header="Copy",Command=ApplicationCommands.Copy,CommandTarget=Editor});menu.Items.Add(new MenuItem{Header="Select all",Command=ApplicationCommands.SelectAll,CommandTarget=Editor});Editor.ContextMenu=menu;
            menu.Closed+=(_,_)=>{if(!Editor.IsKeyboardFocusWithin)Close();};
        }
        internal void Close(){if(active!=this)return;Owner.ReleaseMouseCapture();Owner.PreviewMouseMove-=move;Owner.PreviewMouseLeftButtonUp-=up;layer.Remove(this);active=null;}
        protected override int VisualChildrenCount=>1;
        protected override Visual GetVisualChild(int index)=>Editor;
        protected override Size MeasureOverride(Size constraint){Editor.Measure(Owner.RenderSize);return Owner.RenderSize;}
        protected override Size ArrangeOverride(Size finalSize){Editor.Arrange(new Rect(finalSize));return finalSize;}
    }
}

public partial class MainWindow
{
    void InitializeInformationCopy()
    {
        InformationCopy.Register();
        Loaded+=(_,_)=>InformationCopy.AttachTree((Visual)Content);
        AddHandler(Selector.SelectionChangedEvent,new SelectionChangedEventHandler((_,e)=>{if(e.Source is TabControl)Dispatcher.InvokeAsync(()=>InformationCopy.AttachTree((Visual)Content),System.Windows.Threading.DispatcherPriority.Loaded);}));
        AddHandler(Expander.ExpandedEvent,new RoutedEventHandler((_,e)=>{if(e.Source is Expander expander)Dispatcher.InvokeAsync(()=>InformationCopy.AttachTree(expander),System.Windows.Threading.DispatcherPriority.Loaded);}));
    }
}
