# Standalone checks for pan state and zoom math; not a replacement for WPF input tests.
$ErrorActionPreference='Stop'
$root=Split-Path -Parent (Split-Path -Parent $PSScriptRoot)
$code=Get-Content -Raw -Encoding UTF8 (Join-Path $root 'src/UI/SilkMapPan.cs')
Add-Type -TypeDefinition ($code + @'
public static class CheckSilkPan {
    static int checks;
    static void Eq(double a,double b){
        checks++;
        if(!(Math.Abs(a-b)<1e-7))throw new Exception("Expected "+b+", got "+a);
    }
    static void Wheel(SilkMapPan pan,ref double scale,double px,double py,double factor){
        double wx=(pan.X+px)/scale,wy=(pan.Y+py)/scale;
        double next=SilkMapPan.Scale(scale,factor);
        double x=SilkMapPan.Anchor(pan.X+px,next/scale,pan.X+px,pan.X,80*next-640);
        double y=SilkMapPan.Anchor(pan.Y+py,next/scale,pan.Y+py,pan.Y,53*next-400);
        pan.Begin(px,py,x,y);
        scale=next;
        Eq((pan.X+px)/scale,wx);Eq((pan.Y+py)/scale,wy);
    }
    public static int Run(){
        var pan=new SilkMapPan();
        double scale=40;
        pan.Begin(130,90,1100,620);
        Wheel(pan,ref scale,130,90,1.35);
        Wheel(pan,ref scale,130,90,1.35);
        double x=pan.X,y=pan.Y;
        pan.Move(133,88,80*scale-640,53*scale-400);
        Eq(pan.X,x-3);Eq(pan.Y,y+2);
        Wheel(pan,ref scale,133,88,1/1.35);
        x=pan.X;y=pan.Y;
        pan.Move(133,88,80*scale-640,53*scale-400);
        Eq(pan.X,x);Eq(pan.Y,y);
        pan.End();pan.End();
        if(pan.Active||pan.Move(500,500,5000,5000))throw new Exception("Lost capture still dragging");
        Eq(pan.X,x);Eq(pan.Y,y);
        // Large pan, then reverse 1 DIP at each edge. Both axes advance immediately.
        foreach(int dx in new[]{-1,1})foreach(int dy in new[]{-1,1}){
            pan.Begin(0,0,100,80);
            pan.Move(500*dx,500*dy,200,160);
            Eq(pan.X,dx==1?0:200);Eq(pan.Y,dy==1?0:160);
            pan.Move(499*dx,499*dy,200,160);
            Eq(pan.X,dx==1?1:199);Eq(pan.Y,dy==1?1:159);
            pan.End();
        }
        Eq(SilkMapPan.Scale(230,1.35),240);Eq(SilkMapPan.Scale(4.5,1/1.35),4);
        Eq(SilkMapPan.Scale(240,1.35),240);Eq(SilkMapPan.Scale(4,1/1.35),4);
        Eq(SilkMapPan.Anchor(900,1.35,900,700,810),810);
        Eq(SilkMapPan.Anchor(200,0.6,200,20,500),0);
        Eq(SilkMapPan.Anchor(500,0.8,300,0,0),0);
        // Previously centered with a 50-DIP gutter, now fills the viewport.
        Eq(SilkMapPan.Anchor(150,2,200,0,500),100);
        // Layout already clamped offset from 700 to 400 after zooming out.
        Eq(SilkMapPan.Anchor(800,0.6,500,400,400),380);
        return checks;
    }
}
'@)
Write-Host "Silk map pan/zoom: $([CheckSilkPan]::Run()) math checks passed."
