using System;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using Card=WandConfig.Card;

internal sealed class NoitaSpellTip:ToolTip {
    static readonly Dictionary<string,string> labels=new Dictionary<string,string>{
        {"damage_projectile","投射物伤害"},{"damage_explosion","爆炸伤害"},{"explosion_radius","爆炸半径"},
        {"damage_critical_chance","暴击率"},{"spread_degrees","散射角度"},{"speed_multiplier","速度"},
        {"bounces","弹跳次数"},{"fire_rate_wait","施放延迟"},{"reload_time","充能时间"}
    };
    readonly Card card;
    readonly string location;
    internal NoitaSpellTip(Card c,string area=null){
        card=c;location=area;
        FontFamily=NoitaTypography.Ember;
        Background=AppWindow.Brush("#FA100E0E");Foreground=AppWindow.Brush("#E6E2DE");
        BorderBrush=AppWindow.Brush("#9D8C6C");BorderThickness=new Thickness(2);
        Padding=new Thickness(10);UseLayoutRounding=true;
        TextOptions.SetTextRenderingMode(this,TextRenderingMode.Grayscale);
        Placement=System.Windows.Controls.Primitives.PlacementMode.Bottom;
        VerticalOffset=4;
    }
    // Build the WPF tree only when the popup is first measured.
    protected override Size MeasureOverride(Size constraint){
        if(Content==null)Content=Build();
        return base.MeasureOverride(constraint);
    }
    StackPanel Build(){
        var panel=new StackPanel{MinWidth=306,MaxWidth=440};
        var info=WandAnalysis.Info(card.Id);
        var title=WandWindow.Label(card.Name,19,Foreground);
        title.Margin=new Thickness(4,1,4,8);
        panel.Children.Add(title);
        string description=info==null?null:info[5]=="???"?"???":OtherChecklists.SpellDescription(info[5]);
        if(!String.IsNullOrWhiteSpace(description)){
            var desc=WandWindow.Label(description,16,Foreground);
            desc.LineHeight=21;desc.Margin=new Thickness(4,0,4,9);
            panel.Children.Add(desc);
        }
        var dock=new DockPanel();
        var art=OtherChecklists.noitaArt.Value;
        var icon=art.Get(card.Sprite)??art.Get(WandAnalysis.Sprite(card.Id));
        if(icon!=null){
            var image=WandWindow.Picture(icon,64,64);
            image.VerticalAlignment=VerticalAlignment.Top;
            DockPanel.SetDock(image,Dock.Right);dock.Children.Add(image);
        }
        var stats=new StackPanel();
        Action<string,string,string> stat=(key,label,value)=>WandCard.Stat(stats,key,label,value,Foreground);
        stat("action_type","类型",WandAnalysis.Kind(card));
        if(info!=null)stat("mana_drain","法力消耗",card.Permanent&&int.Parse(info[2])>0?"0":info[2]);
        if(card.Permanent)stat("gun_permanent_actions","常驻施放","是");
        else if(card.Uses>=0)stat("action_max_uses","剩余次数",card.Uses.ToString());
        if(info!=null){
            int group=0;
            foreach(string pair in info[7].Split(';')){
                string[] fields=pair.Split('=');
                string key=fields[0],label;
                if(fields.Length!=2||!labels.TryGetValue(key,out label))continue;
                int section=key=="fire_rate_wait"||key=="reload_time"?2:1;
                if(group!=section)stats.Children.Add(new Border{Height=10});
                group=section;
                stat(key,label,fields[1]);
            }
        }
        dock.Children.Add(stats);panel.Children.Add(dock);
        string foot=info==null?card.Id:location;
        if(!String.IsNullOrWhiteSpace(foot))panel.Children.Add(NoitaNumbers.Apply(WandWindow.Label(foot,14,AppWindow.Brush("#C3AD8C"))));
        return panel;
    }
}
