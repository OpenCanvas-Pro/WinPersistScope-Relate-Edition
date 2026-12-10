using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Media;
namespace RelatePreview;
public partial class MainWindow
{
    string[] visiblePriorityIds=Array.Empty<string>();
    string? currentPriorityId,prioritySnapshot;
    PriorityContextItem[] CaptureVisiblePriorityItems()=>guidanceVisible.Where(id=>nodeButtons.ContainsKey(id)&&guidanceVisualStates.ContainsKey(id)).OrderBy(id=>id,StringComparer.Ordinal).Select(id=>new PriorityContextItem(id,guidanceVisualStates[id].Review,guidanceVisualStates[id].Conflict)).ToArray();
    void RefreshPriorityNavigator()
    {
        if(PriorityIndex is null)return;
        string? snapshot=graph.ValueKind==System.Text.Json.JsonValueKind.Object?graph.GetProperty("snapshotSha256").GetString():null;
        visiblePriorityIds=CaptureVisiblePriorityItems().Select(item=>item.Id).ToArray();
        if(currentPriorityId is not null&&selectedNode==currentPriorityId&&!nodeButtons.ContainsKey(currentPriorityId))
        {
            selectedNode=null;RadialFocusButton.IsEnabled=false;
            Properties.Text="Selected priority left the displayed scope. Choose a visible observation. Selection is not evidence.";
            PropertyFields.Children.Clear();PropertyFields.Children.Add(new TextBlock{Text=Properties.Text,TextWrapping=TextWrapping.Wrap,Margin=new Thickness(12)});
        }
        if(prioritySnapshot!=snapshot){currentPriorityId=null;prioritySnapshot=snapshot;}
        if(selectedNode is not null&&visiblePriorityIds.Contains(selectedNode,StringComparer.Ordinal))currentPriorityId=selectedNode;
        if(currentPriorityId is null||!visiblePriorityIds.Contains(currentPriorityId,StringComparer.Ordinal))currentPriorityId=visiblePriorityIds.FirstOrDefault();
        int index=Array.IndexOf(visiblePriorityIds,currentPriorityId);
        PriorityIndex.Text=index<0?"0 of 0":$"Priority {index+1} of {visiblePriorityIds.Length}";
        PriorityPrevious.IsEnabled=index>0;PriorityNext.IsEnabled=index>=0&&index<visiblePriorityIds.Length-1;PriorityFocus.IsEnabled=index>=0;
        PriorityTarget.Text="No visible priority";PriorityTarget.Foreground=(Brush)FindResource("Muted");
        if(currentPriorityId is not null&&guidanceVisualStates.TryGetValue(currentPriorityId,out var state))
        {
            PriorityTarget.Text=(state.Conflict?(state.Review?"≠ ! ":"≠ "):"! ")+currentPriorityId;
            PriorityTarget.Foreground=(Brush)FindResource(state.Conflict?"GuidanceCoral":"GuidanceAmber");
        }
        PriorityTarget.ToolTip=currentPriorityId;
        AutomationProperties.SetName(PriorityIndex,PriorityIndex.Text+". Ordered by node ID, not severity.");
        AutomationProperties.SetName(PriorityTarget,currentPriorityId is null?"No visible eligible priority":("Current priority: "+PriorityTarget.Text));
        AutomationProperties.SetHelpText(PriorityFocus,currentPriorityId is null?"No currently visible Review or Conflict node is available.":"Select and center visible node "+currentPriorityId+". Does not change layout, Radial center, exploration root or evidence.");
    }
    void NavigatePriority(int delta)
    {
        RefreshPriorityNavigator();int index=Array.IndexOf(visiblePriorityIds,currentPriorityId);
        if(index<0)return;int next=Math.Clamp(index+delta,0,visiblePriorityIds.Length-1);
        currentPriorityId=visiblePriorityIds[next];SelectNode(currentPriorityId);
    }
    void PreviousPriorityClick(object sender,RoutedEventArgs e)=>NavigatePriority(-1);
    void NextPriorityClick(object sender,RoutedEventArgs e)=>NavigatePriority(1);
    void PriorityCardSizeChanged(object sender,SizeChangedEventArgs e)=>QueueLabels();
    void FocusPriorityClick(object sender,RoutedEventArgs e)
    {
        RefreshPriorityNavigator();if(currentPriorityId is null||!nodeButtons.TryGetValue(currentPriorityId,out var button)||!graphPoints.TryGetValue(currentPriorityId,out var point))return;
        SelectNode(currentPriorityId);FocusVisibleGraphNode(currentPriorityId);
    }
}
