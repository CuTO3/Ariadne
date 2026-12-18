﻿using System;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Web.Script.Serialization;

internal sealed class WandWindow:Window {
    internal static readonly string Folder=Path.Combine(AppPaths.Backups,"noita-wands");
    static readonly Brush Gold=AppWindow.Brush("#FFDA83"),Paper=AppWindow.Brush("#E8E1DB"),Dark=AppWindow.Brush("#17131D");
    readonly StackPanel body=new StackPanel();
    readonly JavaScriptSerializer json=new JavaScriptSerializer();
    static readonly NoitaIcons art=OtherChecklists.noitaArt.Value;
    internal static TextBlock Label(string text,double size=15,Brush ink=null){
        return new TextBlock{Text=text,FontSize=size,Foreground=ink??Paper,VerticalAlignment=VerticalAlignment.Center,
            TextWrapping=TextWrapping.Wrap,Margin=new Thickness(4,3,4,3)};
    }
    internal static Image Picture(ImageSource source,int w,int h){
        var image=new Image{Source=source,Width=w,Height=h,Stretch=Stretch.Uniform,Margin=new Thickness(3)};
        RenderOptions.SetBitmapScalingMode(image,BitmapScalingMode.NearestNeighbor);
        return image;
    }
    static Button ActionButton(string text,Action click){
        var button=AppWindow.Button(text,false,click);
        button.Foreground=Gold;
        button.Background=AppWindow.Brush("#362B3F");
        return button;
    }
    internal WandWindow(Window owner,WandConfig wand){
        Owner=owner;Icon=owner.Icon;WindowStartupLocation=WindowStartupLocation.CenterOwner;
        Width=554;MaxHeight=Math.Min(740,SystemParameters.WorkArea.Height-30);SizeToContent=SizeToContent.Height;MinWidth=440;MinHeight=350;
        TextOptions.SetTextRenderingMode(this,TextRenderingMode.Grayscale);FontFamily=NoitaTypography.Ember;FontSize=15;
        Background=Dark;UseLayoutRounding=true;
        Content=new Border{BorderBrush=AppWindow.Brush("#938064"),BorderThickness=new Thickness(2),Padding=new Thickness(18),
            Background=Dark,Child=new ScrollViewer{VerticalScrollBarVisibility=ScrollBarVisibility.Auto,Content=body}};
        PreviewKeyDown+=(s,e)=>{if(e.Key==System.Windows.Input.Key.Escape)Close();};
        Details(wand);
    }
    void Reset(string title){
        Title=title;body.Children.Clear();((ScrollViewer)((Border)Content).Child).ScrollToTop();
    }
    static void Stat(Panel body,string key,string title,string value){
        var row=new DockPanel{Margin=new Thickness(0,4,22,4)};
        var symbol=Picture(art.Get("data/ui_gfx/inventory/icon_"+key+".png"),20,20);symbol.Opacity=.78;row.Children.Add(symbol);
        var number=Label(String.IsNullOrEmpty(value)?"—":value,16,Gold);
        DockPanel.SetDock(number,Dock.Right);row.Children.Add(number);row.Children.Add(Label(title));
        body.Children.Add(row);
    }
    static void Slots(Panel body,WandConfig wand,bool permanent){
        var cards=wand.Cards.Where(c=>c.Permanent==permanent).OrderBy(c=>c.Slot).ToArray();
        int count=permanent?cards.Length:wand.Slots;
        if(count==0&&permanent)return;
        body.Children.Add(Label(permanent?"常驻施放":"法术槽   "+cards.Length+" / "+count,16,Gold));
        var panel=new WrapPanel{Margin=new Thickness(0,3,0,9)};
        body.Children.Add(panel);
        for(int i=0;i<Math.Min(count,256);i++){
            var card=permanent?cards[i]:cards.FirstOrDefault(c=>c.Slot==i);
            var grid=new Grid();
            var cell=new Border{Width=48,Height=48,Margin=new Thickness(2),BorderThickness=new Thickness(2),
                BorderBrush=permanent?Gold:AppWindow.Brush("#805343"),Background=AppWindow.Brush("#392629"),Child=grid};
            panel.Children.Add(cell);
            if(card==null){cell.ToolTip="空槽 "+(i+1);continue;}
            var icon=art.Get(card.Sprite)??art.Get("data/ui_gfx/gun_actions/"+card.Id+".png");
            if(icon!=null)grid.Children.Add(Picture(icon,36,36));else grid.Children.Add(Label(card.Name,10));
            cell.ToolTip=card.Name+"\n"+card.Id+(card.Uses<0?"":"\n剩余 "+card.Uses+" 次");
            if(card.Uses>=0){
                var uses=Label(card.Uses.ToString(),13);uses.VerticalAlignment=VerticalAlignment.Top;
                uses.HorizontalAlignment=HorizontalAlignment.Left;uses.Background=Dark;grid.Children.Add(uses);
            }
        }
    }
    internal static void Attributes(StackPanel body,WandConfig w,bool compact){
        var stats=new System.Windows.Controls.Primitives.UniformGrid{Columns=compact?2:1,Margin=new Thickness(0,0,0,14)};
        Stat(stats,"gun_shuffle","乱序",w.Shuffle);Stat(stats,"gun_actions_per_round","每次施放法术数",w.Draw);
        Stat(stats,"fire_rate_wait","施放延迟",w.Delay);Stat(stats,"reload_time","充能时间",w.Reload);
        Stat(stats,"mana_max","法力上限",w.MaxMana);Stat(stats,"mana_charge_speed","法力回复速度",w.Charge);
        Stat(stats,"gun_capacity","容量",w.Slots.ToString());Stat(stats,"spread_degrees","散射角度",String.IsNullOrEmpty(w.Spread)?"—":w.Spread+"°");
        if(!String.IsNullOrEmpty(w.Speed)&&w.Speed!="1")Stat(stats,"speed_multiplier","速度倍率",w.Speed+" ×");
        body.Children.Add(stats);
        Slots(body,w,true);Slots(body,w,false);
    }
    void Details(WandConfig w){
        Reset("法杖配置");
        var head=new DockPanel{Margin=new Thickness(0,0,0,9)};
        head.Children.Add(Picture(art.Get(w.Sprite),96,48));head.Children.Add(Label(w.Name,21,Gold));body.Children.Add(head);
        Attributes(body,w,false);
        var actions=new WrapPanel{Margin=new Thickness(0,10,0,0)};
        {
            var name=new TextBox{Text=w.Name,MaxLength=60,Padding=new Thickness(8,5,8,5),Background=Dark,Foreground=Paper,BorderBrush=Gold};
            body.Children.Add(Label("保存名称",14));body.Children.Add(name);
            actions.Children.Add(ActionButton("保存到库",()=>{
                if(String.IsNullOrWhiteSpace(name.Text)){name.Focus();return;}
                try{
                    var copy=json.Deserialize<WandConfig>(json.Serialize(w));copy.Name=name.Text.Trim();
                    Directory.CreateDirectory(Folder);
                    var target=Path.Combine(Folder,Guid.NewGuid().ToString("N")+".json");
                    File.WriteAllText(target+".tmp",json.Serialize(copy));
                    File.Move(target+".tmp",target);
                    var owner=Owner;Close();WandLibrary.Open(owner,target);
                }catch(Exception ex){MessageBox.Show(this,ex.Message,"保存失败");}
            }));
        }
        actions.Children.Add(ActionButton("查看保存库",()=>{var owner=Owner;Close();WandLibrary.Open(owner,null);}));
        actions.Children.Add(ActionButton("关闭",Close));body.Children.Add(actions);
    }
}
