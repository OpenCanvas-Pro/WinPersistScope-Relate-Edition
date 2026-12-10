using System.Text.Json;
using System.Windows;
namespace RelatePreview;
public partial class MainWindow
{
    // Stable rectangle packing around focal bounds, with no virtual relationships.
    Dictionary<string,Point> PackRadialContext(JsonElement[] nodes,JsonElement[] allEdges,IReadOnlyDictionary<string,Point> focal)
    {
        var byId=nodes.ToDictionary(n=>n.GetProperty("id").GetString()!,StringComparer.Ordinal);var ids=byId.Keys.ToHashSet(StringComparer.Ordinal);var edges=allEdges.Where(e=>ids.Contains(e.GetProperty("source").GetString()!)&&ids.Contains(e.GetProperty("target").GetString()!)).Select(e=>(a:e.GetProperty("source").GetString()!,b:e.GetProperty("target").GetString()!)).ToArray();var adjacent=ids.ToDictionary(x=>x,_=>new SortedSet<string>(StringComparer.Ordinal));foreach(var e in edges){adjacent[e.a].Add(e.b);adjacent[e.b].Add(e.a);}
        var groups=new List<HashSet<string>>();var unseen=ids.ToHashSet(StringComparer.Ordinal);while(unseen.Count>0){string root=unseen.OrderBy(x=>x,StringComparer.Ordinal).First();var group=new HashSet<string>(StringComparer.Ordinal){root};var queue=new Queue<string>();queue.Enqueue(root);unseen.Remove(root);while(queue.TryDequeue(out var id))foreach(var other in adjacent[id])if(unseen.Remove(other)){group.Add(other);queue.Enqueue(other);}groups.Add(group);}
        const double margin=70,gap=55;var occupied=new List<Rect>{new Rect(focal.Values.Min(p=>p.X)-margin,focal.Values.Min(p=>p.Y)-margin,focal.Values.Max(p=>p.X)-focal.Values.Min(p=>p.X)+2*margin,focal.Values.Max(p=>p.Y)-focal.Values.Min(p=>p.Y)+2*margin)};var result=new Dictionary<string,Point>(StringComparer.Ordinal);
        foreach(var group in groups.OrderByDescending(g=>g.Count).ThenBy(g=>g.OrderBy(x=>x,StringComparer.Ordinal).First(),StringComparer.Ordinal))
        {
            string center=group.OrderByDescending(x=>adjacent[x].Count).ThenBy(x=>x,StringComparer.Ordinal).First();var diameters=group.ToDictionary(x=>x,x=>NodeDiameter(byId[x]),StringComparer.Ordinal);var piece=RadialLayoutEngine.Compute(diameters,edges.Where(e=>group.Contains(e.a)),center).Points;double left=piece.Values.Min(p=>p.X),top=piece.Values.Min(p=>p.Y),w=piece.Values.Max(p=>p.X)-left+2*margin,h=piece.Values.Max(p=>p.Y)-top+2*margin;
            var candidates=new List<Rect>();foreach(var box in occupied){candidates.Add(new Rect(box.Right+gap,box.Top,w,h));candidates.Add(new Rect(box.Left-gap-w,box.Top,w,h));candidates.Add(new Rect(box.Left,box.Bottom+gap,w,h));candidates.Add(new Rect(box.Left,box.Top-gap-h,w,h));candidates.Add(new Rect(box.Right+gap,-h/2,w,h));candidates.Add(new Rect(box.Left-gap-w,-h/2,w,h));candidates.Add(new Rect(-w/2,box.Bottom+gap,w,h));candidates.Add(new Rect(-w/2,box.Top-gap-h,w,h));}
            double Score(Rect box){var all=occupied.Append(box);double rx=all.Max(x=>Math.Max(Math.Abs(x.Left),Math.Abs(x.Right))),ry=all.Max(x=>Math.Max(Math.Abs(x.Top),Math.Abs(x.Bottom)));return Math.Max(rx/1.45,ry)*10000+rx*ry*.01+new Vector(box.X+w/2,box.Y+h/2).Length;}
            var placement=candidates.Where(box=>occupied.All(old=>!old.IntersectsWith(box))).OrderBy(Score).ThenBy(x=>x.X).ThenBy(x=>x.Y).First();occupied.Add(placement);foreach(var p in piece)result[p.Key]=new Point(placement.X+margin+p.Value.X-left,placement.Y+margin+p.Value.Y-top);
        }return result;
    }
}
