using System;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Markup;
using System.Threading.Tasks;
using System.Collections.Generic;

internal sealed class ExploreRow {
    public string Group,Extra;
    public string Name {get;set;}
    public string Area {get;set;}
    public bool? Done {get;set;}
    public string Mark {get{return Done==null?"·":Done.Value?"✓":"○";}}
    public string State {get{return "";}}
    public string LocationHint {get{return "";}}
    public bool Hunter {get{return false;}}
    public bool Branch {get{return false;}}
    public object Children {get{return null;}}
    public ImageSource Ring {get{return null;}}
    public ImageSource Icon {get{return null;}}
    public ExploreRow(string group,string name,string detail,bool? done=null,string extra=""){
        Group=group;Name=name;Area=detail;Done=done;Extra=extra;
    }
}

internal sealed class Explorer:Window {
    internal static Window Create(Window owner,List<Game> slots,Game selected,string initial){
        if(selected.Preset==StardewFarms.Preset)return new ValleyBook(owner,slots,selected,initial);
        return new Explorer(owner,slots,selected,initial);
    }
    internal static bool Supports(Game g){
        return g!=null&&new[]{"stardew","celeste","spire","spire2","spire2mod","cultist","noita"}.Contains(g.Preset);
    }
    // Include the base chapter data for modded profiles only in the read-only explorer.
    internal static List<Game> Profiles(Game library,List<Game> slots){
        if(library==null||library.Preset!=VanillaSlots.Celeste)return slots;
        try{
            if(!VanillaSlots.LocalRoot(library.Source,library.Preset))return slots;
            for(int i=0;i<3;i++){
                string name=i+".celeste",path=System.IO.Path.Combine(library.Source,name);
                if(slots.Any(s=>s.SlotName==name)||!System.IO.File.Exists(path))continue;
                SavePaths.Guard(path);
                slots.Add(new Game{Name=library.Name+" · "+name+" · 只读",Preset=library.Preset,SlotName=name,Source=path,Live=true});
            }
        }catch(System.IO.IOException){}catch(UnauthorizedAccessException){}catch(System.IO.InvalidDataException){}
        return slots.OrderBy(g=>g.SlotName).ToList();
    }
    sealed class Shelf {
        public string Name {get;set;}
        public string CountLabel {get;set;}
    }
    readonly Grid view;
    readonly ListBox categories,items,profiles;
    readonly ComboBox versions;
    readonly TextBox search;
    readonly List<ExploreRow> rows=new List<ExploreRow>();
    readonly Button map;
    readonly string[] filters={"全部","未达成","已达成","记录"};
    Game slot;

