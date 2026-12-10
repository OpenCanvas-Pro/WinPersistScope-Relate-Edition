using System.Text.Json;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Shapes;
namespace RelatePreview;
public partial class MainWindow
{
    sealed class RelationshipVisual
    {
        internal required Shape Shape;
        internal required Polygon Arrow;
        internal required System.Windows.Shapes.Path Hit;
        internal required Brush BaseBrush;
        internal required double BaseWidth;
        internal required JsonElement Record;
        internal required string Key;
        internal required Border Label;
        internal required TextBlock Text;
    }
    readonly List<RelationshipVisual> relationshipVisuals=new();
    string? selectedRelationshipKey;
    string? relationshipConnectionAnchor;
    string? pendingConnectionAnchor;
    Ellipse? relationshipTargetHalo;
    RelationshipVisual? hoveredRelationship;
    readonly Dictionary<string,int> relationshipOccurrences=new(StringComparer.Ordinal);
    void ClearRelationshipVisuals()
    {
        RefreshRelationshipTargetMotion(stop: true);
        if (relationshipTargetHalo is not null) GraphCanvas.Children.Remove(relationshipTargetHalo);
        relationshipTargetHalo = null;
        hoveredRelationship=null;relationshipVisuals.Clear();relationshipOccurrences.Clear();RelationshipLabelsLayer.Children.Clear();
    }
    void ReconcileRelationshipSelection()
    {
        if(selectedRelationshipKey is null||relationshipVisuals.Any(v=>v.Key==selectedRelationshipKey))return;
        selectedRelationshipKey=null;
        Properties.Text="Selected relationship left the displayed scope. Selection is a UI action, not evidence admission.";
        PropertyFields.Children.Clear();PropertyFields.Children.Add(new TextBlock{Text=Properties.Text,TextWrapping=TextWrapping.Wrap,Margin=new Thickness(12)});
    }
    void ClearRelationshipSelection()
    {
        selectedRelationshipKey=null;relationshipConnectionAnchor=null;pendingConnectionAnchor=null;hoveredRelationship=null;RefreshRelationshipPresentation();
    }
    Geometry RelationshipGeometry(RelationshipVisual visual)
    {
        if(visual.Shape is Line line)return new LineGeometry(new Point(line.X1,line.Y1),new Point(line.X2,line.Y2));
        return ((System.Windows.Shapes.Path)visual.Shape).Data;
    }
    Point RelationshipAnchor(RelationshipVisual visual)
    {
        // WPF arc-length midpoint follows the rendered curve, including native self-loops.
        var geometry=PathGeometry.CreateFromGeometry(RelationshipGeometry(visual));
        geometry.GetPointAtFractionLength(.5,out var anchor,out _);
        return visual.Shape.RenderTransform.Transform(anchor);
    }
    bool RelationshipNearNode(Point graphPoint)
    {
        double margin=5/Math.Max(.08,GraphScale.ScaleX);
        return nodeButtons.Any(pair=>(graphPoints[pair.Key]-graphPoint).Length<=pair.Value.Width/2+margin);
    }
    RelationshipVisual? ResolveRelationship(Point point)
    {
        if(RelationshipNearNode(point))return null;
        // Flatten only for pointer proximity, in graph units corresponding to a quarter screen pixel.
        double best=6/Math.Max(.08,GraphScale.ScaleX);RelationshipVisual? nearest=null;
        foreach(var visual in relationshipVisuals.Where(v=>v.Shape.Visibility==Visibility.Visible))
        {
            var probe=PathGeometry.CreateFromGeometry(RelationshipGeometry(visual)).CloneCurrentValue();
            // WPF flattening omits our intentionally unfilled open curve figures unless the probe is filled.
            // This temporary probe never changes the rendered geometry or its original record.
            foreach(var figure in probe.Figures)figure.IsFilled=true;
            var path=probe.GetFlattenedPathGeometry(.25/Math.Max(.08,GraphScale.ScaleX),ToleranceType.Absolute);
            foreach(var figure in path.Figures)
            {
                Point previous=visual.Shape.RenderTransform.Transform(figure.StartPoint);
                foreach(var segment in figure.Segments)
                {
                    IEnumerable<Point> points=segment is PolyLineSegment poly?poly.Points:segment is LineSegment line?new[]{line.Point}:Array.Empty<Point>();
                    foreach(var vertex in points)
                    {
                        Point next=visual.Shape.RenderTransform.Transform(vertex);var d=next-previous;
                        double t=d.LengthSquared<1e-12?0:Math.Clamp(Vector.Multiply(point-previous,d)/d.LengthSquared,0,1);
                        double distance=(point-(previous+d*t)).Length;
                        if(distance<best-1e-6){best=distance;nearest=visual;}previous=next;
                    }
                }
            }
        }
        return nearest;
    }
    void HoverRelationship(RelationshipVisual? visual)
    {
        if(hoveredRelationship==visual)return;hoveredRelationship=visual;RefreshRelationshipPresentation();
    }
    void RegisterRelationship(Shape shape,Polygon arrow,JsonElement record)
    {
        string raw=record.GetRawText();relationshipOccurrences.TryGetValue(raw,out int occurrence);relationshipOccurrences[raw]=occurrence+1;
        string key=graph.GetProperty("snapshotSha256").GetString()+"|"+raw+"|"+occurrence;
        if(ProductRelationshipAdmitted(key)){shape.Stroke=CanvasEdgeBrush(true);shape.StrokeThickness=3;arrow.Fill=shape.Stroke;}
        var text=new TextBlock{FontSize=11,MaxWidth=340,TextTrimming=TextTrimming.CharacterEllipsis,Foreground=(Brush)FindResource("Ink")};
        var label=new Border{Child=text,Background=(Brush)FindResource("Sidebar"),BorderThickness=new Thickness(1),CornerRadius=new CornerRadius(5),Padding=new Thickness(9,6,9,6),Visibility=Visibility.Collapsed,IsHitTestVisible=false};
        var hit=new System.Windows.Shapes.Path{Tag="RelationshipHit",Stroke=Brushes.Transparent,Fill=null,Focusable=false};
        var visual=new RelationshipVisual{Shape=shape,Arrow=arrow,Hit=hit,BaseBrush=shape.Stroke,BaseWidth=shape.StrokeThickness,Record=record,Key=key,Label=label,Text=text};
        relationshipVisuals.Add(visual);RelationshipLabelsLayer.Children.Add(label);GraphCanvas.Children.Add(hit);
        if (relationshipVisuals.Count == 1) graphPositionUpdates.Add(UpdateRelationshipTargetHalo);
        string description=record.GetProperty("type").GetString()+" · "+record.GetProperty("source").GetString()+" → "+record.GetProperty("target").GetString();
        shape.ToolTip=hit.ToolTip=description;
        // The contextual surface replaces the native popup; keep its text for automation and inspection.
        ToolTipService.SetIsEnabled(shape,false);ToolTipService.SetIsEnabled(hit,false);
        AutomationProperties.SetName(shape,description);AutomationProperties.SetHelpText(shape,"Relationship selection is a UI action, not evidence admission.");
        void Enter(object sender,MouseEventArgs e){HoverRelationship(ResolveRelationship(e.GetPosition(GraphCanvas)));}
        void Leave(object sender,MouseEventArgs e){HoverRelationship(ResolveRelationship(e.GetPosition(GraphCanvas)));}
        shape.MouseEnter+=Enter;hit.MouseEnter+=Enter;shape.MouseMove+=Enter;hit.MouseMove+=Enter;shape.MouseLeave+=Leave;hit.MouseLeave+=Leave;
        hit.MouseLeftButtonDown+=(_,e)=>{var nearest=ResolveRelationship(e.GetPosition(GraphCanvas));if(nearest is null)return;nearest.Shape.RaiseEvent(new MouseButtonEventArgs(e.MouseDevice,e.Timestamp,MouseButton.Left){RoutedEvent=MouseLeftButtonDownEvent});e.Handled=true;};
        shape.AddHandler(MouseLeftButtonDownEvent,new MouseButtonEventHandler((_,e)=>{
            relationshipConnectionAnchor=pendingConnectionAnchor;pendingConnectionAnchor=null;
            showingNodeConnections=false;
            if(selectedRelationshipKey==key)
            {
                selectedRelationshipKey=null;hoveredRelationship=visual;
                Properties.Text="No relationship selected. Hover to inspect a relationship; click to select it. Selection is a UI action, not evidence admission.";
                PropertyFields.Children.Clear();PropertyFields.Children.Add(new TextBlock{Text=Properties.Text,TextWrapping=TextWrapping.Wrap,Margin=new Thickness(12)});
            }
            else
            {
                selectedRelationshipKey=key;hoveredRelationship=null;
                Properties.Text+="\nSelection is a UI action, not evidence admission.";
                ShowStructuredProperties(record,"Selected relationship: "+description+"\nSelection is a UI action, not evidence admission.");
            }
            RefreshRelationshipPresentation();e.Handled=true;
        }),true);
    }
    // Connections highlights the other endpoint relative to the inspected node.
    // Direct edge clicks keep the stored target. Neither changes arrow/evidence state.
    void UpdateRelationshipTargetHalo()
    {
        var edge = relationshipVisuals.FirstOrDefault(v => v.Key == selectedRelationshipKey);
        string? target = edge?.Record.GetProperty("target").GetString();
        string? source = edge?.Record.GetProperty("source").GetString();
        if (relationshipConnectionAnchor == target) target = source;
        if (target is null || !nodeButtons.TryGetValue(target, out var node) || !graphPoints.TryGetValue(target, out var point))
        {
            if (relationshipTargetHalo is not null) relationshipTargetHalo.Visibility = Visibility.Collapsed;
            RefreshRelationshipTargetMotion(stop: true);
            return;
        }
        if (relationshipTargetHalo is null)
        {
            relationshipTargetHalo = new Ellipse
            {
                Tag = "RelationshipTargetHalo", Stroke = Brushes.DeepSkyBlue, StrokeThickness = 3,
                Fill = null, IsHitTestVisible = false, Focusable = false,
                RenderTransformOrigin = new Point(.5, .5), RenderTransform = new ScaleTransform(1, 1),
                Effect = new System.Windows.Media.Effects.DropShadowEffect
                { Color = Color.FromRgb(0, 191, 255), BlurRadius = 20, ShadowDepth = 0, Opacity = .95 }
            };
            Panel.SetZIndex(relationshipTargetHalo, -1);
            GraphCanvas.Children.Add(relationshipTargetHalo);
        }
        double size = node.Width + 16;
        relationshipTargetHalo.Width = relationshipTargetHalo.Height = size;
        Canvas.SetLeft(relationshipTargetHalo, point.X - size / 2);
        Canvas.SetTop(relationshipTargetHalo, point.Y - size / 2);
        relationshipTargetHalo.Visibility = Visibility.Visible;
        RefreshRelationshipTargetMotion();
    }
    void RefreshRelationshipTargetMotion(bool stop = false)
    {
        var halo = relationshipTargetHalo;
        if (halo is null) return;
        var scale = (ScaleTransform)halo.RenderTransform;
        bool active = !stop && halo.Visibility == Visibility.Visible && !graphClosed
            && Tabs.SelectedIndex == 2 && WindowState != WindowState.Minimized && SystemParameters.ClientAreaAnimation;
        if (!active)
        {
            halo.BeginAnimation(OpacityProperty, null);
            scale.BeginAnimation(ScaleTransform.ScaleXProperty, null);
            scale.BeginAnimation(ScaleTransform.ScaleYProperty, null);
            return;
        }
        if (halo.HasAnimatedProperties) return;
        var pulse = new System.Windows.Media.Animation.DoubleAnimation(.45, 1, TimeSpan.FromSeconds(.85))
        { AutoReverse = true, RepeatBehavior = System.Windows.Media.Animation.RepeatBehavior.Forever };
        var expansion = new System.Windows.Media.Animation.DoubleAnimation(1, 1.15, TimeSpan.FromSeconds(.85))
        { AutoReverse = true, RepeatBehavior = System.Windows.Media.Animation.RepeatBehavior.Forever };
        halo.BeginAnimation(OpacityProperty, pulse);
        scale.BeginAnimation(ScaleTransform.ScaleXProperty, expansion);
        scale.BeginAnimation(ScaleTransform.ScaleYProperty, expansion);
    }
    void RefreshRelationshipPresentation()
    {
        UpdateRelationshipTargetHalo();
        if(RelationshipLabelsLayer is null)return;
        var shown=new List<Rect>();
        var obstacles=nodeButtons.Select(p=>{var at=graphPoints[p.Key];double radius=(p.Value.Width/2+8)*GraphScale.ScaleX;return new Rect(at.X*GraphScale.ScaleX+GraphTranslate.X-radius,at.Y*GraphScale.ScaleY+GraphTranslate.Y-radius,2*radius,2*radius);}).ToList();
        foreach(var region in clusterRegions.Where(r=>r.Label.Visibility==Visibility.Visible))
            obstacles.Add(new Rect(Canvas.GetLeft(region.Label),Canvas.GetTop(region.Label),region.Label.Width,region.Label.Height));
        obstacles.AddRange(labelPlacements.Values.Where(p=>p.Visible).Select(p=>p.Bounds));
        var nodeMenu=NodeMenuExclusion();if(!nodeMenu.IsEmpty)obstacles.Add(nodeMenu);
        var picker=BackgroundPickerExclusion();if(!picker.IsEmpty)obstacles.Add(picker);
        var scoped=ProductScopeExclusion();if(!scoped.IsEmpty)obstacles.Add(scoped);
        var toolbar=ToolbarLabelExclusion();if(!toolbar.IsEmpty)obstacles.Add(toolbar);
        if(GuidanceSummary.IsVisible)obstacles.Add(GuidanceSummary.TransformToAncestor((Visual)RelationshipLabelsLayer.Parent).TransformBounds(new Rect(GuidanceSummary.RenderSize)));
        if(GhostFrontierNotice.IsVisible)obstacles.Add(GhostFrontierNotice.TransformToAncestor((Visual)RelationshipLabelsLayer.Parent).TransformBounds(new Rect(GhostFrontierNotice.RenderSize)));
        double width=RelationshipLabelsLayer.ActualWidth,height=RelationshipLabelsLayer.ActualHeight;
        var activeLabel=hoveredRelationship??relationshipVisuals.FirstOrDefault(v=>v.Key==selectedRelationshipKey);
        foreach(var v in relationshipVisuals.OrderByDescending(v=>v.Key==selectedRelationshipKey))
        {
            v.Hit.Data=RelationshipGeometry(v);v.Hit.RenderTransform=v.Shape.RenderTransform;v.Hit.Visibility=v.Shape.Visibility;
            v.Hit.StrokeThickness=Math.Max(v.BaseWidth,12/Math.Max(.08,GraphScale.ScaleX));
            bool selected=v.Key==selectedRelationshipKey,hovered=v==hoveredRelationship;
            var color=selected?CanvasSelectionBrush:hovered?CanvasHoverBrush:v.BaseBrush;
            v.Shape.Stroke=color;v.Arrow.Fill=color;v.Shape.StrokeThickness=v.BaseWidth+(selected?1.8:hovered?1:0);
            v.Label.Visibility=Visibility.Collapsed;
            if(v!=activeLabel||v.Shape.Visibility!=Visibility.Visible||width<40||height<40)continue;
            v.Text.Text=v.Record.GetProperty("type").GetString()+"\n"+v.Record.GetProperty("source").GetString()+" → "+v.Record.GetProperty("target").GetString();
            v.Label.BorderBrush=selected?Brushes.Gold:hovered?(Brush)FindResource("Mint"):color;v.Label.BorderThickness=new Thickness(selected?2:1);v.Text.FontWeight=selected?FontWeights.SemiBold:FontWeights.Normal;
            v.Label.Measure(new Size(Math.Max(1,Math.Min(360,width-12)),double.PositiveInfinity));var size=v.Label.DesiredSize;
            var at=RelationshipAnchor(v);at=new Point(at.X*GraphScale.ScaleX+GraphTranslate.X,at.Y*GraphScale.ScaleY+GraphTranslate.Y);
            // Bounded screen-space candidates, avoiding displayed node labels and controls. Dense scenes may fall back to Inspector/tooltip.
            bool placed=false;
            foreach(double dy in new[]{-size.Height-12,12d,-size.Height-45,45d,-size.Height-90,90d,-size.Height-150,150d})
            {
                foreach(double dx in new[]{-size.Width/2,16d,-size.Width-16})
                {
                    var rect=new Rect(at.X+dx,at.Y+dy,size.Width,size.Height);
                    if(rect.Left<6||rect.Top<6||rect.Right>width-6||rect.Bottom>height-6||obstacles.Concat(shown).Any(r=>r.IntersectsWith(rect)))continue;
                    Canvas.SetLeft(v.Label,rect.Left);Canvas.SetTop(v.Label,rect.Top);v.Label.Visibility=Visibility.Visible;shown.Add(rect);placed=true;break;
                }
                if(placed)break;
            }
        }
    }
}
