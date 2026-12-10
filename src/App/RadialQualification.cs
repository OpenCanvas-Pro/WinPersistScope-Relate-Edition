using System.Diagnostics;
using System.IO;
using System.Text.Json;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Shapes;
using System.Windows.Threading;
namespace RelatePreview;
public partial class MainWindow
{
    static double Cross(Vector a,Vector b)=>a.X*b.Y-a.Y*b.X;
    internal static int RadialCrossings(IReadOnlyDictionary<string,Point> points,IEnumerable<(string a,string b)> edges)
    {
        var lines=edges.Where(e=>e.a!=e.b).Select(e=>string.CompareOrdinal(e.a,e.b)<0?e:(a:e.b,b:e.a)).Distinct().ToArray();int count=0;
        for(int i=0;i<lines.Length;i++)for(int j=i+1;j<lines.Length;j++)
        {
            var e=lines[i];var f=lines[j];if(e.a==f.a||e.a==f.b||e.b==f.a||e.b==f.b)continue;
            var a=points[e.a];var b=points[e.b];var c=points[f.a];var d=points[f.b];
            if(Cross(b-a,c-a)*Cross(b-a,d-a)<-1e-6 && Cross(d-c,a-c)*Cross(d-c,b-c)<-1e-6)count++;
        }return count;
    }
    object RadialMetrics(string name)
    {
        var points=graphPoints;var ids=points.Keys.OrderBy(x=>x,StringComparer.Ordinal).ToArray();var edges=graph.GetProperty("edges").EnumerateArray().Where(e=>points.ContainsKey(e.GetProperty("source").GetString()!)&&points.ContainsKey(e.GetProperty("target").GetString()!)).Select(e=>(a:e.GetProperty("source").GetString()!,b:e.GetProperty("target").GetString()!)).ToArray();
        double total=0,min=double.PositiveInfinity;int pairs=0,collisions=0;for(int i=0;i<ids.Length;i++)for(int j=i+1;j<ids.Length;j++){double d=(points[ids[i]]-points[ids[j]]).Length;total+=d;min=Math.Min(min,d);pairs++;if(d<(nodeButtons[ids[i]].Width+nodeButtons[ids[j]].Width)/2)collisions++;}
        var unseen=ids.ToHashSet(StringComparer.Ordinal);var boxes=new List<Rect>();while(unseen.Count>0){string first=unseen.OrderBy(x=>x,StringComparer.Ordinal).First();var component=new HashSet<string>{first};var q=new Queue<string>();q.Enqueue(first);unseen.Remove(first);while(q.TryDequeue(out var id))foreach(var next in edges.Where(e=>e.a==id||e.b==id).Select(e=>e.a==id?e.b:e.a))if(unseen.Remove(next)){component.Add(next);q.Enqueue(next);}double left=component.Min(x=>points[x].X-nodeButtons[x].Width/2),top=component.Min(x=>points[x].Y-nodeButtons[x].Height/2),right=component.Max(x=>points[x].X+nodeButtons[x].Width/2),bottom=component.Max(x=>points[x].Y+nodeButtons[x].Height/2);boxes.Add(new Rect(left,top,right-left,bottom-top));}int componentBoundsOverlaps=0;for(int i=0;i<boxes.Count;i++)for(int j=i+1;j<boxes.Count;j++)if(PositiveIntersection(boxes[i],boxes[j]))componentBoundsOverlaps++;
        var audit=AuditLabels(name);return new{name,componentBoundsOverlaps,crossings=RadialCrossings(points,edges),selfLoops=edges.Count(e=>e.a==e.b),parallelInstances=edges.Length-edges.Distinct().Count(),averagePairDistance=pairs>0?total/pairs:0,minPairDistance=double.IsFinite(min)?min:0,area=visibleBounds.Width*visibleBounds.Height,layoutMs,collisions,labels=audit,center=RadialCenter.SelectedItem,viewport=new{width=GraphViewport.ActualWidth,height=GraphViewport.ActualHeight},points=points.ToDictionary(x=>x.Key,x=>new{x=x.Value.X,y=x.Value.Y})};
    }
    public async Task QualifyRadial(string output,string input,string? baseline)
    {
        Directory.CreateDirectory(System.IO.Path.GetDirectoryName(output)!);var checks=new Dictionary<string,bool>();var metrics=new List<object>();string? failure=null;
        async Task Settle(){await Task.Delay(100);await Dispatcher.InvokeAsync(()=>{},DispatcherPriority.ContextIdle);UpdateLayout();RefreshLabelPlacement(true);}
        bool EdgesExact(){var ids=nodeButtons.Keys.ToHashSet();var expected=graph.GetProperty("edges").EnumerateArray().Where(e=>ids.Contains(e.GetProperty("source").GetString()!)&&ids.Contains(e.GetProperty("target").GetString()!)).Select(e=>e.GetRawText()).OrderBy(x=>x,StringComparer.Ordinal);var drawn=GraphCanvas.Children.OfType<Shape>().Where(x=>x.Tag is JsonElement).Select(x=>((JsonElement)x.Tag).GetRawText()).OrderBy(x=>x,StringComparer.Ordinal);return expected.SequenceEqual(drawn);}
        try
        {
            ReduceMotion.IsChecked=true;LoadDynamicPreview(input);await Settle();string original=graph.GetRawText();checks["G02-51-47"]=nodeButtons.Count==51&&graph.GetProperty("edges").GetArrayLength()==47;
            GraphLayout.SelectedIndex=1;
            foreach(string center in new[]{"E-0000","E-0001","E-0002","ADV-HUB","ADV-CHECK-TRUE","ADV-ORPHAN"})
            {
                RadialCenter.SelectedItem=center;layoutSnapshot=null;DrawGraph();await Settle();ResetGraph(this,new RoutedEventArgs());await Settle();metrics.Add(RadialMetrics(center));await CapturePolish(output+"-"+center+".png");
                var before=graphPoints.ToDictionary(x=>x.Key,x=>x.Value);layoutSnapshot=null;DrawGraph();await Settle();checks[center+"-Deterministic"]=before.All(x=>x.Value==graphPoints[x.Key]);checks[center+"-Topology"]=EdgesExact()&&graph.GetRawText()==original;checks[center+"-Static"]=graphInteraction is null;
                var root=graphPoints[center];checks[center+"-HopRings"]=radialHops.Where(x=>x.Value>0).GroupBy(x=>x.Value).All(g=>g.Max(x=>(graphPoints[x.Key]-root).Length)-g.Min(x=>(graphPoints[x.Key]-root).Length)<.01);
            }
            RadialCenter.SelectedItem="E-0000";SelectNode("E-0000");await Settle();var seed=graphPoints.ToDictionary(x=>x.Key,x=>x.Value);var scene=GraphCanvas.Children.Cast<UIElement>().ToArray();var labels=GraphLabelsLayer.Children.Cast<UIElement>().ToArray();var start=graphPoints["E-0000"];BeginNodePointer("E-0000",new Point(100,100),start);MoveNodePointer(new Point(150,130),start+new Vector(50,30),true);EndDraggedNode();await Settle();checks["ManualDrag"]=graphPoints["E-0000"]!=start&&graphInteraction is null;checks["DragRetainsScene"]=scene.SequenceEqual(GraphCanvas.Children.Cast<UIElement>())&&labels.SequenceEqual(GraphLabelsLayer.Children.Cast<UIElement>());ResetLayout(this,new RoutedEventArgs());await Settle();checks["ResetRestoresRings"]=seed.All(x=>x.Value==graphPoints[x.Key]);
            var stable=graphPoints.ToDictionary(x=>x.Key,x=>x.Value);ZoomIn(this,new RoutedEventArgs());GraphTranslate.X+=35;GraphTranslate.Y+=20;await Settle();ResetGraph(this,new RoutedEventArgs());await Settle();checks["SelectedLabelVisibleWhenSpace"]=graphLabels["E-0000"].Visibility==Visibility.Visible;checks["CameraDoesNotMoveNodes"]=stable.All(x=>x.Value==graphPoints[x.Key]);var rootPoint=graphPoints["E-0000"];checks["FitCentersFocalNode"]=Math.Abs(rootPoint.X*GraphScale.ScaleX+GraphTranslate.X-GraphViewport.ActualWidth/2)<1&&Math.Abs(rootPoint.Y*GraphScale.ScaleY+GraphTranslate.Y-GraphViewport.ActualHeight/2)<1;
            returnedIds.Clear();returnedIds.UnionWith(new[]{"E-0000","TREF-0000"});SelectNode("E-0000");FocusSelectedRadially(this,new RoutedEventArgs());await Settle();checks["FocusUsesOnlyAdmittedIDs"]=GraphMode.SelectedIndex==1&&nodeButtons.Keys.ToHashSet().SetEquals(returnedIds)&&EdgesExact();await CapturePolish(output+"-focus.png");GraphMode.SelectedIndex=0;returnedIds.Clear();CategoryFilter.SelectedItem="AdversarialCheck";await Settle();checks["CategoryFilterExplicitHiddenCenter"]=appliedLayout=="Organic"&&LayoutNotice.Text.Contains("hidden");CategoryFilter.SelectedIndex=0;RadialCenter.SelectedItem="E-0000";GraphLayout.SelectedIndex=1;await Settle();
            SetGraphExpanded(true);await Settle();metrics.Add(RadialMetrics("expanded"));await CapturePolish(output+"-expanded.png");SetGraphExpanded(false);await Settle();checks["ExpandedReturnsSameViewport"]=!graphExpanded&&EdgesExact();InspectorWidth.Width=new GridLength(500);await Settle();metrics.Add(RadialMetrics("inspector-wide"));SystemCommands.MaximizeWindow(this);await Settle();metrics.Add(RadialMetrics("maximized"));await CapturePolish(output+"-maximized.png");SystemCommands.RestoreWindow(this);await Settle();
            foreach(int mode in new[]{0,2}){GraphLayout.SelectedIndex=mode;await Settle();checks["RegressionLayout"+mode]=EdgesExact()&&graph.GetRawText()==original&&graphPoints.Values.All(p=>double.IsFinite(p.X)&&double.IsFinite(p.Y));}
            graph=JsonSerializer.SerializeToElement(new{snapshotSha256="RADIAL-QUAL-SYNTHETIC",nodes=new[]{new{id="A",labels=new[]{"Fixture"},props=new{name="Root"}},new{id="B",labels=new[]{"Fixture"},props=new{name="Long label for parallel edge participant"}},new{id="C",labels=new[]{"Fixture"},props=new{name="Cycle participant"}},new{id="ISOLATED",labels=new[]{"Fixture"},props=new{name="Isolated"}}},edges=new[]{new{source="A",target="B",type="ONE",props=new{}},new{source="A",target="B",type="TWO",props=new{}},new{source="B",target="C",type="NEXT",props=new{}},new{source="C",target="A",type="BACK",props=new{}},new{source="A",target="A",type="LOOP",props=new{}}}});RadialCenter.ItemsSource=new[]{"A","B","C","ISOLATED"};RadialCenter.SelectedItem="A";GraphLayout.SelectedIndex=1;layoutSnapshot=null;DrawGraph();await Settle();ResetGraph(this,new RoutedEventArgs());await Settle();checks["SyntheticCycleLoopParallelIsolated"]=EdgesExact()&&nodeButtons.Count==4&&graphPoints.Count==4&&radialHops.Count==3;metrics.Add(RadialMetrics("synthetic"));checks["LabelsReuseNoninteractiveLayer"]=!GraphLabelsLayer.IsHitTestVisible&&graphLabels.Count==4;
            foreach(var audit in metrics.Select(m=>JsonSerializer.SerializeToElement(m))){var a=audit.GetProperty("labels");checks[audit.GetProperty("name").GetString()+"-ComponentsSeparate"]=audit.GetProperty("componentBoundsOverlaps").GetInt32()==0;checks[audit.GetProperty("name").GetString()+"-LabelsSafe"]=a.GetProperty("TextCollisions").GetInt32()==0&&a.GetProperty("NodeCollisions").GetInt32()==0&&a.GetProperty("ToolbarCollisions").GetInt32()==0&&a.GetProperty("Clipped").GetInt32()==0;}
            var testPoints=new Dictionary<string,Point>{{"A",new(0,0)},{"B",new(10,10)},{"C",new(0,10)},{"D",new(10,0)}};
            checks["CrossingCounterExcludesLoopsParallelSharedEndpoints"]=RadialCrossings(testPoints,new[]{("A","B"),("C","D"),("A","B"),("A","A"),("A","C")})==1;
            if(baseline is not null){using var old=JsonDocument.Parse(File.ReadAllBytes(baseline));foreach(var current in metrics.Take(6).Select(m=>JsonSerializer.SerializeToElement(m))){string name=current.GetProperty("name").GetString()!;var before=old.RootElement.GetProperty("metrics").EnumerateArray().Single(x=>x.GetProperty("name").GetString()==name);checks[name+"-MatchedViewport"]=Math.Abs(current.GetProperty("viewport").GetProperty("width").GetDouble()-before.GetProperty("viewport").GetProperty("width").GetDouble())<.01&&Math.Abs(current.GetProperty("viewport").GetProperty("height").GetDouble()-before.GetProperty("viewport").GetProperty("height").GetDouble())<.01;checks[name+"-CrossingsNotWorse"]=current.GetProperty("crossings").GetInt32()<=before.GetProperty("crossings").GetInt32();checks[name+"-NoNodeCollision"]=current.GetProperty("collisions").GetInt32()==0;}}
        }catch(Exception ex){failure=ex.ToString();}
        File.WriteAllText(output,JsonSerializer.Serialize(new{status=failure is null&&checks.Values.All(x=>x)?"PASS_LOCAL_RADIAL":"FAIL",checks,metrics,failure,scope="Offline archived graph; no model or bridge; real WPF captures; proper segment intersections excluding shared endpoints, deduplicated undirected parallel pairs; loops counted separately",notRun=new[]{"Physical mouse/accessibility/multi-DPI matrix","Performance on large corpora","Independent human review"}},new JsonSerializerOptions{WriteIndented=true}));
    }
}
