using System.Windows;
using System.Windows.Controls;
namespace RelatePreview;
public sealed class ResponsiveColumnsPanel:Panel
{
    public int MaximumColumns{get;set;}=2;
    public double MinimumColumnWidth{get;set;}=280;
    public double Gap{get;set;}=12;
    public int ColumnsAt(double width)=>!double.IsInfinity(width)&&width>=MaximumColumns*MinimumColumnWidth+(MaximumColumns-1)*Gap?MaximumColumns:1;
    protected override Size MeasureOverride(Size available)
    {
        int columns=ColumnsAt(available.Width);double width=double.IsInfinity(available.Width)?MinimumColumnWidth:Math.Max(0,(available.Width-Gap*(columns-1))/columns);double height=0,row=0;
        for(int i=0;i<InternalChildren.Count;i++){var child=InternalChildren[i];child.Measure(new Size(width,double.PositiveInfinity));row=Math.Max(row,child.DesiredSize.Height);if(i%columns==columns-1||i==InternalChildren.Count-1){height+=row+(i>=columns?Gap:0);row=0;}}
        return new(double.IsInfinity(available.Width)?MinimumColumnWidth:available.Width,height);
    }
    protected override Size ArrangeOverride(Size final)
    {
        int columns=ColumnsAt(final.Width);double width=Math.Max(0,(final.Width-Gap*(columns-1))/columns),y=0;
        for(int start=0;start<InternalChildren.Count;start+=columns)
        {double height=0;for(int i=start;i<Math.Min(start+columns,InternalChildren.Count);i++)height=Math.Max(height,InternalChildren[i].DesiredSize.Height);for(int i=start;i<Math.Min(start+columns,InternalChildren.Count);i++)InternalChildren[i].Arrange(new Rect((i-start)*(width+Gap),y,width,height));y+=height+Gap;}
        return final;
    }
}
