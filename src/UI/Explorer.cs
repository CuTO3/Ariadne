using System;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Markup;
using System.Threading.Tasks;
using System.Collections.Generic;

internal sealed class ExploreRow {
    public string Group {get;private set;}
    internal WandConfig Wand;
    public bool IsWand {get{return Wand!=null;}}
    public FrameworkElement WandPreview {get{return IsWand?WandCard.Summary(Wand):null;}}
    internal string EnemyId;
    public string Extra,Zone,Progress,SearchAlias;
    public double X=-1,Y=-1;
    public string Glyph {get;set;}
    public string ShortName {get{
        if(Zone==null||!Name.StartsWith(Zone+" · ",StringComparison.Ordinal))return Name;
        return Name.Substring(Zone.Length+3);
    }}
    public string TileLabel {get{
        int split=ShortName.LastIndexOf(" · ",StringComparison.Ordinal);
        return split<0?ShortName:ShortName.Substring(split+3);
    }}
    public string Badge {get{return !String.IsNullOrEmpty(Progress)?Progress:Done==true?"✓":"";}}
    public ToolTip SpellToolTip {get{return Group=="法术"?new NoitaSpellTip(new WandConfig.Card{Id=Extra,Name=Name,Uses=-1},Area):null;}}
    public object OverviewToolTip {get{return SpellToolTip??(object)OverviewTip;}}
    public string OverviewTip {get{return Group+" · "+Name+"  "+Badge+"\n"+Area+(Zone==null?"":"\n"+Zone+" · 双击定位");}}
    public string Name {get;set;}
    public string Area {get;set;}
    public bool? Done {get;set;}
    public string Mark {get{return Progress!=null?"":Done==null?"·":Done.Value?"✓":"○";}}
    public string State {get{return Progress??"";}}
    public string LocationHint {get{return Zone==null?"":"定位 ↗";}}
    public bool Hunter {get{return false;}}
    public bool Branch {get{return false;}}
    public object Children {get{return null;}}
    public ImageSource Ring {get{return null;}}
    public ImageSource Icon {get;set;}
    public ExploreRow(string group,string name,string detail,bool? done=null,string extra=""){
        Glyph=group.Contains("击杀")||group.Contains("敌人")?"☠":group.Contains("法")?"✧":group.Contains("天赋")?"✦":group.Contains("牌")?"♠":"◆";
        Group=group;Name=name;Area=detail;Done=done;Extra=extra;
    }
}

