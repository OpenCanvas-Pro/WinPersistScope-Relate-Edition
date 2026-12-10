namespace RelatePreview;

// Presentation-only reachability grants over an already eligible induced graph.
internal sealed class ProgressiveExploration
{
    string? snapshot;
    readonly Dictionary<string,SortedSet<string>> adjacent=new(StringComparer.Ordinal);
    readonly HashSet<string> expanded=new(StringComparer.Ordinal);
    public bool Enabled {get;set;}
    public string? Root {get;private set;}
    public IReadOnlySet<string> Expanded=>expanded;
    public IReadOnlyCollection<string> Eligible=>adjacent.Keys;
    public void Configure(string identity,IEnumerable<string> ids,IEnumerable<(string a,string b)> edges)
    {
        if(snapshot!=identity){snapshot=identity;Root=null;expanded.Clear();}
        adjacent.Clear();foreach(var id in ids.OrderBy(x=>x,StringComparer.Ordinal))adjacent[id]=new(StringComparer.Ordinal);
        foreach(var e in edges)if(adjacent.ContainsKey(e.a)&&adjacent.ContainsKey(e.b)){adjacent[e.a].Add(e.b);adjacent[e.b].Add(e.a);}
        expanded.IntersectWith(adjacent.Keys);if(Root is not null&&!adjacent.ContainsKey(Root)){Root=null;expanded.Clear();}Prune();
    }
    internal void RestoreState(string? root,IEnumerable<string> state)
    {
        Root=root is not null&&adjacent.ContainsKey(root)?root:null;expanded.Clear();
        if(Root is not null)expanded.UnionWith(state.Where(adjacent.ContainsKey));Prune();
    }
    public bool Start(string? id){if(id is null||!adjacent.ContainsKey(id))return false;Root=id;expanded.Clear();expanded.Add(id);return true;}
    public void Clear(){Root=null;expanded.Clear();}
    public void Reset(){expanded.Clear();}
    public HashSet<string> Visible()
    {
        if(!Enabled)return adjacent.Keys.ToHashSet(StringComparer.Ordinal);
        var shown=new HashSet<string>(StringComparer.Ordinal);if(Root is null)return shown;shown.Add(Root);var q=new Queue<string>();q.Enqueue(Root);
        while(q.TryDequeue(out var id))if(expanded.Contains(id))foreach(var n in adjacent[id])if(shown.Add(n))q.Enqueue(n);return shown;
    }
    public bool Expand(string? id){if(id is null||!Visible().Contains(id))return false;return expanded.Add(id);}
    public void Next(){foreach(var id in Visible().OrderBy(x=>x,StringComparer.Ordinal))expanded.Add(id);}
    public void Collapse(string? id){if(id is not null)expanded.Remove(id);Prune();}
    void Prune(){if(Root is null){expanded.Clear();return;}expanded.IntersectWith(VisibleFromRoot());}
    HashSet<string> VisibleFromRoot(){bool enabled=Enabled;Enabled=true;try{return Visible();}finally{Enabled=enabled;}}
    public int HiddenNeighbors(string? id,IReadOnlySet<string> visible)=>id is not null&&adjacent.TryGetValue(id,out var neighbors)?neighbors.Count(x=>!visible.Contains(x)):0;
    public bool CanAdvance=>Visible().Any(id=>HiddenNeighbors(id,Visible())>0);
    public int Depth
    {
        get{var visible=Visible();if(Root is null||!visible.Contains(Root))return 0;var depth=new Dictionary<string,int>{{Root,0}};var q=new Queue<string>();q.Enqueue(Root);while(q.TryDequeue(out var id))foreach(var n in adjacent[id])if(visible.Contains(n)&&!depth.ContainsKey(n)){depth[n]=depth[id]+1;q.Enqueue(n);}return depth.Values.Max();}
    }
}
