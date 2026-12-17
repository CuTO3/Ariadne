using System;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Effects;
using System.Windows.Media.Imaging;
using System.Windows.Threading;

internal static partial class Appearance {
    internal static int Frost,Blur,Brightness=100;
    static string effectsPath;
    static Brush lastSource,blurred;
    static int lastBlur;
    internal static void ReadEffects(){
        effectsPath=AppPaths.Effects;
        try{
            if(!File.Exists(effectsPath))return;
            var parts=File.ReadAllText(effectsPath).Split(',');
            int f,b,l;
            if(parts.Length==3&&int.TryParse(parts[0],out f)&&int.TryParse(parts[1],out b)&&int.TryParse(parts[2],out l)
                &&f>=0&&f<=100&&b>=0&&b<=32&&l>=30&&l<=130){Frost=f;Blur=b;Brightness=l;}
        }catch(IOException){}catch(UnauthorizedAccessException){}
    }
    static Brush mist;
    static Brush Mist(){
        if(mist!=null)return mist;
        var g=new DrawingGroup();
        var random=new Random(124);
        var box=new Rect(0,0,1200,750);
        using(var dc=g.Open()){
            dc.DrawRectangle(Brushes.Black,null,box);
            var halo=new RadialGradientBrush(Parse("#1D3337"),Color.FromArgb(0,0,5,8));
            dc.DrawEllipse(halo,null,new Point(619,369),458,250);
            for(int i=0;i<195;i++){
                double x=random.NextDouble()*780-390,y=random.NextDouble()*270-135;
                double r=random.NextDouble()*107+18;
                var ink=i%3==0?Color.FromArgb(24,47,71,76):Color.FromArgb(92,0,2,4);
                var cloud=new RadialGradientBrush(ink,Color.FromArgb(0,ink.R,ink.G,ink.B));
                dc.DrawEllipse(cloud,null,new Point(610+x,391+y+35*Math.Sin(x/72)),r,r*.76);
            }
            for(int i=0;i<165;i++){
                var pt=new Point(random.Next(1200),random.Next(750));
                double r=.45+random.NextDouble()*1.7;
                var dot=i%4==0?Color.FromArgb(155,0,0,0):Color.FromArgb((byte)random.Next(25,84),51,102,109);
                dc.DrawEllipse(new SolidColorBrush(dot),null,pt,r,r);
            }
        }
        g.ClipGeometry=new RectangleGeometry(box);g.Freeze();
        mist=new DrawingBrush(g){ViewboxUnits=BrushMappingMode.Absolute,Viewbox=box};mist.Freeze();
        return mist;
    }
    static Brush Process(Brush source){
        // Compose effects in source space. Only the outer brush fits the window.
        var image=source as ImageBrush;
        var bitmap=image==null?null:image.ImageSource as BitmapSource;
        int width=bitmap==null?1200:bitmap.PixelWidth;
        int height=bitmap==null?750:bitmap.PixelHeight;
        var rect=new Rect(0,0,width,height);
        if(lastSource!=source||lastBlur!=Blur){
            lastSource=source;lastBlur=Blur;blurred=source;
            if(Blur>0){
                // Rasterize only the scenery. Text, menus and controls stay sharp.
                var layer=new Border{Width=width,Height=height,Background=source,Effect=new BlurEffect{Radius=Blur,RenderingBias=RenderingBias.Performance}};
                layer.Measure(rect.Size);layer.Arrange(rect);
                var frame=new RenderTargetBitmap(width,height,96,96,PixelFormats.Pbgra32);
                frame.Render(layer);frame.Freeze();blurred=new ImageBrush(frame);
            }
        }
        if(bitmap==null&&Frost==0&&Brightness==100&&Blur==0)return source;
        var g=new DrawingGroup();
        using(var dc=g.Open()){
            dc.DrawRectangle(blurred,null,rect);
            if(Frost>0){
                dc.PushOpacity(Frost*.004);
                dc.DrawRectangle(new LinearGradientBrush(Parse("#91A6BA"),Parse("#44576A"),65),null,rect);
                dc.Pop();
                dc.PushOpacity(Frost*.0012);dc.DrawRectangle(Grain,null,rect);dc.Pop();
            }
            if(Brightness!=100){
                dc.PushOpacity(Brightness<100?(100-Brightness)/100.0:(Brightness-100)/220.0);
                dc.DrawRectangle(Brightness<100?Brushes.Black:Brushes.White,null,rect);dc.Pop();
            }
        }
        var result=new DrawingBrush(g){
            ViewboxUnits=BrushMappingMode.Absolute,Viewbox=rect,
            Stretch=image==null?Stretch.Fill:image.Stretch,
            AlignmentX=image==null?AlignmentX.Center:image.AlignmentX,
            AlignmentY=image==null?AlignmentY.Center:image.AlignmentY
        };
        result.Freeze();
        return result;
    }
    static readonly Brush Grain=MakeGrain();
    static Brush MakeGrain(){
        var bytes=new byte[128*128];new Random(27).NextBytes(bytes);
        var texture=BitmapSource.Create(128,128,96,96,PixelFormats.Gray8,null,bytes,128);
        var brush=new ImageBrush(texture){TileMode=TileMode.Tile,ViewportUnits=BrushMappingMode.Absolute,Viewport=new Rect(0,0,128,128)};
        brush.Freeze();return brush;
    }
    internal static void Preview(string name,int f,int b,int l){
        name=ThemeScenes.Resolve(Theme,name);
        if(Scene!=name){Scene=name;illustration=null;}
        Frost=f;Blur=b;Brightness=l;UpdateBackground();
    }
    internal static void Commit(){
        Directory.CreateDirectory(Path.GetDirectoryName(scenePath));
        File.WriteAllText(scenePath,Scene);
        File.WriteAllText(effectsPath,Frost+","+Blur+","+Brightness);
    }
}
