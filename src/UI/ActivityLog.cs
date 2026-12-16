using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media.Animation;
using System.Windows.Media.Effects;

public partial class AppWindow {
    StackPanel activity;
    bool pending;
    void InitLog(){
        activity=(StackPanel)body.FindName("Status");
        activity.MouseEnter+=(s,e)=>StyleLog();
        activity.MouseLeave+=(s,e)=>StyleLog();
    }
    void Log(string text){
        if(String.IsNullOrWhiteSpace(text))return;
        var list=activity.Children;
        if(pending&&list.Count>0)list.RemoveAt(list.Count-1);
        pending=text.EndsWith("…",StringComparison.Ordinal);
        if(list.Count==4)list.RemoveAt(0);
        var line=new TextBlock{Height=18,LineHeight=18,LineStackingStrategy=LineStackingStrategy.BlockLineHeight,FontSize=15,TextTrimming=TextTrimming.CharacterEllipsis,
            ToolTip=text,Text=text.Replace('\r',' ').Replace('\n',' ')};
        list.Add(line);
        ((Border)activity.Parent).Visibility=Visibility.Visible;
        StyleLog();
        if(Transitions.Milliseconds>0&&!pending){
            line.BeginAnimation(OpacityProperty,new DoubleAnimation(.15,1,TimeSpan.FromMilliseconds(Transitions.Milliseconds)){
                FillBehavior=FillBehavior.Stop});
        }
    }
    void StyleLog(){
        var list=activity.Children;
        for(int i=0;i<list.Count;i++){
            var line=(TextBlock)list[i];
            int age=activity.IsMouseOver?0:list.Count-i-1;
            line.BeginAnimation(OpacityProperty,null);
            line.Opacity=1-age*.18;
            line.Effect=age==0?null:new BlurEffect{Radius=age*.85,RenderingBias=RenderingBias.Quality};
            line.SetResourceReference(TextBlock.ForegroundProperty,line.Text.Contains("失败")?"ThemeAA2C35":
                age==0?"Theme1D1D1F":"Theme475569");
        }
    }
}