internal sealed class Explorer:Window {
    internal static Window Create(Window owner,List<Game> slots,Game selected,string initial){
        if(selected.Preset==StardewFarms.Preset)return new ValleyBook(owner,slots,selected,initial);
        return new Explorer(owner,slots,selected,initial);
    }
    internal static bool Supports(Game g){
        return AdventureBook.Supports(g)||g!=null&&new[]{"stardew","spire","spire2","spire2mod","cultist","noita"}.Contains(g.Preset);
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
    AdventureBook book;
    readonly ComboBox chapter=new ComboBox{Visibility=Visibility.Collapsed,MaxWidth=290,MaxDropDownHeight=320};
    readonly ItemsPanelTemplate listPanel;
    readonly DataTemplate listItem;
    int request,mode;
    T Part<T>(string name) where T:FrameworkElement{return (T)view.FindName(name);}
    public Explorer(Window owner,List<Game> slots,Game selected,string initial){
        Icon=GameIcons.Find(selected)??owner.Icon;
        Width=976;Height=Math.Min(766,SystemParameters.WorkArea.Height);
        MinWidth=780;MinHeight=480;FontSize=16;WindowStartupLocation=WindowStartupLocation.CenterScreen;
        using(var stream=GetType().Assembly.GetManifestResourceStream("SilkLayout"))view=(Grid)XamlReader.Load(stream);
        JournalSkin.Bind(this);Content=view;
        if(selected.Preset=="noita"){
            view.Resources["GalleryWidth"]=100.0;
            view.Resources["GalleryHeight"]=92.0;
            view.Resources["GalleryIconHeight"]=46.0;
            view.Resources["GalleryLabel"]=14.0;
        }
        HollowFrame.Surround(Part<Border>("ChecklistRail"),-9,68);
        HollowFrame.Surround(Part<Border>("ChecklistFrame"),-12,88);
        categories=Part<ListBox>("Categories");items=Part<ListBox>("Items");
        listPanel=items.ItemsPanel;listItem=items.ItemTemplate;
        profiles=Part<ListBox>("Profiles");versions=Part<ComboBox>("Versions");search=Part<TextBox>("Search");
        var heading=selected.Name.Split(new[]{" · "},StringSplitOptions.None)[0];
        Title=heading+" · 探索清单";
        Part<TextBlock>("GameHeading").Text=heading;
        Part<TextBlock>("TotalLabel").Text=selected.Preset=="noita"?"本局与图鉴":"存档记录";
        Part<TextBlock>("Total").FontSize=20;
        var bar=Part<WrapPanel>("Scopes");
        map=AppWindow.Button("世界地图",false,()=>OpenMap(null));
        if(selected.Preset=="noita"||AdventureBook.Supports(selected))bar.Children.Add(map);
        if(selected.Preset=="noita"){
            bar.Children.Add(AppWindow.Button("法杖保存库",false,()=>WandLibrary.Open(this,null)));
            items.PreviewMouseLeftButtonUp+=(s,e)=>{
                var box=ItemsControl.ContainerFromElement(items,e.OriginalSource as DependencyObject) as ListBoxItem;
                var row=box==null?null:box.Content as ExploreRow;
                if(row!=null&&row.Wand!=null&&items.SelectedItem==row){
                    e.Handled=true;
                    new WandWindow(this,row.Wand).ShowDialog();
                }
            };
            items.PreviewKeyDown+=(s,e)=>{
                var row=items.SelectedItem as ExploreRow;
                if(e.Key==System.Windows.Input.Key.Enter&&row!=null&&row.EnemyId!=null){
                    e.Handled=true;new NoitaEnemyWindow(this,row).ShowDialog();return;
                }
                if(e.Key==System.Windows.Input.Key.Enter&&row!=null&&row.Wand!=null){
                    e.Handled=true;
                    new WandWindow(this,row.Wand).ShowDialog();
                }
            };
        }
        chapter.ToolTip=selected.Preset=="deltarune"?"查看本槽位的玩家档或通关档":"选择查看的存档，备份与恢复覆盖整个游戏存档目录";
        MapChrome.StylePicker(chapter);
        bar.Children.Add(chapter);
        chapter.SelectionChanged+=(s,e)=>{if(book!=null&&chapter.SelectedItem!=null&&(string)chapter.SelectedItem!=book.Selected)LoadVersion();};
        bar.Children.Add(AppWindow.Button("刷新",false,LoadVersion));
        if(selected.Preset=="deltarune"){
            var factory=new FrameworkElementFactory(typeof(System.Windows.Controls.Primitives.UniformGrid));
            factory.SetValue(System.Windows.Controls.Primitives.UniformGrid.ColumnsProperty,3);
            profiles.ItemsPanel=new ItemsPanelTemplate(factory);
            profiles.MaxHeight=196;
        }
        profiles.ItemsSource=slots.Select((g,i)=>new {Game=g,ChecklistSlot=g.Preset=="deltarune"?(g.Number==0?"旧档":((g.Number-1)%3+1).ToString()):g.Preset=="celeste"?g.SlotName.Split('.')[0]:(i+1).ToString(),SlotName=g.SlotName??g.Name}).ToList();
        profiles.SelectionChanged+=(s,e)=>{
            slot=profiles.SelectedIndex<0?null:slots[profiles.SelectedIndex];
            if(slot==null)return;
            var choices=slot.Vault==null?new List<VersionChoice>{new VersionChoice{Root=slot.Source,Label="原版章节 · 只读",Description="不包含模组关卡"}}:VersionChoice.For(slot,this);
            versions.ItemsSource=choices;
            versions.SelectedItem=choices.FirstOrDefault(c=>c.Path==initial)??choices.FirstOrDefault();
            initial=null;
            if(choices.Count==0)LoadVersion();
        };
        versions.SelectionChanged+=(s,e)=>{chapter.SelectedIndex=-1;LoadVersion();};
        items.MouseDoubleClick+=(s,e)=>{
            var row=items.SelectedItem as ExploreRow;
            if(row==null||ItemsControl.ContainerFromElement(items,e.OriginalSource as DependencyObject)==null)return;
            if(row.EnemyId!=null){e.Handled=true;new NoitaEnemyWindow(this,row).ShowDialog();return;}
            if(row.Wand!=null)return;
            if(row.Zone!=null)OpenMap(row);
            else if(categories.SelectedIndex==0){
                categories.SelectedItem=categories.Items.Cast<Shelf>().First(x=>x.Name==row.Group);
                items.SelectedItem=row;items.ScrollIntoView(row);
            }
        };
        categories.SelectionChanged+=(s,e)=>{mode=0;Filter();};
        search.TextChanged+=(s,e)=>Filter();
        Part<Button>("FilterTitle").Click+=(s,e)=>{
            var menu=Part<Button>("FilterTitle").ContextMenu;
            if(menu!=null){menu.PlacementTarget=(Button)s;menu.Placement=System.Windows.Controls.Primitives.PlacementMode.Bottom;menu.IsOpen=true;}
        };
        items.SelectionChanged+=(s,e)=>{
            var row=items.SelectedItem as ExploreRow;
            Part<Border>("Inspector").Visibility=row==null||row.IsWand||(slot!=null&&slot.Preset=="noita"&&categories.SelectedIndex==0)||String.IsNullOrEmpty(row.Extra)?Visibility.Collapsed:Visibility.Visible;
            Part<TextBox>("Raw").Text=row==null?"":row.Extra;
        };
        Loaded+=(s,e)=>{profiles.SelectedIndex=slots.IndexOf(selected);search.Focus();};
        Closed+=(s,e)=>{request++;if(atlas!=null)atlas.Close();};
    }
    void OpenMap(ExploreRow target){
        if(atlas!=null){atlas.Activate();if(atlas is AdventureMap)((AdventureMap)atlas).Locate(target);return;}
        if(AdventureBook.Supports(slot)&&book!=null)atlas=new AdventureMap(this,book,Part<TextBlock>("VersionTitle").Text,target);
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
        var key=chapter.SelectedItem as string;
        book=null;chapter.Visibility=Visibility.Collapsed;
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
            Func<string,AdventureBook> parse=path=>AdventureBook.Read(game,path,key);
            var data=await Task.Run(()=>choice.Path==null?parse(choice.Root):SnapshotData.Read(choice.Path,root=>parse(System.IO.Path.Combine(root,"data"))));
            if(id!=request)return;
            if(game.Preset=="deltarune"||game.Preset=="undertale")DeltaIcons.Bind(data,game.Preset=="deltarune");
            if(game.Preset=="deltarune"){
                var order=new[]{"怪物","物品","关键物品","武器","防具","宝箱与奖励","照片","线索","隐藏收集","暗影水晶","队伍"}.ToList();
                rows.AddRange(data.Rows.OrderBy(r=>order.IndexOf(r.Group)));
            }else rows.AddRange(data.Rows);
            chapter.ItemsSource=data.Choices;chapter.SelectedItem=data.Selected;
            chapter.Visibility=data.Choices.Length>1?Visibility.Visible:Visibility.Collapsed;
            book=data;
            if(AdventureBook.Supports(game)){
                map.IsEnabled=book.Rooms.Count>0||rows.Any(x=>x.Zone!=null);
                map.ToolTip=map.IsEnabled?"查看此版本的收集地图":"未找到可定位的地图数据";
                ToolTipService.SetShowOnDisabled(map,true);
                if(book.Selected!=null)Part<TextBlock>("VersionTitle").Text+=" · "+(game.Preset=="deltarune"&&game.Number>0?book.Selected.Split('·').Last().Trim():book.Selected);
            }
            Part<TextBlock>("Total").Text=rows.Count+" 项";
            Part<TextBlock>("Hint").Text=map.IsEnabled&&AdventureBook.Supports(game)?"双击带位置的条目查看地图。"+(game.Preset=="celeste"?"":game.Preset=="deltarune"&&game.Number>0?"仅备份本槽位的玩家档与通关档。":"备份与恢复覆盖整个存档目录。"):"双击图标进入分类，选择条目查看补充信息。";
            if(game.Preset=="noita")Part<TextBlock>("Hint").Text="单击法杖查看配置并保存。双击怪物查看生命、伤害耐性与弱点。";
            var groups=rows.GroupBy(r=>r.Group).Select(g=>new Shelf{Name=g.Key,CountLabel=game.Preset!="noita"&&g.All(x=>x.Done.HasValue)?g.Count(x=>x.Done==true)+" / "+g.Count():g.Count().ToString()}).ToList();
            if(groups.Count>0)groups.Insert(0,new Shelf{Name=game.Preset=="noita"?"图鉴总览":"全部项目",CountLabel=rows.Count.ToString()});
            categories.ItemsSource=groups;
            if(groups.Count>0)categories.SelectedIndex=0;else empty.Text="这个版本没有可展示的记录";
        }catch(Exception ex){if(id==request){empty.Visibility=Visibility.Visible;empty.Text="无法读取清单 · "+ex.Message;map.IsEnabled=false;}}
    }
    void Filter(){
        var shelf=categories.SelectedItem as Shelf;
        var term=search.Text.Trim();
        var found=rows.Where(x=>shelf!=null&&(categories.SelectedIndex==0||x.Group==shelf.Name)&&(x.Name+" "+x.Area+" "+x.Zone+" "+x.Extra+" "+x.SearchAlias).IndexOf(term,StringComparison.OrdinalIgnoreCase)>=0).ToList();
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
        bool grid=categories.SelectedIndex==0&&mode==0&&term.Length==0;
        if(grid!=(items.ItemsPanel!=listPanel)){
            items.ItemsSource=null;
            items.ItemsPanel=grid?(ItemsPanelTemplate)view.FindResource("OverviewPanel"):listPanel;
            items.ItemTemplate=grid?(DataTemplate)view.FindResource("AdventureItem"):listItem;
            items.ItemContainerStyle=grid?(Style)view.FindResource("OverviewCell"):null;
        }
        if(grid&&slot!=null&&(slot.Preset=="deltarune"||slot.Preset=="undertale"||slot.Preset=="noita")){
            var grouped=new System.Windows.Data.ListCollectionView(visible);
            grouped.GroupDescriptions.Add(new System.Windows.Data.PropertyGroupDescription("Group"));
            items.GroupStyle[0].Panel=new ItemsPanelTemplate(new FrameworkElementFactory(typeof(StackPanel)));
            items.ItemsSource=grouped;
        }else items.ItemsSource=visible;
        if(visible.Count!=0)items.ScrollIntoView(visible[0]);
        Part<TextBlock>("Empty").Visibility=visible.Count==0?Visibility.Visible:Visibility.Collapsed;
        Part<TextBlock>("Empty").Text="没有匹配的记录";
    }
    static bool Matches(ExploreRow row,int mode){return mode==0||(mode==1?row.Done==false:mode==2?row.Done==true:row.Done==null);}
}
