using System;
using System.Globalization;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Markup;
using System.Windows.Media;

internal sealed class OptionSlider : Grid {
    readonly Slider slider;
    readonly TextBox number;
    readonly double[] stops;
    readonly double step;
    readonly string format;
    bool dragging,warning;
    static readonly ControlTemplate skin=(ControlTemplate)XamlReader.Parse(@"
<ControlTemplate xmlns='http://schemas.microsoft.com/winfx/2006/xaml/presentation' xmlns:x='http://schemas.microsoft.com/winfx/2006/xaml' TargetType='Slider'>
 <Grid Background='Transparent'>
  <Border Height='2' Margin='10,8,10,0' Background='{DynamicResource Theme58677A}' Opacity='.5'/>
  <Track x:Name='PART_Track' IsHitTestVisible='False'>
   <Track.DecreaseRepeatButton><RepeatButton Focusable='False'><RepeatButton.Template><ControlTemplate TargetType='RepeatButton'>
    <Border Height='2' Margin='10,8,-10,0' Background='{DynamicResource Theme1D1D1F}'/>
   </ControlTemplate></RepeatButton.Template></RepeatButton></Track.DecreaseRepeatButton>
   <Track.Thumb><Thumb Width='20' Height='36'><Thumb.Template><ControlTemplate TargetType='Thumb'>
    <Grid Width='20' Height='36'><Path Visibility='{DynamicResource DefaultThumb}' HorizontalAlignment='Center' VerticalAlignment='Top' Margin='0,4,0,0' Fill='{DynamicResource Theme1D1D1F}' Data='M1,1 Q6,0 9,7 Q12,0 17,1 Q11,6 9,17 Q7,6 1,1 M9,3 L6,0 9,-2 12,0 Z'/>
    <Path Visibility='{DynamicResource SpireThumb}' Stroke='#2D1710' StrokeThickness='1.5' Fill='#FFB735' Data='M10,7 L18,14 18,28 10,35 2,28 2,14 Z'/>
    <Path Visibility='{DynamicResource SpireThumb}' Stroke='#FFE697' Data='M5,27 L5,15 10,11 15,15'/>
    <Rectangle Visibility='{DynamicResource PixelThumb}' Height='16' Width='10' Margin='0,8,0,0' Fill='#100F14' Stroke='#FFE6A2' StrokeThickness='2'/>
    </Grid>
   </ControlTemplate></Thumb.Template></Thumb></Track.Thumb>
   <Track.IncreaseRepeatButton><RepeatButton Opacity='0' Focusable='False'/></Track.IncreaseRepeatButton>
  </Track>
 </Grid>
</ControlTemplate>");
    public double Value {get{return slider.Value;}set{slider.Value=value;Display();}}
    public Action<double> Changed,Committed;
    public OptionSlider(string name,string unit,double minimum,double maximum,double increment,double initial,params double[] anchors){
        Height=42;Margin=new Thickness(0,1,0,1);Background=Brushes.Transparent;
        stops=anchors;step=increment;format=step<1?"0.00":"0";
        foreach(double width in new[]{24,152,0,72,36,24})ColumnDefinitions.Add(new ColumnDefinition{Width=width==0?new GridLength(1,GridUnitType.Star):new GridLength(width)});
        Children.Add(new TextBlock{Text=name,FontSize=19,VerticalAlignment=VerticalAlignment.Center});
        SetColumn(Children[0],1);
        slider=new Slider{Minimum=minimum,Maximum=maximum,SmallChange=step,LargeChange=step*5,
            Value=initial,Template=skin,Height=36,VerticalAlignment=VerticalAlignment.Center,Cursor=Cursors.Hand,FocusVisualStyle=null};
        System.Windows.Automation.AutomationProperties.SetName(slider,name);
        SetColumn(slider,2);Children.Add(slider);
        number=new TextBox{FontSize=18,TextAlignment=TextAlignment.Right,Background=Brushes.Transparent,
            BorderThickness=new Thickness(0),VerticalContentAlignment=VerticalAlignment.Center,Height=34,
            Padding=new Thickness(2),MaxLength=8,ToolTip="点击输入数值，Enter 确认，Esc 取消"};
        number.SetResourceReference(TextBox.ForegroundProperty,"Theme1D1D1F");
        number.SetResourceReference(TextBox.CaretBrushProperty,"Theme1D1D1F");
        System.Windows.Automation.AutomationProperties.SetName(number,name+"数值");
        SetColumn(number,3);Children.Add(number);
        unitLabel=new TextBlock{Text=unit,VerticalAlignment=VerticalAlignment.Center,FontSize=15,Opacity=.85};
        SetColumn(unitLabel,4);Children.Add(unitLabel);
        OptionHover.Decorate(this,this);
        slider.ValueChanged+=(s,e)=>{Display();if(Changed!=null)Changed(Value);};
        slider.PreviewMouseLeftButtonDown+=(s,e)=>{
            e.Handled=true;slider.Focus();dragging=slider.CaptureMouse();MoveTo(e.GetPosition(slider).X);
        };
        slider.PreviewMouseMove+=(s,e)=>{if(dragging)MoveTo(e.GetPosition(slider).X);};
        slider.PreviewMouseLeftButtonUp+=(s,e)=>{if(dragging){e.Handled=true;slider.ReleaseMouseCapture();}};
        slider.LostMouseCapture+=(s,e)=>{if(dragging){dragging=false;Commit();}};
        slider.PreviewKeyDown+=(s,e)=>{
            if(e.Key!=Key.Left&&e.Key!=Key.Right&&e.Key!=Key.Home&&e.Key!=Key.End)return;
            e.Handled=true;
            slider.Value=e.Key==Key.Home?minimum:e.Key==Key.End?maximum:Normalize(Value+(e.Key==Key.Left?-step:step));
            Commit();
        };
        slider.PreviewKeyUp+=(s,e)=>{if(e.Key==Key.PageDown||e.Key==Key.PageUp)Commit();};
        number.PreviewMouseLeftButtonDown+=(s,e)=>{if(!number.IsKeyboardFocusWithin){e.Handled=true;number.Focus();}};
        number.GotKeyboardFocus+=(s,e)=>{if(number.Text=="关闭"){number.Text="0";unitLabel.Visibility=Visibility.Visible;}number.SelectAll();number.SetResourceReference(BackgroundProperty,"ThemeE5F0FF");};
        number.LostKeyboardFocus+=(s,e)=>{
            number.Background=Brushes.Transparent;
            if(warning)return;if(!Pending){Display();return;}
            if(FinishNumber(false))Commit();
            else Display();
        };
        number.PreviewKeyDown+=(s,e)=>{
            if(e.Key!=Key.Enter&&e.Key!=Key.Escape)return;
            e.Handled=true;if(e.Key==Key.Escape)Display();slider.Focus();
        };
        Display();
    }
    bool Pending {get{return !(Value==0&&number.Text=="关闭")&&number.Text!=Value.ToString(format,CultureInfo.InvariantCulture);}}
    // Stage the edit only. On close the page saves all four controls together,
    // so a failed write can restore the profile and veto closing.
    public bool FinishNumber(bool closing=true){
        if(!Pending)return true;
        double v;
        if(!double.TryParse(number.Text.Trim().Replace(',','.'),NumberStyles.AllowDecimalPoint|NumberStyles.AllowLeadingSign,CultureInfo.InvariantCulture,out v)
            ||double.IsNaN(v)||double.IsInfinity(v)||(closing&&(v<slider.Minimum||v>slider.Maximum))){
            if(closing){
                warning=true;
                try{MessageBox.Show(Window.GetWindow(this),"请输入 "+slider.Minimum+" 到 "+slider.Maximum+" 之间的数值，或按 Esc 取消修改。","数值无效");}
                finally{warning=false;}
                number.Focus();number.SelectAll();
            }
            return false;
        }
        Value=Normalize(v);
        return true;
    }
    void Commit(){if(Committed!=null)Committed(Value);}
    double Normalize(double v){return Math.Max(slider.Minimum,Math.Min(slider.Maximum,Math.Round(v/step,MidpointRounding.AwayFromZero)*step));}
    void MoveTo(double x){
        double width=Math.Max(1,slider.ActualWidth-20),span=slider.Maximum-slider.Minimum;
        double raw=slider.Minimum+(x-10)*span/width;
        double threshold=Math.Min(span*.038,span*7/width);
        double nearest=stops.OrderBy(n=>Math.Abs(n-raw)).First();
        slider.Value=Math.Abs(raw-nearest)<=threshold?nearest:Normalize(raw);
    }
    readonly TextBlock unitLabel;
    void Display(){
        bool off=unitLabel.Text=="秒"&&Value==0&&!number.IsKeyboardFocused;
        unitLabel.Visibility=off?Visibility.Hidden:Visibility.Visible;
        number.Text=off?"关闭":Value.ToString(format,CultureInfo.InvariantCulture);
    }
}
