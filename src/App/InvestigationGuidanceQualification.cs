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
    public async Task QualifyGuidance(string output, string input)
    {
        Directory.CreateDirectory(System.IO.Path.GetDirectoryName(output)!);
        var checks = new Dictionary<string,bool>(); string? failure = null;
        async Task Settle() { await Task.Delay(130); await Dispatcher.InvokeAsync(()=>{},DispatcherPriority.ContextIdle); UpdateLayout(); RefreshLabelPlacement(true); }
        Ellipse[] Halos()=>GraphCanvas.Children.OfType<Ellipse>().Where(e=>e.Tag is string t && t.StartsWith("Guidance:")).ToArray();
        try
        {
            Width=1520;Height=960;ReduceMotion.IsChecked=true;LoadDynamicPreview(input);await Settle();
            var real=graph.Clone();string original=graph.GetRawText();
            var review=graph.GetProperty("nodes").EnumerateArray().First(n=>GuidanceFor(n).Review);string reviewId=review.GetProperty("id").GetString()!;
            checks["RecordedReviewAmber"]=Halos().Length==2 && Halos().All(e=>e.Stroke==FindResource("GuidanceAmber"));
            checks["NoSupportingStateNoHalo"]=guidanceVisible.SetEquals(new[]{reviewId});
            investigationState="CONFLICTED";returnedIds.UnionWith(nodeButtons.Keys);DrawGraph();
            checks["GlobalConflictDoesNotClassifyNodes"]=guidanceVisible.SetEquals(new[]{reviewId}) && guidanceConflicts.Count==0;
            returnedIds.Clear();investigationState="Not run";
            var result=JsonSerializer.SerializeToElement(new {rendered=new {semanticState="CONFLICTED",contractId="S07",snapshotSha256=graph.GetProperty("snapshotSha256").GetString()},executedActions=new[]{new {templateId="S07_conflicting_observations",status="VERIFIED",rows=new[]{new{check_id="ADV-CHECK-TRUE",pointer="/G02/Checks/TRUE",status="ObservedTrue"},new{check_id="ADV-CHECK-FALSE",pointer="/G02/Checks/FALSE",status="ObservedFalse"}}}}});
            // Constructed receipt is a UI test vector, never a fresh host attestation.
            AdmitGuidanceContext(result);DrawGraph();await Settle();
            checks["ConflictExactCheckIdentities"]=guidanceConflicts.SetEquals(new[]{"ADV-CHECK-TRUE","ADV-CHECK-FALSE"}) && Halos().Count(e=>e.Stroke==FindResource("GuidanceCoral"))==4;
            checks["SummaryUniqueVisibleOnly"]=guidanceVisible.Count==3 && GuidanceCount.Text.StartsWith("3 visible observations");
            checks["DecorationsNoninteractive"]=Halos().All(e=>!e.IsHitTestVisible&&!e.Focusable) && Halos().All(e=>!nodeButtons.Values.Any(b=>ReferenceEquals(b,e)));
            checks["OriginalDataUnchanged"]=graph.GetRawText()==original;
            ClearGuidanceContext();DrawGraph();
            checks["ClearedContextRemovesConflict"]=guidanceVisible.SetEquals(new[]{reviewId});
            for(int layout=0;layout<3;layout++)
            {
                GraphLayout.SelectedIndex=layout;layoutSnapshot=null;DrawGraph();await Settle();ResetGraph(this,new RoutedEventArgs());await Settle();
                string name=new[]{"Organic","Radial","Hierarchical"}[layout];
                checks[name+"-IdentityCounts"]=nodeButtons.Count==real.GetProperty("nodes").GetArrayLength() && GraphCanvas.Children.OfType<Shape>().Count(e=>e.Tag is JsonElement)==real.GetProperty("edges").GetArrayLength();
                var halo=Halos().First();var point=graphPoints[reviewId];
                checks[name+"-Aligned"]=Math.Abs(Canvas.GetLeft(halo)+halo.Width/2-point.X)<.01 && Math.Abs(Canvas.GetTop(halo)+halo.Height/2-point.Y)<.01;
                await CapturePolish(output+"-"+name+".png");
                SelectNode(reviewId);checks[name+"-SelectionGold"]=nodeButtons[reviewId].BorderBrush==Brushes.Gold && Halos().Length==2;
                await CapturePolish(output+"-"+name+"-selected.png");
                graphPoints[reviewId]=point+new Vector(25,17);foreach(var update in graphPositionUpdates)update();
                checks[name+"-PositionCallback"]=Math.Abs(Canvas.GetLeft(halo)+halo.Width/2-graphPoints[reviewId].X)<.01;
                checks[name+"-MotionPreference"]=layout==2?graphInteraction is null:ReduceMotion.IsChecked==true;
            }
            GraphLayout.SelectedIndex=1;ProgressiveToggle.IsChecked=true;ExploreNodeChoice.SelectedItem="E-0000";ExploreStartClick(this,new RoutedEventArgs());ExploreResetClick(this,new RoutedEventArgs());await Settle();
            checks["GhostPrioritiesRemainHidden"]=!guidanceVisible.Overlaps(ghostNodes.Keys) && guidanceVisible.All(nodeButtons.ContainsKey);
            ProgressiveToggle.IsChecked=false;
            CategoryFilter.SelectedItem="No such category"; // Explicitly set a valid empty filter below.
            CategoryFilter.ItemsSource=new[]{"All categories","Empty qualification category"};CategoryFilter.SelectedIndex=1;DrawGraph();
            checks["EmptyScopePriorityNavigatorDisabled"]=guidanceVisible.Count==0 && GuidanceSummary.Visibility==Visibility.Visible && Halos().Length==0 && PriorityIndex.Text=="0 of 0" && !PriorityFocus.IsEnabled;
            CategoryFilter.SelectedIndex=0;
            var both=JsonSerializer.SerializeToElement(new{id="ADV-CHECK-TRUE",labels=new[]{"Check"},props=new{review_level="Review",source_pointer="/G02/Checks/TRUE"}});
            AdmitGuidanceContext(result);var state=GuidanceFor(both);
            checks["MultipleMeaningsPreserved"]=state.Review && state.Conflict && GuidanceDescription(both).Contains("review priority") && GuidanceDescription(both).Contains("Conflicting");
            graph=JsonSerializer.SerializeToElement(new{snapshotSha256=real.GetProperty("snapshotSha256").GetString(),nodes=real.GetProperty("nodes").EnumerateArray().Select(n=>n.GetProperty("id").GetString()=="ADV-CHECK-TRUE"?both:n).ToArray(),edges=real.GetProperty("edges")});
            layoutSnapshot=null;DrawGraph();await Settle();
            checks["MultipleIndicatorsRenderOnceWithBothSymbols"]=guidanceVisible.Count==3 && Halos().Count(e=>Equals(e.Tag,"Guidance:ADV-CHECK-TRUE"))==2
                && nodeButtons["ADV-CHECK-TRUE"].Content.ToString()!.Contains("≠ !") && GuidanceCount.Text.StartsWith("3 visible observations");
            Status.Text="UI qualification vector · constructed conflict receipt and combined-state node · no fresh admission attestation.";
            ResetGraph(this,new RoutedEventArgs());await Settle();await CapturePolish(output+"-conflict-UI-test-vector.png");
            graph=real;
            var missing=JsonSerializer.SerializeToElement(new{id="Missing",labels=new[]{"Check"},props=new{incomplete=true}});
            var absent=GuidanceFor(missing);checks["UnsupportedIncompleteNeverClassified"]=!absent.Review&&!absent.Conflict;
            graph=JsonSerializer.SerializeToElement(new{snapshotSha256="NEW",nodes=real.GetProperty("nodes"),edges=real.GetProperty("edges")});DrawGraph();
            checks["NewSnapshotRejectsOldConflict"]=!GuidanceFor(both).Conflict;
            graph=real;ClearGuidanceContext();DrawGraph();
            checks["SourceBytesPreserved"]=graph.GetRawText()==original;
            LoadGuidanceVectorPreview(input);await Settle();
            checks["VectorPreviewExplicitlyLabeledAndOffline"]=offlineGraphPreview && Title.Contains("UI TEST VECTOR") && Status.Text.Contains("no fresh admission") && !InvestigateButton.IsEnabled;
            checks["VectorPreviewExactStatesAndSource"]=guidanceConflicts.SetEquals(new[]{"ADV-CHECK-TRUE","ADV-CHECK-FALSE"}) && guidanceVisible.Count==3 && graph.GetRawText()==original;
            await CapturePolish(output+"-persistent-vector-preview.png");
            WindowState=WindowState.Maximized;await Settle();
            for(int layout=0;layout<3;layout++)
            {
                selectedNode=null;GraphLayout.SelectedIndex=layout;layoutSnapshot=null;DrawGraph();await Settle();ResetGraph(this,new RoutedEventArgs());await Settle();
                string name=new[]{"Organic","Radial","Hierarchical"}[layout];
                // Inspection camera only: keep all identities and visible counts; frame the highlighted nodes.
                var attention=guidanceVisible.Select(id=>graphPoints[id]).ToArray();
                double left=attention.Min(p=>p.X),right=attention.Max(p=>p.X),top=attention.Min(p=>p.Y),bottom=attention.Max(p=>p.Y);
                double zoom=Math.Min(1.25,Math.Min((GraphViewport.ActualWidth-220)/Math.Max(200,right-left+150),(GraphViewport.ActualHeight-260)/Math.Max(200,bottom-top+150)));
                ZoomAt(zoom/GraphScale.ScaleX,null);
                GraphTranslate.X=GraphViewport.ActualWidth/2-(left+right)/2*GraphScale.ScaleX;
                GraphTranslate.Y=(GraphViewport.ActualHeight-80)/2-(top+bottom)/2*GraphScale.ScaleY;
                UpdateGraphLabels();await Settle();
                var reviewButton=nodeButtons[reviewId];var conflictButton=nodeButtons["ADV-CHECK-FALSE"];
                checks[name+"-NeonReviewBorder"]=reviewButton.BorderBrush==FindResource("GuidanceAmberNeon")&&reviewButton.BorderThickness.Left==3;
                checks[name+"-NeonConflictBorder"]=conflictButton.BorderBrush==FindResource("GuidanceCoralNeon")&&conflictButton.BorderThickness.Left==3;
                ReduceMotion.IsChecked=false;RefreshGuidanceMotion();
                checks[name+"-PulseEnabled"]=!SystemParameters.ClientAreaAnimation||Halos().All(h=>h.HasAnimatedProperties);
                if(SystemParameters.ClientAreaAnimation)
                {
                    double initial=Halos()[0].Opacity;await Task.Delay(350);
                    checks[name+"-PulseActuallyChangesOpacity"]=Math.Abs(Halos()[0].Opacity-initial)>.01;
                    checks[name+"-PulseActuallyExpands"]=Halos()[0].RenderTransform is ScaleTransform t&&t.ScaleX>.82&&t.ScaleX<1;
                }
                WindowState=WindowState.Minimized;RefreshGuidanceMotion();
                checks[name+"-MinimizedStopsPulse"]=Halos().All(h=>!h.HasAnimatedProperties);
                WindowState=WindowState.Maximized;RefreshGuidanceMotion();
                checks[name+"-RestoredResumesPulse"]=!SystemParameters.ClientAreaAnimation||Halos().All(h=>h.HasAnimatedProperties);
                ReduceMotion.IsChecked=true;RefreshGuidanceMotion();
                checks[name+"-PhysicsPauseKeepsHaloAnimation"]=Halos().All(h=>h.HasAnimatedProperties==SystemParameters.ClientAreaAnimation);
                var stablePoints=graphPoints.ToDictionary(p=>p.Key,p=>p.Value);var stableHalos=Halos();
                double opacity=stableHalos[0].Opacity;await Task.Delay(160);double middle=stableHalos[0].Opacity;await Task.Delay(160);double final=stableHalos[0].Opacity;
                checks[name+"-PausedPhysicsPositionsStayFixed"]=stablePoints.All(p=>graphPoints[p.Key]==p.Value)&&graphInteraction?.IsRunning!=true;
                if(SystemParameters.ClientAreaAnimation)checks[name+"-PulseActuallyMovesWithPhysicsPaused"]=Math.Max(opacity,Math.Max(middle,final))-Math.Min(opacity,Math.Min(middle,final))>.005;
                checks[name+"-ToggleKeepsSameHaloVisuals"]=stableHalos.SequenceEqual(Halos());
                if(layout<2)
                {
                    var start=graphPoints[reviewId];BeginNodePointer(reviewId,new Point(100,100),start);MoveNodePointer(new Point(140,120),start+new Vector(40,20),true);EndDraggedNode();await Settle();
                    checks[name+"-ManualDragAndPulseCoexist"]=graphPoints[reviewId]==start+new Vector(40,20)&&graphInteraction?.IsRunning!=true&&Halos().All(h=>h.HasAnimatedProperties==SystemParameters.ClientAreaAnimation);
                }
                checks[name+"-ReviewBodyAndInternalSymbol"]=reviewButton.Background==FindResource("GuidanceReviewBody") && reviewButton.Content.ToString()!.StartsWith("!");
                checks[name+"-ConflictBodyAndInternalSymbol"]=conflictButton.Background==FindResource("GuidanceConflictBody") && conflictButton.Content.ToString()!.StartsWith("≠");
                checks[name+"-ProminentHalos"]=Halos().All(h=>(double)h.GetAnimationBaseValue(UIElement.OpacityProperty)>=.60 && h.StrokeThickness>=2.5&&h.Effect is System.Windows.Media.Effects.DropShadowEffect);
                checks[name+"-PhysicsPauseKeepsHaloExpansion"]=Halos().All(h=>h.RenderTransform is ScaleTransform t&&t.HasAnimatedProperties==SystemParameters.ClientAreaAnimation);
                reviewButton.ApplyTemplate();var glow=reviewButton.Template.FindName("NeonGlow",reviewButton) as Ellipse;
                checks[name+"-NeonGlowVisible"]=glow?.Visibility==Visibility.Visible&&glow.Effect is System.Windows.Media.Effects.DropShadowEffect;
                checks[name+"-VisibleCategories"]=new System.Windows.Documents.TextRange(GuidanceCategories.ContentStart,GuidanceCategories.ContentEnd).Text.Contains("Review priority") && new System.Windows.Documents.TextRange(GuidanceCategories.ContentStart,GuidanceCategories.ContentEnd).Text.Contains("Conflict");
                Status.Text="UI TEST VECTOR · constructed conflict context · no fresh admission attestation · bridge and model operations disabled.";
                await CapturePolish(output+"-refined-"+name+"-review-conflict.png");
                SelectNode(reviewId);checks[name+"-SelectedReviewKeepsBody"]=reviewButton.BorderBrush==Brushes.Gold && reviewButton.Background==FindResource("GuidanceReviewBody");
                await CapturePolish(output+"-refined-"+name+"-selected-review.png");
                SelectNode("ADV-CHECK-FALSE");checks[name+"-DeselectedReviewRestoresNeon"]=reviewButton.BorderBrush==FindResource("GuidanceAmberNeon");checks[name+"-SelectedConflictKeepsBody"]=conflictButton.BorderBrush==Brushes.Gold && conflictButton.Background==FindResource("GuidanceConflictBody");
                await CapturePolish(output+"-refined-"+name+"-selected-conflict.png");
                foreach(var detail in new[]{(id:reviewId,label:"review"),(id:"ADV-CHECK-FALSE",label:"conflict")})
                {
                    var center=graphPoints[detail.id];ZoomAt(1.25/GraphScale.ScaleX,null);
                    GraphTranslate.X=GraphViewport.ActualWidth/2-center.X*GraphScale.ScaleX;
                    GraphTranslate.Y=(GraphViewport.ActualHeight-80)/2-center.Y*GraphScale.ScaleY;
                    SelectNode(detail.id);UpdateGraphLabels();await Settle();
                    await CapturePolish(output+"-detail-"+name+"-"+detail.label+".png");
                }
            }
            GraphScale.ScaleX=GraphScale.ScaleY=1;UpdateGraphLabels();
            checks["ReviewCombinedLabelWhenItFits"]=nodeButtons[reviewId].Content.ToString()=="! "+reviewId;
            checks["LongConflictLabelFallsBackToInternalSymbol"]=nodeButtons["ADV-CHECK-FALSE"].Content.ToString()=="≠" && graphLabels.ContainsKey("ADV-CHECK-FALSE");
            GraphScale.ScaleX=GraphScale.ScaleY=.2;UpdateGraphLabels();
            checks["SmallZoomRetainsInternalSymbols"]=nodeButtons[reviewId].Content.ToString()=="!" && nodeButtons["ADV-CHECK-FALSE"].Content.ToString()=="≠";
            ClearGuidanceContext();DrawGraph();
            checks["ReviewOnlyPanelOmitsConflictCategory"]=!new System.Windows.Documents.TextRange(GuidanceCategories.ContentStart,GuidanceCategories.ContentEnd).Text.Contains("Conflict");
        }
        catch(Exception ex){failure=ex.ToString();checks["HarnessCompleted"]=false;}
        File.WriteAllText(output,JsonSerializer.Serialize(new{status=failure is null&&checks.Values.All(x=>x)?"PASS":"FAIL",checks,failure,
            incomplete="NOT_IMPLEMENTED — NO SUPPORTED FIELD",scope="Offline WPF UI qualification; constructed conflict receipt is a test vector, not admission evidence. Conflict screenshots use a clearly labeled constructed UI test vector; archived source graph bytes remain unchanged."},new JsonSerializerOptions{WriteIndented=true}));
    }
}
