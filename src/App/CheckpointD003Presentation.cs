using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Shapes;
namespace RelatePreview;
public partial class MainWindow
{
    string? automaticRadialCenter;
    void SynchronizeExplorationCenter(IReadOnlySet<string> eligible)
    {
        if(GraphLayout.SelectedIndex!=1||!exploration.Enabled||exploration.Root is not string rootId||!eligible.Contains(rootId))return;
        string? current=RadialCenter.SelectedItem as string;
        // A valid explicit choice survives even if currently hidden: never reveal it to satisfy presentation.
        if(current is not null&&eligible.Contains(current)&&automaticRadialCenter!=current)return;
        if(current==rootId)return;
        choosingRadialCenter=true;
        try{automaticRadialCenter=rootId;RadialCenter.SelectedItem=rootId;}finally{choosingRadialCenter=false;}
        layoutSnapshot=null;
    }
    Brush CorpusAccent(bool variant)=>variant?new SolidColorBrush(Color.FromRgb(182,165,235)):(Brush)FindResource("Mint");
    internal static FrameworkElement MetricIcon(bool relationship,Brush color)
    {
        var icon=new System.Windows.Shapes.Path{Width=17,Height=17,Stretch=Stretch.Uniform,Stroke=color,StrokeThickness=1.6,VerticalAlignment=VerticalAlignment.Center,Margin=new Thickness(0,0,8,0),IsHitTestVisible=false,Focusable=false};
        icon.Data=Geometry.Parse(relationship?"M8,4 V8 M3,12 V8 H13 V12 M10,2 A2,2 0 1 1 6,2 A2,2 0 1 1 10,2 M5,14 A2,2 0 1 1 1,14 A2,2 0 1 1 5,14 M15,14 A2,2 0 1 1 11,14 A2,2 0 1 1 15,14":"M16,8 A8,8 0 1 1 0,8 A8,8 0 1 1 16,8 M12,8 A4,4 0 1 1 4,8 A4,4 0 1 1 12,8");
        return icon;
    }
    FrameworkElement DatasetMetric(string count,string label,bool relationship,Brush accent)
    {
        var row=new StackPanel{Orientation=Orientation.Horizontal,Margin=new Thickness(0,0,24,8)};row.Children.Add(MetricIcon(relationship,accent));var words=new StackPanel();var number=PolishVisuals.Text(count,24,true);number.Foreground=accent;words.Children.Add(number);words.Children.Add(PolishVisuals.Text(label,12,false,"Muted"));row.Children.Add(words);return row;
    }
    void RefreshMI6Presentation()
    {
        if(!d002Initialized||integrationPaths is null)return;
        IntegratedCorpusBadge.Foreground=CorpusAccent(IntegratedVariant);
        if(graph.ValueKind==System.Text.Json.JsonValueKind.Object)
        {
            // Icons are structural presentation only. Counts still come directly from the admitted graph.
            WorkspaceMetrics.Inlines.Clear();var accent=CorpusAccent(IntegratedVariant);
            WorkspaceMetrics.Inlines.Add(new System.Windows.Documents.InlineUIContainer(MetricIcon(false,accent)){BaselineAlignment=BaselineAlignment.Center});
            WorkspaceMetrics.Inlines.Add(new System.Windows.Documents.Run(graph.GetProperty("nodes").GetArrayLength().ToString()){Foreground=accent,FontWeight=FontWeights.SemiBold});
            WorkspaceMetrics.Inlines.Add(new System.Windows.Documents.Run(" nodes · "));
            WorkspaceMetrics.Inlines.Add(new System.Windows.Documents.InlineUIContainer(MetricIcon(true,accent)){BaselineAlignment=BaselineAlignment.Center});
            WorkspaceMetrics.Inlines.Add(new System.Windows.Documents.Run(graph.GetProperty("edges").GetArrayLength().ToString()){Foreground=accent,FontWeight=FontWeights.SemiBold});
            WorkspaceMetrics.Inlines.Add(new System.Windows.Documents.Run(" directed relationships"+(IntegratedVariant?" · Experimental":"")));
        }
        if(ExplorerEmpty.Child is StackPanel empty)
        {
            var texts=empty.Children.OfType<TextBlock>().ToArray();if(texts.Length>1){texts[0].Text=IntegratedVariant?"Guided investigation unavailable":"No investigation records yet";texts[1].Text=IntegratedVariant?"The active dataset, G02-VAR-01, supports visual graph exploration and Agent SMITH investigations. SMITH supporting evidence and execution details are available in the Investigation Workspace.":"Complete a Guided investigation on G02 to inspect its original execution record here. Agent SMITH evidence and execution details are available in the Investigation Workspace.";}
        }
    }
    void InitializeMI6Presentation()
    {
        NaturalLanguage.SettingsRequested+=()=>{GoSettings(this,new RoutedEventArgs());SettingsTabs.SelectedIndex=0;Dispatcher.InvokeAsync(()=>SettingsCheckButton.Focus(),System.Windows.Threading.DispatcherPriority.Loaded);};
        TooltipLifecycle.Install(this);
        foreach(TabItem item in InspectorTabs.Items)item.ToolTip=item.Header+" · investigation panel";
        foreach(TabItem item in SmithModes.Items)if(item!=GuidedModeTab)item.ToolTip="Ask Agent SMITH about recorded evidence. Local AI prerequisites and execution guards apply.";
        StyleGraphBackground();RefreshMI6Presentation();
    }
}
