using System.Text.Json;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Shapes;
namespace RelatePreview;
public partial class MainWindow
{
    sealed class RadialEdgeVisual
    {
        internal required System.Windows.Shapes.Path Path;
        internal required PathFigure Figure;
        internal required QuadraticBezierSegment Segment;
        internal required Polygon Arrow;
        internal RadialCurveGeometry Current=new(false,new Point(),new Point(),new Point(),new Vector(1,0),Array.Empty<Point>(),Array.Empty<Point>());
    }
    readonly List<RadialEdgeVisual> radialEdgeVisuals=new();
    void AddRadialEdge(string source,string target,int ordinal,int total,IReadOnlyDictionary<string,double> diameters,Brush brush,double thickness,JsonElement record,string tooltip,MouseButtonEventHandler inspect)
    {
        var segment=new QuadraticBezierSegment();var figure=new PathFigure{IsClosed=false,IsFilled=false};figure.Segments.Add(segment);
        var path=new System.Windows.Shapes.Path{Tag=record,Data=new PathGeometry(new[]{figure}),Stroke=brush,StrokeThickness=thickness,ToolTip=tooltip};
        path.MouseLeftButtonDown+=inspect;var arrow=new Polygon{Fill=brush,IsHitTestVisible=false,Points=new PointCollection{new Point(),new Point(),new Point()}};
        var visual=new RadialEdgeVisual{Path=path,Figure=figure,Segment=segment,Arrow=arrow};radialEdgeVisuals.Add(visual);
        GraphCanvas.Children.Add(path);GraphCanvas.Children.Add(arrow);RegisterRelationship(path,arrow,record);
        void Update()
        {
            var obstacles=diameters.Where(p=>p.Key!=source&&p.Key!=target).Select(p=>new CurveObstacle(graphPoints[p.Key],p.Value/2)).ToArray();
            var curve=RadialBezierGeometry.Build(source,target,graphPoints[source],graphPoints[target],diameters[source]/2,diameters[target]/2,ordinal,total,obstacles);
            visual.Current=curve;figure.StartPoint=curve.Start;segment.Point1=curve.Control;segment.Point2=curve.End;
            path.Visibility=arrow.Visibility=curve.Visible?Visibility.Visible:Visibility.Collapsed;
            if(curve.Visible)for(int i=0;i<3;i++)arrow.Points[i]=curve.Arrow[i];
        }
        Update();graphPositionUpdates.Add(Update);
    }
    LabelSegment[] RenderedEdgeLabelSegments()
    {
        Point Screen(Point point)=>new(point.X*GraphScale.ScaleX+GraphTranslate.X,point.Y*GraphScale.ScaleY+GraphTranslate.Y);
        var segments=GraphCanvas.Children.OfType<Line>().Select(line=>new LabelSegment(Screen(new Point(line.X1,line.Y1)),Screen(new Point(line.X2,line.Y2)))).ToList();
        foreach(var visual in radialEdgeVisuals)if(visual.Current.Visible)
            for(int i=1;i<visual.Current.Samples.Length;i++)segments.Add(new LabelSegment(Screen(visual.Current.Samples[i-1]),Screen(visual.Current.Samples[i])));
        return segments.ToArray();
    }
}
