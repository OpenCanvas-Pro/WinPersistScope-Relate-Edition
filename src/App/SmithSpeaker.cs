using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
namespace RelatePreview;
public static class SmithSpeaker
{
    public static readonly DependencyProperty ReducedMotionProperty=DependencyProperty.RegisterAttached("ReducedMotion",typeof(bool),typeof(SmithSpeaker),new FrameworkPropertyMetadata(false,FrameworkPropertyMetadataOptions.Inherits));
    public static bool GetReducedMotion(DependencyObject value)=>(bool)value.GetValue(ReducedMotionProperty);
    public static void SetReducedMotion(DependencyObject value,bool reduced)=>value.SetValue(ReducedMotionProperty,reduced);
    public static FrameworkElement Create()
    {
        var header=new Grid{Tag="SmithResponseHeader",Margin=new Thickness(0,6,0,6)};
        header.ColumnDefinitions.Add(new ColumnDefinition{Width=new GridLength(1,GridUnitType.Star)});header.ColumnDefinitions.Add(new ColumnDefinition{Width=GridLength.Auto});
        var identity=new StackPanel{Orientation=Orientation.Horizontal};header.Children.Add(identity);
        var identityBrush=new SolidColorBrush(Color.FromRgb(0x00,0xFF,0x41));identityBrush.Freeze();
        var icon=new ContentControl{Width=24,Height=24,Margin=new Thickness(0,0,8,0),Focusable=false,ToolTip="Mr. Anderson, I see you."};
        System.Windows.Automation.AutomationProperties.SetName(icon,"Agent SMITH");
        icon.SetResourceReference(FrameworkElement.StyleProperty,"SmithGlassesIcon");icon.Foreground=identityBrush;
        // Resource is also available in isolated offline response controls, outside MainWindow.
        if(Application.Current is null){var resources=new ResourceDictionary{Source=new Uri("/WinPersistScope.RelatePreview;component/Resources/SmithGlassesIcon.xaml",UriKind.Relative)};icon.Resources.MergedDictionaries.Add(resources);}
        identity.Children.Add(icon);identity.Children.Add(new SelectableText{Text="SMITH",Foreground=identityBrush,FontWeight=FontWeights.SemiBold,VerticalAlignment=VerticalAlignment.Center});return header;
    }
    internal static void BindCopy(Grid header,string complete,Action<string> feedback)
    {
        foreach(var old in header.Children.OfType<Button>().ToArray())header.Children.Remove(old);
        var copy=new Button{Tag=complete,ToolTip="Copy response",Padding=new Thickness(6),MinWidth=30,MinHeight=30,VerticalAlignment=VerticalAlignment.Center,HorizontalAlignment=HorizontalAlignment.Right};
        var glyph=new TextBlock{Text="\uE8C8",FontFamily=new FontFamily("Segoe MDL2 Assets"),FontSize=16};copy.Content=glyph;System.Windows.Automation.AutomationProperties.SetName(copy,"Copy response");
        copy.Click+=(_,_)=>{try{Clipboard.SetText((string)copy.Tag);feedback("Response copied.");}catch(System.Runtime.InteropServices.COMException){feedback("Clipboard is unavailable. Select the response and try Copy.");}};
        Grid.SetColumn(copy,1);header.Children.Add(copy);
    }
}
