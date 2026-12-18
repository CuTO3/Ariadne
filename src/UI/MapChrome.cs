using System;
using Media=System.Windows.Media;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Markup;

// Small controls cannot use the wide action templates' side ornaments. Keep
// their hit areas stable and only vary the rails, ink and corner profiles.
internal sealed class MapProfile {
    internal readonly string Mat,Edge,Focus,Area,Room;
    internal readonly int Radius,Frame;
    internal readonly bool Pixel;
    MapProfile(string mat,string edge,string focus,string area,string room,int radius,int frame,bool pixel=false){
        Mat=mat;Edge=edge;Focus=focus;Area=area;Room=room;Radius=radius;Frame=frame;Pixel=pixel;
    }
    internal static MapProfile For(string theme){
        if(AdventureTheme.Has(theme)){
            var p=AdventureTheme.Palette(theme).Split();
            bool pixel=theme!="hollowknight"&&theme!="cultist";
            return new MapProfile("#"+p[0],"#"+p[5],"#"+p[4],"#"+p[2],"#"+p[3],pixel?0:5,pixel?2:1,pixel);
        }
        switch(theme){
            case "light":return new MapProfile("#263547","#A2B9D2","#16589D","#F0FFFF","#E4EDFC",8,1);
            case "noita":return new MapProfile("#171627","#88678E","#FFD27C","#FFF1B8","#F5DDFB",0,2,true);
            case "spire":return new MapProfile("#172932","#B19455","#79E4EE","#FFE6A1","#C9EFFA",5,2);
            default:return new MapProfile("#101117","#676677","#FFF6E2","#E2FFF5","#E4EDFC",2,1);
        }
    }
}

