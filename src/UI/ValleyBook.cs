using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Media;
using System.Threading.Tasks;

internal sealed partial class ValleyBook:Window {
    static Brush Paint(string hex){var b=(SolidColorBrush)new BrushConverter().ConvertFromString("#"+hex);b.Freeze();return b;}
    static readonly Brush ink=Paint("512811"),edge=Paint("703516"),paper=Paint("FFDE97"),light=Paint("FFF0B7"),wood=Paint("D88037"),slot=Paint("ECC073");
    static readonly string[] groups={"鱼类","制作物品","作物","全物品","烹饪","村民","技能"};
    readonly List<Game> slots;
    readonly List<Button> tabs=new List<Button>();
    readonly Button profile,version,filter,season,prev,next,map;
    readonly TextBlock date=Text("",16),status=Text("",17),pageLabel=Text("",16);
    readonly TextBox search;
    readonly Grid pages=new Grid();
    readonly DockPanel catalog=new DockPanel();
    readonly UniformGrid cells=new UniformGrid{Columns=8,Rows=6};
    readonly StackPanel info=new StackPanel();
    readonly List<ValleyEntry> all=new List<ValleyEntry>();
    List<ValleyEntry> results=new List<ValleyEntry>();
    List<VersionChoice> choices;
    ValleyFarm farm;
    ValleyMap atlas;
    int page,group,request;
    string state="全部",period="四季";
    Game game;
    VersionChoice choice;
    const int PageSize=48;
    static TextBlock Text(string value,int size,Brush color=null){
        return new TextBlock{Text=value,FontSize=size,Foreground=color??ink,VerticalAlignment=VerticalAlignment.Center,TextWrapping=TextWrapping.Wrap};
    }
    static Border Rim(UIElement child,Brush fill,Brush line,int width,int pad=0){
        return new Border{Child=child,Background=fill,BorderBrush=line,BorderThickness=new Thickness(width),Padding=new Thickness(pad),CornerRadius=new CornerRadius(3)};
    }
    internal static Border Frame(UIElement child){
        return Rim(Rim(Rim(Rim(Rim(child,paper,light,3,12),wood,edge,2),wood,wood,5),wood,Paint("FFA849"),3),wood,edge,3);
    }
    internal static Button ButtonFor(string title,bool primary,Action click){
        var b=new Button{Content=title,Template=FarmTheme.buttons,Background=primary?light:paper,Foreground=ink,
            Cursor=Cursors.Hand,MinHeight=38,Margin=new Thickness(2),FontSize=16};
        b.Click+=(s,e)=>click();return b;
    }
    static Image Picture(ImageSource art,int size){
        var img=new Image{Source=art,Width=size,Height=size,Stretch=Stretch.Uniform,VerticalAlignment=VerticalAlignment.Center};
        RenderOptions.SetBitmapScalingMode(img,BitmapScalingMode.NearestNeighbor);return img;
    }
    static ImageSource Art(ValleyEntry row){return row.Npc==null?ValleyArt.Item(row.Texture,row.Index):ValleyArt.Portrait(row.Npc);}
    static void Choose<T>(Button b,IEnumerable<T> entries,Func<T,string> label,Action<T> select){
        var menu=new ContextMenu{PlacementTarget=b,Placement=PlacementMode.Bottom,Background=light,Foreground=ink,BorderBrush=edge,BorderThickness=new Thickness(2),MaxHeight=380,FontSize=16};
        foreach(var entry in entries){
            var item=new MenuItem{Header=label(entry),Foreground=ink,Background=light};
            item.Click+=(s,e)=>select(entry);menu.Items.Add(item);
        }
        menu.IsOpen=true;
    }
    public ValleyBook(Window owner,List<Game> slots,Game selected,string initial){
        this.slots=slots;Title="星露谷物语 · 农场图鉴";Icon=GameIcons.Find(selected)??owner.Icon;
        Width=Math.Min(1120,SystemParameters.WorkArea.Width);Height=Math.Min(752,SystemParameters.WorkArea.Height);
        MinWidth=820;MinHeight=560;WindowStartupLocation=WindowStartupLocation.CenterScreen;
        UseLayoutRounding=true;FontFamily=new FontFamily("Microsoft YaHei UI");FontSize=16;
        var sky=new Grid{Background=FarmTheme.LandscapeBrush};
        var body=new DockPanel();
        var frame=Frame(body);frame.Margin=new Thickness(25,32,25,36);sky.Children.Add(frame);Content=sky;
        var top=new DockPanel{Margin=new Thickness(0,0,0,10)};
        DockPanel.SetDock(top,Dock.Top);body.Children.Add(top);
        var title=Text("农场图鉴",24);title.FontWeight=FontWeights.Bold;title.Margin=new Thickness(4,0,16,0);top.Children.Add(title);
        profile=ButtonFor("",false,()=>Choose(profile,this.slots,g=>g.SlotName,g=>LoadSlot(g,null)));
        profile.MaxWidth=156;top.Children.Add(profile);
        version=ButtonFor("",false,()=>Choose(version,choices,c=>c.Label+"  "+(c.Path==null?"":c.Description),Read));
        version.MaxWidth=174;top.Children.Add(version);
        var refresh=ButtonFor("刷新",false,()=>LoadSlot(game,choice==null?null:choice.Path));
        DockPanel.SetDock(refresh,Dock.Right);top.Children.Add(refresh);
        map=ButtonFor("村民地图",true,OpenMap);map.Width=104;DockPanel.SetDock(map,Dock.Right);top.Children.Add(map);
        date.TextAlignment=TextAlignment.Center;top.Children.Add(date);
        var bar=new UniformGrid{Rows=1,Margin=new Thickness(0,0,0,9)};
        DockPanel.SetDock(bar,Dock.Top);body.Children.Add(bar);
        for(int i=0;i<groups.Length;i++){
            int index=i;
            var button=ButtonFor(groups[i],false,()=>SelectTab(index));
            var label=new StackPanel{Orientation=Orientation.Horizontal};
            label.Children.Add(Picture(i==5?ValleyArt.Portrait("Abigail"):i==1?ValleyArt.Item("TileSheets/Craftables",12):ValleyArt.Item(null,new[]{128,388,24,72,194,0,386}[i]),28));
            var t=Text(groups[i],16);t.Margin=new Thickness(5,0,0,0);label.Children.Add(t);
            button.Height=49;button.Content=label;tabs.Add(button);bar.Children.Add(button);
        }
        body.Children.Add(pages);pages.Children.Add(catalog);body=catalog;
        var tools=new DockPanel{Margin=new Thickness(1,1,1,10)};
        DockPanel.SetDock(tools,Dock.Top);body.Children.Add(tools);
        search=new TextBox{Width=182,Background=light,Foreground=ink,BorderBrush=edge,BorderThickness=new Thickness(2),Padding=new Thickness(6,2,6,2),VerticalContentAlignment=VerticalAlignment.Center};
        search.TextChanged+=(s,e)=>Filter();DockPanel.SetDock(search,Dock.Right);tools.Children.Add(search);
        var find=Text("搜索  ",16);DockPanel.SetDock(find,Dock.Right);tools.Children.Add(find);
        filter=ButtonFor("全部 ▾",false,SelectFilter);filter.MinWidth=107;tools.Children.Add(filter);
        season=ButtonFor("四季 ▾",false,()=>Choose(season,new[]{"四季","春","夏","秋","冬"},x=>x,x=>{period=x;Filter();}));
        season.MinWidth=80;tools.Children.Add(season);
        status.Margin=new Thickness(12,0,4,0);tools.Children.Add(status);
        var inspector=Rim(new ScrollViewer{Content=info,VerticalScrollBarVisibility=ScrollBarVisibility.Auto},light,Paint("AC602B"),3,13);
        inspector.Width=285;inspector.Margin=new Thickness(14,0,0,0);DockPanel.SetDock(inspector,Dock.Right);body.Children.Add(inspector);
        var nav=new StackPanel{Orientation=Orientation.Horizontal,HorizontalAlignment=HorizontalAlignment.Center,Margin=new Thickness(0,6,0,0)};
        prev=ButtonFor("◀",false,()=>Flip(-1));next=ButtonFor("▶",false,()=>Flip(1));prev.Width=next.Width=52;
        pageLabel.Width=120;pageLabel.TextAlignment=TextAlignment.Center;nav.Children.Add(prev);nav.Children.Add(pageLabel);nav.Children.Add(next);
        DockPanel.SetDock(nav,Dock.Bottom);body.Children.Add(nav);
        body.Children.Add(cells);cells.MouseWheel+=(s,e)=>Flip(e.Delta>0?-1:1);
        KeyDown+=(s,e)=>{if(group!=6&&e.Key==Key.PageDown)Flip(1);if(group!=6&&e.Key==Key.PageUp)Flip(-1);if(e.Key==Key.Escape)Close();};
        Closed+=(s,e)=>{request++;if(atlas!=null)atlas.Close();};
        Loaded+=(s,e)=>LoadSlot(selected,initial);
    }
    void LoadSlot(Game selected,string path){
        game=selected;choices=VersionChoice.For(game,this);
        profile.Content=game.SlotName.Split('_')[0]+" ▾";profile.ToolTip=game.SlotName;
        Read(choices.FirstOrDefault(x=>x.Path==path)??choices.FirstOrDefault());
    }
    async void Read(VersionChoice c){
        int seq=++request;
        if(atlas!=null)atlas.Close();
        choice=c;var g=game;
        version.Content=(c==null?"无存档":c.Label)+" ▾";version.ToolTip=c==null?"":c.Description;
        map.IsEnabled=false;farm=null;all.Clear();date.Text="";
        SelectTab(group);status.Text=c==null?"此农场暂无存档":"读取中…";
        if(c==null)return;
        try{
            ValleyFarm parsed=null;
            Func<string,List<ValleyEntry>> parse=path=>{parsed=new ValleyFarm(g,path);return ValleyEntry.Read(parsed).ToList();};
            var records=await Task.Run(()=>c.Path==null?parse(c.Root):SnapshotData.Read(c.Path,r=>parse(System.IO.Path.Combine(r,"data"))));
            if(seq!=request)return;
            farm=parsed;all.AddRange(records);map.IsEnabled=true;date.Text=farm.Date;
            profile.Content=farm.Farm+" ▾";Filter();
        }catch(Exception ex){if(request==seq){status.Text="读取失败";info.Children.Add(Text(ex.Message,16));}}
    }
    void OpenMap(){
        if(atlas!=null){atlas.Activate();return;}
        atlas=new ValleyMap(this,farm,choice.Label);atlas.Closed+=(s,e)=>atlas=null;atlas.Show();
    }
    void SelectTab(int index){
        group=index;state="全部";period="四季";search.Clear();
        for(int i=0;i<tabs.Count;i++)tabs[i].Background=i==index?Paint("FFAA46"):light;
        filter.Visibility=index>=5?Visibility.Collapsed:Visibility.Visible;
        season.Visibility=index==0||index==2?Visibility.Visible:Visibility.Collapsed;
        Filter();
    }
    void SelectFilter(){
        var options=group==3?new[]{"全部"}.Concat(all.Where(x=>x.Npc==null&&x.Group!="技能").Select(x=>x.Group).Distinct().OrderBy(x=>x)):
            new[]{"全部",group==0?"已捕获":group==2?"已出货":"已完成",group==0?"未捕获":group==2?"未出货":"未完成"};
        Choose(filter,options,x=>x,x=>{state=x;Filter();});
    }
    void Filter(){
        catalog.Visibility=group==6&&farm!=null?Visibility.Collapsed:Visibility.Visible;
        if(pages.Children.Count>1)pages.Children.RemoveAt(1);
        if(group==6&&farm!=null){pages.Children.Add(SkillPage());return;}
        filter.Content=state+" ▾";season.Content=period+" ▾";
        string q=search.Text.Trim();
        results=all.Where(x=>group==3?x.Npc==null&&x.Group!="技能":group==1?x.Craft:x.Group==groups[group])
            .Where(x=>state=="全部"||(group==3?x.Group==state:x.Done==state.StartsWith("已")))
            .Where(x=>period=="四季"||x.Season=="四季"||(x.Season??"").Contains(period))
            .Where(x=>q==""||(x.Name+" "+x.Key+" "+x.Recipe+" "+x.Location+" "+x.Materials).IndexOf(q,StringComparison.OrdinalIgnoreCase)>=0).ToList();
        status.Text=results.Count+" 项"+(results.Any(x=>x.Done.HasValue)&&group!=3?"   ·   "+(group==0?"已捕获 ":group==2?"已出货 ":"已完成 ")+results.Count(x=>x.Done==true):"");
        page=0;RenderPage();
    }
    void Flip(int direction){
        int target=page+direction;
        if(target>=0&&target*PageSize<results.Count){page=target;RenderPage();}
    }
    void RenderPage(){
        cells.Children.Clear();info.Children.Clear();
        pageLabel.Text=(page+1)+" / "+Math.Max(1,(results.Count+PageSize-1)/PageSize);
        prev.IsEnabled=page>0;next.IsEnabled=(page+1)*PageSize<results.Count;
        if(results.Count==0){info.Children.Add(Text("暂无匹配的条目",16));return;}
        Button active=null;
        foreach(var entry in results.Skip(page*PageSize).Take(PageSize)){
            var row=entry;
            var art=Art(row);
            var icon=new Grid();
            if(art==null)icon.Children.Add(Text(row.Name,12));
            else icon.Children.Add(new Viewbox{Child=Picture(art,42),Stretch=Stretch.Uniform,MaxHeight=43,MaxWidth=43});
            if(row.Count.HasValue){
                var count=Text(row.Count.Value.ToString(),15,Brushes.White);
                count.FontWeight=FontWeights.Bold;
                count.Effect=new System.Windows.Media.Effects.DropShadowEffect{Color=Colors.Black,ShadowDepth=1,BlurRadius=2,Opacity=1};
                var badge=new Border{Child=count,Padding=new Thickness(3,0,3,0),Background=Paint("92532A"),CornerRadius=new CornerRadius(3),
                    HorizontalAlignment=HorizontalAlignment.Right,VerticalAlignment=VerticalAlignment.Bottom,Margin=new Thickness(0,0,-5,-3)};
                icon.Children.Add(badge);
            }
            Button b=null;
            Action select=()=>{
                if(active!=null)active.Background=slot;
                active=b;b.Background=Paint("FFFAAE");ShowInfo(row,art);
            };
            b=ButtonFor("",false,select);
            if(row.Npc!=null)OnDoubleClick(b,()=>ValleyMap.Detail(this,farm,row.Npc,farm.Season,farm.Day,farm.Rain));
            b.MinHeight=0;b.Content=icon;b.ToolTip=row.Name+(row.Note==null?"":" · "+row.Note);b.Background=slot;
            b.GotKeyboardFocus+=(s,e)=>select();
            cells.Children.Add(b);
            if(active==null)select();
        }
    }
    internal static void OnDoubleClick(Button button,Action open){
        button.MouseDoubleClick+=(s,e)=>{if(e.ChangedButton==MouseButton.Left){e.Handled=true;open();}};
        button.PreviewKeyDown+=(s,e)=>{if(e.Key==Key.Enter&&!e.IsRepeat){e.Handled=true;open();}};
    }
    internal static FrameworkElement HeartMeter(ValleyFarm farm,string npc){
        int limit=farm.HeartLimit(npc),points;
        farm.Hearts.TryGetValue(npc,out points);
        var meter=new UniformGrid{Rows=1,Height=21,Width=limit==14?224:170,Margin=new Thickness(0,5,0,4),HorizontalAlignment=HorizontalAlignment.Center,
            ToolTip=points+" 点"+(limit==8?" · 赠送花束后可解锁最后两颗心":"")};
        for(int i=0;i<Math.Max(10,limit);i++){
            var heart=ValleyArt.Sprite("Cursors",i<points/250&&i<limit?211:218,428,7,6);
            bool full=i<points/250&&i<limit;
            FrameworkElement cell=heart!=null?(FrameworkElement)Picture(heart,14):Text(full?"♥":"♡",14,Brushes.Firebrick);
            if(i>=limit)cell=new Border{Width=14,Height=12,Background=Brushes.Gray,
                OpacityMask=new ImageBrush(ValleyArt.Sprite("Cursors",211,428,7,6)),Opacity=.6};
            meter.Children.Add(cell);
        }
        return meter;
    }
    void Villager(string id,ImageSource art){
        var name=Text(ValleyArt.Name(id),21);name.FontWeight=FontWeights.Bold;name.TextAlignment=TextAlignment.Center;
        info.Children.Add(Rim(name,Paint("FFCC74"),wood,1,4));
        if(art!=null)info.Children.Add(Picture(art,102));
        info.Children.Add(HeartMeter(farm,id));
        Action<string,string> property=(label,value)=>{
            var line=new DockPanel{Margin=new Thickness(4,5,2,5)};
            var key=Text(label,15);key.Width=74;key.FontWeight=FontWeights.Bold;
            line.Children.Add(key);line.Children.Add(Text(value,15));
            info.Children.Add(new Border{Child=line,BorderBrush=wood,BorderThickness=new Thickness(0,0,0,1)});
        };
        string relation;
        property("关系",farm.Relations.TryGetValue(id,out relation)?relation:"尚未结识");
        property("生日",ValleyArt.Birthday(id));
        if(farm.LivesHere(id))property("现居","农舍");
        property(farm.LivesHere(id)?"原住处":"住处",ValleyArt.Home(id));
        int gifts;farm.Gifts.TryGetValue(id,out gifts);
        property("本周送礼",gifts+" 次");
        var favorites=new WrapPanel();
        foreach(var key in ValleyGifts.Favorites(id)){
            var gift=all.FirstOrDefault(x=>x.Key=="(O)"+key);
            if(gift==null)continue;
            var sprite=Art(gift);
            if(sprite==null)continue;
            var icon=Picture(sprite,26);icon.ToolTip=gift.Name;icon.Margin=new Thickness(2);
            favorites.Children.Add(icon);
        }
        if(favorites.Children.Count>0){
            var heading=Text("最爱礼物",15);heading.Margin=new Thickness(4,7,0,4);heading.FontWeight=FontWeights.Bold;
            info.Children.Add(heading);info.Children.Add(favorites);
        }
    }
    void ShowInfo(ValleyEntry row,ImageSource art){
        info.Children.Clear();
        if(row.Npc!=null){Villager(row.Npc,art);info.BringIntoView(new Rect(0,0,1,1));return;}
        if(art!=null)info.Children.Add(Picture(art,76));
        var title=Text(row.Name,22);title.FontWeight=FontWeights.Bold;title.TextAlignment=TextAlignment.Center;
        title.Margin=new Thickness(0,6,0,4);info.Children.Add(title);
        if(row.Price>0){
            var price=new StackPanel{Orientation=Orientation.Horizontal,HorizontalAlignment=HorizontalAlignment.Center,Margin=new Thickness(0,6,0,0)};
            var amount=Text(row.Price.ToString(),19);amount.FontWeight=FontWeights.Bold;
            price.Children.Add(amount);
            var coin=ValleyArt.Sprite("Cursors",193,373,9,9);
            var symbol=coin==null?(FrameworkElement)Text("🪙",18):Picture(coin,18);
            symbol.Margin=new Thickness(5,0,0,0);symbol.VerticalAlignment=VerticalAlignment.Center;
            price.Children.Add(symbol);info.Children.Add(price);
        }
        info.Children.Add(new Border{Height=2,Background=wood,Margin=new Thickness(0,12,0,5)});
        Action<string,string> field=(label,value)=>{
            if(String.IsNullOrWhiteSpace(value))return;
            var line=Text(label+value,16);line.Margin=new Thickness(0,6,0,0);line.LineHeight=23;info.Children.Add(line);
        };
        field("季节    ",row.Season);field("时段    ",row.Time);field("天气    ",row.Weather);
        field("",row.Growth);field(row.Group=="鱼类"?"水域    ":"",row.Location);
        field("材料    ",row.Materials);field("",row.Description);
        field("",row.Note);
        info.BringIntoView(new Rect(0,0,1,1));
    }
}
