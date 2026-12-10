using System.Windows;
namespace RelatePreview;

internal sealed record CurveObstacle(Point Center,double Radius);
internal sealed record RadialCurveGeometry(bool Visible,Point Start,Point Control,Point End,Vector Tangent,Point[] Samples,Point[] Arrow);
internal static class RadialBezierGeometry
{
    internal const int SampleSegments=12;
    internal static (string,string) Pair(string a,string b)=>string.CompareOrdinal(a,b)<=0?(a,b):(b,a);
    static bool Finite(Point p)=>double.IsFinite(p.X)&&double.IsFinite(p.Y);
    internal static Point At(Point a,Point c,Point b,double t)=>new((1-t)*(1-t)*a.X+2*(1-t)*t*c.X+t*t*b.X,(1-t)*(1-t)*a.Y+2*(1-t)*t*c.Y+t*t*b.Y);
    internal static RadialCurveGeometry Build(string source,string target,Point a,Point b,double sourceRadius,double targetRadius,int ordinal,int total,IReadOnlyList<CurveObstacle>? obstacles=null)
    {
        RadialCurveGeometry Empty(){var p=Finite(a)?a:new Point();return new(false,p,p,p,new Vector(1,0),Array.Empty<Point>(),Array.Empty<Point>());}
        if(!Finite(a)||!Finite(b)||!double.IsFinite(sourceRadius)||!double.IsFinite(targetRadius)||sourceRadius<=0||targetRadius<=0)return Empty();
        var direction=b-a;double distance=direction.Length;
        // Coincident/overlapping distinct bodies have no safe exposed span. Keep the original record, suppress only its geometry.
        if(!double.IsFinite(distance)||distance<=sourceRadius+targetRadius+2)return Empty();
        direction.Normalize();var normal=new Vector(-direction.Y,direction.X);if(string.CompareOrdinal(source,target)>0)normal=-normal;
        double baseBend=Math.Clamp(distance*.22,18,64);
        int sides=Math.Max(1,(total+1)/2);double magnitude=total<=1?baseBend:baseBend*(.5+.5*(ordinal/2)/Math.Max(1d,sides-1));
        double bend=(ordinal%2==0?1:-1)*magnitude;
        RadialCurveGeometry Curve(double signedBend)
        {
            var control=new Point((a.X+b.X)/2,(a.Y+b.Y)/2)+normal*signedBend;
            double Boundary(Point center,double radius,bool sourceEnd)
            {
                double lo=0,hi=1;for(int i=0;i<40;i++){double t=(lo+hi)/2;double length=(At(a,control,b,t)-center).Length;
                    if(sourceEnd?length<radius:length>radius)lo=t;else hi=t;}
                return (lo+hi)/2;
            }
            double first=Boundary(a,sourceRadius,true),last=Boundary(b,targetRadius,false);if(last<=first)return Empty();
            var start=At(a,control,b,first);var end=At(a,control,b,last);
            var halfDerivative=(control-a)*(1-first)+(b-control)*first;
            var clippedControl=start+halfDerivative*(last-first);var tangent=end-clippedControl;if(tangent.Length<.00001)return Empty();tangent.Normalize();
            var samples=Enumerable.Range(0,SampleSegments+1).Select(i=>At(start,clippedControl,end,(double)i/SampleSegments)).ToArray();
            double size=Math.Min(11,(end-start).Length*.45);var n=new Vector(-tangent.Y,tangent.X);
            return new(true,start,clippedControl,end,tangent,samples,new[]{end,end-tangent*size+n*(size*.45),end-tangent*size-n*(size*.45)});
        }
        var original=Curve(bend);
        if(total==1&&obstacles is not null&&obstacles.Count>0&&Hits(original,obstacles)>0)
        {
            var alternative=Curve(-bend);if(alternative.Visible&&Hits(alternative,obstacles)<Hits(original,obstacles))return alternative;
        }
        return original;
    }
    internal static int Hits(RadialCurveGeometry curve,IReadOnlyList<CurveObstacle> obstacles)
    {
        int count=0;
        foreach(var obstacle in obstacles)for(int i=1;i<curve.Samples.Length;i++)
        {
            var a=curve.Samples[i-1];var d=curve.Samples[i]-a;double t=d.LengthSquared<1e-12?0:Math.Clamp(Vector.Multiply(obstacle.Center-a,d)/d.LengthSquared,0,1);
            if((obstacle.Center-(a+d*t)).Length<obstacle.Radius+3){count++;break;}
        }
        return count;
    }
}