internal static class MapChrome {
    internal static Border Sidebar(DockPanel panel,string title,string version){
        Border bar;
        using(var stream=typeof(MapChrome).Assembly.GetManifestResourceStream("MapSidebar"))
            bar=(Border)XamlReader.Load(stream);
        ((TextBlock)bar.FindName("MapHeading")).Text=title;
        HollowFrame.Surround(bar,5,67);
        panel.Children.Add(bar);
        var subtitle=(TextBlock)bar.FindName("Version");
        subtitle.Text=version;subtitle.ToolTip=version;
        return bar;
    }
    // Appearance replaces its window brushes when changing game/theme. Watch
    // this on the map itself: no global event holding closed windows alive.
    static readonly DependencyProperty Surface=DependencyProperty.RegisterAttached("Surface",typeof(Brush),typeof(MapChrome),
        new PropertyMetadata(null,(d,e)=>{
            var window=(Window)d;
            if(window.IsLoaded)window.Dispatcher.BeginInvoke(new Action(()=>{if(window.IsLoaded)Apply(window);}));
        }));
    internal static void StylePicker(ComboBox box){
        using(var stream=typeof(MapChrome).Assembly.GetManifestResourceStream("MapChrome")){
            var styles=(ResourceDictionary)XamlReader.Load(stream);
            box.Resources.MergedDictionaries.Add(styles);
            box.Style=(Style)styles[typeof(ComboBox)];
            box.ItemContainerStyle=(Style)styles[typeof(ComboBoxItem)];
        }
        box.Resources["MapFrame"]=new Thickness(1);
        box.Resources["MapSmall"]=new CornerRadius(4);
        box.Resources["MapCorners"]=new CornerRadius(6);
        box.Resources["MapEdge"]=box.FindResource("ThemeDEE3EA");
        box.Resources["MapFocus"]=box.FindResource("Theme104C97");
    }
    static void Apply(Window w){
        var p=MapProfile.For(Appearance.Theme);
        var res=w.Resources;
        if((string)res["MapThemeKey"]==Appearance.Theme)return;
        res["MapThemeKey"]=Appearance.Theme;
        res["MapMat"]=AppWindow.Brush(p.Mat);
        res["MapEdge"]=AppWindow.Brush(p.Edge);
        res["MapFocus"]=AppWindow.Brush(p.Focus);
        res["MapCorners"]=new CornerRadius(Appearance.Theme=="hollow"?9:p.Radius);
        res["MapSmall"]=new CornerRadius(Appearance.Theme=="hollow"?6:Math.Min(p.Radius,4));
        res["MapFrame"]=new Thickness(p.Frame);
        res["MapSidebarEdge"]=new Thickness(0,0,p.Frame,0);
        res["MapRowEdge"]=new Thickness(p.Pixel?4:p.Frame+1,0,0,0);
        res["MapFormat"]=p.Pixel?TextFormattingMode.Display:TextFormattingMode.Ideal;
        res["MapTitle"]=Appearance.Special?w.FindResource("Theme104C97"):w.FindResource("Theme1D1D1F");
        var repaint=res["MapRepaint"] as Action;
        if(w.IsLoaded&&repaint!=null)repaint();
    }
    internal static void Install(Window w){
        using(var stream=typeof(MapChrome).Assembly.GetManifestResourceStream("MapChrome"))
            w.Resources.MergedDictionaries.Add((ResourceDictionary)XamlReader.Load(stream));
        w.SetResourceReference(Window.FontFamilyProperty,"BodyFont");
        w.SetResourceReference(Window.ForegroundProperty,"Theme1D1D1F");
        w.SetResourceReference(Window.BackgroundProperty,"ThemeFFFFFF");
        w.SetResourceReference(Surface,"ThemeFFFFFF");
        Apply(w);
        w.GetValue(Surface);
        w.Loaded+=(s,e)=>Apply(w);
    }
    internal static void Paint(Button button,bool active){
        button.SetResourceReference(Control.BackgroundProperty,active?"ThemeE5F0FF":"ThemeFFFFFF");
        button.SetResourceReference(Control.BorderBrushProperty,active?"Theme104C97":"MapEdge");
        button.SetResourceReference(Control.ForegroundProperty,active?"Theme104C97":"Theme58677A");
    }
    internal static void DrawNames(Canvas canvas,SilkMapLabels captions,double scale,bool areas,bool rooms,string selected){
        if(!SilkMapLabels.Enabled(scale,areas,rooms))return;
        // The map mat is dark even in the daylight theme. Use pale ink with
        // theme-specific hues instead of the sidebar's dark daylight text.
        var profile=MapProfile.For(Appearance.Theme);
        var areaInk=AppWindow.Brush(profile.Area);
        var roomInk=AppWindow.Brush(profile.Room);
        var heading=profile.Pixel?new Media.Typeface(NoitaTypography.Family,FontStyles.Normal,FontWeights.Normal,FontStretches.Normal):
            new Media.Typeface(new Media.FontFamily("Georgia, Times New Roman"),FontStyles.Italic,FontWeights.Normal,FontStretches.Normal);
        var roomFace=profile.Pixel?heading:new Media.Typeface("Arial, Segoe UI");
        double dpi=Media.VisualTreeHelper.GetDpi(canvas).PixelsPerDip;
        var art=new Media.DrawingGroup();
        using(var dc=art.Open()){
            // Clip any edge overhang so the DrawingImage cannot rescale the anchors.
            var extent=new Rect(0,0,canvas.Width,canvas.Height);
            dc.PushClip(new Media.RectangleGeometry(extent));
            dc.DrawRectangle(Media.Brushes.Transparent,null,extent);
            Media.FormattedText text=null;
            captions.Place(areas,rooms,selected,
                (name,area,font)=>{
                    text=new Media.FormattedText(name,System.Globalization.CultureInfo.CurrentUICulture,
                        FlowDirection.LeftToRight,area?heading:roomFace,font,Media.Brushes.Black,dpi);
                    return new SilkMapLabels.Box(0,0,text.Width+(area?12:4),Math.Max(area?22:16,text.Height));
                },(name,area,box,alpha)=>{
                    var at=new Point(box.X+(box.W-text.Width)/2,box.Y+(box.H-text.Height)/2);
                    dc.PushOpacity(alpha*(area ? .65 : .34));
                    dc.DrawText(text,new Point(at.X,at.Y+1));dc.Pop();
                    text.SetForegroundBrush(area?areaInk:roomInk);
                    dc.PushOpacity(alpha);dc.DrawText(text,at);dc.Pop();
                });
            dc.Pop();
        }
        canvas.Children.Add(new Image{Source=new Media.DrawingImage(art),Width=canvas.Width,Height=canvas.Height,
            Stretch=Media.Stretch.Fill,IsHitTestVisible=false});
    }
}

internal sealed class MapStatusChoice : System.ComponentModel.INotifyPropertyChanged {
    public string Label {get;set;}
    public Brush Ink {get;set;}
    int count;
    public int Count {
        get{return count;}
        set{
            if(value==count)return;
            count=value;
            var handler=PropertyChanged;
            if(handler!=null)handler(this,new System.ComponentModel.PropertyChangedEventArgs("Count"));
        }
    }
    public event System.ComponentModel.PropertyChangedEventHandler PropertyChanged;
    public override string ToString(){return Label;}
}
