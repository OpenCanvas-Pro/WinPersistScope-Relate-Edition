using System.Text.Json;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Shapes;
namespace RelatePreview;

// Read-only projection of original eligible relationships. Never grants exploration visibility.
internal static class GhostFrontierProjection
{
    internal static (HashSet<string> ids, JsonElement[] edges) Compute(bool enabled, string? root,
        IReadOnlySet<string> active, IReadOnlySet<string> eligible, JsonElement[] edges)
    {
        var ids = new HashSet<string>(StringComparer.Ordinal);
        if (!enabled || root is null || !active.Contains(root)) return (ids, Array.Empty<JsonElement>());
        var boundary = edges.Where(e => {
            string a=e.GetProperty("source").GetString()!, b=e.GetProperty("target").GetString()!;
            return eligible.Contains(a) && eligible.Contains(b) && active.Contains(a)!=active.Contains(b);
        }).ToArray();
        foreach(var e in boundary) foreach(string key in new[]{"source","target"}) {
            string id=e.GetProperty(key).GetString()!; if(!active.Contains(id))ids.Add(id);
        }
        return (ids,boundary);
    }
}
public partial class MainWindow
{
    readonly Canvas ghostFrontierLayer = new() { IsHitTestVisible=false, Focusable=false };
    readonly Dictionary<string,Point> ghostPoints = new(StringComparer.Ordinal);
    readonly Dictionary<string,Ellipse> ghostNodes = new(StringComparer.Ordinal);
    JsonElement[] ghostEdges=Array.Empty<JsonElement>();
    void ClearGhostFrontier()
    {
        ghostFrontierLayer.Children.Clear();ghostPoints.Clear();ghostNodes.Clear();ghostEdges=Array.Empty<JsonElement>();
        if(GhostFrontierNotice is not null)GhostFrontierNotice.Visibility=Visibility.Collapsed;
    }
    Rect IncludeGhostBounds(Rect bounds)
    {
        foreach(var p in ghostPoints.Values) bounds.Union(new Rect(p.X-55,p.Y-55,110,110));
        return bounds;
    }
    void DrawGhostFrontier(JsonElement[] eligible,JsonElement[] eligibleEdges,IReadOnlySet<string> active)
    {
        var projection=GhostFrontierProjection.Compute(exploration.Enabled,exploration.Root,active,
            eligible.Select(n=>n.GetProperty("id").GetString()!).ToHashSet(StringComparer.Ordinal),eligibleEdges);
        ghostEdges=projection.edges;
        if(projection.ids.Count==0)return;
        GhostFrontierNotice.Visibility=Visibility.Visible;
        // A non-interactive child shares the existing camera but is absent from nodeButtons,
        // graphPoints, label inputs, active relationship tags and the MSAGL solver.
        Panel.SetZIndex(ghostFrontierLayer,-1);GraphCanvas.Children.Add(ghostFrontierLayer);
        var byId=eligible.ToDictionary(n=>n.GetProperty("id").GetString()!,StringComparer.Ordinal);
        var parents=projection.ids.ToDictionary(id=>id,id=>ghostEdges
            .Where(e=>e.GetProperty("source").GetString()==id||e.GetProperty("target").GetString()==id)
            .Select(e=>e.GetProperty("source").GetString()==id?e.GetProperty("target").GetString()!:e.GetProperty("source").GetString()!)
            .OrderBy(x=>x,StringComparer.Ordinal).First(),StringComparer.Ordinal);
        var anchors=new Dictionary<string,Vector>(StringComparer.Ordinal);
        Point root=graphPoints[exploration.Root!];
        Dictionary<string,Point>? radial=null;double angle=0;Point center=root;
        if(appliedLayout=="Radial"&&RadialCenter.SelectedItem is string centerId&&active.Contains(centerId))
        {
            center=graphPoints[centerId];var all=active.Concat(projection.ids).ToHashSet(StringComparer.Ordinal);
            var links=eligibleEdges.Where(e=>all.Contains(e.GetProperty("source").GetString()!)&&all.Contains(e.GetProperty("target").GetString()!))
                .Select(e=>(a:e.GetProperty("source").GetString()!,b:e.GetProperty("target").GetString()!));
            radial=RadialLayoutEngine.Compute(all.ToDictionary(id=>id,id=>NodeDiameter(byId[id]),StringComparer.Ordinal),links,centerId).Points;
            string? reference=active.Where(id=>id!=centerId&&radial.ContainsKey(id)).OrderBy(id=>id,StringComparer.Ordinal).FirstOrDefault();
            if(reference is not null){var old=graphPoints[reference]-center;var next=radial[reference];angle=Math.Atan2(old.Y,old.X)-Math.Atan2(next.Y,next.X);}
        }
        var ordered=projection.ids.OrderBy(id=>parents[id],StringComparer.Ordinal).ThenBy(id=>id,StringComparer.Ordinal).ToArray();
        foreach(string id in ordered)
        {
            string parent=parents[id];var siblings=ordered.Where(x=>parents[x]==parent).ToArray();int index=Array.IndexOf(siblings,id);
            Point anchor=graphPoints[parent];Point point;
            if(radial is not null&&radial.TryGetValue(id,out var ring))
            {
                double theta=Math.Atan2(ring.Y,ring.X)+angle;
                double radius=Math.Max((ring-new Point()).Length,(anchor-center).Length+160);
                point=center+new Vector(Math.Cos(theta)*radius,Math.Sin(theta)*radius);
            }
            else if(appliedLayout=="Hierarchical")
            {
                bool outgoing=ghostEdges.Any(e=>e.GetProperty("source").GetString()==parent&&e.GetProperty("target").GetString()==id);
                point=anchor+new Vector((index-(siblings.Length-1)/2.0)*105,outgoing?175:-175);
            }
            else
            {
                var outward=anchor-root;double theta=outward.Length<1?-Math.PI/2:Math.Atan2(outward.Y,outward.X);
                double span=outward.Length<1?2*Math.PI:Math.Min(Math.PI,Math.Max(.7,siblings.Length*.48));
                theta+=siblings.Length==1?0:(index-(siblings.Length-1)/2.0)*span/siblings.Length;
                point=anchor+new Vector(Math.Cos(theta)*175,Math.Sin(theta)*175);
            }
            // Bounded geometry-only collision avoidance. Never moves active nodes.
            Point desired=point;bool Free(Point p)=>active.All(x=>(p-graphPoints[x]).Length>NodeDiameter(byId[x])/2+65)
                &&ghostPoints.All(x=>(p-x.Value).Length>85);
            if(!Free(point))for(int pass=1;pass<=120;pass++) {
                double t=pass*2.399963229728653;double radius=30*Math.Sqrt(pass);
                var candidate=desired+new Vector(Math.Cos(t)*radius,Math.Sin(t)*radius);
                if(appliedLayout=="Radial"&&(candidate-center).Length<(anchor-center).Length+100)continue;
                if(Free(candidate)){point=candidate;break;}
            }
            ghostPoints[id]=point;anchors[id]=point-anchor;
            double diameter=NodeDiameter(byId[id]);var circle=new Ellipse {Width=diameter,Height=diameter,
                Fill=new SolidColorBrush(Color.FromArgb(24,165,210,220)),Stroke=new SolidColorBrush(Color.FromRgb(153,196,208)),
                StrokeThickness=1.8,StrokeDashArray=new DoubleCollection{3,3},Opacity=.64,IsHitTestVisible=false,Focusable=false};
            ghostNodes[id]=circle;ghostFrontierLayer.Children.Add(circle);
        }
        var updates=new List<Action>();var ordinals=new Dictionary<(string,string),int>();
        var totals=ghostEdges.GroupBy(e=>RadialBezierGeometry.Pair(e.GetProperty("source").GetString()!,e.GetProperty("target").GetString()!)).ToDictionary(g=>g.Key,g=>g.Count());
        foreach(var e in ghostEdges)
        {
            string a=e.GetProperty("source").GetString()!,b=e.GetProperty("target").GetString()!;
            var key=string.CompareOrdinal(a,b)<0?(a,b):(b,a);int ordinal=ordinals.GetValueOrDefault(key);ordinals[key]=ordinal+1;
            double offset=ordinal==0?0:(ordinal%2==1?1:-1)*((ordinal+1)/2)*10;if(string.CompareOrdinal(a,b)>0)offset=-offset;
            var brush=new SolidColorBrush(Color.FromRgb(153,196,208));
            var line=new Line {Stroke=brush,StrokeThickness=1.25,StrokeDashArray=new DoubleCollection{5,4},Opacity=.44,IsHitTestVisible=false};
            var arrow=new Polygon {Fill=brush,Opacity=.5,IsHitTestVisible=false};
            var curvePath=new System.Windows.Shapes.Path{Stroke=brush,StrokeThickness=1.25,StrokeDashArray=new DoubleCollection{5,4},Opacity=.44,IsHitTestVisible=false};
            bool curved=appliedLayout=="Radial";
            ghostFrontierLayer.Children.Insert(0,curved?curvePath:line);ghostFrontierLayer.Children.Insert(1,arrow);
            updates.Add(()=> {
                Point At(string id)=>ghostPoints.TryGetValue(id,out var p)?p:graphPoints[id];
                var from=At(a);var to=At(b);
                if(curved)
                {
                    var geometry=RadialBezierGeometry.Build(a,b,from,to,NodeDiameter(byId[a])/2,NodeDiameter(byId[b])/2,ordinal,totals[key]);
                    curvePath.Visibility=arrow.Visibility=geometry.Visible?Visibility.Visible:Visibility.Collapsed;
                    if(geometry.Visible){var figure=new PathFigure{StartPoint=geometry.Start,IsFilled=false};figure.Segments.Add(new QuadraticBezierSegment(geometry.Control,geometry.End,true));curvePath.Data=new PathGeometry(new[]{figure});arrow.Points=new PointCollection(geometry.Arrow);}
                    return;
                }
                var d=to-from;if(d.Length<.001)return;d.Normalize();var n=new Vector(-d.Y,d.X);
                var start=from+d*(NodeDiameter(byId[a])/2)+n*offset;var end=to-d*(NodeDiameter(byId[b])/2)+n*offset;
                line.X1=start.X;line.Y1=start.Y;line.X2=end.X;line.Y2=end.Y;
                arrow.Points=new PointCollection{end,end-d*9+n*4,end-d*9-n*4};
            });
        }
        void Update(){foreach(string id in ordered){ghostPoints[id]=graphPoints[parents[id]]+anchors[id];var p=ghostPoints[id];var c=ghostNodes[id];Canvas.SetLeft(c,p.X-c.Width/2);Canvas.SetTop(c,p.Y-c.Height/2);}foreach(var update in updates)update();}
        Update();graphPositionUpdates.Add(Update);
    }
}