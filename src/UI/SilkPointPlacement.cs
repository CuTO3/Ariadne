using System;

// DIPs relative to the visible ScrollContentPresenter, not to the scroll extent.
internal struct SilkPointPlacement {
    internal double Left,Top,Width,Height;
    const double Edge=10,Gap=31;
    static double Clamp(double p,double span,double size){
        return Math.Max(Edge,Math.Min(span-Edge-size,p-size/2));
    }
    internal bool Place(double width,double height,double x,double y,double desiredHeight){
        if(!(x>=0&&y>=0&&x<width&&y<height&&width>=220&&height>=120))return false;
        double right=width-x,down=height-y;
        Width=Math.Min(280,Math.Max(x,right)-Gap-Edge);
        if(Width>=210){
            Height=Math.Min(desiredHeight,height-2*Edge);
            Left=right>=Width+Gap+Edge||right>=x?x+Gap:x-Gap-Width;
            Top=Clamp(y,height,Height);
        }else{
            Width=Math.Min(280,width-2*Edge);
            Height=Math.Min(desiredHeight,Math.Max(y,down)-Gap-Edge);
            if(Height<86)return false;
            Left=Clamp(x,width,Width);
            Top=down>=y?y+Gap:y-Gap-Height;
        }
        return true;
    }
}
