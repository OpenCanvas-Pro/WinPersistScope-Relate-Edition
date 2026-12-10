using System.IO;
using System.Text.Json;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Shapes;
using System.Windows.Threading;
namespace RelatePreview;
public partial class MainWindow
{
    public async Task QualifyGraphBackground(string output,string input)
    {
        Directory.CreateDirectory(System.IO.Path.GetDirectoryName(output)!);var checks=new Dictionary<string,bool>();var states=new List<object>();string? failure=null;
        async Task Settle(){await Task.Delay(120);await Dispatcher.InvokeAsync(()=>{},DispatcherPriority.ContextIdle);UpdateLayout();RefreshLabelPlacement(true);}
        void Click(Button b)=>b.RaiseEvent(new RoutedEventArgs(System.Windows.Controls.Primitives.ButtonBase.ClickEvent));
        string State()=>JsonSerializer.Serialize(new{graph=graph.GetRawText(),ids=nodeButtons.Keys.OrderBy(x=>x),ghosts=ghostNodes.Keys.OrderBy(x=>x),root=exploration.Root,grants=exploration.Expanded.OrderBy(x=>x),selectedNode,edge=selectedRelationshipKey,layout=GraphLayout.SelectedIndex,center=RadialCenter.SelectedItem,scope=GraphMode.SelectedIndex});
        double Contrast(Brush text,Brush surface)
        {
            double L(Brush brush){var c=((SolidColorBrush)brush).Color;double Channel(byte x){double s=x/255d;return s<=.04045?s/12.92:Math.Pow((s+.055)/1.055,2.4);}return .2126*Channel(c.R)+.7152*Channel(c.G)+.0722*Channel(c.B);}
            double a=L(text),b=L(surface);return (Math.Max(a,b)+.05)/(Math.Min(a,b)+.05);
        }
        async Task Capture(string name){await Settle();states.Add(new{name,color=graphBackgroundNames[graphBackgroundIndex],background=((SolidColorBrush)GraphViewport.Background).Color.ToString(),normalTextContrast=Contrast(CanvasLabelBrush,GraphViewport.Background),selectedTextContrast=Contrast(CanvasSelectionBrush,GraphViewport.Background),normalEdgeContrast=Contrast(CanvasEdgeBrush(false),GraphViewport.Background),documentaryEdgeContrast=Contrast(CanvasEdgeBrush(true),GraphViewport.Background),palette=BackgroundOptions.Visibility.ToString(),scope=State()});await CapturePolish(output+"-"+name+".png");}
        try
        {
            Width=1520;Height=960;ReduceMotion.IsChecked=true;LoadGuidanceVectorPreview(input);await Settle();string original=graph.GetRawText();
            checks["IdentityTealDefault"]=graphBackgroundIndex==0&&GraphViewport.Background==FindResource("GraphSurface")&&((SolidColorBrush)GraphViewport.Background).Color==Color.FromRgb(25,69,80);
            Click(BackgroundCurrent);await Settle();checks["PaletteShowsOtherTwoVerticalSwatches"]=BackgroundOptions.Visibility==Visibility.Visible&&BackgroundOptions.Children.Count==2&&BackgroundOptions.Children.OfType<Button>().All(b=>AutomationProperties.GetName(b).Contains("graph background"));await Capture("palette-open");
            var white=BackgroundOptions.Children.OfType<Button>().Single(b=>b.Background==Brushes.White);string before=State();var scene=GraphCanvas.Children.Cast<UIElement>().ToArray();var camera=(GraphScale.ScaleX,GraphTranslate.X,GraphTranslate.Y);Click(white);await Settle();
            checks["SelectingWhiteCollapsesAndMarksCurrent"]=graphBackgroundIndex==1&&GraphViewport.Background==Brushes.White&&BackgroundCurrent.Background==Brushes.White&&BackgroundCurrent.BorderThickness.Left==3&&BackgroundOptions.Visibility==Visibility.Collapsed&&AutomationProperties.GetHelpText(BackgroundCurrent).Contains("White. Press to open");
            checks["ColorChoiceKeepsSceneCameraAndState"]=before==State()&&scene.SequenceEqual(GraphCanvas.Children.Cast<UIElement>())&&camera==(GraphScale.ScaleX,GraphTranslate.X,GraphTranslate.Y);
            ClusterMode.SelectedIndex=1;
            for(int layout=0;layout<3;layout++)
            {
                GraphLayout.SelectedIndex=layout;await Settle();SelectNode("E-0002");var selected=relationshipVisuals.First();selected.Shape.RaiseEvent(new MouseButtonEventArgs(Mouse.PrimaryDevice,0,MouseButton.Left){RoutedEvent=MouseLeftButtonDownEvent});
                before=State();scene=GraphCanvas.Children.Cast<UIElement>().ToArray();camera=(GraphScale.ScaleX,GraphTranslate.X,GraphTranslate.Y);
                for(int color=0;color<3;color++)
                {
                    ChooseGraphBackground(color);await Settle();string key=$"{layout}-{color}";
                    checks[key+"-GraphStateAndSceneInvariant"]=before==State()&&scene.SequenceEqual(GraphCanvas.Children.Cast<UIElement>())&&camera==(GraphScale.ScaleX,GraphTranslate.X,GraphTranslate.Y);
                    checks[key+"-SelectedRelationshipStyleAndCardPreserved"]=selected.Shape.Stroke==CanvasSelectionBrush&&selected.Arrow.Fill==CanvasSelectionBrush&&relationshipVisuals.Count(v=>v.Label.Visibility==Visibility.Visible)<=1;
                    checks[key+"-GuidanceAndGroupsIntact"]=guidanceVisible.Count==3&&nodeButtons["E-0002"].Background==FindResource("GuidanceReviewBody")&&nodeButtons["ADV-CHECK-FALSE"].Background==FindResource("GuidanceConflictBody")&&clusterGroups.Sum(g=>g.Members.Length)==51;
                    checks[key+"-ReadableCanvasText"]=Contrast(CanvasLabelBrush,GraphViewport.Background)>=4.5&&Contrast(CanvasSelectionBrush,GraphViewport.Background)>=4.5;
                    if(color==1)checks[key+"-WhiteEdgeContrast"]=Contrast(CanvasEdgeBrush(false),GraphViewport.Background)>=3&&Contrast(CanvasEdgeBrush(true),GraphViewport.Background)>=3;
                    await Capture(key+"-selected");
                }
                Click(BackgroundCurrent);await Settle();var picker=BackgroundPickerExclusion();checks[layout+"-NodeLabelsAvoidOpenPalette"]=labelPlacements.Values.Where(p=>p.Visible).All(p=>!p.Bounds.IntersectsWith(picker));
                var screen=GraphBackgroundPicker.TransformToAncestor(GraphViewport).Transform(new Point());GraphTranslate.X+=35;GraphTranslate.Y-=22;ZoomAt(1.15,null);await Settle();checks[layout+"-PickerFixedDuringPanZoom"]=screen==GraphBackgroundPicker.TransformToAncestor(GraphViewport).Transform(new Point());
                BackgroundPickerKeyDown(BackgroundCurrent,new KeyEventArgs(Keyboard.PrimaryDevice,PresentationSource.FromVisual(this)!,0,Key.Escape){RoutedEvent=Keyboard.PreviewKeyDownEvent});checks[layout+"-EscapeCollapsesPalette"]=BackgroundOptions.Visibility==Visibility.Collapsed;
                SelectNode("E-0002");Click(PriorityFocus);await Settle();checks[layout+"-PriorityFocusWorks"]=selectedNode=="E-0002"&&currentPriorityId=="E-0002";
            }
            GraphLayout.SelectedIndex=1;ClusterMode.SelectedIndex=0;SelectNode("E-0002");ProgressiveToggle.IsChecked=true;await Settle();before=State();
            ChooseGraphBackground(1);await Settle();checks["WhiteGhostsRemainNonInteractiveAndHidden"]=nodeButtons.Count==1&&ghostNodes.Count==8&&before==State()&&ghostNodes.Values.All(n=>!n.IsHitTestVisible&&n.Stroke==Brushes.DarkSlateGray)&&ghostFrontierLayer.Children.OfType<Line>().All(l=>!l.IsHitTestVisible&&l.Stroke==Brushes.DarkSlateGray);await Capture("white-progressive-root");
            ChooseGraphBackground(2);await Settle();checks["BlackSwitchDoesNotRevealNodes"]=before==State()&&nodeButtons.Count==1;await Capture("black-progressive-root");
            DrawGraph();await Settle();checks["BackgroundPersistsAcrossRedraw"]=graphBackgroundIndex==2&&GraphViewport.Background==Brushes.Black&&BackgroundCurrent.Background==Brushes.Black;
            WindowState=WindowState.Maximized;await Settle();checks["PickerRemainsAtTopLeftOnMaximize"]=GraphBackgroundPicker.TransformToAncestor(GraphViewport).Transform(new Point()).X<20;await Capture("black-maximized");
            ChooseGraphBackground(0);checks["OriginalThemeResourceNotMutated"]=GraphViewport.Background==FindResource("GraphSurface")&&((SolidColorBrush)FindResource("GraphSurface")).Color==Color.FromRgb(25,69,80);
            checks["SnapshotOriginalRecordsUnchanged"]=graph.GetRawText()==original;
        }
        catch(Exception ex){failure=ex.ToString();checks["HarnessCompleted"]=false;}
        File.WriteAllText(output,JsonSerializer.Serialize(new{status=failure is null&&checks.Values.All(x=>x)?"PASS":"FAIL",checks,states,failure,notRun=new[]{"Physical pointer/keyboard and screen-reader review","Multi-monitor DPI, all zoom extremes and large-graph performance","Fresh model/bridge investigation"},scope="Offline actual WPF; programmatic swatch clicks and computed solid-color contrast. Conflict context is UI TEST VECTOR; no new evidence admission."},new JsonSerializerOptions{WriteIndented=true}));
    }
}