    Window atlas;
    int request,mode;
    T Part<T>(string name) where T:FrameworkElement{return (T)view.FindName(name);}
    public Explorer(Window owner,List<Game> slots,Game selected,string initial){
        Icon=GameIcons.Find(selected)??owner.Icon;
        Width=976;Height=Math.Min(766,SystemParameters.WorkArea.Height);
        MinWidth=780;MinHeight=480;FontSize=16;WindowStartupLocation=WindowStartupLocation.CenterScreen;
        using(var stream=GetType().Assembly.GetManifestResourceStream("SilkLayout"))view=(Grid)XamlReader.Load(stream);
        JournalSkin.Bind(this);Content=view;
        HollowFrame.Surround(Part<Border>("ChecklistRail"),-9,68);
        HollowFrame.Surround(Part<Border>("ChecklistFrame"),-12,88);
        categories=Part<ListBox>("Categories");items=Part<ListBox>("Items");
        profiles=Part<ListBox>("Profiles");versions=Part<ComboBox>("Versions");search=Part<TextBox>("Search");
        var heading=selected.Name.Split(new[]{" · "},StringSplitOptions.None)[0];
        Title=heading+" · 探索清单";
        Part<TextBlock>("GameHeading").Text=heading;
        Part<TextBlock>("TotalLabel").Text="存档记录";
        Part<TextBlock>("Total").FontSize=20;
        var bar=Part<WrapPanel>("Scopes");
        map=AppWindow.Button("世界地图",false,OpenMap);
        if(selected.Preset=="noita")bar.Children.Add(map);
        bar.Children.Add(AppWindow.Button("刷新",false,LoadVersion));
        profiles.ItemsSource=slots.Select((g,i)=>new {Game=g,ChecklistSlot=g.Preset=="celeste"?g.SlotName.Split('.')[0]:(i+1).ToString(),SlotName=g.SlotName??g.Name}).ToList();
        profiles.SelectionChanged+=(s,e)=>{
            slot=profiles.SelectedIndex<0?null:slots[profiles.SelectedIndex];
            if(slot==null)return;
            var choices=slot.Vault==null?new List<VersionChoice>{new VersionChoice{Root=slot.Source,Label="原版章节 · 只读",Description="不包含模组关卡"}}:VersionChoice.For(slot,this);
            versions.ItemsSource=choices;
            versions.SelectedItem=choices.FirstOrDefault(c=>c.Path==initial)??choices.FirstOrDefault();
            initial=null;
            if(choices.Count==0)LoadVersion();
        };
        versions.SelectionChanged+=(s,e)=>LoadVersion();
        categories.SelectionChanged+=(s,e)=>{mode=0;Filter();};
        search.TextChanged+=(s,e)=>Filter();
        Part<Button>("FilterTitle").Click+=(s,e)=>{
            var menu=Part<Button>("FilterTitle").ContextMenu;
            if(menu!=null){menu.PlacementTarget=(Button)s;menu.Placement=System.Windows.Controls.Primitives.PlacementMode.Bottom;menu.IsOpen=true;}
        };
        items.SelectionChanged+=(s,e)=>{
            var row=items.SelectedItem as ExploreRow;
            Part<Border>("Inspector").Visibility=row==null||String.IsNullOrEmpty(row.Extra)?Visibility.Collapsed:Visibility.Visible;
            Part<TextBox>("Raw").Text=row==null?"":row.Extra;
        };
        Loaded+=(s,e)=>{profiles.SelectedIndex=slots.IndexOf(selected);search.Focus();};
        Closed+=(s,e)=>{request++;if(atlas!=null)atlas.Close();};
    }
    void OpenMap(){
        if(atlas!=null){atlas.Activate();return;}
        var choice=versions.SelectedItem as VersionChoice;
        if(slot.Preset=="noita")atlas=new NoitaMap(this,slot,choice==null||choice.Path==null?null:BackupEntry.Read(choice.Path));

        if(atlas==null)return;
        atlas.Closed+=(s,e)=>atlas=null;
        atlas.Show();
    }
    async void LoadVersion(){
        int id=++request;
        if(atlas!=null)atlas.Close();
        var game=slot;
        var choice=versions.SelectedItem as VersionChoice;
        rows.Clear();categories.ItemsSource=null;search.Clear();mode=0;
        map.IsEnabled=game.Preset=="noita";
        Part<TextBlock>("Total").Text="—";
        Part<TextBlock>("VersionTitle").Text=game.Name+(choice==null?"":"  ·  "+choice.Description);
        Part<TextBlock>("Hint").Text="";
        Filter();
        var empty=Part<TextBlock>("Empty");
        empty.Text=choice==null?"这个槽位暂无存档":"正在读取…";
        if(choice==null)return;
        try{
            Func<string,List<ExploreRow>> parse=path=>OtherChecklists.Read(game,path).ToList();
            var data=await Task.Run(()=>choice.Path==null?parse(choice.Root):SnapshotData.Read(choice.Path,root=>parse(System.IO.Path.Combine(root,"data"))));
            if(id!=request)return;
            rows.AddRange(data);
            Part<TextBlock>("Total").Text=rows.Count+" 项";
            Part<TextBlock>("Hint").Text="仅显示此版本中的记录。选择条目查看补充信息。";
            var groups=rows.GroupBy(r=>r.Group).Select(g=>new Shelf{Name=g.Key,CountLabel=g.Any(x=>x.Done==false)&&g.All(x=>x.Done.HasValue)?g.Count(x=>x.Done==true)+" / "+g.Count():g.Count().ToString()}).ToList();
            categories.ItemsSource=groups;
            if(groups.Count>0)categories.SelectedIndex=0;else empty.Text="这个版本没有可展示的记录";
        }catch(Exception ex){if(id==request){empty.Visibility=Visibility.Visible;empty.Text="无法读取清单 · "+ex.Message;map.IsEnabled=false;}}
    }
    void Filter(){
        var shelf=categories.SelectedItem as Shelf;
        var term=search.Text.Trim();
        var found=rows.Where(x=>shelf!=null&&x.Group==shelf.Name&&(x.Name+" "+x.Area+" "+x.Extra).IndexOf(term,StringComparison.OrdinalIgnoreCase)>=0).ToList();
        var menu=new ContextMenu{Style=(Style)view.FindResource("StatusPopup")};
        JournalSkin.Bind(menu);
        for(int i=0;i<filters.Length;i++){
            int index=i;
            int count=found.Count(x=>Matches(x,index));
            if(i!=0&&count==0&&i!=mode)continue;
            var option=new MenuItem{Header=filters[i],Tag=count,IsChecked=i==mode,Style=(Style)view.FindResource("StatusOption")};
            option.Click+=(s,e)=>{Transitions.Before(this);mode=index;Filter();};
            menu.Items.Add(option);
        }
        Part<Button>("FilterTitle").ContextMenu=menu;
        Part<TextBlock>("Title").Text=shelf==null?"":shelf.Name;
        var visible=found.Where(x=>Matches(x,mode)).ToList();
        Part<TextBlock>("Result").Text="·  "+filters[mode]+" "+visible.Count;
        items.ItemsSource=visible;
        if(visible.Count!=0)items.ScrollIntoView(visible[0]);
        Part<TextBlock>("Empty").Visibility=visible.Count==0?Visibility.Visible:Visibility.Collapsed;
        Part<TextBlock>("Empty").Text="没有匹配的记录";
    }
    static bool Matches(ExploreRow row,int mode){return mode==0||(mode==1?row.Done==false:mode==2?row.Done==true:row.Done==null);}
}
