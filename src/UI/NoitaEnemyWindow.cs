using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Web.Script.Serialization;

internal sealed class NoitaEnemyWindow:Window {
    static readonly string[] keys="projectile melee explosion fire electricity ice slice drill holy poison radioactive freeze".Split();
    static readonly string[] labels="投射物 近战 爆炸 火焰 电击 冰霜 切割 钻掘 神圣 毒素 放射 冻结".Split();
    static readonly Brush gold=AppWindow.Brush("#FFD88A"),quiet=AppWindow.Brush("#C4B8D0"),ink=AppWindow.Brush("#F4E9DE");
    static readonly Lazy<Dictionary<string,Dictionary<string,double>>> stats=new Lazy<Dictionary<string,Dictionary<string,double>>>(()=>{
        using(var stream=typeof(NoitaEnemyWindow).Assembly.GetManifestResourceStream("NoitaDefense"))
        using(var reader=new StreamReader(stream))
            return new JavaScriptSerializer().Deserialize<Dictionary<string,Dictionary<string,double>>>(reader.ReadToEnd());
    });
    static TextBlock Text(string value,double size,Brush color){
        return WandWindow.Label(value,size,color);
    }
    internal NoitaEnemyWindow(Window owner,ExploreRow row){
        Owner=owner;Icon=owner.Icon;Title=row.Name+" · 怪物详情";
        WindowStartupLocation=WindowStartupLocation.CenterOwner;
        Width=530;Height=600;MinWidth=415;MinHeight=340;
        FontFamily=NoitaTypography.Ember;Background=AppWindow.Brush("#13101A");
        TextOptions.SetTextRenderingMode(this,TextRenderingMode.Grayscale);
        var body=new StackPanel{Margin=new Thickness(18,14,18,14)};
        Content=new Border{BorderBrush=AppWindow.Brush("#967D58"),BorderThickness=new Thickness(2),
            Child=new ScrollViewer{Content=body,VerticalScrollBarVisibility=ScrollBarVisibility.Auto}};
        var header=new DockPanel();
        if(row.Icon!=null){
            var portrait=WandWindow.Picture(row.Icon,68,68);
            portrait.Margin=new Thickness(4,4,18,4);header.Children.Add(portrait);
        }
        var summary=new StackPanel();
        header.Children.Add(summary);body.Children.Add(header);
        summary.Children.Add(Text(row.Name,22,gold));
        summary.Children.Add(Text(row.Extra,14,quiet));
        Dictionary<string,double> data;
        bool known=stats.Value.TryGetValue(row.EnemyId,out data);
        summary.Children.Add(Text((known?"基础生命  "+(25*data["hp"]).ToString("0.##")+"     ":"")+"最近一局击杀  "+row.Progress,16,ink));
        if(!known){
            body.Children.Add(Text("尚无可核实的伤害倍率。",16,quiet));return;
        }
        var caption=Text("伤害倍率",18,gold);caption.Margin=new Thickness(4,19,0,8);body.Children.Add(caption);
        var art=OtherChecklists.noitaArt.Value;
        for(int i=0;i<keys.Length;i++){
            double value;
            if(!data.TryGetValue(keys[i],out value)){
                if(i>=9)continue;
                value=1;
            }
            var color=value>1?AppWindow.Brush("#FF986E"):value<1?AppWindow.Brush("#86DBD3"):quiet;
            var line=new DockPanel{Margin=new Thickness(0,1,0,1),Height=34,Background=AppWindow.Brush(i%2==0?"#282230":"#201B29")};
            var icon=art.Get("data/ui_gfx/inventory/icon_damage_"+keys[i]+".png");
            line.Children.Add(WandWindow.Picture(icon,22,22));
            var name=Text(labels[i],15,ink);name.Width=65;line.Children.Add(name);
            var tag=Text(value<0?"吸收":value==0?"免疫":value<1?"耐性":value>1?"弱点":"普通",15,color);
            tag.Width=55;DockPanel.SetDock(tag,Dock.Right);line.Children.Add(tag);
            var rate=Text(value.ToString("0.###")+"×",15,color);
            rate.TextAlignment=TextAlignment.Right;rate.Width=77;DockPanel.SetDock(rate,Dock.Right);line.Children.Add(rate);
            var gauge=new Grid{Height=8,Background=AppWindow.Brush("#100D17"),Margin=new Thickness(4,0,4,0)};
            double fraction=Math.Min(1,Math.Abs(value)/2);
            gauge.ColumnDefinitions.Add(new ColumnDefinition{Width=new GridLength(fraction,GridUnitType.Star)});
            gauge.ColumnDefinitions.Add(new ColumnDefinition{Width=new GridLength(1-fraction,GridUnitType.Star)});
            gauge.Children.Add(new Border{Background=color});
            var center=new Border{Background=ink,Width=1,Height=8};
            Grid.SetColumnSpan(center,2);gauge.Children.Add(center);
            line.Children.Add(gauge);body.Children.Add(line);
        }
        var help=Text("中线为 1×。0.3× 表示只承受该类伤害的 30%。",14,quiet);
        help.Margin=new Thickness(4,13,4,3);body.Children.Add(help);
        body.Children.Add(Text("取自游戏基础实体配置。护盾、状态、阶段和模组可能改变实战伤害。",14,quiet));
        PreviewKeyDown+=(s,e)=>{if(e.Key==System.Windows.Input.Key.Escape)Close();};
    }
}
