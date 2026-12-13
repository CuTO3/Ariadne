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
    void ShowSilkChecklist(){
        if(Current==null||Current.Preset!="silksong"||!Current.Live)return;
        new SilkWindow(this,slotList.Items.Cast<Game>().Where(x=>x.Live).ToList(),Current).ShowDialog();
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
    readonly ComboBox profiles;
    readonly TextBox search;
    readonly List<Button> tabs=new List<Button>();
    List<SilkChecklist.Item> rows=new List<SilkChecklist.Item>();
    int mode=1,request;
    T Part<T>(string name) where T:FrameworkElement{return (T)layout.FindName(name);}
    public SilkWindow(Window owner,List<Game> slots,Game selected){
        Owner=owner;Icon=owner.Icon;FontFamily=owner.FontFamily;FontSize=14;Foreground=owner.Foreground;
        Title="丝之歌 · 探索清单";Width=976;Height=Math.Min(766,SystemParameters.WorkArea.Height);
        MinWidth=780;MinHeight=480;WindowStartupLocation=WindowStartupLocation.CenterOwner;
        using(var stream=GetType().Assembly.GetManifestResourceStream("SilkLayout"))layout=(Grid)XamlReader.Load(stream);
        Content=layout;
        categories=Part<ListBox>("Categories");items=Part<ListBox>("Items");
        profiles=Part<ComboBox>("Profiles");search=Part<TextBox>("Search");
        foreach(string text in new[]{"全部","未达成","已达成"}){
            var tab=AppWindow.Button(text,false,()=>{});
            int index=tabs.Count;
            tab.Click+=(s,e)=>{mode=index;UpdateResults();};
            tabs.Add(tab);Part<StackPanel>("Tabs").Children.Add(tab);
        }
        search.TextChanged+=(s,e)=>UpdateResults();
        categories.SelectionChanged+=(s,e)=>UpdateResults();
        items.SelectionChanged+=(s,e)=>{
            var item=items.SelectedItem as SilkChecklist.Item;
            Part<Border>("Inspector").Visibility=item==null?Visibility.Collapsed:Visibility.Visible;
            Part<TextBox>("Raw").Text=item==null?"":item.Name+"   ·   "+item.Key;
        };
        profiles.ItemsSource=slots;
        profiles.SelectionChanged+=(s,e)=>LoadSlot();
        Loaded+=(s,e)=>{profiles.SelectedItem=selected;search.Focus();};
    }
    async void LoadSlot(){
        var slot=profiles.SelectedItem as Game;
        if(slot==null)return;
        int version=++request;
        var old=categories.SelectedItem as Category;
        string previous=old==null?null:old.Name;
        categories.ItemsSource=null;items.ItemsSource=null;
        Part<TextBlock>("Total").Text="正在读取…";
        var empty=Part<TextBlock>("Empty");empty.Visibility=Visibility.Visible;empty.Text="正在读取…";
        try{
            var data=await Task.Run(()=>SilkChecklist.Read(slot,slot.Source));
            if(version!=request||!IsVisible)return;
            rows=data.OrderBy(x=>x.Group=="其他标记").ToList();
            var all=new Category("全部项目",rows);
            Part<TextBlock>("Total").Text="已达成  "+all.CountLabel;
            Part<ProgressBar>("Progress").Value=100.0*all.Done/Math.Max(1,all.Total);
            var groups=new List<Category>{all};
            groups.AddRange(rows.GroupBy(x=>x.Group).Select(x=>new Category(x.Key,x)));
            categories.ItemsSource=groups;
            categories.SelectedItem=groups.FirstOrDefault(x=>x.Name==previous)??all;
        }catch(Exception ex){if(version==request)empty.Text="读取失败 · "+ex.Message;}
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
