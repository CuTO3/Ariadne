using System;
using System.IO;
using System.Windows;
using System.Windows.Documents;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Media.Imaging;

internal static class Transitions {
    internal static int Milliseconds=250;
    static string file;
    internal static void Init(string root){
        file=Path.Combine(root,"var","motion.txt");
        try{
            int ms;
            if(File.Exists(file)&&Int32.TryParse(File.ReadAllText(file),out ms)&&ms>=0&&ms<=1000)Milliseconds=ms;
        }catch(IOException){}catch(UnauthorizedAccessException){}
    }
    internal static void Save(int ms){
        Directory.CreateDirectory(Path.GetDirectoryName(file));
        File.WriteAllText(file,ms.ToString());
        Milliseconds=ms;
    }
    static DoubleAnimation Fade(double from,double to){
        return new DoubleAnimation(from,to,TimeSpan.FromMilliseconds(Milliseconds)){
            EasingFunction=new SineEase{EasingMode=EasingMode.EaseInOut},FillBehavior=FillBehavior.Stop};
    }
    internal static void Open(Window w){
        if(Milliseconds>0)w.BeginAnimation(UIElement.OpacityProperty,Fade(0,1));
    }
    sealed class Previous : Adorner {
        readonly BitmapSource image;
        readonly Rect area;
        internal Previous(UIElement target,BitmapSource picture,Rect rect):base(target){
            image=picture;area=rect;IsHitTestVisible=false;Focusable=false;Opacity=0;
        }
        protected override void OnRender(DrawingContext dc){dc.DrawImage(image,area);}
    }
    // One transient frame per window. Input always goes to the new view.
    internal static void Before(Window w){
        if(Milliseconds==0||w==null||!w.IsLoaded||!w.IsVisible||w.WindowState==WindowState.Minimized)return;
        var content=w.Content as UIElement;
        if(content==null||w.ActualWidth<1||w.ActualHeight<1)return;
        var layer=AdornerLayer.GetAdornerLayer(content);
        if(layer==null)return;
        try{
            var current=layer.GetAdorners(content);
            if(current!=null)foreach(var item in current)if(item is Previous)layer.Remove(item);
            var origin=w.TranslatePoint(new Point(),content);
            double scale=Math.Min(1,Math.Min(1440/w.ActualWidth,1000/w.ActualHeight));
            var picture=new RenderTargetBitmap((int)Math.Ceiling(w.ActualWidth*scale),(int)Math.Ceiling(w.ActualHeight*scale),96*scale,96*scale,PixelFormats.Pbgra32);
            picture.Render(w);picture.Freeze();
            var overlay=new Previous(content,picture,new Rect(origin,new Size(w.ActualWidth,w.ActualHeight)));
            layer.Add(overlay);
            var fade=Fade(1,0);
            fade.Completed+=(s,e)=>{if(VisualTreeHelper.GetParent(overlay)==layer)layer.Remove(overlay);};
            overlay.BeginAnimation(UIElement.OpacityProperty,fade);
        }catch(InvalidOperationException){}catch(System.Runtime.InteropServices.COMException){}
    }
    internal static void All(){
        foreach(Window w in Application.Current.Windows)Before(w);
    }
}
