using System;
using System.IO;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Media;
using System.Windows.Controls;
using System.Windows.Interop;
using System.Runtime.InteropServices;

internal static partial class Appearance {
    static readonly Dictionary<string,SolidColorBrush> shared=new Dictionary<string,SolidColorBrush>();
    static readonly Dictionary<string,string> dark=new Dictionary<string,string>();
    internal static bool Night;
    internal static string Theme="hollow";
    internal static bool Special {get{return AdventureTheme.Has(Theme)||Theme=="noita"||Theme=="spire"||Theme=="stardew";}}
    static string path;
    static string scenePath;
    internal static string Scene="素夜";
    static Brush illustration;
    static Color Parse(string s){return (Color)ColorConverter.ConvertFromString(s);}
    static void Group(string dest,string keys){
        foreach(string key in keys.Split(' '))dark["#"+key]=dest;
    }
    static Appearance(){
        Group("#08080D","F5F5F7 F4F5F8");
        Group("#101117","FFFFFF");
        Group("#202129","F5F7FA F6F8FC EDF0F5 EDF1F7 EEF1F5 E4E9F0 E8EBF0 E7EAF1 E6EDF7");
        Group("#2F3037","F1F5FA F3F6FA E5ECF7");
        Group("#39383C","E5F0FF DFECFF EAF2FE");
        Group("#494953","CAD3DE CCD4DE CFD4DC D6E0ED DCE1E9 DCE3EE DEE3EA DEE5EE DFE2E7 DFE6F0 E0E4EC E0E5EC E6ECF4");
        Group("#7C7B82","C4CBD6");
        Group("#F5F1E7","1D1D1F 132B49 162D47 182F4E 203752 263344 2D4563 34465D 344F70 38506A");
        Group("#C5C3C6","435E7B 456281 475569 506078 516783 526276 526885 536984 56677E 566880 576579 58677A 586C86 59697D 596B83 5B6B80 607087 637994 646A73 657185 687D97 65748A");
        Group("#FFF6E2","0854AF 104C97 125AB8 1261C9 1265CF 2463BF 2564AF 256AD5 3974B4");
        Group("#4B4851","007AFF 153357 1767CF");
        Group("#FFB0AC","AA2C35 A33531");
        Group("#462632","FCE7E9");
        Group("#8EE0CC","13765C");
    }
    internal static Brush Ink(string value){
        if(value=="White")return Brushes.White;
        if(!dark.ContainsKey(value))return (Brush)new BrushConverter().ConvertFromString(value);
        SolidColorBrush brush;
        if(!shared.TryGetValue(value,out brush))shared[value]=brush=new SolidColorBrush(Parse(Night?dark[value]:value));
        return brush;
    }
    internal static void Init(){
        var res=Application.Current.Resources;
        foreach(string id in new[]{"HollowCity","HollowTop","HollowBottom","HollowCrown","HollowTail"}){
            using(var stream=typeof(Appearance).Assembly.GetManifestResourceStream(id)){
                var img=System.Windows.Media.Imaging.BitmapFrame.Create(stream,System.Windows.Media.Imaging.BitmapCreateOptions.None,System.Windows.Media.Imaging.BitmapCacheOption.OnLoad);
                img.Freeze();res[id]=img;
            }
        }
        res["DayButton"]=System.Windows.Markup.XamlReader.Parse(@"<ControlTemplate xmlns='http://schemas.microsoft.com/winfx/2006/xaml/presentation' xmlns:x='http://schemas.microsoft.com/winfx/2006/xaml' TargetType='Button'>
          <Grid>
            <Border x:Name='box' CornerRadius='9' Background='{TemplateBinding Background}' BorderThickness='1' BorderBrush='#263E688D'/>
            <Border x:Name='wash' CornerRadius='9' IsHitTestVisible='False'/>
            <Border Padding='{TemplateBinding Padding}'><ContentPresenter HorizontalAlignment='Center' VerticalAlignment='Center'/></Border>
          </Grid>
          <ControlTemplate.Triggers>
            <Trigger Property='IsMouseOver' Value='True'><Setter TargetName='wash' Property='Background' Value='#123786C7'/><Setter TargetName='box' Property='BorderBrush' Value='#78A8CF'/></Trigger>
            <Trigger Property='IsKeyboardFocused' Value='True'><Setter TargetName='box' Property='BorderBrush' Value='#205D9C'/></Trigger>
            <Trigger Property='IsPressed' Value='True'><Setter TargetName='wash' Property='Background' Value='#24325C87'/></Trigger>
            <Trigger Property='IsEnabled' Value='False'><Setter Property='Opacity' Value='.55'/></Trigger>
          </ControlTemplate.Triggers>
        </ControlTemplate>");
        res["NightButton"]=System.Windows.Markup.XamlReader.Parse(@"<ControlTemplate xmlns='http://schemas.microsoft.com/winfx/2006/xaml/presentation' xmlns:x='http://schemas.microsoft.com/winfx/2006/xaml' TargetType='Button'>
          <Grid Background='Transparent'>
            <Border x:Name='Halo' Background='{DynamicResource Selection}' Opacity='0'/>
            <Border Padding='{TemplateBinding Padding}'><ContentPresenter HorizontalAlignment='Center' VerticalAlignment='Center'/></Border>
            <Grid x:Name='Tips' Visibility='Collapsed' IsHitTestVisible='False'>
              <Path HorizontalAlignment='Left' VerticalAlignment='Center' Fill='White' Data='M0,7 L6,3 Q4,7 12,7 Q4,7 6,11 Z M7,0 Q6,5 13,7 Q4,4 7,0 M7,14 Q6,9 13,7 Q4,10 7,14'/>
              <Path HorizontalAlignment='Right' VerticalAlignment='Center' Fill='White' RenderTransformOrigin='.5,.5' Data='M0,7 L6,3 Q4,7 12,7 Q4,7 6,11 Z M7,0 Q6,5 13,7 Q4,4 7,0 M7,14 Q6,9 13,7 Q4,10 7,14'><Path.RenderTransform><ScaleTransform ScaleX='-1'/></Path.RenderTransform></Path>
            </Grid>
          </Grid>
          <ControlTemplate.Triggers>
            <Trigger Property='Tag' Value='ActiveScope'><Setter TargetName='Tips' Property='Visibility' Value='Visible'/><Setter TargetName='Halo' Property='Opacity' Value='1'/></Trigger>
            <Trigger Property='IsMouseOver' Value='True'><Setter TargetName='Tips' Property='Visibility' Value='Visible'/><Setter TargetName='Halo' Property='Opacity' Value='1'/></Trigger>
            <Trigger Property='IsKeyboardFocused' Value='True'><Setter TargetName='Tips' Property='Visibility' Value='Visible'/></Trigger>
            <Trigger Property='IsEnabled' Value='False'><Setter Property='Opacity' Value='.42'/></Trigger>
          </ControlTemplate.Triggers>
        </ControlTemplate>");
        path=AppPaths.Appearance;
        scenePath=AppPaths.Background;
        string saved=null;
        try{if(File.Exists(scenePath))saved=File.ReadAllText(scenePath).Trim();}
        catch(IOException){}catch(UnauthorizedAccessException){}
        ReadEffects();Transitions.Init();
        bool night=true;
        try{if(File.Exists(path))Theme=File.ReadAllText(path).Trim();night=Theme!="light";}catch(IOException){}catch(UnauthorizedAccessException){}
        Scene=ThemeScenes.Resolve(Theme,saved);
        Apply(night);
        EventManager.RegisterClassHandler(typeof(Window),FrameworkElement.LoadedEvent,new RoutedEventHandler((s,e)=>{Caption((Window)s);Transitions.Open((Window)s);}));
    }
    [DllImport("dwmapi.dll")]
    static extern int DwmSetWindowAttribute(IntPtr hwnd,int attribute,ref int value,int size);
    static void Caption(Window window){
        if(Environment.OSVersion.Version.Major<6)return;
        int on=Night?1:0;
        var handle=new WindowInteropHelper(window).Handle;
        if(handle!=IntPtr.Zero)DwmSetWindowAttribute(handle,20,ref on,4);
    }
    static void Apply(bool night){
        Night=night;
        var res=Application.Current.Resources;
        foreach(var pair in dark){
            var paint=(SolidColorBrush)Ink(pair.Key);
            if(paint.IsFrozen)shared[pair.Key]=paint=paint.Clone();
            string color=night?pair.Value:pair.Key;
            if(Theme=="stardew")color=FarmTheme.ColorFor(pair.Value);
            else if(AdventureTheme.Has(Theme))color=AdventureTheme.ColorFor(Theme,color);
            else if(Special){
                bool blue=Theme=="spire";
                if(!blue&&color=="#F5F1E7")color="#EAE7F1";
                switch(color){
                    case "#101117":color=blue?"#172932":"#171627";break;
                    case "#202129":color=blue?"#29434E":"#29263D";break;
                    case "#494953":color=blue?"#557985":"#544C67";break;
                    case "#39383C":color=blue?"#355E70":"#45334C";break;
                    case "#FFF6E2":color=blue?"#FFCE51":"#FFD27C";break;
                    case "#C5C3C6":color=blue?"#B8DDEA":"#C1BBD0";break;
                }
            }
            paint.Color=Parse(color);
            res["Theme"+pair.Key.Substring(1)]=paint.Clone();
        }
        bool spire=Theme=="spire";
        bool farm=Theme=="stardew";
        res["FarmHome"]=farm?Visibility.Visible:Visibility.Collapsed;
        res["StandardHome"]=farm?Visibility.Collapsed:Visibility.Visible;
        bool pixel=Theme=="noita"||farm;
        NoitaTheme.SetMetrics(res,pixel);
        res["DefaultThumb"]=Special&&!AdventureTheme.Has(Theme)?Visibility.Collapsed:Visibility.Visible;
        res["SpireThumb"]=spire?Visibility.Visible:Visibility.Collapsed;
        res["PixelThumb"]=pixel?Visibility.Visible:Visibility.Collapsed;
        res["SettingsArtOpacity"]=Special?1.0:.52;
        res["ScenerySampling"]=Theme=="noita"||farm?BitmapScalingMode.NearestNeighbor:BitmapScalingMode.HighQuality;
        res["DarkArt"]=night?Visibility.Visible:Visibility.Collapsed;
        res["ClassicTitle"]=Special?Visibility.Collapsed:Visibility.Visible;
        res["GameTitleArt"]=Special?Visibility.Visible:Visibility.Collapsed;
        res["NightOnly"]=night&&!Special?Visibility.Visible:Visibility.Collapsed;
        res["LightOnly"]=night?Visibility.Collapsed:Visibility.Visible;
        res["Heading"]=res["BodyFont"]=Theme=="noita"?NoitaTypography.Ember:pixel?NoitaTypography.Family:new FontFamily("FangSong, 仿宋, STFangsong, SimSun");
        res[SystemFonts.MessageFontFamilyKey]=res["BodyFont"];
        res["PanelRadius"]=new CornerRadius(night?0:16);
        res["PanelEdge"]=new Thickness(night?0:1);
        res["PanelFill"]=night?(Brush)new SolidColorBrush(Color.FromArgb(105,0,0,3)):(Brush)res["ThemeFFFFFF"];
        res["Selection"]=night?(Brush)new LinearGradientBrush(new GradientStopCollection{
            new GradientStop(Colors.Transparent,0),new GradientStop(Color.FromArgb(56,226,226,234),.45),new GradientStop(Colors.Transparent,1)},0):(Brush)res["ThemeE5F0FF"];
        if(AdventureTheme.Has(Theme))AdventureTheme.Style(res,Theme);
        else if(Special&&!farm){
            res["PanelFill"]=spire?Ink("#FFFFFF"):new SolidColorBrush(Parse("#D2161526"));
            res["PanelEdge"]=new Thickness(spire?2:1);
            res["PanelRadius"]=new CornerRadius(spire?9:0);
            res["Selection"]=Ink("#E5F0FF");
            if(spire)res["Heading"]=new FontFamily("Georgia, FangSong");
            res["TitleArt"]=GameThemes.Title(spire);
            res["TitleShift"]=spire?new Thickness(0,0,190,0):new Thickness(0);
            res["SettingsFill"]=spire?new SolidColorBrush(Parse("#C4151A22")):Brushes.Transparent;
            res["SettingsEdge"]=new Thickness(spire?1:0);
        }else{
            res["TitleShift"]=new Thickness(0);
            res["SettingsFill"]=Brushes.Transparent;
            res["SettingsEdge"]=new Thickness(0);
        }
        UpdateBackground();
        res["PrimaryInk"]=Brushes.White;
        res["PrimaryFill"]=night?res["Theme007AFF"]:new SolidColorBrush(Parse("#245D89"));
        res["SecondaryFill"]=night?res["ThemeE8EBF0"]:new SolidColorBrush(Parse("#EDFFFFFF"));
        if(farm)FarmTheme.Apply(res);
        else if(AdventureTheme.Has(Theme))res["ActionTemplate"]=AdventureTheme.Buttons(Theme);
        else if(Special)res["ActionTemplate"]=GameThemes.Buttons(spire);
        else res["ActionTemplate"]=res[night?"NightButton":"DayButton"];
        res["LogPaper"]=farm?(Brush)res["PanelFill"]:Brushes.Transparent;
        res["LogEdge"]=farm?Ink("#A65524"):Brushes.Transparent;
        res["LogPadding"]=farm?new Thickness(9,2,9,2):new Thickness(0);
        res[SystemColors.WindowBrushKey]=res["ThemeFFFFFF"];
        res[SystemColors.WindowTextBrushKey]=res["Theme1D1D1F"];
        res[SystemColors.ControlTextBrushKey]=res["Theme1D1D1F"];
        res[SystemColors.ControlBrushKey]=res["ThemeE8EBF0"];
        foreach(Window window in Application.Current.Windows)Caption(window);
    }
    static void UpdateBackground(){
        var res=Application.Current.Resources;
        {

            var drawing=new DrawingGroup();
            using(var dc=drawing.Open()){
                dc.DrawRectangle(Brushes.Black,null,new Rect(0,0,1000,650));
                dc.PushOpacity(.52);
                dc.DrawImage((ImageSource)res["HollowCity"],new Rect(0,0,1000,650));
                dc.Pop();
                dc.DrawRectangle(new RadialGradientBrush(Color.FromArgb(18,70,75,110),Color.FromArgb(165,0,0,0)),null,new Rect(0,0,1000,650));
            }
            drawing.Freeze();
            var plain=new LinearGradientBrush(Parse("#06070C"),Parse("#131A29"),90);
            if(illustration==null&&AdventureTheme.Has(Theme))illustration=AdventureTheme.Art(Theme);
            if(illustration==null && !Night)illustration=Daylight(Scene);
            if(illustration==null)illustration=Theme=="stardew"?FarmTheme.LandscapeBrush:Special?GameThemes.Art(Theme,Scene):Scene=="素夜"?(Brush)plain:Scene=="幽雾"?Mist():Scene=="圣堡"?new DrawingBrush(drawing):AppWindow.Landscape(Scene);
            var processed=Process(illustration);
            res["HomeScene"]=processed;


            if(!Night){
                var daylight=new LinearGradientBrush(new GradientStopCollection{
                    new GradientStop(Parse("#FFF9EF"),0),new GradientStop(Parse("#F4F8FC"),.46),new GradientStop(Parse("#D3E5F2"),1)},70);
                if(Scene=="素夜"){res["Page"]=daylight;return;}
                var light=new DrawingGroup();
                using(var dc=light.Open()){
                    dc.DrawRectangle(processed,null,new Rect(0,0,1200,750));
                    daylight.Opacity=.18;
                    dc.DrawRectangle(daylight,null,new Rect(0,0,1200,750));
                }
                res["Page"]=new DrawingBrush(light);return;
            }
            if(Special){res["Page"]=processed;return;}
            if(Scene=="素夜"||Scene=="圣堡"||Scene=="幽雾")res["Page"]=processed;
            else{
                var dim=new DrawingGroup();
                using(var dc=dim.Open()){
                    dc.DrawRectangle(processed,null,new Rect(0,0,1200,750));
                    dc.DrawRectangle(new SolidColorBrush(Color.FromArgb(125,0,0,0)),null,new Rect(0,0,1200,750));
                }
                res["Page"]=new DrawingBrush(dim);
            }
        }
    }
    static Brush Daylight(string name){
        switch(name){
            case "杏白":return new LinearGradientBrush(Parse("#FFF9EE"),Parse("#EDD2B6"),65);
            case "晴空":return new LinearGradientBrush(Parse("#F5FCFF"),Parse("#ADD6F6"),110);
            case "薄荷":return new LinearGradientBrush(Parse("#FFFFF2"),Parse("#ABDFD0"),75);
            case "晚樱":return new LinearGradientBrush(Parse("#FFF6E9"),Parse("#EABCD2"),45);
            default:return Brushes.White;
        }
    }
    internal static void LoadProfile(VideoProfile v){
        Theme=AdventureTheme.Has(v.Theme)||v.Theme=="light"||v.Theme=="spire"||v.Theme=="noita"||v.Theme=="stardew"?v.Theme:"hollow";
        string scene=ThemeScenes.Resolve(Theme,v.Scene);
        if(Scene!=scene)illustration=null;
        Scene=scene;Frost=Math.Max(0,Math.Min(100,v.Frost));Blur=Math.Max(0,Math.Min(32,v.Blur));
        Brightness=Math.Max(30,Math.Min(130,v.Brightness));
        Apply(Theme!="light");
    }
}
