using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Shapes;

// Keep the ornament outside the scrollable content and pointer hit tests.
internal static class HollowFrame {
    static readonly Geometry leaf=Geometry.Parse("M0,78 Q3,36 1,23 Q0,9 14,7 Q29,8 38,0 Q41,5 66,3 L126,4 L68,5 Q51,5 44,11 Q34,7 18,10 Q7,10 5,26 Z M5,11 Q11,4 7,1 Q4,6 5,11 M20,8 Q31,8 36,3 Q20,1 20,8 M3,31 Q12,26 7,16 Q7,26 3,31");
    internal static void Add(Grid host,double inset,double width){
        var frame=new Grid{Margin=new Thickness(inset),IsHitTestVisible=false,Opacity=.84};
        frame.SetResourceReference(UIElement.VisibilityProperty,"NightOnly");
        foreach(bool right in new[]{false,true})
            foreach(bool bottom in new[]{false,true})
                frame.Children.Add(new Path{
                    Data=leaf,Fill=Brushes.AliceBlue,Stretch=Stretch.Fill,Width=width,Height=width*.59,
                    HorizontalAlignment=right?HorizontalAlignment.Right:HorizontalAlignment.Left,
                    VerticalAlignment=bottom?VerticalAlignment.Bottom:VerticalAlignment.Top,
                    RenderTransformOrigin=new Point(.5,.5),
                    RenderTransform=new ScaleTransform(right?-1:1,bottom?-1:1)
                });
        var tail=new Image{Height=12,Width=width<80?76:140,VerticalAlignment=VerticalAlignment.Bottom,HorizontalAlignment=HorizontalAlignment.Center};
        tail.SetResourceReference(Image.SourceProperty,"HollowBottom");
        frame.Children.Add(tail);
        host.Children.Add(frame);
    }
    internal static void Surround(Border border,double inset,double width){
        var child=border.Child;
        border.Child=null;
        var grid=new Grid();
        grid.Children.Add(child);
        Add(grid,inset,width);
        border.Child=grid;
    }
}