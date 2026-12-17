using System;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Input;

public partial class AppWindow {
    Grid landing;
    Action resumeWindows;
    static string StartupFile {get{return AppPaths.Startup;}}
    bool SkipHome {get{return skipHome;}}
    internal static ImageSource HomeImage(string id){
        using(var stream=typeof(AppWindow).Assembly.GetManifestResourceStream(id)){
            var frame=BitmapFrame.Create(stream,BitmapCreateOptions.None,BitmapCacheOption.OnLoad);
            frame.Freeze();return frame;
        }
    }
    internal static Brush Landscape(string name){
        var scene=new DrawingGroup();
        using(var dc=scene.Open()){
            var screen=new Rect(0,0,1200,750);
            dc.DrawRectangle(new LinearGradientBrush(Color.FromRgb(3,5,12),Color.FromRgb(11,17,31),90),null,screen);
            var light=new RadialGradientBrush((Color)ColorConverter.ConvertFromString(name=="钢铁"?"#605960":name=="畸芽"?"#30514E":name=="虚空"?"#363859":"#28505A"),Color.FromArgb(0,0,0,0)){
                Center=new Point(.61,1.07),GradientOrigin=new Point(.61,1.07),RadiusX=.6,RadiusY=.68};
            dc.DrawRectangle(light,null,screen);
            if(name=="海湾"){dc.PushOpacity(.36);dc.DrawImage(HomeImage("BayBack"),new Rect(657,-185,620,690));dc.Pop();}
            var random=new Random(44);
            for(int i=0;i<280;i++){
                double x=random.NextDouble()*1200,y=random.NextDouble()*750;
                if(x>380&&x<820&&y>100&&y<660)continue;
                double size=.35+random.NextDouble()*1.65;
                var ink=new SolidColorBrush(Color.FromArgb((byte)random.Next(29,119),212,221,233));
                dc.DrawEllipse(ink,null,new Point(x,y),size,size);
                if(i%4==0)dc.DrawEllipse(new RadialGradientBrush(Color.FromArgb(54,208,220,246),Colors.Transparent),null,new Point(x,y),size*4,size*4);
            }
            if(name=="海湾"){
            dc.DrawImage(HomeImage("BayPin"),new Rect(844,363,49,330));
            dc.DrawImage(HomeImage("BayNeedle"),new Rect(916,133,127,575));
            dc.DrawImage(HomeImage("BayReef"),new Rect(703,606,586,283));
            }else using(var stream=typeof(AppWindow).Assembly.GetManifestResourceStream("Scenes"))
            using(var archive=new System.IO.Compression.ZipArchive(stream,System.IO.Compression.ZipArchiveMode.Read)){
                Action<string,double,double,double,double> draw=(id,x,y,height,alpha)=>{
                    using(var input=archive.GetEntry(id+".png").Open())
                    using(var buf=new MemoryStream()){
                        input.CopyTo(buf);buf.Position=0;
                        var frame=BitmapFrame.Create(buf,BitmapCreateOptions.None,BitmapCacheOption.OnLoad);frame.Freeze();
                        dc.PushOpacity(alpha);
                        // Fade the cut end of the left vine, keeping the silhouette of the needles intact.
                        bool feather=id=="Curse_FG2";
                        bool distant=id.StartsWith("SS_")||id.StartsWith("Abyss_");
                        if(distant){
                            var stops=new GradientStopCollection{
                                new GradientStop(Colors.Transparent,0),new GradientStop(Colors.White,.16),
                                new GradientStop(Colors.White,.8),new GradientStop(Colors.Transparent,1)};
                            dc.PushOpacityMask(new LinearGradientBrush(stops,0));
                            dc.PushOpacityMask(new LinearGradientBrush(stops,90));
                        }
                        if(id=="Curse_BG")dc.PushOpacityMask(new LinearGradientBrush(new GradientStopCollection{
                            new GradientStop(Colors.White,0),new GradientStop(Colors.White,.37),
                            new GradientStop(Colors.Transparent,.56)},90));
                        if(feather)dc.PushOpacityMask(new LinearGradientBrush(new GradientStopCollection{
                            new GradientStop(Colors.White,0),new GradientStop(Colors.White,.49),
                            new GradientStop(Color.FromArgb(220,255,255,255),.61),
                            new GradientStop(Color.FromArgb(65,255,255,255),.83),
                            new GradientStop(Colors.Transparent,1)},0));
                        dc.DrawImage(frame,new Rect(x,y,height*frame.PixelWidth/frame.PixelHeight,height));
                        if(feather||id=="Curse_BG")dc.Pop();
                        if(distant){dc.Pop();dc.Pop();}
                        dc.Pop();
                    }
                };
                if(name=="虚空"){
                    draw("Abyss_BG_Far",320,310,450,.9);draw("Abyss_FOG",110,5,410,.21);
                    draw("Curse_dark_pin",842,338,340,1);draw("Curse_dark_needle",919,126,580,1);
                    draw("Abyss_Needle_Vine",912,185,506,.97);draw("Abyss_Pin_Vine",850,434,255,1);
                    draw("Abyss_MID",537,577,202,1);
                }else if(name=="畸芽"){
                    draw("Curse_BG",624,-64,878,.92);draw("Curse_FG2",-256,76,785,.78);
                    draw("Curse_dark_pin",849,351,322,1);draw("Curse_dark_needle",907,104,598,1);
                    draw("Curse_MID",594,413,417,.97);draw("Curse_FG3",935,335,590,1);
                }else{
                    draw("SS_BG",470,280,606,.42);draw("SS_MID_BG",0,590,172,.8);
                    draw("Hornet_title_screen_boneforest_0002_lace_pin",837,338,355,1);
                    draw("Hornet_title_screen_boneforest_0003_hornet_needle",912,106,589,1);
                    draw("SS_MID",481,560,210,1);
                }
            }
            var shade=new RadialGradientBrush{RadiusX=.69,RadiusY=.69,GradientStops=new GradientStopCollection{
                new GradientStop(Color.FromArgb(0,0,0,0),.46),
                new GradientStop(Color.FromArgb(52,1,3,9),.77),new GradientStop(Color.FromArgb(160,1,3,9),1)}};
            dc.DrawRectangle(shade,null,screen);
        }
        scene.ClipGeometry=new RectangleGeometry(new Rect(0,0,1200,750));scene.Freeze();
        return new DrawingBrush(scene){ViewboxUnits=BrushMappingMode.Absolute,Viewbox=new Rect(0,0,1200,750),Stretch=Stretch.Fill};
    }
    void SetupLanding(){
        var controls=(StackPanel)body.FindName("WindowActions");
        var header=(Panel)controls.Parent;header.Children.Remove(controls);
        header.Margin=new Thickness(0,0,124,18);
        controls.Margin=new Thickness(0,5,-4,0);controls.HorizontalAlignment=HorizontalAlignment.Right;controls.VerticalAlignment=VerticalAlignment.Top;
        Panel.SetZIndex(controls,11);body.Children.Add(controls);
        var holder=new Grid{Margin=new Thickness(-28,-20,-28,-20)};
        Grid.SetRowSpan(holder,4);Panel.SetZIndex(holder,10);body.Children.Add(holder);
        landing=holder;
        landing.SetResourceReference(BackgroundProperty,"Page");
        var sea=new Border{IsHitTestVisible=false};sea.SetResourceReference(Border.BackgroundProperty,"HomeScene");
        sea.SetResourceReference(RenderOptions.BitmapScalingModeProperty,"ScenerySampling");
        sea.SetResourceReference(VisibilityProperty,"DarkArt");landing.Children.Add(sea);
        var center=new StackPanel{Width=530,HorizontalAlignment=HorizontalAlignment.Center,VerticalAlignment=VerticalAlignment.Center};
        var logo=new StackPanel{Margin=new Thickness(0,0,0,34)};
        var top=new Image{Source=HomeImage("BayTop"),Height=52};
        var bottom=new Image{Source=HomeImage("BayBottom"),Height=42};
        foreach(var img in new[]{top,bottom})img.SetResourceReference(VisibilityProperty,"NightOnly");
        center.SetResourceReference(MarginProperty,"TitleShift");
        var gameArt=new Image{Margin=new Thickness(0,0,0,48)};
        gameArt.SetResourceReference(RenderOptions.BitmapScalingModeProperty,"ScenerySampling");
        gameArt.SetResourceReference(WidthProperty,"HomeTitleWidth");
        gameArt.SetResourceReference(HeightProperty,"HomeTitleHeight");
        gameArt.SetResourceReference(Image.SourceProperty,"TitleArt");
        gameArt.SetResourceReference(VisibilityProperty,"GameTitleArt");
        center.Children.Add(gameArt);
        logo.SetResourceReference(VisibilityProperty,"ClassicTitle");
        logo.Children.Add(top);
        logo.Children.Add(new TextBlock{Text="归   线",FontSize=33,HorizontalAlignment=HorizontalAlignment.Center});
        logo.Children.Add(new TextBlock{Text="ARIADNE",FontSize=93,HorizontalAlignment=HorizontalAlignment.Center});
        logo.Children.Add(bottom);
        logo.Effect=new System.Windows.Media.Effects.DropShadowEffect{ShadowDepth=0,BlurRadius=16,Opacity=.48,Color=Colors.LightSteelBlue};
        center.Children.Add(logo);
        Action<string,Action> add=(text,action)=>{
            var b=Button(text,false,action);b.Width=214;
            b.SetResourceReference(FontSizeProperty,"HomeTypeSize");
            b.SetResourceReference(HeightProperty,"HomeRowHeight");
            b.Margin=new Thickness(0,4,0,4);
            center.Children.Add(b);
        };
        add("进入存档库",()=>ShowLanding(false));add("设置",GlobalSettings);add("使用教程",ShowGuide);add("退出",Close);
        var standard=new Viewbox{Child=center,StretchDirection=StretchDirection.DownOnly,Margin=new Thickness(0,64,0,38)};
        standard.SetResourceReference(VisibilityProperty,"StandardHome");landing.Children.Add(standard);
        var farmMenu=FarmTheme.Home(()=>ShowLanding(false),GlobalSettings,ShowGuide,Close);
        farmMenu.SetResourceReference(VisibilityProperty,"FarmHome");landing.Children.Add(farmMenu);
        var home=(Button)body.FindName("HomeLink");home.Click+=(s,e)=>ShowLanding(true);
        PreviewKeyDown+=(s,e)=>{
            if(settings!=null||landing.Visibility!=Visibility.Visible)return;
            if(farmMenu.IsVisible){
                if(e.Key==Key.Left||e.Key==Key.Right||e.Key==Key.Up||e.Key==Key.Down){
                    bool back=e.Key==Key.Left||e.Key==Key.Up;
                    var buttons=(StackPanel)farmMenu.Tag;
                    int index=buttons.Children.IndexOf(Keyboard.FocusedElement as UIElement);
                    int count=buttons.Children.Count;
                    buttons.Children[index<0?(back?count-1:0):(index+count+(back?-1:1))%count].Focus();
                    e.Handled=true;
                }
                return;
            }
            if(e.Key==Key.Up||e.Key==Key.Down){
                int index=Keyboard.FocusedElement is UIElement?center.Children.IndexOf((UIElement)Keyboard.FocusedElement):0;
                int next=index+(e.Key==Key.Up?-1:1);
                if(next<2)next=index<2&&e.Key==Key.Down?2:center.Children.Count-1;
                if(next>=center.Children.Count)next=2;
                center.Children[next].Focus();e.Handled=true;
            }
        };
        landing.Focusable=true;landing.FocusVisualStyle=null;
        Loaded+=(s,e)=>{if(landing.Visibility==Visibility.Visible)landing.Focus();else RestoreTools();};
    }
    void RestoreTools(){
        var restore=resumeWindows;resumeWindows=null;
        if(restore!=null)restore();
    }
    void ShowLanding(bool show){
        Transitions.Before(this);
        landing.Visibility=show?Visibility.Visible:Visibility.Collapsed;
        foreach(UIElement child in body.Children)if(child!=landing&&child!=body.FindName("WindowActions"))
            {child.Opacity=show?0:1;child.IsEnabled=!show;}
        AllowDrop=!show;
        if(!IsLoaded)return;
        if(show)landing.Focus();else{slotList.Focus();RestoreTools();}
    }
}
