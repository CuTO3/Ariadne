using System.Windows;
using System.Windows.Controls;
using System.Windows.Markup;
using System.Windows.Media;
using System.Windows.Shapes;

internal static class OptionHover {
    // Use the row's own ornaments instead of the global action button's focus arrows.
    internal static readonly ControlTemplate RowTemplate=(ControlTemplate)XamlReader.Parse(@"
<ControlTemplate xmlns='http://schemas.microsoft.com/winfx/2006/xaml/presentation' TargetType='Button'>
    <Border Background='Transparent'><ContentPresenter VerticalAlignment='Center'/></Border>
</ControlTemplate>");

    internal static readonly Geometry Leaf=Geometry.Parse(
        "M0,12 C6,11 9,5 14,9 Q16,11 21,12 Q16,13 14,15 C9,19 6,13 0,12 Z "+
        "M7,12 Q11,11 13,12 Q11,13 7,12 Z "+
        "M25,11 C19,11 11,7 13,3 C15,-1 22,1 19,5 C19,2 15,3 16,5 Q17,8 25,11 Z "+
        "M25,13 C19,13 11,17 13,21 C15,25 22,23 19,19 C19,22 15,21 16,19 Q17,16 25,13 Z");

    static Path Arrow(HorizontalAlignment side){
        var arrow=new Path{Stretch=Stretch.Uniform,Width=22,Height=21,
            HorizontalAlignment=side,VerticalAlignment=VerticalAlignment.Center,IsHitTestVisible=false};
        arrow.SetResourceReference(Path.DataProperty,"OptionPointer");
        arrow.SetResourceReference(Shape.FillProperty,"OptionPointerInk");
        if(side==HorizontalAlignment.Right){
            arrow.RenderTransformOrigin=new Point(.5,.5);
            arrow.RenderTransform=new ScaleTransform(-1,1);
        }
        return arrow;
    }

    internal static void Decorate(Grid row,FrameworkElement owner){
        var arrows=new Grid{IsHitTestVisible=false};
        arrows.Children.Add(Arrow(HorizontalAlignment.Left));
        arrows.Children.Add(Arrow(HorizontalAlignment.Right));
        var focus=new Border{Height=1,VerticalAlignment=VerticalAlignment.Bottom,
            Margin=new Thickness(30,0,30,0),IsHitTestVisible=false};
        focus.SetResourceReference(Border.BackgroundProperty,"Theme1D1D1F");
        int span=System.Math.Max(1,row.ColumnDefinitions.Count);
        Grid.SetColumnSpan(arrows,span);
        Grid.SetColumnSpan(focus,span);
        row.Children.Add(arrows);
        row.Children.Add(focus);
        System.Action update=()=>{
            arrows.Opacity=owner.IsMouseOver && owner.IsEnabled?1:0;
            focus.Opacity=owner.IsKeyboardFocusWithin ? .85 : 0;
        };
        owner.MouseEnter+=(s,e)=>update();
        owner.MouseLeave+=(s,e)=>update();
        owner.IsEnabledChanged+=(s,e)=>update();
        owner.IsKeyboardFocusWithinChanged+=(s,e)=>update();
        update();
    }

    internal static TextBlock Hint(FrameworkElement owner,string text){
        // Opacity keeps the measured height and the hit area stable on mouse leave.
        var hint=new TextBlock{Text=text,FontSize=14,Margin=new Thickness(0,3,0,0),
            TextWrapping=TextWrapping.Wrap,IsHitTestVisible=false,Opacity=0};
        owner.MouseEnter+=(s,e)=>hint.Opacity=.8;
        owner.MouseLeave+=(s,e)=>hint.Opacity=0;
        return hint;
    }
}
