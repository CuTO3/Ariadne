using System.Windows;
using System.Windows.Controls;
using System.Windows.Markup;
using System.Windows.Media;
using System.Windows.Media.Effects;
using System.Windows.Media.Imaging;

internal static class NoitaTheme {
    static ImageSource title;
    static readonly System.Collections.Generic.Dictionary<string,Brush> scenes=new System.Collections.Generic.Dictionary<string,Brush>();
    static ControlTemplate actions;

    static ImageSource Raster(NoitaPixels p){
        var image=BitmapSource.Create(p.Width,p.Height,96,96,PixelFormats.Bgra32,null,p.Data,p.Width*4);
        image.Freeze();
        return image;
    }
    internal static ImageSource Title {get{return title??(title=Raster(NoitaPixels.Title()));}}
    internal static Brush Background(string name){
        Brush cached;
        if(scenes.TryGetValue(name,out cached))return cached;
        var scene=new ImageBrush(Raster(NoitaPixels.Landscape(name))){Stretch=Stretch.Fill};
        RenderOptions.SetBitmapScalingMode(scene,BitmapScalingMode.NearestNeighbor);
        scene.Freeze();
        scenes[name]=scene;
        return scene;
    }

    // These resources also drive controls already on screen when a game or
    // theme changes. Always restore the original values on the way out.
    internal static void SetMetrics(ResourceDictionary res,bool active){
        res["ScenerySampling"]=active?BitmapScalingMode.NearestNeighbor:BitmapScalingMode.Unspecified;
        res["HomeTypeSize"]=active?24.0:22.0;
        res["HomeRowHeight"]=active?36.0:45.0;
        res["HomeTitleWidth"]=active?375.0:420.0;
        res["HomeTitleHeight"]=active?99.0:146.0;
        res["SwitchGameCaption"]=active?"切换游戏  ▸":"切换游戏  ›";
        res["LibraryPill"]=new CornerRadius(active?0:16);
        res["OptionPointer"]=active?Geometry.Parse("M0,8 H4 V6 H8 V4 H12 V2 H16 V0 H20 V4 H16 V6 H14 V8 H12 V10 H14 V12 H16 V14 H20 V18 H16 V16 H12 V14 H8 V12 H4 V10 H0 Z"):OptionHover.Leaf;
        res["OptionPointerInk"]=active?new SolidColorBrush(Color.FromRgb(255,211,117)):res["Theme1D1D1F"];
        res["SettingsTitleInk"]=active?new SolidColorBrush(Color.FromRgb(255,205,115)):res["Theme1D1D1F"];
        res["SettingsWeight"]=active?FontWeights.Normal:FontWeights.SemiBold;
        if(active){
            var shadow=new DropShadowEffect{BlurRadius=0,ShadowDepth=2,Direction=270,Color=Color.FromRgb(10,8,20)};
            shadow.Freeze();
            res["SettingsShadow"]=shadow;
        }else res.Remove("SettingsShadow");
    }

    internal static ControlTemplate Buttons {
        get{
            if(actions!=null)return actions;
            actions=(ControlTemplate)XamlReader.Parse(@"
<ControlTemplate xmlns='http://schemas.microsoft.com/winfx/2006/xaml/presentation' xmlns:x='http://schemas.microsoft.com/winfx/2006/xaml' TargetType='Button'>
 <Border x:Name='hit' Background='Transparent' Padding='2,2' SnapsToDevicePixels='True'>
  <StackPanel x:Name='label' Orientation='Horizontal' HorizontalAlignment='Center' VerticalAlignment='Center'
              TextElement.Foreground='{TemplateBinding Foreground}' TextOptions.TextFormattingMode='Display'>
   <StackPanel.Effect><DropShadowEffect Color='#0A0814' ShadowDepth='2' Direction='270' BlurRadius='0'/></StackPanel.Effect>
   <Path x:Name='left' Visibility='Hidden' Fill='#FFC565' VerticalAlignment='Center' Data='M0,0 H3 V2 H6 V4 H9 V7 H6 V9 H3 V11 H0 V8 H3 V6 H5 V5 H3 V3 H0 Z'/>
   <ContentPresenter Margin='6,0' VerticalAlignment='Center'/>
   <Path x:Name='right' Visibility='Hidden' Fill='#FFC565' VerticalAlignment='Center' Data='M9,0 H6 V2 H3 V4 H0 V7 H3 V9 H6 V11 H9 V8 H6 V6 H4 V5 H6 V3 H9 Z'/>
  </StackPanel>
 </Border>
 <ControlTemplate.Triggers>
  <Trigger Property='IsKeyboardFocused' Value='True'>
   <Setter TargetName='label' Property='TextElement.Foreground' Value='#FFE49F'/>
   <Setter TargetName='left' Property='Visibility' Value='Visible'/>
  </Trigger>
  <Trigger Property='IsMouseOver' Value='True'>
   <Setter TargetName='label' Property='TextElement.Foreground' Value='#FFE49F'/>
   <Setter TargetName='left' Property='Visibility' Value='Visible'/>
   <Setter TargetName='right' Property='Visibility' Value='Visible'/>
  </Trigger>
  <Trigger Property='IsPressed' Value='True'><Setter TargetName='label' Property='TextElement.Foreground' Value='#FF9A5B'/></Trigger>
  <Trigger Property='IsEnabled' Value='False'><Setter TargetName='hit' Property='Opacity' Value='.46'/></Trigger>
 </ControlTemplate.Triggers>
</ControlTemplate>");
            return actions;
        }
    }
}
