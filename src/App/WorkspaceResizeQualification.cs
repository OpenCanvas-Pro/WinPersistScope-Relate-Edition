using System.IO;
using System.Text.Json;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Threading;
namespace RelatePreview;
public partial class MainWindow
{
    public async Task QualifyWorkspaceResize(string output,string input)
    {
        Directory.CreateDirectory(System.IO.Path.GetDirectoryName(output)!);
        var checks=new Dictionary<string,bool>();var states=new List<object>();string? failure=null;
        async Task Settle(){await Task.Delay(140);await Dispatcher.InvokeAsync(()=>{},DispatcherPriority.ContextIdle);UpdateLayout();}
        string EvidenceState()=>JsonSerializer.Serialize(new{source=graph.GetRawText(),root=exploration.Root,depth=exploration.Depth,visible=exploration.Visible().OrderBy(x=>x),expanded=exploration.Expanded.OrderBy(x=>x),selectedNode});
        void Audit(string name,string before)
        {
            var workspace=(Grid)((TabItem)Tabs.Items[2]).Content;var sidebar=(Border)Tabs.Template.FindName("Sidebar",Tabs);
            double expected=Tabs.ActualWidth-sidebar.ActualWidth-44;
            var origin=workspace.TransformToAncestor(Tabs).Transform(new Point());
            var toolbar=GraphToolbar.TransformToAncestor(GraphViewport).TransformBounds(new Rect(GraphToolbar.RenderSize));
            checks[name+"-WorkspaceFillsAvailableWidth"]=Math.Abs(workspace.ActualWidth-expected)<=2 && Math.Abs(origin.X-sidebar.ActualWidth-22)<=2;
            checks[name+"-ToolbarAnchored"]=Math.Abs(GraphViewport.ActualWidth-toolbar.Right-17)<=2 && Math.Abs(GraphViewport.ActualHeight-toolbar.Bottom-17)<=2;
            if(GuidanceSummary.IsVisible){var card=GuidanceSummary.TransformToAncestor(GraphViewport).TransformBounds(new Rect(GuidanceSummary.RenderSize));checks[name+"-CardAligned"]=Math.Abs(card.Bottom-toolbar.Bottom)<=1;}
            checks[name+"-EvidenceAndExplorationUnchanged"]=EvidenceState()==before;
            states.Add(new{name,window=WindowState.ToString(),compact=sidebarCompact,progressive=exploration.Enabled,layout=appliedLayout,expected,width=workspace.ActualWidth,left=origin.X,viewportWidth=GraphViewport.ActualWidth});
        }
        try
        {
            Width=1520;Height=960;ReduceMotion.IsChecked=true;LoadDynamicPreview(input);await Settle();
            for(int compact=0;compact<2;compact++)
            {
                if(sidebarCompact!=(compact==1))ToggleSidebar(this,new RoutedEventArgs());
                Tabs.SelectedIndex=0;Tabs.SelectedIndex=2;await Settle();
                for(int layout=0;layout<3;layout++)for(int progressive=0;progressive<3;progressive++)
                {
                    WindowState=WindowState.Normal;GraphLayout.SelectedIndex=layout;ProgressiveToggle.IsChecked=false;SelectNode("E-0002");
                    if(progressive>0)ProgressiveToggle.IsChecked=true;
                    if(progressive==1)ExploreResetClick(this,new RoutedEventArgs());
                    if(progressive==2)ExploreNextClick(this,new RoutedEventArgs());
                    await Settle();string before=EvidenceState();string name=$"{compact}-{layout}-{progressive}";
                    Audit(name+"-normal",before);WindowState=WindowState.Maximized;await Settle();Audit(name+"-maximized",before);
                    if(compact==1&&progressive==1)await CapturePolish(output+"-"+appliedLayout+"-maximized.png");
                    WindowState=WindowState.Normal;await Settle();Audit(name+"-restored",before);
                }
            }
        }catch(Exception ex){failure=ex.ToString();}
        File.WriteAllText(output,JsonSerializer.Serialize(new{status=failure is null&&checks.Values.All(x=>x)?"PASS":"FAIL",checks,states,failure,scope="Actual WPF normal/maximize/restore; three layouts, progressive off/root-only/one-hop, expanded/compact sidebar; no host operations."},new JsonSerializerOptions{WriteIndented=true}));
    }
}
