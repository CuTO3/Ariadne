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
        if(Current==null||(Current.Preset!="silksong"&&Current.Preset!=VanillaSlots.HollowKnight)||(snapshot?entry==null:!Current.Live))return;
        var checklist=new SilkWindow(this,slotList.Items.Cast<Game>().ToList(),Current,snapshot?entry.Path:null);
        Track(checklist);
    }
}

internal partial class SilkWindow : Window {
    internal LastView RestoreView;
    internal void Capture(LastView state){
        var slot=profiles.SelectedItem as Game;
        var choice=versions.SelectedItem as VersionChoice;
        if(slot==null||choice==null)return;
        state.Checklist=slot.Vault;state.Version=choice.Path;
        state.Scope=scope;state.Mode=mode;state.Query=search.Text;state.Hallownest=hk;state.Map=map!=null||hkMap!=null;
        if(hkMap!=null)state.SilkPosition=hkMap.CaptureView();
        if(map!=null)state.SilkPosition=map.CaptureView();
        var category=categories.SelectedItem as Category;
        if(category!=null)state.Category=category.Name;
    }
    class Category {
        public string Name {get;set;}
        public int Done,Total;
        public string CountLabel {get{return Done+" / "+Total;}}
        public Category(string name,IEnumerable<SilkChecklist.Item> rows){
            Name=name;Done=rows.Count(x=>x.Done);Total=rows.Count(x=>!x.Unavailable);
        }
    }
    readonly bool hk;
    Hallownest world;
    HallownestMap hkMap;
    readonly Grid layout;
    readonly ListBox categories,items;
    readonly ItemsPanelTemplate listPanel;
    readonly DataTemplate listItem;
    readonly ListBox profiles;
    readonly ComboBox versions;
    readonly TextBox search;
    Window journalDetail;
    List<SilkChecklist.Item> rows=new List<SilkChecklist.Item>();
    int mode=0,request,scope=1;
    readonly List<Button> scopes=new List<Button>();
    SilkMapProgress mapProgress;
    List<SilkChecklist.Item> records=new List<SilkChecklist.Item>();
    T Part<T>(string name) where T:FrameworkElement{return (T)layout.FindName(name);}
    public SilkWindow(Window owner,List<Game> slots,Game selected,string initialPath){
        Icon=owner.Icon;FontFamily=owner.FontFamily;FontSize=16;Foreground=owner.Foreground;
        hk=selected.Preset==VanillaSlots.HollowKnight;
        if(hk)Icon=GameIcons.Find(selected)??Icon;
        Title=(hk?"空洞骑士":"丝之歌")+" · 探索清单";Width=976;Height=Math.Min(766,SystemParameters.WorkArea.Height);
        MinWidth=780;MinHeight=480;WindowStartupLocation=WindowStartupLocation.CenterScreen;
        using(var stream=GetType().Assembly.GetManifestResourceStream("SilkLayout"))layout=(Grid)XamlReader.Load(stream);
        if(hk)Part<TextBlock>("GameHeading").Text="空洞骑士";
        JournalSkin.Bind(this);Content=layout;
        HollowFrame.Surround(Part<Border>("ChecklistRail"),-9,68);
        HollowFrame.Surround(Part<Border>("ChecklistFrame"),-12,88);
        Closed+=(s,e)=>{if(map!=null)map.Close();if(hkMap!=null)hkMap.Close();};
        categories=Part<ListBox>("Categories");items=Part<ListBox>("Items");
        listPanel=items.ItemsPanel;listItem=items.ItemTemplate;
        profiles=Part<ListBox>("Profiles");search=Part<TextBox>("Search");
        var header=Part<Button>("FilterTitle");
        header.Click+=(s,e)=>{
            if(header.ContextMenu==null)return;
            header.ContextMenu.PlacementTarget=header;
            header.ContextMenu.Placement=System.Windows.Controls.Primitives.PlacementMode.Bottom;
            header.ContextMenu.IsOpen=true;
        };
        var bar=Part<WrapPanel>("Scopes");
        foreach(string title in hk?new[]{"幼虫","完成度","全收集","猎人日志"}:new[]{"跳蚤","完成度","全收集","猎人日志","钓鱼日志"}){
            int index=scopes.Count;
            var button=AppWindow.Button(title,false,()=>{
                Transitions.Before(this);scope=index; search.Clear(); mode=0; ShowScope(null);
            });
            button.MinHeight=34;
            scopes.Add(button);
            bar.Children.Add(new Border{Child=button,BorderThickness=new Thickness(0,0,0,2),Margin=new Thickness(0,0,0,4)});
        }
        bar.Children.Add(AppWindow.Button("交互地图",false,()=>OpenMap(-1)));
        items.MouseDoubleClick+=(s,e)=>{
            if(e.ChangedButton!=System.Windows.Input.MouseButton.Left)return;
            var source=e.OriginalSource as FrameworkElement;
            var row=source==null?null:source.DataContext as SilkChecklist.Item;
            if(row==null)return;
            if(row.Branch){
                if(items.ItemTemplate!=listItem){
                    e.Handled=true;
                    categories.SelectedItem=categories.Items.Cast<Category>().FirstOrDefault(c=>c.Name==row.Group);
                }
                return;
            }
            e.Handled=true;
            if(row.Journal!=0){ShowJournal(row);return;}
            if(row.Location>=0)OpenMap(row.Location,null,row.Rooms);
            else Part<TextBlock>("Hint").Text="「"+row.Name+"」暂无已核实的获取坐标。";
        };
        search.TextChanged+=(s,e)=>UpdateResults();
        categories.SelectionChanged+=(s,e)=>{if(categories.IsKeyboardFocusWithin)Transitions.Before(this);UpdateResults();};
        items.SelectionChanged+=(s,e)=>{
            var item=items.SelectedItem as SilkChecklist.Item;
            Part<Border>("Inspector").Visibility=item==null||item.Journal!=0||item.Branch||items.ItemTemplate==listItem?Visibility.Collapsed:Visibility.Visible;
            Part<TextBox>("Raw").Text=item==null?"":item.Name+"   ·   "+item.Key;
        };
        Part<Button>("TrackProgress").Click+=(s,e)=>ToggleTracker();
        Closed+=(s,e)=>{if(tracker!=null)tracker.Close();};
        profiles.ItemsSource=slots;
        versions=Part<ComboBox>("Versions");
        versions.SelectionChanged+=(s,e)=>LoadSlot();
        profiles.SelectionChanged+=(s,e)=>{
            var slot=profiles.SelectedItem as Game;
            if(slot==null)return;
            var choices=VersionChoice.For(slot,this);
            versions.ItemsSource=choices;
            versions.SelectedItem=choices.FirstOrDefault(x=>x.Path==initialPath)??choices.FirstOrDefault();
            initialPath=null;
            if(choices.Count==0)LoadSlot();
        };
        Loaded+=(s,e)=>{profiles.SelectedItem=selected;search.Focus();};
    }
    SilkMap map;
    void OpenMap(int location,Viewport resume=null,string scenes=null,string enemy=null){
        var slot=profiles.SelectedItem as Game;
        var version=versions.SelectedItem as VersionChoice;
        if(slot==null||version==null||records.Count==0)return;
        try{
            if(hk){
                if(hkMap==null){
                    hkMap=new HallownestMap(this,world,"槽位 "+slot.ChecklistSlot+" · "+version.Description,location,resume,scenes,enemy);
                    hkMap.Closed+=(s,e)=>hkMap=null;
                    hkMap.Show();
                }else{
                    if(hkMap.WindowState==WindowState.Minimized)hkMap.WindowState=WindowState.Normal;
                    hkMap.Navigate(location,scenes,enemy);hkMap.Activate();
                }
                return;
            }
            if(map!=null){
                if(map.WindowState==WindowState.Minimized)map.WindowState=WindowState.Normal;
                if(location>=0)map.Locate(location);
                map.Activate();
                return;
            }
            map=new SilkMap(this,mapProgress,records,scope,Part<TextBlock>("VersionTitle").Text,slot.Vault+"|"+version.Root);
            map.Closed+=(s,e)=>map=null;
            map.Show();
            if(location>=0)map.Locate(location);
        }catch(Exception ex){MessageBox.Show(this,ex.Message);}
    }
    readonly Dictionary<string,List<SilkChecklist.Item>> pickups=new Dictionary<string,List<SilkChecklist.Item>>();
    void LinkLocations(){
        pickups.Clear();
        var byKey=records.GroupBy(i=>i.Key).ToDictionary(g=>g.Key,g=>g.First());
        for(int i=0;i<SilkMap.Points.Length;i++){
            var p=(object[])SilkMap.Points[i];
            var type=(string)p[0];
            if(type=="gate")continue;
            string key=SilkMap.PointKey(p);
            SilkChecklist.Item item;
            if(key=="Tools · Dazzle Bind Upgraded · IsUnlocked")key="Tools · Dazzle Bind · IsUnlocked";
            if(key!=null&&byKey.TryGetValue(key,out item)&&item.Location<0)item.Location=i;
            string family=type=="mask"?"maxHealthBase":type=="spool"?"silkMax":type=="silkheart"?"silkRegenMax":
                type=="paleoil"?"nailUpgrades":(string)p[7]=="Tool Pouch Pickup"?"ToolPouchUpgrades":null;
            if(family==null)continue;
            if(!pickups.ContainsKey(family))pickups[family]=new List<SilkChecklist.Item>();
            string reason;
            int state=mapProgress.Resolve(p,key,byKey,out reason);
            string title=type=="mask"?"面具碎片":type=="spool"?"丝轴碎片":type=="silkheart"?"丝心":type=="paleoil"?"苍白矿油":"工具袋";
            pickups[family].Add(new SilkChecklist.Item{Name=title+" · "+p[1],Location=i,Key=reason,Done=state==2,
                GroupSummary=state==3?"待核实":null});
        }
    }
    List<SilkChecklist.Item> DisplayRows(List<SilkChecklist.Item> visible){
        if(hk||scope!=1)return visible;
        var result=visible.Where(x=>x.Group!="强化").ToList();
        foreach(var group in visible.Where(x=>x.Group=="强化").GroupBy(x=>x.Key.Split(' ')[0])){
            var first=group.First();
            var all=rows.Where(x=>x.Key.StartsWith(group.Key+" ≥ ")).ToList();
            var children=group.ToList();
            List<SilkChecklist.Item> locations;
            if(pickups.TryGetValue(group.Key,out locations))
                children.AddRange(locations.Where(x=>mode==0||(x.GroupSummary==null&&x.Done==(mode==2))));
            result.Add(new SilkChecklist.Item{Key=first.Key,Group="强化",Name=first.Name.Split('·')[0].Trim(),
                CurrentCount=all.Count(x=>x.Done),TargetCount=all.Count,Children=children,Done=all.All(x=>x.Done),GroupSummary=all.Count(x=>x.Done)+" / "+all.Count+" 级"});
        }
        return result;
    }
    async void LoadSlot(){
        Transitions.Before(this);
        if(journalDetail!=null)journalDetail.Close();
        Part<Button>("FilterTitle").ContextMenu=null;
        Part<TextBlock>("Result").Text="";
        if(map!=null)map.Close();if(hkMap!=null)hkMap.Close();
        var slot=profiles.SelectedItem as Game;
        var choice=versions.SelectedItem as VersionChoice;
        int version=++request;
        ResetTracker();
        var old=categories.SelectedItem as Category;
        string previous=old==null?null:old.Name;
        records.Clear();categories.ItemsSource=null;items.ItemsSource=null;
        Part<TextBlock>("Total").Text="—";
        Part<TextBlock>("VersionTitle").Text=choice==null?"":(hk?"槽位 "+slot.ChecklistSlot:slot.SlotName)+"  ·  "+choice.Label;
        Part<TextBlock>("Result").Text="";
        Part<TextBlock>("Title").Text="探索记录";
        Part<Button>("FilterTitle").IsEnabled=choice!=null;
        var empty=Part<TextBlock>("Empty");empty.Visibility=Visibility.Visible;empty.Text="正在读取…";
        if(choice==null){empty.Text="此槽位没有可读取的存档或备份";return;}
        try{
            Func<string,SilkChecklist.Report> read=root=>hk?HallownestChecklist.Read(root):SilkChecklist.Read(slot,root);
            var data=await Task.Run(()=>choice.Path==null?read(choice.Root):SnapshotData.Read(choice.Path,path=>read(System.IO.Path.Combine(path,"data"))));
            if(version!=request||!IsVisible)return;
            world=data.World;mapProgress=data.Map;
            records=data.Items.OrderBy(x=>x.Group=="其他标记").ToList();
            Part<TextBlock>("Total").Text=data.Completion;
            if(!hk)LinkLocations();
            var resume=RestoreView;RestoreView=null;
            if(resume!=null){
                scope=Math.Min(scopes.Count-1,Math.Max(0,resume.Scope));mode=Math.Min(scope==3?4:scope==4?3:2,Math.Max(0,resume.Mode));
                search.Text=resume.Query??"";previous=resume.Category;
            }
            ShowScope(previous);
            if(resume!=null&&resume.Map){
                OpenMap(-1,resume.SilkPosition);
                if(map!=null&&resume.SilkPosition!=null)map.RestorePosition(resume.SilkPosition);
            }
        }catch(Exception ex){if(version==request)empty.Text="读取失败 · "+ex.Message;}
    }
    void ShowScope(string previous){
        for(int i=0;i<scopes.Count;i++){
            scopes[i].Tag=i==scope?"ActiveScope":null;
            scopes[i].SetResourceReference(Control.BackgroundProperty,i==scope?"JournalTabFill":"SecondaryFill");
            scopes[i].SetResourceReference(Control.ForegroundProperty,i==scope?"JournalTabInk":"JournalInk");
            var frame=(Border)scopes[i].Parent;
            if(i==scope)frame.SetResourceReference(Border.BorderBrushProperty,"JournalTabRule");
            else frame.ClearValue(Border.BorderBrushProperty);
        }
        if(records.Count==0)return;
        rows=records.Where(x=>scope>=3?x.Journal==scope:x.Journal==0&&(scope==2||(scope==0?(hk?x.Grub:x.Group=="跳蚤救援"):x.Counts))).ToList();
        if(hk)foreach(var item in rows.Where(r=>r.Grub))item.Group=scope==0?world.Find(item.Key).Region:"幼虫救援";
        Part<TextBlock>("Hint").Text=new[]{
            "按存档中的救援标记统计，房间编号可用于地图搜索。救援本身不直接加分。",
            "双击带「定位」的道具查看地图。展开强化查看等级和已知拾取点，拾取点不重复计分。",
            "包含计分项、跳蚤和其他探索记录。标记数量不代表游戏完成度。",
            "击杀数 / 研究目标。0/0 表示本档不可收集，不计入进度。双击查看原因及地图位置。",
            "1/1 表示已取得，左侧按交付数统计。双击查看鱼饵来源和水域。"
        }[scope];
        if(hk)Part<TextBlock>("Hint").Text=new[]{
            "已救援 "+world.Get("grubsCollected")+" / 46 只。按 44 个地点统计，爱之塔有 3 只。双击定位。",
            world.Get("bossRushMode")=="True"?"神居模式使用预设进度。左侧显示存档记录，清单按可读取的实际标记展示。":"计分项合计 "+rows.Where(x=>x.Done).Sum(x=>x.Points)+" / 112%。每项能力占 2%，其余各占 1%。左侧显示存档记录。",
            "包含计分项目和额外收集记录。双击带「定位」的条目查看对应房间。",
            "游戏记录 "+world.Get("journalNotesCompleted")+" / "+world.Get("journalEntriesTotal")+"。清单含额外条目和不同形态，双击查看详情。"
        }[scope];
        var all=new Category(new[]{hk?"救援地点":"跳蚤救援","计分项目","全部项目","全部怪物","全部鱼类"}[scope],rows);
        var groups=new List<Category>{all};
        if(hk||scope!=0)groups.AddRange(rows.GroupBy(x=>x.Group).Select(x=>new Category(x.Key,x)));
        categories.ItemsSource=groups;
        categories.SelectedItem=groups.FirstOrDefault(x=>x.Name==previous)??all;
    }
    void UpdateResults(){
        var category=categories.SelectedItem as Category;
        if(category==null)return;
        Part<TextBlock>("Title").Text=category.Name;
        var term=search.Text.Trim();
        var matches=rows.Where(x=>
            (x.Name+" "+x.English+" "+x.Key+" "+x.Group+" "+x.Area+" "+x.Rooms+" "+x.BaitHint).IndexOf(term,StringComparison.OrdinalIgnoreCase)>=0);
        var found=matches.Where(x=>categories.SelectedIndex==0||x.Group==category.Name).ToList();
        RenderTracker(category.Name,found,matches);
        int done=found.Count(x=>x.Done);
        int unseen=found.Count(x=>x.Unseen);
        int blocked=found.Count(x=>x.Unavailable);
        var counts=new[]{found.Count,found.Count-done-unseen-blocked,done,unseen,blocked};
        var names=scope==4?new[]{"全部","已取得","已交付","未取得"}:scope==3?new[]{"全部","未完成","已完成","未见过","本档不可收集"}:new[]{"全部","未达成","已达成"};
        var menu=new ContextMenu{Style=(Style)layout.FindResource("StatusPopup")};
        JournalSkin.Bind(menu);
        foreach(int index in scope==4?new[]{0,2,1,3}:scope==3?new[]{0,3,1,2,4}:new[]{0,1,2}){
            int selected=index;
            var option=new MenuItem{Header=names[index],Tag=counts[index],IsChecked=index==mode,Style=(Style)layout.FindResource("StatusOption")};
            option.Click+=(s,e)=>{Transitions.Before(this);mode=selected;UpdateResults();};
            menu.Items.Add(option);
        }
        Part<Button>("FilterTitle").ContextMenu=menu;
        var visible=found.Where(x=>mode==0||(mode==4?x.Unavailable:mode==3?x.Unseen:mode==2?x.Done:!x.Done&&!x.Unseen&&!x.Unavailable)).ToList();
        var view=new ListCollectionView(DisplayRows(visible));
        bool overview=categories.SelectedIndex==0&&mode==0&&term.Length==0;
        if(!overview)view.GroupDescriptions.Add(new PropertyGroupDescription("Group"));
        if(overview!=(items.ItemTemplate!=listItem)){
            items.ItemsSource=null;
            items.ItemsPanel=overview?(ItemsPanelTemplate)layout.FindResource("OverviewPanel"):listPanel;
            items.ItemTemplate=overview?(DataTemplate)layout.FindResource("OverviewItem"):listItem;
            items.ItemContainerStyle=overview?(Style)layout.FindResource("OverviewCell"):null;
        }
        items.ItemsSource=view;
        items.SelectedIndex=-1;
        if(view.Count>0)items.ScrollIntoView(view.GetItemAt(0));
        Part<TextBlock>("Result").Text="·  "+names[mode]+" "+visible.Count;
        var empty=Part<TextBlock>("Empty");
        empty.Visibility=visible.Count==0?Visibility.Visible:Visibility.Collapsed;
        empty.Text=found.Count==0?"没有匹配项目":"暂无「"+names[mode]+"」项目";
    }
}
