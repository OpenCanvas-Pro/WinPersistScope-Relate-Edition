using System.Diagnostics;
using System.Text.Json;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Shapes;
namespace RelatePreview;

public partial class MainWindow
{
    readonly Canvas clusterRegionLayer=new(){IsHitTestVisible=false,Focusable=false};
    readonly Canvas clusterLabelLayer=new(){IsHitTestVisible=false,Focusable=false};
    readonly Dictionary<string,(object? Tooltip,string Help)> clusterOriginalHints=new(StringComparer.Ordinal);
    readonly List<(ClusterGroup Group,string[] Members,Rectangle Boundary,Border Label)> clusterRegions=new();
    ClusterGroup[] clusterGroups=Array.Empty<ClusterGroup>();
    JsonElement[] clusterVisible=Array.Empty<JsonElement>(),clusterEdges=Array.Empty<JsonElement>();
    bool clusterPartial,updatingClusterMode;
    double clusterGeometryMs,clusterGeometryMaxMs;int clusterGeometryUpdates;
    void ClearGraphClusters()
    {
        NaturalLanguage?.InvalidateDerivedView();
        clusterRegionLayer.Children.Clear();clusterLabelLayer.Children.Clear();clusterRegions.Clear();clusterGroups=Array.Empty<ClusterGroup>();
        clusterOriginalHints.Clear();clusterVisible=clusterEdges=Array.Empty<JsonElement>();
    }
    void GroupModeChanged(object sender,SelectionChangedEventArgs e)
    {
        if(productViewTransition||updatingClusterMode||GraphCanvas is null||GraphLabelsLayer is null||graph.ValueKind!=JsonValueKind.Object)return;
        RebuildGraphClusters();UpdateGraphLabels();
    }
    void PrepareGraphClusters(JsonElement[] visible,JsonElement[] edges,bool partial)
    {
        clusterVisible=visible;clusterEdges=edges;clusterPartial=partial;
        foreach(var pair in nodeButtons)clusterOriginalHints[pair.Key]=(pair.Value.ToolTip,AutomationProperties.GetHelpText(pair.Value));
        CollectionSourcesMode.IsEnabled=graph.GetProperty("nodes").EnumerateArray().Any(n=>GraphClusterProjection.Source(n).Category!="Unattributed Context");
        CollectionSourcesMode.ToolTip=CollectionSourcesMode.IsEnabled?"Only explicitly recorded source assignments; other nodes remain Unattributed Context.":"Recorded collection-source fields are unavailable for this snapshot.";
        if(!CollectionSourcesMode.IsEnabled&&ClusterMode.SelectedIndex==2){updatingClusterMode=true;try{ClusterMode.SelectedIndex=0;}finally{updatingClusterMode=false;}}
        RebuildGraphClusters();
        graphPositionUpdates.Add(UpdateClusterGeometry);
    }
    void RebuildGraphClusters()
    {
        NaturalLanguage?.InvalidateDerivedView();
        clusterRegionLayer.Children.Clear();clusterLabelLayer.Children.Clear();clusterRegions.Clear();
        if(!GraphCanvas.Children.Contains(clusterRegionLayer)){Panel.SetZIndex(clusterRegionLayer,-2);GraphCanvas.Children.Add(clusterRegionLayer);}
        if(!GraphLabelsLayer.Children.Contains(clusterLabelLayer)){Panel.SetZIndex(clusterLabelLayer,-1);GraphLabelsLayer.Children.Add(clusterLabelLayer);}
        foreach(var pair in nodeButtons)if(clusterOriginalHints.TryGetValue(pair.Key,out var hint)){pair.Value.ToolTip=hint.Tooltip;AutomationProperties.SetHelpText(pair.Value,hint.Help);}
        clusterGroups=GraphClusterProjection.Build(ClusterMode.SelectedIndex,clusterVisible,clusterEdges,clusterPartial);
        var palette=new[]{Color.FromRgb(132,173,198),Color.FromRgb(161,154,202),Color.FromRgb(126,180,172)};
        for(int index=0;index<clusterGroups.Length;index++)
        {
            var group=clusterGroups[index];var brush=new SolidColorBrush(palette[index%palette.Length]);brush.Freeze();
            var pieces=group.Type=="Visible structural component"?new[]{group.Members}:GraphClusterProjection.Components(group.Members,clusterEdges);
            foreach(var piece in pieces)
            {
                var boundary=new Rectangle{Stroke=brush,StrokeThickness=1,Fill=new SolidColorBrush(Color.FromArgb(10,brush.Color.R,brush.Color.G,brush.Color.B)),RadiusX=22,RadiusY=22,Opacity=.75,IsHitTestVisible=false,Focusable=false};
                var heading=new TextBlock{Text=group.Name,FontSize=11,FontFamily=FontFamily,Foreground=brush,TextTrimming=TextTrimming.CharacterEllipsis,TextWrapping=TextWrapping.NoWrap,MaxWidth=230,IsHitTestVisible=false};
                var detail=new TextBlock{Text=piece.Length+(pieces.Length>1?" here":" visible")+(group.Partial?" · partial scope":""),FontSize=10,FontFamily=FontFamily,Foreground=brush,TextWrapping=TextWrapping.NoWrap,MaxWidth=230,IsHitTestVisible=false};
                var content=new StackPanel();content.Children.Add(heading);content.Children.Add(detail);
                var label=new Border{Child=content,Background=(Brush)FindResource("Sidebar"),Padding=new Thickness(6,3,6,3),CornerRadius=new CornerRadius(5),IsHitTestVisible=false,Focusable=false};
                clusterRegions.Add((group,piece,boundary,label));clusterRegionLayer.Children.Add(boundary);clusterLabelLayer.Children.Add(label);
                label.Measure(new Size(245,40));label.Width=Math.Ceiling(label.DesiredSize.Width)+2;label.Height=Math.Ceiling(label.DesiredSize.Height)+2;
            }
            foreach(string id in group.Members)if(nodeButtons.TryGetValue(id,out var button)&&clusterOriginalHints.TryGetValue(id,out var hint))
            {
                string info=group.Name+" · "+group.Type+" · "+group.Members.Length+" currently visible member(s) · "+(group.Partial?"Partial displayed scope; hidden nodes are not members of this projection.":"Complete displayed snapshot scope.");
                if(group.Basis.TryGetValue(id,out var basis))info+="\nProvenance basis: "+basis;
                else info+="\nMembership: undirected connected component of displayed original relationships; not a persistence category.";
                button.ToolTip=hint.Tooltip+"\n\n"+info;AutomationProperties.SetHelpText(button,hint.Help+"\n"+info);
            }
        }
        ClusterMode.ToolTip="Presentation only. Components are computed from displayed nodes and relationships. Source assignment never propagates through an edge. Details are available on node tooltips.";
        UpdateClusterGeometry();
    }
    Rect ClusterBounds(string[] ids)
    {
        var bounds=Rect.Empty;
        foreach(string id in ids){var p=graphPoints[id];double radius=nodeButtons[id].Width/2+22;bounds.Union(new Rect(p.X-radius,p.Y-radius,radius*2,radius*2));}
        return bounds;
    }
    void UpdateClusterGeometry()
    {
        if(clusterRegions.Count==0)return;
        var clock=Stopwatch.StartNew();
        foreach(var region in clusterRegions)
        {
            var bounds=ClusterBounds(region.Members);var members=region.Members.ToHashSet(StringComparer.Ordinal);
            // Never enclose unrelated active nodes or unrevealed frontier geometry. Unsafe enclosures are omitted.
            bool clear=region.Members.Length>1&&!nodeButtons.Any(pair=>!members.Contains(pair.Key)&&bounds.IntersectsWith(new Rect(graphPoints[pair.Key].X-pair.Value.Width/2-8,graphPoints[pair.Key].Y-pair.Value.Height/2-8,pair.Value.Width+16,pair.Value.Height+16)))
                &&!ghostPoints.Any(pair=>bounds.IntersectsWith(new Rect(pair.Value.X-45,pair.Value.Y-45,90,90)));
            region.Boundary.Visibility=clear?Visibility.Visible:Visibility.Collapsed;
            region.Boundary.Width=bounds.Width;region.Boundary.Height=bounds.Height;Canvas.SetLeft(region.Boundary,bounds.Left);Canvas.SetTop(region.Boundary,bounds.Top);
        }
        clusterGeometryUpdates++;clusterGeometryMs+=clock.Elapsed.TotalMilliseconds;clusterGeometryMaxMs=Math.Max(clusterGeometryMaxMs,clock.Elapsed.TotalMilliseconds);
    }
    void PlaceClusterLabels()
    {
        if(clusterRegions.Count==0)return;
        var occupied=graphLabels.Values.Where(l=>l.Visibility==Visibility.Visible).Select(l=>new Rect(Canvas.GetLeft(l),Canvas.GetTop(l),l.Width,l.Height)).ToList();
        double scale=GraphScale.ScaleX;
        foreach(var pair in nodeButtons){var p=graphPoints[pair.Key];double radius=(pair.Value.Width/2+16)*scale;occupied.Add(new Rect(p.X*scale+GraphTranslate.X-radius,p.Y*scale+GraphTranslate.Y-radius,radius*2,radius*2));}
        var menuBounds=NodeMenuExclusion();if(!menuBounds.IsEmpty)occupied.Add(menuBounds);
        void Exclude(FrameworkElement element){if(element.IsVisible){var rect=element.TransformToAncestor((Grid)GraphLabelsLayer.Parent).TransformBounds(new Rect(element.RenderSize));rect.Inflate(5,5);occupied.Add(rect);}}
        Exclude(ProductScopeActions);Exclude(GraphToolbar);Exclude(GuidanceSummary);Exclude(GhostFrontierNotice);Exclude(GraphBackgroundPicker);
        var viewport=new Rect(4,4,Math.Max(0,GraphLabelsLayer.ActualWidth-8),Math.Max(0,GraphLabelsLayer.ActualHeight-8));
        foreach(var region in clusterRegions.OrderBy(r=>r.Group.Name=="Unattributed Context"?1:0).ThenByDescending(r=>r.Members.Length).ThenBy(r=>r.Group.Key,StringComparer.Ordinal).ThenBy(r=>r.Members[0],StringComparer.Ordinal))
        {
            // Dense unattributed singletons retain their per-node details, without a repeated floating badge.
            if(region.Group.Name=="Unattributed Context"&&region.Members.Length==1&&!region.Members.Contains(selectedNode??"")){region.Label.Visibility=Visibility.Collapsed;continue;}
            var bounds=ClusterBounds(region.Members);double w=region.Label.Width,h=region.Label.Height;bool placed=false;
            var anchor=graphPoints[region.Members[0]];
            var candidates=new[]{new Point((bounds.Left+bounds.Right)/2*scale+GraphTranslate.X-w/2,bounds.Top*scale+GraphTranslate.Y-h-4),new Point(bounds.Left*scale+GraphTranslate.X,bounds.Bottom*scale+GraphTranslate.Y+4),new Point(anchor.X*scale+GraphTranslate.X-w/2,anchor.Y*scale+GraphTranslate.Y-nodeButtons[region.Members[0]].Width/2*scale-h-22),new Point(bounds.Right*scale+GraphTranslate.X+6,(bounds.Top+bounds.Bottom)/2*scale+GraphTranslate.Y-h/2)};
            var search=candidates.ToList();
            foreach(string id in region.Members.Take(8))
            {
                var point=graphPoints[id];var center=new Point(point.X*scale+GraphTranslate.X,point.Y*scale+GraphTranslate.Y);double radius=(nodeButtons[id].Width/2+22)*scale;
                foreach(double gap in new[]{4d,26d,54d,86d})
                {
                    search.Add(new Point(center.X-w/2,center.Y-radius-h-gap));search.Add(new Point(center.X-w/2,center.Y+radius+gap));
                    search.Add(new Point(center.X-radius-w-gap,center.Y-h/2));search.Add(new Point(center.X+radius+gap,center.Y-h/2));
                }
            }
            foreach(var at in search)
            {
                var rect=new Rect(at,new Size(w,h));if(!viewport.Contains(rect)||occupied.Any(r=>r.IntersectsWith(rect)))continue;
                Canvas.SetLeft(region.Label,at.X);Canvas.SetTop(region.Label,at.Y);region.Label.Visibility=Visibility.Visible;occupied.Add(rect);placed=true;break;
            }
            if(!placed)region.Label.Visibility=Visibility.Collapsed;
        }
    }
}
