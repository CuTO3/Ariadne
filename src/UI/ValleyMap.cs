using System;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Collections.Generic;

internal sealed class ValleyMap:Window {
    readonly ValleyFarm farm;
    int season,day,time=1200;
    bool rain;
    readonly Canvas board=new Canvas{Width=1200,Height=720};
    readonly StackPanel people=new StackPanel();
    readonly TextBox search=new TextBox{FontSize=16,Padding=new Thickness(8,6,8,6)};
    readonly TextBlock date=Label("",17),clock=Label("",17),caption=Label("",14);
    readonly Button weather;
    readonly List<Button> seasons=new List<Button>();
    static TextBlock Label(string text,int size=16,string color="Ink"){
        var t=new TextBlock{Text=text,FontSize=size,TextWrapping=TextWrapping.Wrap,VerticalAlignment=VerticalAlignment.Center};
        t.SetResourceReference(TextBlock.ForegroundProperty,"Journal"+color);return t;
    }
    static string DateText(int s,int d){return "春夏秋冬"[s].ToString()+d+"日 · 周"+"日一二三四五六"[d%7];}
    static string Clock(int stamp){return (stamp/100).ToString("00")+":"+(stamp%100).ToString("00");}
    static Image Picture(ImageSource image,double size){
        var img=new Image{Source=image,Width=size,Height=size,Stretch=Stretch.Uniform};
        RenderOptions.SetBitmapScalingMode(img,BitmapScalingMode.NearestNeighbor);return img;
    }
    static void Frame(Window window){
        window.FontFamily=new FontFamily("Microsoft YaHei UI");window.FontSize=16;
        var colors=new[]{"FFF0B7","FFDE97","512811","753B19","8D300E","994C21","386423"};
        int n=0;
        foreach(string key in "Sheet Rail Ink Quiet Accent Line Done".Split())
            window.Resources["Journal"+key]=new BrushConverter().ConvertFromString("#"+colors[n++]);
        window.SetResourceReference(BackgroundProperty,"JournalRail");
        window.WindowStartupLocation=WindowStartupLocation.CenterOwner;
        window.KeyDown+=(s,e)=>{if(e.Key==Key.Escape)window.Close();};
    }
    internal ValleyMap(Window owner,ValleyFarm save,string version){
        Owner=owner;Icon=owner.Icon;farm=save;season=farm.Season;day=farm.Day;rain=farm.Rain;
        Title="星露谷 · 村民地图  /  "+farm.Farm+" · "+version;
        Width=Math.Min(1200,SystemParameters.WorkArea.Width);Height=Math.Min(746,SystemParameters.WorkArea.Height);
        MinWidth=850;MinHeight=540;Frame(this);
        var root=new DockPanel();
        root.SetResourceReference(Panel.BackgroundProperty,"JournalRail");
        Content=ValleyBook.Frame(root);
        var side=new DockPanel{Width=228,Margin=new Thickness(0,0,18,0)};
        root.Children.Add(side);
        var head=new StackPanel();
        DockPanel.SetDock(head,Dock.Top);side.Children.Add(head);
        head.Children.Add(Label("村民行踪",25,"Accent"));
        caption.Margin=new Thickness(0,7,0,10);head.Children.Add(caption);
        search.SetResourceReference(BackgroundProperty,"JournalSheet");
        search.SetResourceReference(ForegroundProperty,"JournalInk");
        search.SetResourceReference(BorderBrushProperty,"JournalLine");
        search.ToolTip="输入姓名或地点";head.Children.Add(search);
        search.TextChanged+=(s,e)=>Draw();
        side.Children.Add(new ScrollViewer{Content=people,VerticalScrollBarVisibility=ScrollBarVisibility.Auto,Margin=new Thickness(0,8,0,0)});
        var main=new DockPanel();root.Children.Add(main);
        var top=new StackPanel();DockPanel.SetDock(top,Dock.Top);main.Children.Add(top);
        var line=new WrapPanel();top.Children.Add(line);
        for(int i=0;i<4;i++){
            int n=i;
            var b=ValleyBook.ButtonFor("春夏秋冬"[i].ToString(),false,()=>{season=n;Draw();});
            b.Width=44;seasons.Add(b);line.Children.Add(b);
        }
        line.Children.Add(ValleyBook.ButtonFor("‹",false,()=>{day=day==1?28:day-1;Draw();}));
        date.Width=158;date.TextAlignment=TextAlignment.Center;line.Children.Add(date);
        line.Children.Add(ValleyBook.ButtonFor("›",false,()=>{day=day%28+1;Draw();}));
        weather=ValleyBook.ButtonFor("",false,()=>{rain=!rain;Draw();});weather.Width=66;line.Children.Add(weather);
        var slider=new Slider{Minimum=36,Maximum=155,Value=72,TickFrequency=1,IsSnapToTickEnabled=true,IsMoveToPointEnabled=true,VerticalAlignment=VerticalAlignment.Center};
        line.Children.Add(ValleyBook.ButtonFor("存档当天",false,()=>{season=farm.Season;day=farm.Day;rain=farm.Rain;slider.Value=72;search.Clear();Draw();}));
        var timeBar=new DockPanel{Margin=new Thickness(6,14,8,12)};
        top.Children.Add(timeBar);clock.Width=75;timeBar.Children.Add(clock);
        slider.ValueChanged+=(s,e)=>{int tick=(int)slider.Value;time=tick/6*100+tick%6*10;Draw();};
        timeBar.Children.Add(slider);
        var hint=Label("按日程推算目的地，室内标注建筑。途中、节庆、随机行程与模组可能有偏差。点击头像查看详情。",14,"Quiet");
        hint.Margin=new Thickness(0,12,0,0);DockPanel.SetDock(hint,Dock.Bottom);main.Children.Add(hint);
        main.Children.Add(new Viewbox{Child=board,Stretch=Stretch.Uniform});
        Draw();
    }
    void Draw(){
        board.Children.Clear();people.Children.Clear();
        for(int i=0;i<4;i++){
            seasons[i].FontWeight=i==season?FontWeights.Bold:FontWeights.Normal;
            seasons[i].Background=i==season?new SolidColorBrush(Color.FromRgb(255,171,70)):Brushes.LemonChiffon;
        }
        date.Text=DateText(season,day);clock.Text=Clock(time);weather.Content=rain?"雨天":"晴天";
        var art=ValleyArt.SeasonMap(ValleyFarm.Seasons[season]);
        if(art!=null){
            var map=new Image{Source=art,Width=board.Width,Height=board.Height,Stretch=Stretch.Fill};
            RenderOptions.SetBitmapScalingMode(map,BitmapScalingMode.NearestNeighbor);board.Children.Add(map);
        }else{
            var tip=Label("未导入地图素材，请运行 ops/import-valley-art.ps1。左侧仍可查看村民日程。",22);
            Canvas.SetTop(tip,320);Canvas.SetLeft(tip,130);board.Children.Add(tip);
        }
        var used=new List<Point>();
        foreach(var visit in farm.Visits(season,day,time,rain).OrderBy(v=>ValleyArt.Name(v.Name))){
            string id=visit.Name,name=ValleyArt.Name(id),place=ValleyArt.Place(visit.Place);
            if((name+" "+id+" "+place+" "+visit.Place).IndexOf(search.Text.Trim(),StringComparison.OrdinalIgnoreCase)<0)continue;
            Action open=()=>Detail(this,farm,id,season,day,rain);
            var portrait=ValleyArt.Portrait(id);
            var panel=new DockPanel{Margin=new Thickness(2,5,2,5)};
            if(portrait!=null)panel.Children.Add(Picture(portrait,40));
            var text=new StackPanel{Margin=new Thickness(9,0,0,0)};
            text.Children.Add(Label(name,17,"Accent"));text.Children.Add(Label(place+" · "+Clock(visit.Time),14,"Quiet"));panel.Children.Add(text);
            var row=Clickable(panel,null);ValleyBook.OnDoubleClick(row,open);row.HorizontalContentAlignment=HorizontalAlignment.Stretch;
            string tip=name+" · "+place+"  "+Clock(visit.Time)+"  "+visit.Note;
            row.ToolTip=tip;people.Children.Add(row);
            var point=ValleyArt.Position(visit.Place,visit.X,visit.Y);
            if(!point.HasValue||art==null)continue;
            double x=point.Value.X*board.Width,y=point.Value.Y*board.Height;
            var target=new Point(x,y);
            for(int i=0;i<400;i++){
                double r=9*Math.Sqrt(i),a=i*2.4;
                target=new Point(Math.Max(24,Math.Min(board.Width-24,x+r*Math.Cos(a))),Math.Max(24,Math.Min(board.Height-24,y+r*Math.Sin(a))));
                if(used.All(p=>(p-target).Length>=46))break;
            }
            used.Add(target);
            if((target-new Point(x,y)).Length>24)board.Children.Insert(1,new System.Windows.Shapes.Line{X1=x,Y1=y,X2=target.X,Y2=target.Y,Stroke=Brushes.DarkSlateGray,StrokeThickness=3,IsHitTestVisible=false});
            var badge=new Border{Width=46,Height=46,CornerRadius=new CornerRadius(9),BorderThickness=new Thickness(2),BorderBrush=Brushes.Wheat,Background=Brushes.DarkSlateGray};
            badge.Child=portrait==null?(UIElement)Label(name,12):Picture(portrait,40);
            var pin=Clickable(badge,null);ValleyBook.OnDoubleClick(pin,open);pin.ToolTip=tip;
            row.MouseEnter+=(s,e)=>badge.BorderBrush=Brushes.Cyan;
            row.MouseLeave+=(s,e)=>badge.BorderBrush=Brushes.Wheat;
            Canvas.SetLeft(pin,target.X-23);Canvas.SetTop(pin,target.Y-23);board.Children.Add(pin);
        }
        caption.Text="搜索姓名或地点  ·  "+people.Children.Count+" 人";
    }
    static Button Clickable(UIElement child,Action action){
        var b=new Button{Content=child,Cursor=Cursors.Hand,Padding=new Thickness(0),BorderThickness=new Thickness(0),Background=Brushes.Transparent};
        var factory=new FrameworkElementFactory(typeof(ContentPresenter));
        b.Template=new ControlTemplate(typeof(Button)){VisualTree=factory};
        if(action!=null)b.Click+=(s,e)=>action();
        b.MouseEnter+=(s,e)=>b.Opacity=.8;b.MouseLeave+=(s,e)=>b.Opacity=1;
        return b;
    }
    internal static void Detail(Window owner,ValleyFarm farm,string id,int season,int day,bool rain){
        var w=new Window{Owner=owner,Icon=owner.Icon,Title="村民档案 · "+ValleyArt.Name(id),Width=600,Height=Math.Min(730,SystemParameters.WorkArea.Height),MinWidth=430,MinHeight=380};
        Frame(w);
        var content=new StackPanel{Margin=new Thickness(24,18,22,24)};
        var scroll=new ScrollViewer{Content=content,VerticalScrollBarVisibility=ScrollBarVisibility.Auto};
        scroll.SetResourceReference(BackgroundProperty,"JournalSheet");w.Content=ValleyBook.Frame(scroll);
        var head=new DockPanel();
        var icon=ValleyArt.Portrait(id);
        if(icon!=null)head.Children.Add(Picture(icon,92));
        var info=new StackPanel{Margin=new Thickness(14,0,0,0)};
        info.Children.Add(Label(ValleyArt.Name(id)+"  ·  "+id,22,"Accent"));
        var bio=Label("生日  "+ValleyArt.Birthday(id)+"    住处  "+(farm.LivesHere(id)?"农舍":ValleyArt.Home(id)),16);
        bio.Margin=new Thickness(0,10,0,8);info.Children.Add(bio);
        info.Children.Add(ValleyBook.HeartMeter(farm,id));
        if(farm.Gifts.ContainsKey(id))info.Children.Add(Label("本周送礼  "+farm.Gifts[id]+" 次",15,"Done"));
        head.Children.Add(info);content.Children.Add(head);
        if(farm.Social.ContainsKey(id)){
            var social=Label(farm.Social[id],15,"Quiet");social.LineHeight=23;
            social.Margin=new Thickness(0,12,0,0);content.Children.Add(social);
        }
        Action<string> section=title=>{
            var label=Label(title,19,"Accent");label.Margin=new Thickness(0,17,0,8);
            content.Children.Add(label);
        };
        section("礼物偏好");
        var query=new TextBox{Padding=new Thickness(8,5,8,5),Margin=new Thickness(0,0,0,8),ToolTip="输入礼物名称查看喜好"};
        query.SetResourceReference(BackgroundProperty,"JournalRail");
        query.SetResourceReference(ForegroundProperty,"JournalInk");
        query.SetResourceReference(BorderBrushProperty,"JournalLine");
        var searchBar=new DockPanel();
        searchBar.Children.Add(Label("查找礼物   ",15,"Quiet"));searchBar.Children.Add(query);content.Children.Add(searchBar);
        var results=new StackPanel();content.Children.Add(results);
        var giftPanel=new StackPanel();content.Children.Add(giftPanel);
        var giftIndex=new Dictionary<int,string[]>();
        string[] tastes={"最爱","喜欢","不喜欢","讨厌","一般"};
        foreach(int n in new[]{0,1,3,2,4}){
            string gifts=ValleyGifts.Describe(id,n);
            if(String.IsNullOrWhiteSpace(gifts))continue;
            giftIndex[n]=gifts.Split('、');
            var list=Label(gifts,16);list.LineHeight=25;list.Margin=new Thickness(0,5,0,6);
            if(n==0){
                giftPanel.Children.Add(Label(tastes[n],17,"Done"));giftPanel.Children.Add(list);
            }else{
                string title=tastes[n]+"  ·  "+giftIndex[n].Length+" 种";
                var toggle=Label("›   "+title,16,"Accent");toggle.Margin=new Thickness(0,7,0,7);
                list.Visibility=Visibility.Collapsed;
                var button=Clickable(toggle,()=>{
                    bool expand=list.Visibility==Visibility.Collapsed;
                    list.Visibility=expand?Visibility.Visible:Visibility.Collapsed;
                    toggle.Text=(expand?"⌄   ":"›   ")+title;
                });
                button.HorizontalAlignment=HorizontalAlignment.Left;
                giftPanel.Children.Add(button);giftPanel.Children.Add(list);
            }
        }
        if(giftIndex.Count==0){
            searchBar.Visibility=Visibility.Collapsed;
            giftPanel.Children.Add(Label("没有可核实的礼物偏好。",15,"Quiet"));
        }
        query.TextChanged+=(s,e)=>{
            string term=query.Text.Trim();
            giftPanel.Visibility=term.Length==0?Visibility.Visible:Visibility.Collapsed;
            results.Children.Clear();
            if(term.Length==0)return;
            foreach(var pair in giftIndex){
                string matches=String.Join("、",pair.Value.Where(x=>x.Contains(term)));
                if(matches!="")results.Children.Add(Label(tastes[pair.Key]+"    "+matches,16,pair.Key==0?"Done":"Ink"));
            }
            if(results.Children.Count==0)results.Children.Add(Label("没有匹配的礼物",15,"Quiet"));
        };
        section(DateText(season,day)+(rain?"  ·  雨天":"  ·  晴天"));
        var visits=farm.Visits(season,day,2600,rain,id).ToList();
        foreach(var v in visits){
            var step=Label(Clock(v.Time)+"    "+ValleyArt.Place(v.Place)+(v.X>=0&&v.Y>=0?"  ("+v.X+", "+v.Y+")":"")+"    ·    "+v.Note,16);
            if(v.X>=0&&v.Y>=0)step.ToolTip=v.Place+"  ("+v.X+", "+v.Y+")";
            step.Margin=new Thickness(0,3,0,3);content.Children.Add(step);
        }
        content.Children.Add(Label(visits.Count==0?"暂无可核实的日程。":"时间通常是出发时间，地点为预计目的地。好感与送礼取自存档。",14,"Quiet"));
        w.ShowDialog();
    }
}
