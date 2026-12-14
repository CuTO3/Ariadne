using System;

// All positions and offsets are WPF device-independent pixels, not atlas pixels.
internal sealed class SilkMapPan {
    internal bool Active {get;private set;}
    internal double X {get;private set;}
    internal double Y {get;private set;}
    double lastX,lastY;

    internal void Begin(double px,double py,double offsetX,double offsetY){
        Active=true;lastX=px;lastY=py;X=offsetX;Y=offsetY;
    }
    internal void End(){Active=false;}
    static double Clamp(double offset,double limit){return Math.Max(0,Math.Min(limit,offset));}
    internal bool Move(double px,double py,double maxX,double maxY){
        if(!Active)return false;
        // Keep requested offsets until WPF next arranges the viewport. Reversing at
        // a boundary takes effect immediately, with no accumulated overshoot.
        double x=Clamp(X+(lastX-px),maxX),y=Clamp(Y+(lastY-py),maxY);
        lastX=px;lastY=py;
        if(x==X&&y==Y)return false;
        X=x;Y=y;return true;
    }
    internal static double Scale(double current,double factor){
        return Math.Max(4,Math.Min(240,current*factor));
    }
    internal static double Anchor(double before,double ratio,double after,double offset,double limit){
        // 'before' and 'after' are the same viewport point translated into the
        // canvas before and after layout. This accounts for centering and bars.
        return Clamp(offset+(before*ratio-after),limit);
    }
}
