using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Markup;
using System.Windows.Media;
using System.Windows.Media.Imaging;

internal static class FarmTheme {
    internal static string ColorFor(string key){
        switch(key){
            case "#08080D":return "#FFE7A7";
            case "#101117":return "#FFE7A6";
            case "#202129":return "#F7CC80";
            case "#2F3037":return "#FED78D";
            case "#39383C":return "#F3B967";
            case "#494953":return "#914B29";
            case "#7C7B82":return "#A7582B";
            case "#F5F1E7":return "#472014";
            case "#C5C3C6":return "#733E20";
            case "#FFF6E2":return "#8D300E";
            case "#4B4851":return "#477132";
            case "#FFB0AC":return "#992417";
            case "#462632":return "#FFBB90";
            case "#8EE0CC":return "#33581C";
            default:return key;
        }
    }
    static readonly ImageSource sign=Sign();
    static readonly Brush sky=Landscape();
    static readonly Brush paper=new LinearGradientBrush(Color.FromRgb(255,236,177),Color.FromRgb(255,214,135),90);
    internal static Brush LandscapeBrush {
        get{
            if(Appearance.Theme!="stardew")return sky;
            ImageSource scene;
            switch(Appearance.Scene){
                case "朝霞牧场":case "黄昏牧场":case "雨天牧场":case "繁星牧场":return Landscape(Appearance.Scene);
                case "乡间小路":scene=ValleyArt.Sprite("Intro",0,256,240,100);break;
                default:return GameThemes.Art("stardew",Appearance.Scene)??sky;

            }
            if(scene==null)return sky;
            var brush=new ImageBrush(scene){Stretch=Stretch.UniformToFill};
            brush.Freeze();return brush;
        }
    }
    internal static void Apply(ResourceDictionary r){
        r["PanelFill"]=paper;
        r["PanelEdge"]=new Thickness(4);
        r["PanelRadius"]=new CornerRadius(3);
        r["LibraryPill"]=new CornerRadius(3);
        r["SettingsFill"]=paper;
        r["SettingsEdge"]=new Thickness(4);
        r["SettingsWeight"]=FontWeights.Normal;
        r["SettingsTitleInk"]=r["Theme1D1D1F"];
        r.Remove("SettingsShadow");
        r["OptionPointerInk"]=r["Theme0854AF"];
        r["PrimaryFill"]=r["Theme007AFF"];
        r["SecondaryFill"]=r["ThemeE8EBF0"];
        r["HomeTitleWidth"]=438.0;
        r["HomeTitleHeight"]=150.0;
        r["HomeRowHeight"]=45.0;
        r["TitleArt"]=sign;
        r["ActionTemplate"]=buttons;
    }
    internal static readonly ControlTemplate buttons=(ControlTemplate)XamlReader.Parse(@"
<ControlTemplate xmlns='http://schemas.microsoft.com/winfx/2006/xaml/presentation' xmlns:x='http://schemas.microsoft.com/winfx/2006/xaml' TargetType='Button'>
 <Grid Background='Transparent' SnapsToDevicePixels='True'>
  <Border x:Name='edge' Margin='2,0' Background='#6B341C'/>
  <Border Margin='0,2' Background='#6B341C'/>
  <Border x:Name='face' Margin='2' Background='{TemplateBinding Background}' BorderBrush='#AC5925' BorderThickness='1,1,1,3'>
   <Border BorderThickness='2,2,0,0' BorderBrush='#67FFFAC4'/>
  </Border>
  <Border x:Name='glow' Margin='3,3,3,5' Background='#42FFF089' Visibility='Collapsed'/>
  <Border Padding='8,5,8,7'><ContentPresenter VerticalAlignment='Center' HorizontalAlignment='Center' RecognizesAccessKey='True'/></Border>
 </Grid>
 <ControlTemplate.Triggers>
  <Trigger Property='IsMouseOver' Value='True'><Setter TargetName='glow' Property='Visibility' Value='Visible'/></Trigger>
  <Trigger Property='IsKeyboardFocused' Value='True'><Setter TargetName='face' Property='BorderBrush' Value='#FFF9BE'/></Trigger>
  <Trigger Property='Tag' Value='ActiveScope'><Setter TargetName='face' Property='BorderBrush' Value='#BE501A'/></Trigger>
  <Trigger Property='IsPressed' Value='True'><Setter TargetName='face' Property='Margin' Value='2,4,2,2'/></Trigger>
  <Trigger Property='IsEnabled' Value='False'><Setter Property='Opacity' Value='.62'/></Trigger>
 </ControlTemplate.Triggers>
</ControlTemplate>");
    // Small Ariadne plaque, also used when the local game art is unavailable.
    sealed class Pixels {
        readonly int width,height;
        readonly uint[] data;
        internal Pixels(int w,int h){width=w;height=h;data=new uint[w*h];}
        internal void Box(int x,int y,int w,int h,int c){
            for(int j=Math.Max(y,0);j<Math.Min(y+h,height);j++)
                for(int i=Math.Max(x,0);i<Math.Min(x+w,width);i++)data[j*width+i]=0xFF000000u|(uint)c;
        }
        internal void Oval(int x,int y,int rx,int ry,int color){
            for(int j=-ry;j<=ry;j++){
                int a=(int)(rx*Math.Sqrt(1-j*j/(double)(ry*ry)));
                Box(x-a,y+j,a*2+1,1,color);
            }
        }
        internal ImageSource Bitmap(){
            var image=BitmapSource.Create(width,height,96,96,PixelFormats.Bgra32,null,data,width*4);
            image.Freeze();return image;
        }
    }
    static ImageSource Sign(){
        var p=new Pixels(146,50);
        const int oak=0x592712;
        var rng=new Random(12);
        for(int i=0;i<3;i++){
            int y=5+i*13,x=i==1?3:5,w=146-x*2;
            p.Box(x+1,y-1,w-2,17,oak);
            p.Box(x,y,w,15,oak);
            p.Box(x+1,y+1,w-2,12,0xBD6226);
            p.Box(x+2,y+1,w-4,10,0xEEA243);
            p.Box(x+2,y+1,w-4,1,0xFFDF70);
            for(int j=0;j<28;j++)p.Box(rng.Next(x+3,129),y+rng.Next(3,11),rng.Next(2,11),1,j%2==0?0xDE8531:0xFABC53);
            foreach(int pin in new[]{x+5,140-x}){
                p.Box(pin-1,y+5,3,4,oak);p.Box(pin-1,y+5,2,2,0xFFC568);
            }
        }
        string[] letters={"0E11111F111111","1E11111E141211","1F04040404041F","0E11111F111111","1E11111111111E","11191915131311","1F10101E10101F"};
        for(int layer=0;layer<2;layer++)for(int i=0;i<letters.Length;i++)for(int y=0;y<7;y++){
            int bits=Convert.ToInt32(letters[i].Substring(y*2,2),16);
            for(int x=0;x<5;x++)if((bits&(16>>x))!=0){
                int a=12+18*i+3*x,b=14+y*3;
                if(layer==0)p.Box(a-1,b-1,5,6,oak);
                else p.Box(a,b,3,3,y<3?0xFFF4A1:0xFFD352);
            }
        }
        foreach(int x in new[]{11,126}){
            p.Oval(x,5,6,3,0x385623);p.Oval(x-1,4,4,2,0x83BD36);p.Box(x-4,3,4,1,0xC5E85E);
            p.Oval(x+7,3,4,3,0x385623);p.Oval(x+7,2,3,2,0x9AD941);
            p.Oval(x+4,7,3,3,oak);p.Oval(x+4,6,2,2,0xE84A27);p.Box(x+3,5,1,1,0xFFCA89);
        }
        return p.Bitmap();
    }
    static Brush Landscape(string weather=null){
        var scene=new DrawingGroup();
        using(var dc=scene.Open()){
            var bounds=new Rect(0,0,512,320);
            dc.PushClip(new RectangleGeometry(bounds));
            dc.DrawRectangle(new LinearGradientBrush(new GradientStopCollection{
                new GradientStop(Color.FromRgb(14,117,246),0),
                new GradientStop(Color.FromRgb(77,184,255),.42),
                new GradientStop(Color.FromRgb(174,233,255),.71),
                new GradientStop(Color.FromRgb(74,159,77),1)},90),null,bounds);
            var random=new Random(186);
            bool night=weather=="繁星牧场", rain=weather=="雨天牧场";
            if(weather!=null){
                Color upper=night?Color.FromRgb(16,16,67):rain?Color.FromRgb(64,101,144):
                    weather=="朝霞牧场"?Color.FromRgb(92,156,238):Color.FromRgb(91,54,147);
                Color lower=night?Color.FromRgb(97,98,186):rain?Color.FromRgb(182,207,215):
                    weather=="朝霞牧场"?Color.FromRgb(255,222,162):Color.FromRgb(255,131,72);
                dc.DrawRectangle(new LinearGradientBrush(upper,lower,90),null,bounds);
                if(night)for(int i=0;i<235;i++)dc.DrawRectangle(Brushes.White,null,new Rect(random.Next(512),random.Next(195),1,1));
            }
            var cloud=ValleyArt.Sprite("Clouds",0,0,512,335);
            dc.DrawImage(cloud,new Rect(-132,83,302,198));
            dc.DrawImage(cloud,new Rect(339,64,330,216));
            dc.DrawImage(ValleyArt.Sprite("Clouds",0,470,150,68),new Rect(57,39,75,34));
            dc.DrawImage(ValleyArt.Sprite("Clouds",151,446,126,58),new Rect(380,24,84,39));
            dc.DrawImage(ValleyArt.Sprite("Clouds",410,465,65,39),new Rect(156,173,65,39));
            dc.DrawImage(ValleyArt.Sprite("Cursors",0,737,639,148),new Rect(-64,172,640,148));
            var trees=ValleyArt.Sprite("treestrip",0,0,256,64);
            dc.DrawImage(trees,new Rect(-135,236,344,86));
            dc.DrawImage(trees,new Rect(198,252,288,72));
            dc.DrawImage(trees,new Rect(414,228,384,96));
            dc.DrawImage(ValleyArt.Sprite("Clouds",0,544,512,151),new Rect(0,169,512,151));
            if(weather!=null){
                Color tint=night?Color.FromArgb(185,19,17,84):rain?Color.FromArgb(100,44,67,87):
                    weather=="朝霞牧场"?Color.FromArgb(50,255,196,125):Color.FromArgb(110,157,52,73);
                dc.DrawRectangle(new LinearGradientBrush(Colors.Transparent,tint,90),null,bounds);
                if(rain){
                    var drop=new SolidColorBrush(Color.FromArgb(137,190,225,248));
                    for(int i=0;i<380;i++){
                        int x=random.Next(512),y=random.Next(320);
                        dc.DrawRectangle(drop,null,new Rect(x,y,1,3));
                        dc.DrawRectangle(drop,null,new Rect(x-1,y+3,1,3));
                    }
                }
            }
            dc.Pop();
        }
        var result=new DrawingBrush(scene){Stretch=Stretch.Fill};result.Freeze();return result;
    }
    static Brush MenuFace(int index,bool hot){
        int x=index*74,y=hot?245:187;
        var board=ValleyArt.Sprite("TitleButtons",x,y,74,58);
        if(board==null)return paper;
        var face=new DrawingGroup();
        using(var dc=face.Open()){
            dc.DrawImage(board,new Rect(0,0,74,58));
            // Preserve the frame and lower illustration, replacing only the English label.
            dc.DrawImage(ValleyArt.Sprite("TitleButtons",x+30,y+9,10,2),new Rect(7,10,60,25));
        }
        var brush=new DrawingBrush(face);brush.Freeze();return brush;
    }
    internal static FrameworkElement Home(params Action[] commands){
        var layout=new StackPanel{Width=780};
        RenderOptions.SetBitmapScalingMode(layout,BitmapScalingMode.NearestNeighbor);
        var title=ValleyArt.Sprite("TitleButtons",0,0,400,187);
        layout.Children.Add(new Image{Source=title??sign,Height=271,Stretch=Stretch.Uniform});
        if(title!=null)layout.Children.Add(new Image{Source=sign,Height=57,Margin=new Thickness(0,-10,0,0)});
        var row=new StackPanel{Orientation=Orientation.Horizontal,HorizontalAlignment=HorizontalAlignment.Center,Margin=new Thickness(0,122,0,0)};
        layout.Children.Add(row);
        var names=new[]{"存档库","设置","教程","退出"};
        var template=(ControlTemplate)XamlReader.Parse(@"<ControlTemplate xmlns='http://schemas.microsoft.com/winfx/2006/xaml/presentation' TargetType='Button'>
            <Border Background='{TemplateBinding Background}'><ContentPresenter HorizontalAlignment='Center' VerticalAlignment='Top' Margin='0,25,0,0'/></Border>
            </ControlTemplate>");
        for(int i=0;i<names.Length;i++){
            var normal=MenuFace(i,false);var hot=MenuFace(i,true);
            var item=new Button{Content=names[i],Template=template,Background=normal,Width=148,Height=116,Margin=new Thickness(6,0,6,0),
                Foreground=new SolidColorBrush(Color.FromRgb(156,54,34)),FontFamily=new FontFamily("Microsoft YaHei"),
                FontSize=26,FontWeight=FontWeights.Bold,Cursor=System.Windows.Input.Cursors.Hand,FocusVisualStyle=null};
            Action update=()=>item.Background=item.IsMouseOver||item.IsKeyboardFocused?hot:normal;
            item.MouseEnter+=(s,e)=>update();item.MouseLeave+=(s,e)=>update();
            item.IsKeyboardFocusedChanged+=(s,e)=>update();
            var run=commands[i];item.Click+=(s,e)=>run();row.Children.Add(item);
        }
        return new Viewbox{Child=layout,Tag=row,Margin=new Thickness(24,50,24,44)};
    }
}
