using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Controls;

internal class SlotSetup : StackPanel {
    readonly ComboBox mode=new ComboBox(),kind=new ComboBox();
    readonly TextBox pattern=new TextBox{Padding=new Thickness(6)};
    readonly StackPanel multiple=new StackPanel(),items=new StackPanel();
    readonly TextBlock message=new TextBlock{TextWrapping=TextWrapping.Wrap,Margin=new Thickness(0,5,0,4)};
    readonly TextBox source;
    readonly List<SlotMapping> mappings=new List<SlotMapping>();
    int singleId;
    public bool Multiple {get{return mode.SelectedIndex==1;}}
    static void Label(Panel group,string text){
        group.Children.Add(new TextBlock{Text=text,Margin=new Thickness(0,9,0,4),FontWeight=FontWeights.SemiBold});
    }
    public SlotSetup(Game game,TextBox path){
        source=path;
        singleId=game==null?0:game.SingleSlotId>0?game.SingleSlotId:game.MultipleSlots?0:1;
        foreach(var m in game==null?new SlotMapping[0]:game.Mappings??new SlotMapping[0])
            mappings.Add(new SlotMapping{Id=m.Id,Item=m.Item,Folder=m.Folder,Enabled=m.Enabled});
        Label(this,"槽位设置");
        mode.Items.Add("单槽位 · 备份整个所选文件或文件夹");
        mode.Items.Add("多槽位 · 选择目录内的文件或子文件夹");
        Children.Add(mode);Children.Add(multiple);
        Label(multiple,"匹配内容");
        kind.Items.Add("文件");kind.Items.Add("子文件夹");kind.SelectedIndex=game!=null&&game.MatchFolders?1:0;
        multiple.Children.Add(kind);
        Label(multiple,"名称规则（* 匹配任意字符，? 匹配一个字符）");
        pattern.Text=game==null?"*":game.MatchPattern??"*";multiple.Children.Add(pattern);
        var scan=new Button{Content="预览匹配并选择槽位",HorizontalAlignment=HorizontalAlignment.Left,Padding=new Thickness(10,5,10,5),Margin=new Thickness(0,6,0,0)};
        scan.Click+=(s,e)=>Preview();multiple.Children.Add(scan);multiple.Children.Add(message);
        multiple.Children.Add(new ScrollViewer{Content=items,MaxHeight=145,VerticalScrollBarVisibility=ScrollBarVisibility.Auto});
        mode.SelectionChanged+=(s,e)=>multiple.Visibility=Multiple?Visibility.Visible:Visibility.Collapsed;
        mode.SelectedIndex=game!=null&&game.MultipleSlots?1:0;
        Render();
    }
    void Preview(){
        try{
            string root=Environment.ExpandEnvironmentVariables(source.Text.Trim().Trim('"'));
            var found=CustomSlots.Preview(root,pattern.Text.Trim(),kind.SelectedIndex==1);
            foreach(var item in found){
                var old=mappings.FirstOrDefault(m=>m.Folder==item.Folder&&String.Equals(m.Item,item.Item,StringComparison.OrdinalIgnoreCase));
                if(old==null){item.Id=mappings.Select(m=>m.Id).DefaultIfEmpty(0).Concat(new[]{singleId}).Max()+1;mappings.Add(item);}
            }
            Render();message.Text="本次匹配 "+found.Count+" 项。勾选要管理的槽位，可更换规则继续添加。";
        }catch(Exception ex){message.Text=ex.Message;}
    }
    void Render(){
        items.Children.Clear();
        foreach(var m in mappings){
            var box=new CheckBox{Content=m.ToString(),IsChecked=m.Enabled,Margin=new Thickness(2,3,2,3)};
            box.Checked+=(s,e)=>m.Enabled=true;box.Unchecked+=(s,e)=>m.Enabled=false;
            items.Children.Add(box);
        }
        message.Text=mappings.Count==0?"预览后可逐项勾选，每一项独立备份与恢复。":"已配置的槽位";
    }
    public void Apply(Game game){
        if(Multiple&&(!Directory.Exists(game.Source)||!mappings.Any(m=>m.Enabled)))
            throw new ArgumentException("多槽位模式需要选择目录，并至少勾选一个槽位。");
        if(!Multiple&&singleId==0)singleId=mappings.Select(m=>m.Id).DefaultIfEmpty(0).Max()+1;
        game.SingleSlotId=singleId;
        game.MultipleSlots=Multiple;
        game.Mappings=mappings.ToArray();
        game.MatchFolders=kind.SelectedIndex==1;game.MatchPattern=pattern.Text.Trim();
    }
}
