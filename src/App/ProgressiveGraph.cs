using System.Text.Json;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Shapes;
using System.Windows.Automation;
namespace RelatePreview;
public partial class MainWindow
{
    readonly ProgressiveExploration exploration=new();
    bool updatingExploration;
    string? explorationPresentation;
    int eligibleRelations,scopeExcluded;
    void ProgressiveChanged(object sender,RoutedEventArgs e)
    {
        if(productViewTransition)return;
        if(updatingExploration||GraphCanvas is null||graph.ValueKind!=JsonValueKind.Object)return;
        string? selected=selectedNode;exploration.Enabled=ProgressiveToggle.IsChecked==true;
        if(exploration.Enabled)
        {
            if(selected is null||!exploration.Start(selected))exploration.Clear();
            else
            {
                exploration.Reset(); // Enabling selects the root; only an explicit action reveals neighbors.
                // Center synchronization occurs after eligibility/root configuration in DrawGraph.
                // A valid explicit center must not be overwritten merely by enabling exploration.
            }
        }
        else exploration.Clear();
        DrawGraph();if(exploration.Enabled){if(selected is not null&&nodeButtons.ContainsKey(selected))SelectNode(selected);InspectorTabs.SelectedIndex=2;}
        UpdateExplorationControls();QueueViewportFit();
    }
    void ChangeExploration(Action change)
    {
        var before=exploration.Visible();change();
        if(!before.SetEquals(exploration.Visible())){DrawGraph();QueueViewportFit();}
        else UpdateExplorationControls();
    }
    void ExplorationChoiceChanged(object sender,SelectionChangedEventArgs e){if(!updatingExploration&&ExploreSummary is not null)UpdateExplorationControls();}
    void ExploreStartClick(object sender,RoutedEventArgs e){if(exploration.Start(ExploreNodeChoice.SelectedItem as string)){exploration.Enabled=true;updatingExploration=true;try{ProgressiveToggle.IsChecked=true;}finally{updatingExploration=false;}DrawGraph();QueueViewportFit();}}
    void ExploreNeighborsClick(object sender,RoutedEventArgs e){ChangeExploration(()=>exploration.Expand(ExploreNodeChoice.SelectedItem as string));}
    void ExploreNextClick(object sender,RoutedEventArgs e){ChangeExploration(exploration.Next);}
    void ExploreCollapseClick(object sender,RoutedEventArgs e){ChangeExploration(()=>exploration.Collapse(ExploreNodeChoice.SelectedItem as string));}
    void ExploreResetClick(object sender,RoutedEventArgs e){ChangeExploration(exploration.Reset);}
    void ExploreFullClick(object sender,RoutedEventArgs e){ProgressiveToggle.IsChecked=false;}
    JsonElement[] ApplyExploration(JsonElement[] eligible,JsonElement[] edges,int total)
    {
        exploration.Configure(graph.GetProperty("snapshotSha256").GetString()!,eligible.Select(n=>n.GetProperty("id").GetString()!),edges.Select(e=>(e.GetProperty("source").GetString()!,e.GetProperty("target").GetString()!)));
        eligibleRelations=edges.Length;scopeExcluded=total-eligible.Length;
        string? choice=ExploreNodeChoice.SelectedItem as string;
        updatingExploration=true;try{ExploreNodeChoice.ItemsSource=exploration.Eligible.OrderBy(x=>x,StringComparer.Ordinal).ToArray();ExploreNodeChoice.SelectedItem=choice is not null&&exploration.Eligible.Contains(choice)?choice:null;}finally{updatingExploration=false;}
        var visible=exploration.Visible();return eligible.Where(n=>visible.Contains(n.GetProperty("id").GetString()!)).ToArray();
    }
    void UpdateExplorationControls()
    {
        if(ExploreSummary is null)return;
        var visible=exploration.Visible();string? choice=ExploreNodeChoice.SelectedItem as string;int hidden=exploration.Eligible.Count-visible.Count;
        bool active=exploration.Enabled,hasRoot=exploration.Root is not null;
        ProgressiveStatusHost.Visibility=active?Visibility.Visible:Visibility.Collapsed;
        ProgressiveContext.Visibility=active&&!hasRoot?Visibility.Visible:Visibility.Collapsed;
        ProgressiveContext.Text="Choose a real eligible root in Explore.";
        var metricVisibility=active&&hasRoot?Visibility.Visible:Visibility.Collapsed;
        ExplorationRootGroup.Visibility=ExplorationDepth.Visibility=ExplorationNodes.Visibility=ExplorationRelations.Visibility=ExplorationHidden.Visibility=metricVisibility;
        int relations=GraphCanvas.Children.OfType<Shape>().Count(x=>x.Tag is JsonElement);
        string? root=active&&hasRoot?exploration.Root:null;
        ExplorationRoot.Text=root is null?"":root.Length>20?root[..13]+"…":root;
        ExplorationRoot.ToolTip=root;AutomationProperties.SetName(ExplorationRoot,root is null?"Exploration root not chosen":"Exploration root: "+root);
        ExplorationDepth.Text=root is null?"":$"{exploration.Depth} hop"+(exploration.Depth==1?"":"s");
        ExplorationNodes.Text=root is null?"":$"{visible.Count}/{exploration.Eligible.Count} nodes";
        ExplorationRelations.Text=root is null?"":$"{relations}/{eligibleRelations} relations";
        ExplorationHidden.Text=root is null?"":$"{hidden} hidden";
        ExpandedGraphTitle.Text="Evidence Graph";
        string instruction=!active?"Full eligible scope is displayed. Choose a node to begin.":!hasRoot?"Choose a real eligible node and select Explore 1 hop.":choice is null?"Choose a node for the next action.":$"Hidden neighbors of choice: {exploration.HiddenNeighbors(choice,visible)}";
        ExploreSummary.Text=instruction+(scopeExcluded>0?$"\nOutside current scope/filter: {scopeExcluded}":"")+"\n\n"+(active&&hasRoot&&!exploration.CanAdvance?"No more reachable nodes in this scope. Disconnected nodes may remain hidden.\n\n":"")+"Unknown / not collected: not assessed by visual exploration.";
        ExploreStartButton.IsEnabled=choice is not null;ExploreNeighborsButton.IsEnabled=active&&visible.Contains(choice??"")&&!exploration.Expanded.Contains(choice!);ExploreNextButton.IsEnabled=active&&hasRoot&&exploration.CanAdvance;ExploreCollapseButton.IsEnabled=active&&choice is not null&&exploration.Expanded.Contains(choice);ExploreResetButton.IsEnabled=active&&hasRoot;ExploreFullButton.IsEnabled=active;
    }
    Dictionary<string,Point> ExplorationLayout(JsonElement[] visible,JsonElement[] edges)
    {
        var old=graphPoints.ToDictionary(x=>x.Key,x=>x.Value);string key=graph.GetProperty("snapshotSha256").GetString()+"|"+GraphLayout.SelectedIndex+"|"+RadialCenter.SelectedItem;
        if(visible.Length==0){graphPoints=new(StringComparer.Ordinal);layoutSnapshot=null;radialHops.Clear();explorationPresentation=key;return graphPoints;}
        var points=LayoutGraph(visible,edges);
        // Organic already seeds surviving IDs from current positions. Static layouts retain the root anchor.
        if(exploration.Enabled&&explorationPresentation==key&&GraphLayout.SelectedIndex!=0)
        {
            string? anchor=GraphLayout.SelectedIndex==1?RadialCenter.SelectedItem as string:exploration.Root;
            if(anchor is not null&&old.TryGetValue(anchor,out var previous)&&points.TryGetValue(anchor,out var next))
            {
                double angle=0;if(GraphLayout.SelectedIndex==1){string? neighbor=points.Keys.Where(id=>id!=anchor&&old.ContainsKey(id)).OrderBy(id=>id,StringComparer.Ordinal).FirstOrDefault();if(neighbor is not null){var a=old[neighbor]-previous;var b=points[neighbor]-next;angle=Math.Atan2(a.Y,a.X)-Math.Atan2(b.Y,b.X);}}
                double cos=Math.Cos(angle),sin=Math.Sin(angle);points=points.ToDictionary(p=>p.Key,p=>{var d=p.Value-next;return previous+new Vector(d.X*cos-d.Y*sin,d.X*sin+d.Y*cos);},StringComparer.Ordinal);graphPoints=points;
            }
        }
        explorationPresentation=key;return points;
    }
    void ExplorationSelectionHidden()
    {
        if(!exploration.Enabled||selectedNode is null||nodeButtons.ContainsKey(selectedNode))return;
        selectedNode=null;RadialFocusButton.IsEnabled=false;Properties.Text="Selection left the displayed subset. Choose a visible node; hiding is not loss of evidence.";PropertyFields.Children.Clear();PropertyFields.Children.Add(new TextBlock{Text=Properties.Text,TextWrapping=TextWrapping.Wrap,Margin=new Thickness(12)});
    }
}
