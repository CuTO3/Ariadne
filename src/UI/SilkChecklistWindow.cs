using System;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Markup;
using System.Windows.Data;
using System.Collections.Generic;
using System.Threading.Tasks;

public partial class AppWindow {
    Button silkButton;
    void ShowSilkChecklist(bool snapshot,Window parent=null){
        var entry=history.SelectedItem as BackupEntry;
        if(Current==null||Current.Preset!="silksong"||(snapshot?entry==null:!Current.Live))return;
        new SilkWindow(parent??this,slotList.Items.Cast<Game>().ToList(),Current,snapshot?entry.Path:null).ShowDialog();
    }
}

internal class SilkWindow : Window {
    class Category {
        public string Name {get;set;}
        public int Done,Total;
        public string CountLabel {get{return Done+" / "+Total;}}
        public Category(string name,IEnumerable<SilkChecklist.Item> rows){
            Name=name;Done=rows.Count(x=>x.Done);Total=rows.Count();
        }
    }
    readonly Grid layout;
    readonly ListBox categories,items;
    class VersionChoice {
        public string Label {get;set;}
        public string Root,Path;
        public string Description {get;set;}
    }
    readonly ListBox profiles;
    readonly ComboBox versions;
    readonly TextBox search;
    readonly List<Button> tabs=new List<Button>();
    List<SilkChecklist.Item> rows=new List<SilkChecklist.Item>();
    int mode=0,request,scope=1;
    readonly List<Button> scopes=new List<Button>();
    List<SilkChecklist.Item> records=new List<SilkChecklist.Item>();
    T Part<T>(string name) where T:FrameworkElement{return (T)layout.FindName(name);}
    public SilkWindow(Window owner,List<Game> slots,Game selected,string initialPath){
        Owner=owner;Icon=owner.Icon;FontFamily=owner.FontFamily;FontSize=14;Foreground=owner.Foreground;
        Title="丝之歌 · 探索清单";Width=976;Height=Math.Min(766,SystemParameters.WorkArea.Height);
        MinWidth=780;MinHeight=480;WindowStartupLocation=WindowStartupLocation.CenterOwner;
        using(var stream=GetType().Assembly.GetManifestResourceStream("SilkLayout"))layout=(Grid)XamlReader.Load(stream);
        Content=layout;
        categories=Part<ListBox>("Categories");items=Part<ListBox>("Items");
        profiles=Part<ListBox>("Profiles");search=Part<TextBox>("Search");
        foreach(string text in new[]{"全部","未达成","已达成"}){
            var tab=AppWindow.Button(text,false,()=>{});
            int index=tabs.Count;
            tab.Click+=(s,e)=>{mode=index;UpdateResults();};
            tabs.Add(tab);Part<StackPanel>("Tabs").Children.Add(tab);
        }
        var bar=Part<StackPanel>("Scopes");
        foreach(string title in new[]{"跳蚤","完成度","全收集"}){
            int index=scopes.Count;
            var button=AppWindow.Button(title,false,()=>{
                scope=index; search.Clear(); mode=0; ShowScope(null);
            });
            scopes.Add(button);bar.Children.Add(button);
        }
        bar.Children.Add(AppWindow.Button("交互地图",false,()=>{
            try{new SilkMap(this,records,scope,Part<TextBlock>("VersionTitle").Text).ShowDialog();}
            catch(Exception ex){MessageBox.Show(this,ex.Message);}
        }));
        search.TextChanged+=(s,e)=>UpdateResults();
        categories.SelectionChanged+=(s,e)=>UpdateResults();
        items.SelectionChanged+=(s,e)=>{
            var item=items.SelectedItem as SilkChecklist.Item;
            Part<Border>("Inspector").Visibility=item==null?Visibility.Collapsed:Visibility.Visible;
            Part<TextBox>("Raw").Text=item==null?"":item.Name+"   ·   "+item.Key;
        };
        profiles.ItemsSource=slots;
        versions=Part<ComboBox>("Versions");
        versions.SelectionChanged+=(s,e)=>LoadSlot();
        profiles.SelectionChanged+=(s,e)=>{
            var slot=profiles.SelectedItem as Game;
            if(slot==null)return;
            var choices=new List<VersionChoice>();
            if(slot.Live)choices.Add(new VersionChoice{Label="当前存档",Description="当前存档",Root=slot.Source});
            try{
                foreach(string path in Saves.History(slot)){
                    var entry=BackupEntry.Read(path);
                    choices.Add(new VersionChoice{Label=entry.Details,Path=path,Root=System.IO.Path.Combine(path,"data"),
                        Description=entry.Details+"  ·  "+entry.Caption});
                }
            }catch(Exception ex){MessageBox.Show(this,ex.Message);}
            versions.ItemsSource=choices;
            versions.SelectedItem=choices.FirstOrDefault(x=>x.Path==initialPath)??choices.FirstOrDefault();
            initialPath=null;
            if(choices.Count==0)LoadSlot();
        };
        Loaded+=(s,e)=>{profiles.SelectedItem=selected;search.Focus();};
    }
    async void LoadSlot(){
        var slot=profiles.SelectedItem as Game;
        var choice=versions.SelectedItem as VersionChoice;
        int version=++request;
        var old=categories.SelectedItem as Category;
        string previous=old==null?null:old.Name;
        records.Clear();categories.ItemsSource=null;items.ItemsSource=null;
        Part<TextBlock>("Total").Text="—";
        Part<TextBlock>("VersionTitle").Text=choice==null?"":slot.SlotName+"  ·  "+choice.Description;
        Part<TextBlock>("Result").Text="";
        Part<TextBlock>("Title").Text="探索记录";
        foreach(var tab in tabs)tab.IsEnabled=choice!=null;
        var empty=Part<TextBlock>("Empty");empty.Visibility=Visibility.Visible;empty.Text="正在读取…";
        if(choice==null){empty.Text="此槽位没有可读取的存档或备份";return;}
        try{
            var data=await Task.Run(()=>SilkChecklist.Read(slot,choice.Root));
            if(version!=request||!IsVisible)return;
            records=data.Items.OrderBy(x=>x.Group=="其他标记").ToList();
            Part<TextBlock>("Total").Text=data.Completion;
            ShowScope(previous);
        }catch(Exception ex){if(version==request)empty.Text="读取失败 · "+ex.Message;}
    }
    void ShowScope(string previous){
        for(int i=0;i<scopes.Count;i++){
            scopes[i].Background=AppWindow.Brush(i==scope?"#153357":"#E4E9F0");
            scopes[i].Foreground=AppWindow.Brush(i==scope?"White":"#34465D");
        }
        if(records.Count==0)return;
        rows=records.Where(x=>scope==2||(scope==0?x.Group=="跳蚤救援":x.Counts)).ToList();
        Part<TextBlock>("Hint").Text=new[]{
            "按存档中的救援标记统计，房间编号可用于地图搜索。救援本身不直接加分。",
            "本篇 100% · 扩展 7%。每项对应 1%，左侧百分比直接读取游戏存档。",
            "包含计分项、跳蚤和其他探索记录。标记数量不代表游戏完成度。"
        }[scope];
        var all=new Category(new[]{"跳蚤救援","计分项目","全部项目"}[scope],rows);
        var groups=new List<Category>{all};
        if(scope!=0)groups.AddRange(rows.GroupBy(x=>x.Group).Select(x=>new Category(x.Key,x)));
        categories.ItemsSource=groups;
        categories.SelectedItem=groups.FirstOrDefault(x=>x.Name==previous)??all;
    }
    void UpdateResults(){
        var category=categories.SelectedItem as Category;
        if(category==null)return;
        Part<TextBlock>("Title").Text=category.Name;
        var term=search.Text.Trim();
        var found=rows.Where(x=>(categories.SelectedIndex==0||x.Group==category.Name)&&
            (x.Name+" "+x.Key+" "+x.Group).IndexOf(term,StringComparison.OrdinalIgnoreCase)>=0).ToList();
        int done=found.Count(x=>x.Done);
        var counts=new[]{found.Count,found.Count-done,done};
        var names=new[]{"全部","未达成","已达成"};
        for(int i=0;i<tabs.Count;i++){
            tabs[i].Content=names[i]+"  "+counts[i];
            tabs[i].Background=AppWindow.Brush(i==mode?"#1767CF":"#E4E9F0");
            tabs[i].Foreground=AppWindow.Brush(i==mode?"White":"#34465D");
        }
        var visible=found.Where(x=>mode==0||x.Done==(mode==2)).ToList();
        var view=new ListCollectionView(visible);
        view.GroupDescriptions.Add(new PropertyGroupDescription("Group"));
        items.ItemsSource=view;
        items.SelectedIndex=-1;
        Part<TextBlock>("Result").Text=visible.Count+" 项";
        var empty=Part<TextBlock>("Empty");
        empty.Visibility=visible.Count==0?Visibility.Visible:Visibility.Collapsed;
        empty.Text=found.Count==0?"没有匹配项目":mode==1?"此分类的存档标记均已达成":"此分类暂无已达成项目";
    }
}
