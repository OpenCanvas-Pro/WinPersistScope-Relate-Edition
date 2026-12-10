using System.Windows;
namespace RelatePreview;

internal sealed record LabelNode(string Id, Point Center, double Radius, Size TextSize, int Priority, int Degree);
internal sealed record LabelSegment(Point Start, Point End);
internal sealed record LabelPlacement(Rect Bounds, int Slot, bool Visible, string Reason);

// Pure presentation: inputs are measured DIP rectangles, never the evidence graph.
internal sealed class GraphLabelPlacementEngine
{
    public static bool TouchesNode(Rect rect, LabelNode node)
    {
        double x=Math.Clamp(node.Center.X,rect.Left,rect.Right),y=Math.Clamp(node.Center.Y,rect.Top,rect.Bottom);
        return (node.Center-new Point(x,y)).Length<node.Radius+2;
    }
    public static Rect Candidate(LabelNode node,int slot)
    {
        double w=node.TextSize.Width,h=node.TextSize.Height,r=node.Radius+7,cx=node.Center.X,cy=node.Center.Y;
        var p=slot switch {0=>new Point(cx-w/2,cy+r),1=>new Point(cx-w/2,cy-r-h),2=>new Point(cx+r,cy-h/2),3=>new Point(cx-r-w,cy-h/2),4=>new Point(cx+r*.75,cy+r*.75),5=>new Point(cx-r*.75-w,cy+r*.75),6=>new Point(cx+r*.75,cy-r*.75-h),_=>new Point(cx-r*.75-w,cy-r*.75-h)};
        return new Rect(Math.Round(p.X),Math.Round(p.Y),w,h);
    }
    static double EdgePenalty(Rect bounds,IReadOnlyList<LabelSegment> edges)
    {
        // Secondary preference only. Real edges are never moved or removed.
        return edges.Count(e=>bounds.Contains(new Point((e.Start.X+e.End.X)/2,(e.Start.Y+e.End.Y)/2)))*.35;
    }
    public IReadOnlyDictionary<string,LabelPlacement> Place(IReadOnlyList<LabelNode> nodes,Rect viewport,IReadOnlyList<Rect> reserved,IReadOnlyList<LabelSegment> edges,IReadOnlyDictionary<string,LabelPlacement> previous,double zoom,bool searchAlternatives)
    {
        var placed=new Dictionary<string,LabelPlacement>(StringComparer.Ordinal);var occupied=new List<Rect>();
        foreach(var node in nodes.OrderBy(n=>n.Priority).ThenByDescending(n=>n.Degree).ThenBy(n=>n.Id,StringComparer.Ordinal))
        {
            if(!viewport.IntersectsWith(new Rect(node.Center.X-node.Radius,node.Center.Y-node.Radius,node.Radius*2,node.Radius*2))){placed[node.Id]=new(Rect.Empty,0,false,"Outside viewport");continue;}
            bool zoomEligible=zoom>=.65 || node.Priority<=3 || (node.Degree>=3&&(zoom>=.3||node.Degree>=6));
            if(!zoomEligible){placed[node.Id]=new(Rect.Empty,0,false,"Zoom policy");continue;}
            int old=previous.TryGetValue(node.Id,out var before)?before.Slot:0;
            var candidates=searchAlternatives?Enumerable.Range(0,8).OrderBy(i=>i==old?-1:i).ToArray():new[]{old};
            LabelPlacement? best=null;double score=double.PositiveInfinity;
            foreach(int slot in candidates)
            {
                var rect=Candidate(node,slot);var padding=rect;padding.Inflate(2,2);
                if(!viewport.Contains(padding)||reserved.Any(r=>r.IntersectsWith(padding))||occupied.Any(r=>r.IntersectsWith(padding))||nodes.Any(n=>TouchesNode(padding,n)))continue;
                double cost=(slot==old?-1000:0)+slot*.1+(new Point(rect.X+rect.Width/2,rect.Y+rect.Height/2)-node.Center).Length*.001+EdgePenalty(rect,edges);
                if(cost<score){score=cost;best=new(rect,slot,true,"Placed");}
            }
            if(best is null)placed[node.Id]=new(Rect.Empty,old,false,"No collision-free space");
            else {placed[node.Id]=best;occupied.Add(best.Bounds);}
        }
        return placed;
    }
}
