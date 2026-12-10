using System.IO;
using System.Text.Json;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Threading;
namespace RelatePreview;
public partial class MainWindow
{
    public async Task QualifyProgressiveFit(string output,string input)
    {
        Directory.CreateDirectory(System.IO.Path.GetDirectoryName(output)!);var checks=new Dictionary<string,bool>();var states=new List<object>();string? failure=null;
        async Task Settle(){await Task.Delay(140);await Dispatcher.InvokeAsync(()=>{},DispatcherPriority.ContextIdle);UpdateLayout();}
        Rect BodyExtent()
        {
            var bounds=Rect.Empty;
            foreach(var pair in nodeButtons){var p=graphPoints[pair.Key];bounds.Union(new Rect(p.X-pair.Value.Width/2,p.Y-pair.Value.Height/2,pair.Value.Width,pair.Value.Height));}
            foreach(var pair in ghostNodes){var p=ghostPoints[pair.Key];bounds.Union(new Rect(p.X-pair.Value.Width/2,p.Y-pair.Value.Height/2,pair.Value.Width,pair.Value.Height));}
            return bounds;
        }
        string VisibilityState()=>JsonSerializer.Serialize(new{snapshot=graph.GetRawText(),root=exploration.Root,grants=exploration.Expanded.OrderBy(x=>x),active=nodeButtons.Keys.OrderBy(x=>x),ghost=ghostNodes.Keys.OrderBy(x=>x),selectedNode});
        void Audit(string name,string source)
        {
            var bounds=BodyExtent();double scale=GraphScale.ScaleX;
            var screen=new Rect(bounds.X*scale+GraphTranslate.X,bounds.Y*scale+GraphTranslate.Y,bounds.Width*scale,bounds.Height*scale);
            double dx=screen.X+screen.Width/2-GraphViewport.ActualWidth/2,dy=screen.Y+screen.Height/2-GraphViewport.ActualHeight/2;
            checks[name+"-Centered"]=Math.Abs(dx)<=1&&Math.Abs(dy)<=1;
            checks[name+"-AllActiveAndGhostBodiesFramed"]=screen.Left>=15&&screen.Top>=15&&screen.Right<=GraphViewport.ActualWidth-15&&screen.Bottom<=GraphViewport.ActualHeight-15;
            checks[name+"-SourceUnchanged"]=graph.GetRawText()==source;
            checks[name+"-CountsAndGroupsPreserved"]=exploration.Visible().SetEquals(nodeButtons.Keys)&&(ClusterMode.SelectedIndex==0||clusterGroups.Sum(g=>g.Members.Length)==nodeButtons.Count)&&!nodeButtons.Keys.Intersect(ghostNodes.Keys).Any();
            states.Add(new{name,layout=appliedLayout,requested=GraphLayout.SelectedIndex,window=WindowState.ToString(),depth=exploration.Depth,nodes=nodeButtons.Count,ghosts=ghostNodes.Count,scale,dx,dy,screen=new{screen.X,screen.Y,screen.Width,screen.Height},viewport=new{width=GraphViewport.ActualWidth,height=GraphViewport.ActualHeight},fits=viewportFitCount});
        }
        try
        {
            Width=1520;Height=960;ReduceMotion.IsChecked=true;LoadDynamicPreview(input);if(!sidebarCompact)ToggleSidebar(this,new RoutedEventArgs());await Settle();string source=graph.GetRawText();
            for(int mode=0;mode<2;mode++)for(int scenario=0;scenario<4;scenario++)
            {
                ProgressiveToggle.IsChecked=false;WindowState=mode==0?WindowState.Normal:WindowState.Maximized;
                GraphLayout.SelectedIndex=scenario==3?1:scenario;RadialCenter.SelectedItem=scenario==3?"ADV-HUB":"E-0002";
                ClusterMode.SelectedIndex=scenario==2?1:0;SelectNode("E-0002");ProgressiveToggle.IsChecked=true;await Settle();
                string key=$"{mode}-{scenario}";Audit(key+"-root",source);
                checks[key+"-RootOnlyUnchanged"]=nodeButtons.Count==1&&exploration.Depth==0&&ghostNodes.Count==8;
                int hop=0;while(exploration.CanAdvance&&hop<20){ExploreNextClick(this,new RoutedEventArgs());hop++;await Settle();Audit(key+"-hop-"+hop,source);}
                checks[key+"-ReachabilityExhausted"]=!exploration.CanAdvance&&nodeButtons.Count==28;
                await CapturePolish(output+"-"+key+"-exhausted.png");
                var state=VisibilityState();var points=graphPoints.ToDictionary(p=>p.Key,p=>p.Value);var controller=graphInteraction;var scene=GraphCanvas.Children.Cast<UIElement>().ToArray();
                GraphScale.ScaleX=GraphScale.ScaleY=.55;GraphTranslate.X+=190;GraphTranslate.Y-=120;
                ResetGraph(this,new RoutedEventArgs());Audit(key+"-manual-fit",source);
                checks[key+"-ManualFitOnlyChangesCamera"]=VisibilityState()==state&&points.All(p=>graphPoints[p.Key]==p.Value)&&ReferenceEquals(controller,graphInteraction)&&scene.SequenceEqual(GraphCanvas.Children.Cast<UIElement>());
                if(mode==0&&scenario==3){SetGraphExpanded(true);await Settle();Audit(key+"-expanded",source);await CapturePolish(output+"-expanded.png");SetGraphExpanded(false);await Settle();}
                ExploreNodeChoice.SelectedItem="E-0002";ExploreCollapseClick(this,new RoutedEventArgs());await Settle();Audit(key+"-collapsed",source);
                checks[key+"-CollapseReturnsToRoot"]=nodeButtons.Count==1&&exploration.Depth==0&&ghostNodes.Count==8;
                await CapturePolish(output+"-"+key+"-collapsed.png");
                int fits=viewportFitCount;SelectNode("E-0002");await Settle();checks[key+"-SelectionDoesNotRefit"]=viewportFitCount==fits;
                fits=viewportFitCount;ExploreCollapseClick(this,new RoutedEventArgs());await Settle();checks[key+"-NoOpCollapseDoesNotRefit"]=viewportFitCount==fits;
                while(exploration.CanAdvance)ExploreNextClick(this,new RoutedEventArgs());await Settle();Audit(key+"-batched-expansion",source);
                ExploreResetClick(this,new RoutedEventArgs());await Settle();Audit(key+"-reset",source);
            }
            ProgressiveToggle.IsChecked=false;GraphLayout.SelectedIndex=0;ClusterMode.SelectedIndex=0;SelectNode("E-0002");ProgressiveToggle.IsChecked=true;await Settle();
            ExploreNextClick(this,new RoutedEventArgs());await Settle();ReduceMotion.IsChecked=false;await Task.Delay(160);ReduceMotion.IsChecked=true;await Settle();ResetGraph(this,new RoutedEventArgs());Audit("organic-after-motion-manual-fit",source);
            checks["OrganicControllerStillOperational"]=graphInteraction is not null&&graphInteraction.Updates>0;
            var before=VisibilityState();var point=graphPoints["E-0002"];BeginNodePointer("E-0002",new Point(100,100),point);MoveNodePointer(new Point(150,130),point+new Vector(50,30),true);EndDraggedNode();await Settle();ResetGraph(this,new RoutedEventArgs());Audit("after-drag-manual-fit",source);
            checks["DraggingDoesNotChangeVisibility"]=before==VisibilityState();
        }catch(Exception ex){failure=ex.ToString();checks["HarnessCompleted"]=false;}
        File.WriteAllText(output,JsonSerializer.Serialize(new{status=failure is null&&checks.Values.All(x=>x)?"PASS":"FAIL",checks,states,failure,notRun=new[]{"Physical interaction and multiple monitor/DPI qualification","Presented FPS/GPU","Fresh bridge/model/admission"},scope="Offline WPF camera geometry; normal/maximized, all layouts plus Radial hidden-center fallback, explicit hops/exhaustion/collapse/reset, groups and frontier preserved."},new JsonSerializerOptions{WriteIndented=true}));
    }
}
