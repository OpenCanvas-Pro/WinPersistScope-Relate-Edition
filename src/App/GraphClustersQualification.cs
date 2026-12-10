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
    public async Task QualifyClusters(string output,string input)
    {
        Directory.CreateDirectory(System.IO.Path.GetDirectoryName(output)!);
        var checks=new Dictionary<string,bool>();var states=new List<object>();string? failure=null;
        async Task Settle(){await Task.Delay(130);await Dispatcher.InvokeAsync(()=>{},DispatcherPriority.ContextIdle);UpdateLayout();RefreshLabelPlacement(true);}
        string Projection()=>JsonSerializer.Serialize(clusterGroups.Select(g=>new{g.Key,g.Name,g.Type,g.Members,g.Partial,g.Basis}));
        void Audit(string name)
        {
            var ids=nodeButtons.Keys.ToHashSet(StringComparer.Ordinal);var grouped=clusterGroups.SelectMany(g=>g.Members).ToArray();
            checks[name+"-ExactVisibleCounts"]=ClusterMode.SelectedIndex==0?grouped.Length==0:grouped.Length==ids.Count&&grouped.Distinct().Count()==ids.Count&&ids.SetEquals(grouped);
            checks[name+"-NoGhostMembers"]=!grouped.Intersect(ghostNodes.Keys).Any();
            checks[name+"-NoninteractiveLayers"]=!clusterRegionLayer.IsHitTestVisible&&!clusterLabelLayer.IsHitTestVisible&&clusterRegions.All(r=>!r.Boundary.IsHitTestVisible&&!r.Label.IsHitTestVisible);
            checks[name+"-RegionFollowsNodeBounds"]=clusterRegions.All(r=>{var b=ClusterBounds(r.Members);return Math.Abs(Canvas.GetLeft(r.Boundary)-b.Left)<.01&&Math.Abs(Canvas.GetTop(r.Boundary)-b.Top)<.01&&Math.Abs(r.Boundary.Width-b.Width)<.01;});
            checks[name+"-SafeEnclosures"]=clusterRegions.Where(r=>r.Boundary.Visibility==Visibility.Visible).All(r=>{var bounds=ClusterBounds(r.Members);return r.Members.Length>1&&nodeButtons.Where(n=>!r.Members.Contains(n.Key)).All(n=>!bounds.IntersectsWith(new Rect(graphPoints[n.Key].X-n.Value.Width/2-8,graphPoints[n.Key].Y-n.Value.Height/2-8,n.Value.Width+16,n.Value.Height+16)));});
            var visibleLabels=clusterRegions.Where(r=>r.Label.Visibility==Visibility.Visible).Select(r=>new Rect(Canvas.GetLeft(r.Label),Canvas.GetTop(r.Label),r.Label.Width,r.Label.Height)).ToArray();
            var textBounds=graphLabels.Values.Where(l=>l.Visibility==Visibility.Visible).Select(l=>new Rect(Canvas.GetLeft(l),Canvas.GetTop(l),l.Width,l.Height)).ToArray();
            checks[name+"-VisibleLabelsContainReadableCounts"]=clusterRegions.Where(r=>r.Label.Visibility==Visibility.Visible).All(r=>r.Label.Child is StackPanel content&&content.Children.OfType<TextBlock>().Count()==2&&content.Children.OfType<TextBlock>().All(t=>t.IsVisible&&t.ActualHeight>=10));
            checks[name+"-GroupLabelsAvoidNodeLabelsAndToolbar"]=visibleLabels.All(b=>!textBounds.Any(t=>b.IntersectsWith(t))&&(ToolbarLabelExclusion().IsEmpty||!b.IntersectsWith(ToolbarLabelExclusion())));
            states.Add(new{name,mode=ClusterMode.SelectedIndex,layout=appliedLayout,visible=ids.Count,ghosts=ghostNodes.Count,groups=clusterGroups.Select(g=>new{g.Key,g.Name,g.Type,g.Members,g.Partial,g.Basis}).ToArray(),regions=clusterRegions.Count,boundaries=clusterRegions.Count(r=>r.Boundary.IsVisible),labels=visibleLabels.Length});
        }
        async Task Capture(string name){await Settle();Audit(name);await CapturePolish(output+"-"+name+".png");}
        try
        {
            var fixtureEdges=JsonSerializer.SerializeToElement(new[]{new{source="A",target="B"},new{source="B",target="A"},new{source="A",target="A"},new{source="A",target="B"}}).EnumerateArray().ToArray();
            var components=GraphClusterProjection.Components(new[]{"X","D","C","B","A"},fixtureEdges);
            checks["PureConnectedComponentsLoopsParallelIsolates"]=components.Length==4&&components[0].SequenceEqual(new[]{"A","B"})&&components[1].SequenceEqual(new[]{"C"});
            checks["PureOrderIndependent"]=JsonSerializer.Serialize(components)==JsonSerializer.Serialize(GraphClusterProjection.Components(new[]{"A","B","C","D","X"},fixtureEdges.Reverse().ToArray()));
            JsonElement Node(string id,string label,object props)=>JsonSerializer.SerializeToElement(new{id,labels=new[]{label},props});
            checks["ExactRegistryField"]=GraphClusterProjection.Source(Node("test","PersistenceEntry",new{source_type="RegistryRunOnce"})).Category=="Registry Run / RunOnce";
            checks["ExactStartupField"]=GraphClusterProjection.Source(Node("test","Source",new{source_type="CommonStartup"})).Category=="Startup Folders";
            checks["PointerAloneNeverClassifies"]=GraphClusterProjection.Source(Node("test","Context",new{source_pointer="/ScheduledTasks/0"})).Category=="Unattributed Context";
            checks["SubstringNeverClassifies"]=GraphClusterProjection.Source(Node("test","ContainsRegistryRun",new{source_type="RegistryRun"})).Category=="Unattributed Context";
            checks["UnknownServicesAndWmiUnattributed"]=new[]{"Services","WMI","SyntheticSourceA","RegistryRunFake"}.All(value=>GraphClusterProjection.Source(Node("test","PersistenceEntry",new{source_type=value})).Category=="Unattributed Context");
            checks["UnattributedGroupNeverClaimsRecordedSource"]=GraphClusterProjection.Build(2,new[]{Node("unknown","Context",new{source_type="RegistryRun"})},Array.Empty<JsonElement>(),false).Single().Type=="Unattributed context";
            checks["TaskRequiresRecordedState"]=GraphClusterProjection.Source(Node("test","ScheduledTaskDefinition",new{source_pointer="/ScheduledTasks/0"})).Category=="Unattributed Context";
            checks["ExplicitTaskProjection"]=GraphClusterProjection.Source(Node("test","ScheduledTaskDefinition",new{collection_state="DefinitionCollected",evaluation_status="InventoryOnlyNotHeuristicallyAssessed"})).Category=="Scheduled Tasks";
            Width=1520;Height=960;ReduceMotion.IsChecked=true;LoadDynamicPreview(input);await Settle();var real=graph.Clone();string original=graph.GetRawText();
            checks["DefaultOff"]=ClusterMode.SelectedIndex==0&&clusterGroups.Length==0;
            checks["RealSourceModeAvailable"]=CollectionSourcesMode.IsEnabled;
            var initialPoints=graphPoints.ToDictionary(p=>p.Key,p=>p.Value);var controller=graphInteraction;var counts=GraphCounts.Text;
            ClusterMode.SelectedIndex=1;await Settle();checks["ModeChangeDoesNotRebuildSolverOrMoveNodes"]=ReferenceEquals(controller,graphInteraction)&&initialPoints.All(p=>graphPoints[p.Key]==p.Value)&&GraphCounts.Text==counts;
            string projection=Projection();DrawGraph();await Settle();checks["StableProjectionAcrossRedraw"]=projection==Projection();await Capture("full-structural-normal");
            ClusterMode.SelectedIndex=2;await Settle();
            checks["RealSourceMembershipExact"]=clusterGroups.Single(g=>g.Name=="Registry Run / RunOnce").Members.SequenceEqual(new[]{"E-0000","E-0002","SRC-RegistryRun","SRC-RegistryRunOnce"})&&clusterGroups.Single(g=>g.Name=="Startup Folders").Members.SequenceEqual(new[]{"E-0001","SRC-UserStartup"})&&clusterGroups.Single(g=>g.Name=="Scheduled Tasks").Members.SequenceEqual(new[]{"TASK-0000"});
            checks["NoOriginInheritanceToChecksOrTaskActions"]=clusterGroups.Single(g=>g.Name=="Unattributed Context").Members.Length==44&&new[]{"ADV-CHECK-FALSE","ACTION-0000-0","TREF-0000"}.All(id=>clusterGroups.Single(g=>g.Name=="Unattributed Context").Members.Contains(id));
            checks["SourceProvenanceBasisRecorded"]=clusterGroups.All(g=>g.Members.All(id=>g.Basis.ContainsKey(id)));
            checks["DisconnectedSourceUsesSeparateRegions"]=clusterRegions.Count(r=>r.Group.Name=="Registry Run / RunOnce")==2;
            checks["CrossSourceRelationshipsPreserved"]=graph.GetRawText()==original&&GraphCanvas.Children.OfType<Shape>().Count(s=>s.Tag is JsonElement)==47;
            await Capture("full-sources-normal");
            checks["NormalWindowKnownSourceLabelsVisible"]=new[]{"Registry Run / RunOnce","Startup Folders","Scheduled Tasks"}.All(category=>clusterRegions.Any(r=>r.Group.Name==category&&r.Label.Visibility==Visibility.Visible));
            ClusterMode.SelectedIndex=0;await Settle();checks["OffClearsOverlaysAndHints"]=clusterRegions.Count==0&&nodeButtons.Values.All(b=>!b.ToolTip.ToString()!.Contains("Provenance basis"));
            WindowState=WindowState.Maximized;await Settle();
            for(int layout=0;layout<3;layout++)
            {
                GraphLayout.SelectedIndex=layout;RadialCenter.SelectedItem="E-0002";ClusterMode.SelectedIndex=1;DrawGraph();await Settle();ResetGraph(this,new RoutedEventArgs());
                await Capture("layout-"+layout+"-structural");ClusterMode.SelectedIndex=2;await Capture("layout-"+layout+"-sources");
            }
            GraphLayout.SelectedIndex=1;SelectNode("E-0002");ProgressiveToggle.IsChecked=true;await Settle();
            checks["RootOnlyActivationPreserved"]=nodeButtons.Keys.SequenceEqual(new[]{"E-0002"})&&exploration.Depth==0&&ghostNodes.Count==8&&clusterGroups.Length==1&&clusterGroups[0].Members.SequenceEqual(new[]{"E-0002"});
            checks["RootOnlyNoHiddenCategoriesOrEnclosures"]=clusterGroups.All(g=>g.Partial&&g.Name=="Registry Run / RunOnce")&&clusterRegions.All(r=>r.Boundary.Visibility==Visibility.Collapsed);
            await Capture("progressive-root-only");ExploreNextClick(this,new RoutedEventArgs());await Settle();checks["ExplicitHopUpdatesCounts"]=nodeButtons.Count==9&&clusterGroups.Sum(g=>g.Members.Length)==9;await Capture("progressive-one-hop");
            ExploreNodeChoice.SelectedItem="E-0002";ExploreCollapseClick(this,new RoutedEventArgs());await Settle();checks["CollapseUpdatesGroups"]=nodeButtons.Count==1&&clusterGroups.Sum(g=>g.Members.Length)==1;
            ExploreNextClick(this,new RoutedEventArgs());ExploreResetClick(this,new RoutedEventArgs());await Settle();checks["ResetRestoresRootOnlyGrouping"]=nodeButtons.Count==1&&exploration.Depth==0&&clusterGroups.All(g=>g.Partial);
            ProgressiveToggle.IsChecked=false;CategoryFilter.SelectedItem="AdversarialCheck";await Settle();checks["CategoryFilterIndependentAndUnattributed"]=ClusterMode.SelectedIndex==2&&nodeButtons.Count==2&&clusterGroups.Length==1&&clusterGroups[0].Name=="Unattributed Context"&&clusterGroups[0].Partial;Audit("filtered-checks");
            CategoryFilter.SelectedIndex=0;returnedIds.UnionWith(new[]{"E-0000","TREF-0000"});GraphMode.SelectedIndex=1;await Settle();checks["FocusBoundsGroups"]=nodeButtons.Count==2&&clusterGroups.Sum(g=>g.Members.Length)==2&&clusterGroups.All(g=>g.Partial);Audit("focus");
            returnedIds.Clear();GraphMode.SelectedIndex=0;await Settle();
            ClusterMode.SelectedIndex=1;GraphLayout.SelectedIndex=0;await Settle();var before=graphPoints["E-0002"];var sameController=graphInteraction;
            BeginNodePointer("E-0002",new Point(100,100),before);MoveNodePointer(new Point(160,140),before+new Vector(60,40),true);EndDraggedNode();await Settle();
            checks["OrganicDragPreservesControllerAndMovesDecorations"]=ReferenceEquals(sameController,graphInteraction)&&(graphPoints["E-0002"]-before).Length>1;Audit("organic-drag");
            var positions=graphPoints.ToDictionary(p=>p.Key,p=>p.Value);ReduceMotion.IsChecked=false;await Task.Delay(180);ReduceMotion.IsChecked=true;await Settle();checks["OrganicPhysicsUpdatesWithGroups"]=graphInteraction is not null&&graphInteraction.Updates>0&&positions.Any(p=>(graphPoints[p.Key]-p.Value).Length>.01);Audit("organic-motion");
            GraphLayout.SelectedIndex=1;await Settle();before=graphPoints["E-0002"];BeginNodePointer("E-0002",new Point(100,100),before);MoveNodePointer(new Point(140,120),before+new Vector(40,20),true);EndDraggedNode();await Settle();Audit("radial-drag");
            projection=Projection();ZoomIn(this,new RoutedEventArgs());GraphTranslate.X+=20;GraphTranslate.Y+=15;UpdateGraphLabels();ResetGraph(this,new RoutedEventArgs());await Settle();checks["CameraLeavesMembershipUnchanged"]=Projection()==projection;
            SetGraphExpanded(true);await Capture("expanded-view");checks["ExpandedModeRetainsGrouping"]=graphExpanded&&Projection()==projection&&ClusterMode.SelectedIndex==1;SetGraphExpanded(false);await Settle();
            LoadGuidanceVectorPreview(input);ClusterMode.SelectedIndex=1;SelectNode("E-0002");await Settle();
            checks["GuidanceSelectionAndGroupingCoexist"]=guidanceVisible.Count==3&&nodeButtons["E-0002"].Background==FindResource("GuidanceReviewBody")&&nodeButtons["ADV-CHECK-FALSE"].Background==FindResource("GuidanceConflictBody")&&nodeButtons["E-0002"].BorderBrush==Brushes.Gold;
            await Capture("review-conflict-grouping-vector");
            // Empty scope and dense fixtures are UI tests only, never imported or admitted.
            CategoryFilter.ItemsSource=new[]{"All categories","Empty cluster test"};CategoryFilter.SelectedIndex=1;await Settle();checks["EmptyScopeClearsGroups"]=nodeButtons.Count==0&&clusterGroups.Length==0&&clusterRegions.Count==0;
            CategoryFilter.SelectedIndex=0;
            graph=JsonSerializer.SerializeToElement(new{snapshotSha256="CLUSTER-DENSE-TEST",nodes=Enumerable.Range(0,180).Select(i=>new{id="N"+i.ToString("000"),labels=new[]{"Context"},props=new{name="Node "+i}}).ToArray(),edges=Enumerable.Range(1,179).Select(i=>new{source="N000",target="N"+i.ToString("000"),type="TEST",props=new{}}).ToArray()});GraphLayout.SelectedIndex=2;ClusterMode.SelectedIndex=1;layoutSnapshot=null;DrawGraph();await Settle();
            checks["DenseConnectedGroupSafe"]=clusterGroups.Length==1&&clusterGroups[0].Members.Length==180&&nodeButtons.Count==180;Audit("dense-test");
            checks["SourceModeDisabledWithoutSupportedRecords"]=!CollectionSourcesMode.IsEnabled;
            graph=real;CategoryFilter.ItemsSource=new[]{"All categories"};CategoryFilter.SelectedIndex=0;ClusterMode.SelectedIndex=1;layoutSnapshot=null;DrawGraph();await Settle();checks["SnapshotChangeClearsFixtureMembership"]=clusterGroups.SelectMany(g=>g.Members).All(id=>!id.StartsWith("N",StringComparison.Ordinal))&&graph.GetRawText()==original;
        }
        catch(Exception ex){failure=ex.ToString();checks["HarnessCompleted"]=false;}
        File.WriteAllText(output,JsonSerializer.Serialize(new{status=failure is null&&checks.Values.All(x=>x)?"PASS":"FAIL",checks,states,failure,metrics=new{clusterGeometryUpdates,clusterGeometryMs,clusterGeometryMaxMs,averageGeometryMs=clusterGeometryMs/Math.Max(1,clusterGeometryUpdates),dpi=VisualTreeHelper.GetDpi(this)},notRun=new[]{"Physical pointer/keyboard/screen reader and multi-monitor DPI review","Presented FPS/GPU measurements","Fresh bridge/model/Neo4j admission or release packaging"},scope="Offline real WPF against archived synthetic graph; source attribution limited to documented fields; conflict screenshot uses labeled UI TEST VECTOR."},new JsonSerializerOptions{WriteIndented=true}));
    }
}
