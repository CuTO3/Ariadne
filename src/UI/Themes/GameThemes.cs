using System;
using System.Windows;
using System.Windows.Media;
using System.Windows.Controls;
using System.Windows.Markup;

internal static class GameThemes {
    static Color C(string hex){return (Color)ColorConverter.ConvertFromString("#"+hex);}
    static Brush B(string hex){return new SolidColorBrush(C(hex));}
    static Brush Fade(string a,string b){return new LinearGradientBrush(C(a),C(b),90);}
    static string atlasId;
    static System.Windows.Media.Imaging.BitmapSource atlas;
    internal static Brush Art(string theme,string scene){
        if(theme=="spire" && scene=="焰冠港湾")
            return new ImageBrush(AppWindow.HomeImage("SpireHarbor")){Stretch=Stretch.UniformToFill,AlignmentX=AlignmentX.Right};
        int index=ThemeScenes.AtlasIndex(theme,scene);
        if(index<0)return null;
        string id=theme=="spire"?"SpireScenes":theme=="stardew"?"ValleyScenes":"NoitaScenes";
        if(atlasId!=id){
            atlas=(System.Windows.Media.Imaging.BitmapSource)AppWindow.HomeImage(id);
            atlasId=id;
        }
        int w=atlas.PixelWidth/2,h=atlas.PixelHeight/2;
        var crop=new System.Windows.Media.Imaging.CroppedBitmap(atlas,
            new Int32Rect(index%2*w+3,index/2*h+3,w-6,h-6));
        crop.Freeze();
        var brush=new ImageBrush(crop){Stretch=Stretch.UniformToFill};
        if(theme!="spire")RenderOptions.SetBitmapScalingMode(brush,BitmapScalingMode.NearestNeighbor);
        brush.Freeze();
        return brush;
    }
    public static ImageSource Title(bool spire){
        if(!spire)return NoitaTheme.Title;
        var group=new DrawingGroup();
        using(var d=group.Open()){
            var font=new Typeface(new FontFamily("Georgia"),FontStyles.Normal,FontWeights.Bold,FontStretches.Normal);
            var text=new FormattedText("Ariadne",System.Globalization.CultureInfo.InvariantCulture,FlowDirection.LeftToRight,font,94,Brushes.White,1.0);
            var shape=text.BuildGeometry(new Point(0,0));
            d.PushTransform(new TranslateTransform(2,6));d.DrawGeometry(B("091219"),new Pen(B("091219"),7),shape);d.Pop();
            d.DrawGeometry(Fade("FFF584","F2A621"),new Pen(B("181421"),2),shape);
            d.DrawGeometry(Fade("A2FFFF","27ACC1"),new Pen(B("132130"),3),Geometry.Parse("M178,118 L192,99 206,118 192,138Z"));
            d.DrawLine(new Pen(B("FEBF38"),3),new Point(64,118),new Point(173,118));
            d.DrawLine(new Pen(B("FEBF38"),3),new Point(211,118),new Point(320,118));
        }
        group.Freeze();return new DrawingImage(group);
    }
    public static ControlTemplate Buttons(bool spire){
        if(!spire)return NoitaTheme.Buttons;
        string border="Background='#ED253D48' CornerRadius='6' BorderThickness='2' BorderBrush='#51717C'";
        return (ControlTemplate)XamlReader.Parse(@"<ControlTemplate xmlns='http://schemas.microsoft.com/winfx/2006/xaml/presentation' xmlns:x='http://schemas.microsoft.com/winfx/2006/xaml' TargetType='Button'>
          <Border x:Name='box' "+border+@" Padding='6,3'>
          <StackPanel Orientation='Horizontal' HorizontalAlignment='Center' VerticalAlignment='Center' TextElement.Foreground='{TemplateBinding Foreground}' x:Name='row'>
          <Path Fill='#FFE27B' Visibility='Hidden' x:Name='a' Data='M0,0 L6,5 0,10Z' VerticalAlignment='Center'/>
          <ContentPresenter Margin='5,0' VerticalAlignment='Center'/>
          <Path Fill='#FFE27B' Visibility='Hidden' x:Name='b' Data='M6,0 L0,5 6,10Z' VerticalAlignment='Center'/>
          </StackPanel></Border><ControlTemplate.Triggers>"
          +Focus("IsMouseOver")+Focus("IsKeyboardFocused")+
          @"<Trigger Property='IsEnabled' Value='False'><Setter TargetName='box' Property='Opacity' Value='.42'/></Trigger>
          <Trigger Property='IsPressed' Value='True'><Setter TargetName='box' Property='Opacity' Value='.72'/></Trigger>
          </ControlTemplate.Triggers></ControlTemplate>");
    }
    static string Focus(string property){
        return "<Trigger Property='"+property+"' Value='True'><Setter TargetName='row' Property='TextElement.Foreground' Value='#FFE27B'/>"+
            "<Setter TargetName='box' Property='BorderBrush' Value='#67E3ED'/></Trigger>";
    }
}
