using System;
using System.Windows;
using System.Windows.Media;
using System.Windows.Controls;
using System.Windows.Markup;

internal static class GameThemes {
    static Color C(string hex){return (Color)ColorConverter.ConvertFromString("#"+hex);}
    static Brush B(string hex){return new SolidColorBrush(C(hex));}
    static Brush Fade(string a,string b){return new LinearGradientBrush(C(a),C(b),90);}
    static Brush mountains,tower;
    public static Brush Art(bool spire){
        if(spire)return tower??(tower=Paint(true));
        return mountains??(mountains=Paint(false));
    }
    static Brush Paint(bool spire){
        var g=new DrawingGroup();
        var bounds=new Rect(0,0,1040,670);
        var rng=new Random(129);
        using(var d=g.Open()){
            d.DrawRectangle(Fade(spire?"302636":"171427",spire?"496273":"563945"),null,bounds);
            if(!spire){
                for(int i=0;i<350;i++){
                    int size=rng.Next(1,4);
                    d.DrawRectangle(B(new[]{"C8C3CF","817B89","575362","464054"}[rng.Next(4)]),null,new Rect(rng.Next(520)*2,rng.Next(260)*2,size,size));
                }
                Action<string,int[]> ridge=(color,ys)=>{
                    var brush=B(color);
                    double step=1040.0/(ys.Length-1),noise=0;
                    for(int x=0;x<1040;x+=3){
                        int k=(int)(x/step);
                        noise=.81*noise+rng.Next(-3,4);
                        int y=3*(int)((ys[k]+(ys[k+1]-ys[k])*(x/step-k)+noise)/3);
                        d.DrawRectangle(brush,null,new Rect(x,y,3,Math.Max(0,690-y)));
                    }
                };
                ridge("423D54",new[]{120,214,324,277,310,369,431,474,411,401,468,425,420,450,485,434,355});
                ridge("191927",new[]{107,149,191,130,18,191,255,344,402,430,469,481,450,472,432,413,362,391,311,387,449,415,510,526,421,364,250});
                ridge("272B40",new[]{57,143,184,193,267,272,320,356,391,433,467,468,503,535,485,538,535,593,638,663,690,693});
                ridge("222437",new[]{96,156,211,254,310,364,413,461,491,484,538,570,559,600,655,678,690});
                for(int i=0;i<65;i++){
                    int x=rng.Next(0,235),y=135+x+rng.Next(96);
                    for(int j=0;j<rng.Next(6,28);j++)
                        d.DrawRectangle(B("212335"),null,new Rect(x+j*3,y+j*3,4,6));
                }
                RenderOptions.SetEdgeMode(g,EdgeMode.Aliased);
            }else{
                var sun=new RadialGradientBrush(new GradientStopCollection{
                    new GradientStop(C("FFDC76"),0),new GradientStop(C("EB8829"),.29),
                    new GradientStop(C("A74F32"),.49),new GradientStop(C("00302137"),1)});
                d.DrawEllipse(sun,null,new Point(842,65),510,270);
                for(int layer=0;layer<4;layer++){
                    for(int i=0;i<90;i++){
                        int x=rng.Next(1100);
                        double y=220+layer*40-74*Math.Cos((x-820)/170.0)+rng.Next(32);
                        d.DrawEllipse(Fade(layer==0?"40924235":"30332840","00362738"),null,new Point(x,y),rng.Next(38,125),rng.Next(30,94));
                    }
                }
                for(int i=0;i<160;i++)d.DrawEllipse(B("8C75DADF"),null,new Point(rng.Next(1040),rng.Next(235,570)),1,1);
                d.DrawRectangle(Fade("36445B","192130"),null,new Rect(0,583,1040,87));
                d.DrawGeometry(Fade("AB5B31","24172B"),new Pen(B("88201622"),2),Geometry.Parse("M775,588 L795,202 805,80 Q830,56 857,80 L865,245 888,588Z"));
                for(int i=0;i<7;i++){
                    int y=115+i*70;
                    d.DrawGeometry(B("60241526"),null,Geometry.Parse(String.Format("M{0},{1} L{2},{3} l0,20 L{0},{4}Z",804-4*i,y+28,860+4*i,y-30,y+56)));
                    for(int j=0;j<7;j++)d.DrawRoundedRectangle(B("EEA044"),null,new Rect(811+rng.Next(42),y+rng.Next(63),2,5),1,1);
                }
                for(int i=0;i<48;i++){
                    int x=rng.Next(550,1040),h=rng.Next(23,Math.Max(32,135-Math.Abs(x-836)/2)),y=604-h,w=rng.Next(16,39);
                    var color=B(i%3==0?"201C32":"2D263D");
                    d.DrawRectangle(color,null,new Rect(x,y,w,h));
                    d.DrawGeometry(color,null,Geometry.Parse(String.Format("M{0},{1} l{2},-26 {2},26Z",x,y,w/2)));
                    for(int j=0;j<h/7;j++)d.DrawRectangle(B(j%3==0?"FFB94B":"A95C43"),null,new Rect(x+rng.Next(w),y+rng.Next(h),2,4));
                    d.DrawRectangle(B("55977756"),null,new Rect(x,609+rng.Next(58),rng.Next(15),1));
                }
                for(int i=0;i<240;i++)d.DrawRectangle(B("405E8AA8"),null,new Rect(rng.Next(1040),rng.Next(585,670),rng.Next(40),1));
            }
        }
        g.ClipGeometry=new RectangleGeometry(bounds);g.Freeze();
        var art=new DrawingBrush(g){Stretch=Stretch.Fill};art.Freeze();return art;
    }
    public static ImageSource Title(bool spire){
        var group=new DrawingGroup();
        using(var d=group.Open()){
            if(spire){
                var font=new Typeface(new FontFamily("Georgia"),FontStyles.Normal,FontWeights.Bold,FontStretches.Normal);
                var text=new FormattedText("Ariadne",System.Globalization.CultureInfo.InvariantCulture,FlowDirection.LeftToRight,font,94,Brushes.White,1.0);
                var shape=text.BuildGeometry(new Point(0,0));
                d.PushTransform(new TranslateTransform(2,6));d.DrawGeometry(B("091219"),new Pen(B("091219"),7),shape);d.Pop();
                d.DrawGeometry(Fade("FFF584","F2A621"),new Pen(B("181421"),2),shape);
                d.DrawGeometry(Fade("A2FFFF","27ACC1"),new Pen(B("132130"),3),Geometry.Parse("M178,118 L192,99 206,118 192,138Z"));
                d.DrawLine(new Pen(B("FEBF38"),3),new Point(64,118),new Point(173,118));
                d.DrawLine(new Pen(B("FEBF38"),3),new Point(211,118),new Point(320,118));
            }else{
                string[] glyphs={"01110100011000111111100011000110001","11110100011000111110101001001010001","11111001000010000100001000010011111","01110100011000111111100011000110001","11110100011000110001100011000111110","10001110011100110101100111001110001","11111100001000011110100001000011111"};
                var ink=new[]{"FFF4A0","FFCE67","FFAA53","FF884E","F46742","D54B40","A6393E"};
                for(int pass=0;pass<2;pass++)for(int i=0;i<glyphs.Length;i++)
                    for(int j=0;j<35;j++)if(glyphs[i][j]=='1')
                        d.DrawRectangle(B(pass==0?"0A1428":ink[j/5]),null,new Rect(i*54+j%5*9+(1-pass)*5,j/5*13+(1-pass)*6,9,13));
                RenderOptions.SetEdgeMode(group,EdgeMode.Aliased);
            }
        }
        group.Freeze();return new DrawingImage(group);
    }
    public static ControlTemplate Buttons(bool spire){
        string border=spire?"Background='#ED253D48' CornerRadius='6' BorderThickness='2' BorderBrush='#51717C'":"BorderThickness='1' Background='Transparent' BorderBrush='Transparent'";
        return (ControlTemplate)XamlReader.Parse(@"<ControlTemplate xmlns='http://schemas.microsoft.com/winfx/2006/xaml/presentation' xmlns:x='http://schemas.microsoft.com/winfx/2006/xaml' TargetType='Button'>
          <Border x:Name='box' "+border+@" Padding='6,3'>
          <StackPanel Orientation='Horizontal' HorizontalAlignment='Center' VerticalAlignment='Center' TextElement.Foreground='{TemplateBinding Foreground}' x:Name='row'>
          <Path Fill='#FFE27B' Visibility='Hidden' x:Name='a' Data='M0,0 L6,5 0,10Z' VerticalAlignment='Center'/>
          <ContentPresenter Margin='5,0' VerticalAlignment='Center'/>
          <Path Fill='#FFE27B' Visibility='Hidden' x:Name='b' Data='M6,0 L0,5 6,10Z' VerticalAlignment='Center'/>
          </StackPanel></Border><ControlTemplate.Triggers>"
          +Focus("IsMouseOver",spire)+Focus("IsKeyboardFocused",spire)+
          @"<Trigger Property='IsEnabled' Value='False'><Setter TargetName='box' Property='Opacity' Value='.42'/></Trigger>
          <Trigger Property='IsPressed' Value='True'><Setter TargetName='box' Property='Opacity' Value='.72'/></Trigger>
          </ControlTemplate.Triggers></ControlTemplate>");
    }
    static string Focus(string property,bool spire){
        return "<Trigger Property='"+property+"' Value='True'><Setter TargetName='row' Property='TextElement.Foreground' Value='#FFE27B'/>"+
            (spire?"<Setter TargetName='box' Property='BorderBrush' Value='#67E3ED'/>":"<Setter TargetName='a' Property='Visibility' Value='Visible'/><Setter TargetName='b' Property='Visibility' Value='Visible'/>")+"</Trigger>";
    }
}
