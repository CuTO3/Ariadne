using System;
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
        switch(theme){
            case "light":return new MapProfile("#263547","#A2B9D2","#16589D","#F0FFFF","#E4EDFC",8,1);
            case "noita":return new MapProfile("#171627","#88678E","#FFD27C","#FFF1B8","#F5DDFB",0,2,true);
            case "spire":return new MapProfile("#172932","#B19455","#79E4EE","#FFE6A1","#C9EFFA",5,2);
            default:return new MapProfile("#101117","#676677","#FFF6E2","#E2FFF5","#E4EDFC",2,1);
        }
    }
}

internal static class MapChrome {
    // Appearance replaces its window brushes when changing game/theme. Watch
    // this on the map itself: no global event holding closed windows alive.
    static readonly DependencyProperty Surface=DependencyProperty.RegisterAttached("Surface",typeof(Brush),typeof(MapChrome),
        new PropertyMetadata(null,(d,e)=>{
            var window=(Window)d;
            if(window.IsLoaded)window.Dispatcher.BeginInvoke(new Action(()=>{if(window.IsLoaded)Apply(window);}));
        }));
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
}
