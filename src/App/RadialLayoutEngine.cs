using System.Windows;
namespace RelatePreview;

// Geometry only. BFS is undirected for hop rings; stored directed relationships are never changed.
internal static class RadialLayoutEngine
{
    internal sealed record Result(Dictionary<string,Point> Points,Dictionary<string,int> Hops,int SwapEvaluations);
    internal static Result Compute(IReadOnlyDictionary<string,double> diameters,IEnumerable<(string a,string b)> input,string center,double priorityLabelWidth=0)
    {
        var edges=input.Where(e=>diameters.ContainsKey(e.a)&&diameters.ContainsKey(e.b)).ToArray();var adjacency=diameters.Keys.ToDictionary(x=>x,_=>new SortedSet<string>(StringComparer.Ordinal),StringComparer.Ordinal);
        foreach(var e in edges){if(e.a!=e.b){adjacency[e.a].Add(e.b);adjacency[e.b].Add(e.a);}}
        var hops=new Dictionary<string,int>(StringComparer.Ordinal){{center,0}};var queue=new Queue<string>();queue.Enqueue(center);
        while(queue.TryDequeue(out var id))foreach(var next in adjacency[id])if(!hops.ContainsKey(next)){hops[next]=hops[id]+1;queue.Enqueue(next);}
        var children=hops.Keys.ToDictionary(x=>x,_=>new List<string>(),StringComparer.Ordinal);
        foreach(var id in hops.Keys.Where(x=>x!=center).OrderBy(x=>hops[x]).ThenBy(x=>x,StringComparer.Ordinal))
        {var parent=adjacency[id].Where(x=>hops.GetValueOrDefault(x,-1)==hops[id]-1).OrderByDescending(x=>adjacency[x].Count).ThenBy(x=>x,StringComparer.Ordinal).First();children[parent].Add(id);}
        var weight=new Dictionary<string,double>();double Weight(string id){double w=1+children[id].Sum(Weight);weight[id]=w;return w;}Weight(center);
        var desired=new Dictionary<string,double>{{center,-Math.PI/2}};
        void Allocate(string id,double left,double right){double total=children[id].Sum(x=>weight[x]);foreach(var child in children[id].OrderBy(x=>x,StringComparer.Ordinal)){double span=(right-left)*weight[child]/Math.Max(1,total);desired[child]=left+span/2;Allocate(child,left,left+span);left+=span;}}
        Allocate(center,-Math.PI/2,3*Math.PI/2);
        var points=new Dictionary<string,Point>(StringComparer.Ordinal){{center,new Point()}};double previous=0;var rings=new List<string[]>();
        foreach(var ring in hops.Where(x=>x.Value>0).GroupBy(x=>x.Value).OrderBy(x=>x.Key))
        {
            var ids=ring.Select(x=>x.Key).OrderBy(x=>desired[x]).ThenBy(x=>x,StringComparer.Ordinal).ToArray();rings.Add(ids);double diameter=ids.Max(x=>diameters[x]);int between=edges.Count(e=>hops.ContainsKey(e.a)&&hops.ContainsKey(e.b)&&Math.Max(hops[e.a],hops[e.b])==ring.Key&&hops[e.a]!=hops[e.b]);
            double gap=diameter+45+Math.Min(30,priorityLabelWidth*.15)+Math.Min(20,Math.Max(0,between-ids.Length)*2);double radius=Math.Max(previous+Math.Max(155,gap+35),ids.Length*gap/(2*Math.PI));previous=radius;
            // Blend sector targets with a uniform ring to bound crowding without expanding radii excessively.
            double minAngle=2*Math.Asin(Math.Min(.99,gap/(2*radius)));var angles=ids.Select(x=>desired[x]).ToArray();
            for(int pass=0;pass<ids.Length*2;pass++){for(int i=1;i<angles.Length;i++)if(angles[i]-angles[i-1]<minAngle){double delta=(minAngle-angles[i]+angles[i-1])/2;angles[i]+=delta;angles[i-1]-=delta;}if(angles.Length>1&&angles[^1]-angles[0]>2*Math.PI-minAngle){double delta=(angles[^1]-angles[0]-2*Math.PI+minAngle)/2;angles[0]+=delta;angles[^1]-=delta;}}
            for(int i=0;i<ids.Length;i++)points[ids[i]]=new Point(radius*Math.Cos(angles[i]),radius*Math.Sin(angles[i]));
        }
        var visibleEdges=edges.Where(e=>points.ContainsKey(e.a)&&points.ContainsKey(e.b)).ToArray();int evaluated=0;
        double Cost(){int crossing=Crossings(points,visibleEdges);double length=visibleEdges.Sum(e=>(points[e.a]-points[e.b]).Length);return crossing*1000000+length;}
        double best=Cost();
        // Strictly improving deterministic bounded swaps within rings preserve all hop radii.
        for(int pass=0;pass<4;pass++){bool changed=false;foreach(var ring in rings)for(int i=0;i<ring.Length;i++)for(int j=i+1;j<ring.Length;j++){if(evaluated>=2500)break;string a=ring[i],b=ring[j];(points[a],points[b])=(points[b],points[a]);double cost=Cost();evaluated++;if(cost<best-.001){best=cost;changed=true;}else(points[a],points[b])=(points[b],points[a]);}if(!changed||evaluated>=2500)break;}
        return new(points,hops,evaluated);
    }
    internal static int Crossings(IReadOnlyDictionary<string,Point> points,IEnumerable<(string a,string b)> input)
    {
        var lines=input.Where(e=>e.a!=e.b).Select(e=>string.CompareOrdinal(e.a,e.b)<0?e:(a:e.b,b:e.a)).Distinct().ToArray();int count=0;double Cross(Vector a,Vector b)=>a.X*b.Y-a.Y*b.X;
        for(int i=0;i<lines.Length;i++)for(int j=i+1;j<lines.Length;j++){var e=lines[i];var f=lines[j];if(e.a==f.a||e.a==f.b||e.b==f.a||e.b==f.b)continue;var a=points[e.a];var b=points[e.b];var c=points[f.a];var d=points[f.b];if(Cross(b-a,c-a)*Cross(b-a,d-a)<-1e-6&&Cross(d-c,a-c)*Cross(d-c,b-c)<-1e-6)count++;}return count;
    }
}
