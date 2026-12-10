using System.IO;
using System.Text.Json;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Threading;
namespace RelatePreview;
public partial class MainWindow
{
    public async Task QualifyExplorationStatus(string output,string input)
    {
        Directory.CreateDirectory(System.IO.Path.GetDirectoryName(output)!);var checks=new Dictionary<string,bool>();var states=new List<object>();string? failure=null;
        async Task Settle(){await Task.Delay(120);await Dispatcher.InvokeAsync(()=>{},DispatcherPriority.ContextIdle);UpdateLayout();RefreshLabelPlacement(true);}
        string State()=>JsonSerializer.Serialize(new{root=exploration.Root,enabled=exploration.Enabled,ids=exploration.Visible().OrderBy(x=>x,StringComparer.Ordinal),grants=exploration.Expanded.OrderBy(x=>x,StringComparer.Ordinal),depth=exploration.Depth});
        bool Inside(FrameworkElement child,FrameworkElement parent){if(!child.IsVisible)return true;var bounds=child.TransformToAncestor(parent).TransformBounds(new Rect(child.RenderSize));return bounds.Left>=-.5&&bounds.Top>=-.5&&bounds.Right<=parent.ActualWidth+.5&&bounds.Bottom<=parent.ActualHeight+.5;}
        void Audit(string name)
        {
            bool active=exploration.Enabled,root=exploration.Root is not null;var metrics=new FrameworkElement[]{ExplorationRootGroup,ExplorationDepth,ExplorationNodes,ExplorationRelations,ExplorationHidden};
            checks[name+"-SingleStatusHost"]=!active?!ProgressiveStatusHost.IsVisible:ProgressiveStatusHost.IsVisible;
            checks[name+"-ControlsCounterNotVisible"]=!GraphCounts.IsVisible;
            checks[name+"-NoGlobalInspectorSummary"]=!ExploreSummary.Text.Contains("eligible nodes")&&!ExploreSummary.Text.Contains("eligible relations")&&!ExploreSummary.Text.Contains("Hidden by exploration:")&&(exploration.Root is null||!ExploreSummary.Text.Contains(exploration.Root));
            checks[name+"-GroupsContained"]=metrics.All(x=>Inside(x,ExplorationStatusItems))&&Inside(ExplorationStatusItems,ProgressiveStatusHost);
            checks[name+"-RealMetrics"]=!active||!root?metrics.All(x=>!x.IsVisible):ExplorationNodes.Text==$"{nodeButtons.Count}/{exploration.Eligible.Count} nodes"&&ExplorationRelations.Text==$"{GraphCanvas.Children.OfType<System.Windows.Shapes.Shape>().Count(x=>x.Tag is JsonElement)}/{eligibleRelations} relations"&&ExplorationHidden.Text==$"{exploration.Eligible.Count-nodeButtons.Count} hidden"&&ExplorationDepth.Text==$"{exploration.Depth} hop"+(exploration.Depth==1?"":"s");
            states.Add(new{name,active,root=exploration.Root,depth=exploration.Depth,nodes=nodeButtons.Count,eligible=exploration.Eligible.Count,rootText=ExplorationRoot.Text,rootTooltip=ExplorationRoot.ToolTip,depthText=ExplorationDepth.Text,nodesText=ExplorationNodes.Text,relationsText=ExplorationRelations.Text,hiddenText=ExplorationHidden.Text,inspector=ExploreSummary.Text,metadata=WorkspaceMetrics.Text,viewport=new{width=GraphViewport.ActualWidth,height=GraphViewport.ActualHeight},statusSize=new{width=ProgressiveStatusHost.ActualWidth,height=ProgressiveStatusHost.ActualHeight}});
        }
        async Task Capture(string name){await Settle();Audit(name);await CapturePolish(output+"-"+name+".png");}
        try
        {
            ReduceMotion.IsChecked=true;LoadDynamicPreview(input);await Settle();string original=graph.GetRawText(),receipt=lastRawReceipt;string metadata=WorkspaceMetrics.Text;
            await Capture("off");ProgressiveToggle.IsChecked=true;await Settle();checks["NoRootInstructionWithoutFabricatedMetrics"]=exploration.Root is null&&ProgressiveContext.IsVisible&&ExplorationNodes.Text==""&&ExplorationRoot.ToolTip is null;await Capture("no-root");
            string path=graph.GetProperty("nodes").EnumerateArray().Select(n=>n.GetProperty("id").GetString()!).Where(id=>id.StartsWith("PATH-",StringComparison.Ordinal)).OrderBy(x=>x,StringComparer.Ordinal).First();
            GraphLayout.SelectedIndex=1;RadialCenter.SelectedItem=path;ExploreNodeChoice.SelectedItem=path;ExploreStartClick(this,new RoutedEventArgs());for(int i=0;i<3;i++)ExploreNextClick(this,new RoutedEventArgs());InspectorTabs.SelectedIndex=2;await Settle();ResetGraph(this,new RoutedEventArgs());await Capture("path4");
            checks["FullRootTooltipAndAccessibleName"]=ExplorationRoot.Text.Length<path.Length&&(string?)ExplorationRoot.ToolTip==path&&AutomationProperties.GetName(ExplorationRoot).Contains(path)&&ExplorationRoot.Text.EndsWith("…");
            checks["MetadataPreserved"]=WorkspaceMetrics.Text==metadata;
            var scene=GraphCanvas.Children.Cast<UIElement>().ToArray();var points=graphPoints.ToDictionary(x=>x.Key,x=>x.Value);var controller=graphInteraction;string before=State();var camera=(GraphScale.ScaleX,GraphTranslate.X,GraphTranslate.Y);for(int i=0;i<8;i++)UpdateExplorationControls();await Settle();checks["TextRefreshDoesNotMutateSceneOrState"]=scene.SequenceEqual(GraphCanvas.Children.Cast<UIElement>())&&points.All(x=>graphPoints[x.Key]==x.Value)&&ReferenceEquals(controller,graphInteraction)&&before==State()&&camera==(GraphScale.ScaleX,GraphTranslate.X,GraphTranslate.Y);
            var summaryObject=ProgressiveStatusHost;SetGraphExpanded(true);await Capture("expanded");checks["ExpandedUsesSameCanonicalSummary"]=ReferenceEquals(summaryObject,ProgressiveStatusHost)&&ReferenceEquals(ProgressiveStatusHost.Parent,ExpandedExplorationStatusSlot)&&ExpandedGraphTitle.Text=="Evidence Graph";SetGraphExpanded(false);await Settle();checks["SummaryReturnsToWorkspace"]=ReferenceEquals(summaryObject,ProgressiveStatusHost)&&ProgressiveStatusHost.Parent is StackPanel;
            ExploreResetClick(this,new RoutedEventArgs());await Capture("zero-hop");checks["ZeroHopCounts"]=ExplorationDepth.Text=="0 hops"&&nodeButtons.Count==1;ExploreNextClick(this,new RoutedEventArgs());await Capture("one-hop");checks["ButtonsAndSelectorStillOperate"]=exploration.Depth==1&&ExploreNodeChoice.SelectedItem as string==path;ExploreNextClick(this,new RoutedEventArgs());await Settle();ExploreCollapseClick(this,new RoutedEventArgs());await Settle();checks["CollapseUpdatesSummary"]=nodeButtons.Count==1&&ExplorationNodes.Text=="1/51 nodes";
            foreach(int width in new[]{1520,1024})foreach(bool compact in new[]{false,true})foreach(int layout in new[]{0,1,2})
            {Width=width;Height=960;if(sidebarCompact!=compact)ToggleSidebar(this,new RoutedEventArgs());GraphLayout.SelectedIndex=layout;RadialCenter.SelectedItem=path;ExploreNodeChoice.SelectedItem=path;ExploreStartClick(this,new RoutedEventArgs());ExploreNextClick(this,new RoutedEventArgs());await Settle();Audit($"responsive-{width}-{compact}-{layout}");if(width==1024&&layout==1)await CapturePolish(output+$"-narrow-{compact}.png");}
            Width=1520;if(sidebarCompact)ToggleSidebar(this,new RoutedEventArgs());GraphLayout.SelectedIndex=1;ExploreNodeChoice.Focus();checks["SelectorKeyboardFocusAndStatusAccessibility"]=ExploreNodeChoice.IsKeyboardFocusWithin&&AutomationProperties.GetName(ProgressiveStatusHost)=="Exploration status"&&AutomationProperties.GetLiveSetting(ProgressiveStatusHost)==System.Windows.Automation.AutomationLiveSetting.Polite;
            CategoryFilter.SelectedItem="AdversarialCheck";await Settle();checks["FilterClearsSummaryRoot"]=exploration.Root is null&&ExplorationRoot.Text==""&&ExplorationNodes.Text=="";Audit("filtered-no-root");CategoryFilter.SelectedIndex=0;ExploreFullClick(this,new RoutedEventArgs());await Settle();returnedIds.UnionWith(new[]{"E-0000","TREF-0000"});GraphMode.SelectedIndex=1;ProgressiveToggle.IsChecked=true;ExploreNodeChoice.SelectedItem="E-0000";ExploreStartClick(this,new RoutedEventArgs());ExploreNextClick(this,new RoutedEventArgs());await Settle();checks["FocusMetricsUseEligibleScope"]=ExplorationNodes.Text=="2/2 nodes"&&ExploreSummary.Text.Contains("Outside current scope/filter: 49");Audit("focus");ExploreFullClick(this,new RoutedEventArgs());returnedIds.Clear();GraphMode.SelectedIndex=0;await Capture("off-restored");checks["OffDoesNotLeaveStaleSummary"]=!ProgressiveStatusHost.IsVisible&&ExplorationRoot.Text==""&&ExpandedGraphTitle.Text=="Evidence Graph";
            checks["SnapshotReceiptUnchanged"]=graph.GetRawText()==original&&lastRawReceipt==receipt;
            ProgressiveToggle.IsChecked=true;ExploreNodeChoice.SelectedItem=path;ExploreStartClick(this,new RoutedEventArgs());graph=JsonSerializer.SerializeToElement(new{snapshotSha256="VISUAL-QUAL-NEW",nodes=graph.GetProperty("nodes"),edges=graph.GetProperty("edges")});DrawGraph();await Settle();checks["SnapshotChangeClearsAllMetricTexts"]=exploration.Root is null&&ExplorationRoot.Text==""&&ExplorationDepth.Text==""&&ExplorationNodes.Text==""&&ExplorationRelations.Text==""&&ExplorationHidden.Text=="";
        }catch(Exception ex){failure=ex.ToString();}
        File.WriteAllText(output,JsonSerializer.Serialize(new{status=failure is null&&checks.Values.All(x=>x)?"PASS_LOCAL_EXPLORATION_STATUS":"FAIL",checks,states,failure,scope="Real programmatic WPF rendering, archived G02 only; no query/model; injected Focus IDs are controls",notRun=new[]{"Physical keyboard/mouse and screen reader review","Multiple monitors/DPI matrix","New Guided/model investigation"}},new JsonSerializerOptions{WriteIndented=true}));
    }
}
