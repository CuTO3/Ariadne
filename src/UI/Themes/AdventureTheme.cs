using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Markup;
using System.Globalization;

internal static class AdventureTheme {
    static readonly string[] ids={"hollowknight","cultist","celeste","blasphemous","undertale","deltarune"};
    static readonly string[] palettes={
        "0D1726 0C1521 E1F3FF 9FBBD4 B3EAFF 446383 20374C 294964 99E5D3 759AB5 182A40",
        "201820 171319 F6E8CB C5ADA4 E8BD79 856141 392332 582A3B B1D4B2 B89361 431E2F",
        "211B40 181632 FFF6FF CABFE8 FFB9D9 725D9F 38315C 64466F 84EEE6 B590CC 312753",
        "1D1119 140F15 FAE8C9 CDAAA0 F2C281 895142 3B1F26 642632 F3C97A B77857 3F2024",
        "060606 000000 FFFFFF DADADA FFFF36 E8E8E8 242424 43251A FFFF36 FFFFFF 141414",
        "100D26 07071A F3F2FF BCB7E2 7BF6F8 8976C7 332765 533590 FFF66A C395FC 27204E"
    };
    internal static bool Has(string id){return Array.IndexOf(ids,id)>=0;}
    internal static string Palette(string id){return palettes[Array.IndexOf(ids,id)];}
    internal static string ColorFor(string id,string key){
        var p=Palette(id).Split();
        switch(key){
            case "#08080D":return "#"+p[1];
            case "#101117":return "#"+p[0];
            case "#202129":return "#"+p[10];
            case "#2F3037":return "#"+p[6];
            case "#39383C":case "#4B4851":return "#"+p[7];
            case "#494953":return "#"+p[5];
            case "#F5F1E7":return "#"+p[2];
            case "#C5C3C6":return "#"+p[3];
            case "#FFF6E2":return "#"+p[4];
            case "#8EE0CC":return "#"+p[8];
            default:return key;
        }
    }
    static Brush B(string hex){return AppWindow.Brush("#"+hex);}
    static FontFamily Face(string id){
        switch(id){
            case "celeste":return NoitaTypography.Summit.Value;
            case "undertale":return NoitaTypography.Mercy.Value;
            case "deltarune":return NoitaTypography.Rune.Value;
            case "blasphemous":return NoitaTypography.Thorn.Value;
            case "cultist":return new FontFamily("Palatino Linotype, KaiTi, SimSun");
            default:return new FontFamily("Georgia, FangSong, SimSun");
        }
    }
    internal static void Style(ResourceDictionary r,string id){
        int i=Array.IndexOf(ids,id);
        var p=Palette(id).Split();
        r["BodyFont"]=r["Heading"]=Face(id);
        r["TitleShift"]=new Thickness(0);
        r["SettingsTitleInk"]=r["OptionPointerInk"]=B(p[4]);
        r["SettingsWeight"]=FontWeights.Normal;
        r["PanelFill"]=r["SettingsFill"]=B("EA"+p[0]);
        r["PanelEdge"]=r["SettingsEdge"]=new Thickness(i>=4?2:1);
        r["LibraryPill"]=r["PanelRadius"]=new CornerRadius(i==2?12:i==0?6:0);
        r["HomeTitleWidth"]=434.0;r["HomeTitleHeight"]=116.0;
        r["HomeRowHeight"]=45.0;r["HomeTypeSize"]=22.0;
        r["ScenerySampling"]=i>=2?BitmapScalingMode.NearestNeighbor:BitmapScalingMode.HighQuality;
        r["TitleArt"]=Title(id,p,i);
    }
    static ImageSource Title(string id,string[] p,int i){
        var drawing=new DrawingGroup();
        using(var dc=drawing.Open()){
            var font=new Typeface(Face(id),FontStyles.Normal,i==2?FontWeights.Bold:FontWeights.Normal,FontStretches.Normal);
            var text=new FormattedText(i==1?"A R I A D N E":i==2?"Ariadne":"ARIADNE",CultureInfo.InvariantCulture,FlowDirection.LeftToRight,font,90,B(p[2]),1);
            var shape=text.BuildGeometry(new Point(0,0));
            dc.PushTransform(new TranslateTransform(0,5));
            dc.DrawGeometry(B(i==2?"982755":i==5?"8331AB":"090610"),new Pen(B("0B0716"),6),shape);dc.Pop();
            dc.DrawGeometry(i==4?(Brush)Brushes.White:new LinearGradientBrush(Colors.White,((SolidColorBrush)B(p[4])).Color,90),null,shape);
            double x=text.Width/2,y=shape.Bounds.Bottom+24;
            if(i==4||i==5){
                dc.PushTransform(new TranslateTransform(x-14,y-8));
                dc.DrawGeometry(B(i==4?"FF2323":"75FFFF"),null,Geometry.Parse("M0,4H4V0H12V4H16V0H24V4H28V12H24V16H20V20H16V24H12V20H8V16H4V12H0Z"));dc.Pop();
            }else{
                var line=new Pen(B(p[4]),2);
                dc.DrawLine(line,new Point(x*.25,y),new Point(x-20,y));
                dc.DrawLine(line,new Point(x+20,y),new Point(x*1.75,y));
                dc.PushTransform(new TranslateTransform(x,y));
                dc.DrawGeometry(B(p[4]),null,Geometry.Parse(i==2?"M-16,6L-5,-9L0,0L6,-6L15,6Z":"M0,-12L7,0L0,12L-7,0Z"));dc.Pop();
            }
        }
        drawing.Freeze();return new DrawingImage(drawing);
    }
    internal static Brush Art(string id){
        int i=Array.IndexOf(ids,id);
        if(i<4){
            var sheet=(BitmapSource)AppWindow.HomeImage("AdventureScenes");
            int w=sheet.PixelWidth/2,h=sheet.PixelHeight/2;
            var crop=new CroppedBitmap(sheet,new Int32Rect(i%2*w+3,i/2*h+3,w-6,h-6));
            crop.Freeze();return new ImageBrush(crop){Stretch=Stretch.UniformToFill};
        }
        var scene=new DrawingGroup();
        var bounds=new Rect(0,0,960,600);
        using(var dc=scene.Open()){
            dc.DrawRectangle(i==4?Brushes.Black:B("080623"),null,bounds);
            var rng=new Random(31);
            if(i==5){
                dc.DrawEllipse(new RadialGradientBrush(Color.FromRgb(72,28,130),Colors.Transparent),null,new Point(480,487),610,440);
                var pen=new Pen(B("493988"),2);
                for(int x=-20;x<=20;x++)dc.DrawLine(pen,new Point(480+x*15,457),new Point(480+x*110,600));
                foreach(int y in new[]{457,462,470,482,500,528,569})dc.DrawLine(pen,new Point(0,y),new Point(960,y));
            }
            for(int k=0;k<105;k++){
                int x=rng.Next(960),y=rng.Next(460);
                if(Math.Abs(x-480)<242)continue;
                var ink=B(i==4?"81796A":"B29BFF");
                dc.DrawRectangle(ink,null,new Rect(x,y,2,2));
                if(k%6==0){dc.DrawRectangle(ink,null,new Rect(x-3,y,8,2));dc.DrawRectangle(ink,null,new Rect(x,y-4,2,10));}
            }
            for(int x=0;x<960;x+=24){
                int h=rng.Next(32,90)+(int)Math.Pow(Math.Abs(x-480)/480.0,4)*70;
                if(i==5&&Math.Abs(x-480)<345)continue;
                dc.DrawRectangle(B(i==4?"241E32":"160D39"),null,new Rect(x,600-h,24,h));
                dc.DrawRectangle(B(i==4?"463850":"5832A1"),null,new Rect(x,600-h,24,4));
                if(x%3==0)dc.DrawRectangle(B(i==4?"F1C65C":"71FFF4"),null,new Rect(x+8,612-h,4,6));
            }
        }
        scene.ClipGeometry=new RectangleGeometry(bounds);scene.Freeze();return new DrawingBrush(scene){Stretch=Stretch.UniformToFill};
    }
    internal static ControlTemplate Buttons(string id){
        var p=Palette(id).Split();int i=Array.IndexOf(ids,id);
        string marker=new[]{"✧","◇","▲","✦","♥","◆"}[i];
        string x=@"<ControlTemplate xmlns='http://schemas.microsoft.com/winfx/2006/xaml/presentation' xmlns:x='http://schemas.microsoft.com/winfx/2006/xaml' TargetType='Button'>
        <Border Name='frame' Background='#BB@bg' BorderThickness='@edge' BorderBrush='#@line' CornerRadius='@round' Padding='4,3'>
        <Grid><TextBlock Name='mark' FontFamily='Segoe UI Symbol' Text='@mark' HorizontalAlignment='Left' VerticalAlignment='Center' FontSize='14' Visibility='Hidden' Foreground='#@hot'/>
        <ContentPresenter Name='label' TextElement.Foreground='#@ink' HorizontalAlignment='Center' VerticalAlignment='Center' Margin='8,0'/></Grid></Border>
        <ControlTemplate.Triggers><Trigger Property='IsMouseOver' Value='True'><Setter TargetName='frame' Property='BorderBrush' Value='#@accent'/><Setter TargetName='frame' Property='Background' Value='#@selected'/><Setter TargetName='label' Property='TextElement.Foreground' Value='#@accent'/><Setter TargetName='mark' Property='Visibility' Value='Visible'/></Trigger>
        <Trigger Property='IsEnabled' Value='False'><Setter TargetName='frame' Property='Opacity' Value='0.45'/></Trigger></ControlTemplate.Triggers></ControlTemplate>";
        return (ControlTemplate)XamlReader.Parse(x.Replace("@bg",p[0]).Replace("@line",p[5]).Replace("@accent",p[4]).Replace("@ink",p[2]).Replace("@selected",p[7]).Replace("@hot",i==4?"FF2727":p[4]).Replace("@mark",marker).Replace("@round",i==2?"13":i==0?"6":"0").Replace("@edge",i>=4?"2":i==3?"0,1":"1"));
    }
}
