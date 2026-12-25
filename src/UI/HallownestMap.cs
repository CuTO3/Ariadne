using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Shapes;
using Site=Hallownest.Site;

internal sealed class HallownestMap:Window {
    readonly Canvas canvas=new Canvas{ClipToBounds=true};
    readonly Canvas drawing=new Canvas();
    readonly TextBox search;
    readonly ComboBox region,mode;
    readonly System.Windows.Controls.Primitives.ToggleButton areasOn,roomsOn;
    readonly MapStatusChoice[] choices;
    readonly TextBlock status=new TextBlock{Text="正在读取存档…",TextWrapping=TextWrapping.Wrap};
    readonly TextBlock detail=new TextBlock{TextWrapping=TextWrapping.Wrap,Margin=new Thickness(14,8,10,8)};
    readonly string[] keys={"room","grub","bench","stag","tram","spring","root","cocoon","egg","smith","geo"};
    readonly string[] labels={"房间","幼虫","长椅","鹿角站","电车","温泉","低语之根","生命茧","黑卵圣殿","钉子匠","吉欧堆"};
    ImageSource terrain;
    readonly Button retry=new Button{Content="重新下载高清地图",Visibility=Visibility.Collapsed};
    readonly TextBlock notice=new TextBlock{Text="正在加载圣巢高清地图…",Foreground=Brushes.White,Margin=new Thickness(20),TextWrapping=TextWrapping.Wrap};
    readonly List<Site> rooms=Hallownest.Sites.Where(s=>s.Type=="room").OrderByDescending(s=>s.W*s.H).ToList();
    readonly MapLayers layers;
    readonly SilkPointDetails details;
    Hallownest world;
    string trackedEnemy;
    Site focus;
    Site[] relatedRooms=new Site[0];
    List<Site> visible=new List<Site>();
    double scale=1,dx,dy;
    bool autoFit=true;
    Point anchor;
    double initialX,initialY;
    static SolidColorBrush Ink(string color){
        var brush=new SolidColorBrush((Color)ColorConverter.ConvertFromString(color));brush.Freeze();return brush;
    }
    // Area label anchors in the same map units as Hallownest.tsv, away from stations.
    static readonly Point[] anchors={
        new Point(-50,-367),new Point(560,620),new Point(-1010,-912),new Point(1820,380),
        new Point(-1150,-355),new Point(-755,-159),new Point(-337,163),new Point(-1470,-145),
        new Point(-1035,567),new Point(-215,-925),new Point(1415,-380),new Point(1060,-970),
        new Point(470,942),new Point(738,28)};
    static readonly string[] Shapes={
        null,"M2,10 Q0,2 6,2 Q12,2 10,10 M4,5 V7 M8,5 V7",
        "M1,2 H11 V6 H1 Z M0,8 H12 M2,8 V11 M10,8 V11",
        "M0,0 Q0,6 6,6 Q12,6 12,0 M3,4 V1 M9,4 V1 M4,6 L6,11 8,6",
        "M2,1 H10 V9 H2 Z M2,5 H10 M4,9 L2,12 M8,9 L10,12 M4,7 H5 M7,7 H8",
        "M0,9 Q6,14 12,9 M3,7 Q1,5 3,2 M6,7 Q4,5 6,1 M9,7 Q7,5 9,2",
        "M0,11 L6,8 12,11 M6,12 V0 M1,3 Q1,7 6,7 Q11,7 11,3 M3,1 Q6,7 9,1",
        "M6,0 Q-3,9 6,12 Q15,9 6,0 Z M5,6 L6,9 7,6",
        "M6,0 C0,1 -1,12 6,12 C13,12 12,1 6,0 Z M3,6 H4 M6,3 V4 M8,6 H9",
        "M1,3 L4,0 11,7 8,10 Z M6,5 L0,11","M0,8 L3,2 8,0 12,6 10,11 3,12 Z M3,2 L6,7 12,6 M6,7 L3,12"};
    static readonly string[] pinIcons={"","grub","hasPinBench","station","hasPinTram","hasPinSpa","root","cocoon","hasPinBlackEgg","smith","geo"};
    static ImageSource Symbol(int index){
        var image=HallownestIcons.Load(pinIcons[index]);
        if(image!=null)return image;
        var pen=new Pen(Ink(index==1?"#FFCE70":"#DAEDFF"),1.2);
        var icon=new DrawingImage(new GeometryDrawing(null,pen,Geometry.Parse(Shapes[index])));
        icon.Freeze();return icon;
    }

    internal HallownestMap(Window owner,Hallownest save,string version,int location,Viewport resume,string scenes=null,string enemy=null){
        MapChrome.Install(this);Icon=owner.Icon;
        Width=1100;Height=750;MinWidth=740;MinHeight=460;FontSize=16;
        WindowStartupLocation=WindowStartupLocation.CenterScreen;
        Title="圣巢 · 交互地图   /   "+version;
        var pane=new DockPanel();Content=pane;
        var bar=MapChrome.Sidebar(pane,"圣巢地图",version);
        search=(TextBox)bar.FindName("Search");
        region=(ComboBox)bar.FindName("Region");
        mode=(ComboBox)bar.FindName("Status");
        areasOn=(System.Windows.Controls.Primitives.ToggleButton)bar.FindName("AreaLayer");
        roomsOn=(System.Windows.Controls.Primitives.ToggleButton)bar.FindName("RoomLayer");
        roomsOn.ToolTip="房间名 · 放大到 100% 后显示";
        areasOn.Click+=(s,e)=>Draw();roomsOn.Click+=(s,e)=>Draw();
        region.ToolTip="缩放至所选区域并筛选点位";region.Items.Add("全图");foreach(string name in Hallownest.Areas)region.Items.Add(name);
        string[] names={"全部状态","房间已到访","房间未到访","房间已绘制","房间未绘制","幼虫未救援","幼虫已救援"};
        string[] colors={"#E5F0FF","#49D6A3","#FFB259","#79BAFA","#9BADBF","#FFCE70","#93E7B2"};
        choices=names.Select((n,i)=>new MapStatusChoice{Label=n,Ink=Ink(colors[i])}).ToArray();
        mode.ItemsSource=choices;mode.SelectedIndex=region.SelectedIndex=0;
        mode.PreviewKeyDown+=(s,e)=>{
            if(mode.IsDropDownOpen||e.Key!=Key.Left&&e.Key!=Key.Right)return;
            mode.SelectedIndex=(mode.SelectedIndex+choices.Length+(e.Key==Key.Left?-1:1))%choices.Length;e.Handled=true;
        };
        ((Button)bar.FindName("ZoomOut")).Click+=(s,e)=>Zoom(1/1.5,Center);
        ((Button)bar.FindName("ZoomIn")).Click+=(s,e)=>Zoom(1.5,Center);
        ((Button)bar.FindName("Fit")).Click+=(s,e)=>{region.SelectedIndex=0;autoFit=true;Fit();};
        ((Button)bar.FindName("Jump")).Click+=(s,e)=>{
            if(visible.Count>0)Locate(visible[(visible.IndexOf(focus)+1)%visible.Count]);
            else detail.Text="当前条件下没有匹配的房间或点位。";
        };
        var online=(Button)bar.FindName("Online");
        online.Content="高清地图来源  ↗";
        online.ToolTip="Hollow Knight Wiki · Team Cherry";
        online.Click+=(s,e)=>{
            try{System.Diagnostics.Process.Start("https://hollowknight.wiki/w/File:Clean_map_updated.png");}
            catch(Exception ex){detail.Text=ex.Message;}
        };
        var side=(StackPanel)online.Parent;
        var homeButton=AppWindow.Button("定位重生点",false,()=>{if(world!=null)Locate(world.Find(world.Respawn));});
        side.Children.Insert(side.Children.IndexOf(online),homeButton);
        status.LineHeight=22;status.FontSize=14;status.Opacity=.85;status.Margin=new Thickness(5,12,0,0);
        side.Children.Add(status);side.Children.Add(retry);
        layers=new MapLayers(pane,labels,Symbol,0);
        layers.Select(0,6);
        detail.FontSize=14;detail.Opacity=.8;detail.Margin=new Thickness(5,10,0,0);
        side.Children.Add(detail);
        canvas.Children.Add(drawing);
        var view=new ScrollViewer{Content=canvas,HorizontalScrollBarVisibility=ScrollBarVisibility.Disabled,VerticalScrollBarVisibility=ScrollBarVisibility.Disabled};
        details=new SilkPointDetails(this,pane,view);
        canvas.Children.Add(notice);
        retry.Click+=async (s,e)=>await LoadTerrain();
        canvas.Background=Brushes.Black;
        layers.Changed=Refresh;
        search.TextChanged+=(s,e)=>Refresh();
        search.KeyDown+=(s,e)=>{if(e.Key==Key.Enter&&visible.Count>0)Locate(visible[0]);};
        mode.SelectionChanged+=(s,e)=>{if(mode.SelectedIndex>=5)layers.Select(1);else Refresh();};
        region.SelectionChanged+=(s,e)=>{autoFit=true;Refresh();Fit();};

        canvas.SizeChanged+=(s,e)=>{if(autoFit)Fit();else Draw();};
        canvas.MouseWheel+=(s,e)=>Zoom(e.Delta>0?1.25:.8,e.GetPosition(canvas));
        canvas.MouseLeftButtonDown+=(s,e)=>{
            anchor=e.GetPosition(canvas);initialX=dx;initialY=dy;
            if(e.ClickCount==2){autoFit=true;Fit();return;}
            canvas.CaptureMouse();
        };
        canvas.MouseMove+=(s,e)=>{
            if(!canvas.IsMouseCaptured)return;
            var d=e.GetPosition(canvas)-anchor;
            if(d.Length<3)return;
            autoFit=false;drawing.RenderTransform=new TranslateTransform(d.X,d.Y);
        };
        canvas.MouseLeftButtonUp+=(s,e)=>{
            if(!canvas.IsMouseCaptured)return;
            canvas.ReleaseMouseCapture();
            var offset=drawing.RenderTransform as TranslateTransform;
            if(offset!=null){
                dx=initialX+offset.X;dy=initialY+offset.Y;drawing.RenderTransform=Transform.Identity;Draw();
            }
            if((e.GetPosition(canvas)-anchor).Length<3){
                var hit=canvas.InputHitTest(anchor) as FrameworkElement;
                if(hit!=null&&hit.Tag is Site){focus=(Site)hit.Tag;detail.Text=Describe(focus);Draw();}
            }
        };
        Loaded+=async (s,e)=>{
            try{
                world=save;
                status.Text="到访记录  "+world.Visited.Count+" 个场景\n幼虫救援  "+world.Get("grubsCollected")+" 只\n重生点  "+world.Location();
                Refresh();Fit();
                if(resume!=null){
                    region.SelectedItem=resume.Region??"全图";
                    search.Text=resume.Search??"";
                    mode.SelectedIndex=Math.Max(0,Math.Min(choices.Length-1,resume.Status));
                    layers.Select(0,resume.Layers);
                    areasOn.IsChecked=!resume.HideAreas;roomsOn.IsChecked=!resume.HideRooms;
                    if(resume.Scale>0&&resume.Scale<=4){scale=resume.Scale;dx=resume.X;dy=resume.Y;autoFit=false;}
                }
                Navigate(location,scenes,enemy);
                await LoadTerrain();
            }catch(Exception ex){status.Text="地图读取失败 · "+ex.Message;}
        };
    }
    internal Viewport CaptureView(){
        return new Viewport{Scale=scale,X=dx,Y=dy,Search=search.Text,Region=region.SelectedItem as string,
            Status=mode.SelectedIndex,Layers=layers.Mask,HideAreas=areasOn.IsChecked!=true,HideRooms=roomsOn.IsChecked!=true};
    }
    internal void Navigate(int location,string scenes=null,string enemy=null){
        if(location<0||location>=Hallownest.Sites.Count)return;
        var site=Hallownest.Sites[location];
        search.Clear();mode.SelectedIndex=0;
        int index=Array.IndexOf(keys,site.Type);
        if(index>0)layers.Select(index);
        var targets=(scenes??"").Split('·').Select(id=>world.Find(id.Trim())).Where(r=>r!=null&&r.Type=="room").Distinct().ToArray();
        if(targets.Any(r=>!InRegion(r)))region.SelectedIndex=0;
        Locate(site);
        relatedRooms=targets;trackedEnemy=enemy;
        if(enemy!=null&&EnemyPositions.In(enemy,site.Id,false).Any()){
            scale=Math.Max(1.4,Math.Min(4,Math.Min(canvas.ActualWidth/(site.W+30),canvas.ActualHeight/(site.H+30))));
            dx=Center.X-site.X*scale;dy=Center.Y-site.Y*scale;
            detail.Text+=" · "+EnemyPositions.In(enemy,site.Id,false).Count()+" 处初始位置";Draw();return;
        }
        if(targets.Length>1){
            FitRooms(targets);
            detail.Text+= " · "+targets.Length+" 个相关房间";
        }else Draw();
    }
    async Task LoadTerrain(){
        retry.Visibility=Visibility.Collapsed;
        notice.Text="正在加载圣巢高清地图…";
        try{
            terrain=await Task.Run(()=>HallownestArt.Load());
            notice.Visibility=Visibility.Collapsed;
            Draw();
        }catch(Exception ex){
            notice.Text="高清地图加载失败，请检查网络后重试。\n"+ex.Message;
            retry.Visibility=Visibility.Visible;
        }
    }
    Point Center {get{return new Point(canvas.ActualWidth/2,canvas.ActualHeight/2);}}
    void Zoom(double factor,Point p){
        if(world==null)return;
        autoFit=false;double next=Math.Max(.055,Math.Min(4,scale*factor));
        dx=p.X-(p.X-dx)*next/scale;dy=p.Y-(p.Y-dy)*next/scale;scale=next;Draw();
    }
    void Fit(){
        if(world==null||canvas.ActualWidth<60||canvas.ActualHeight<60)return;
        FitRooms(rooms.Where(InRegion).ToArray());
    }
    void FitRooms(Site[] set){
        if(set.Length==0)return;
        double l=set.Min(r=>r.X-r.W*.5),rgt=set.Max(r=>r.X+r.W*.5);
        double t=set.Min(r=>r.Y-r.H*.5),bot=set.Max(r=>r.Y+r.H*.5);
        scale=Math.Max(.055,Math.Min(4,Math.Min((canvas.ActualWidth-56)/Math.Max(1,rgt-l),(canvas.ActualHeight-56)/Math.Max(1,bot-t))));
        dx=Center.X-(l+rgt)*scale*.5;dy=Center.Y-(t+bot)*scale*.5;Draw();
    }
    bool InRegion(Site site){return region.SelectedIndex<=0||site.Area==region.SelectedIndex-1;}
    void Locate(Site site){
        if(site==null){detail.Text="此重生场景没有对应的地图位置。";return;}
        if(!InRegion(site))region.SelectedIndex=0;
        trackedEnemy=null;relatedRooms=new Site[0];
        autoFit=false;focus=site;scale=Math.Max(.7,scale);
        dx=Center.X-site.X*scale;dy=Center.Y-site.Y*scale;
        detail.Text=site==world.Find(world.Respawn)&&site.Id!=world.Respawn?"重生点 · "+world.Location()+"  /  标记为入口所在房间 "+site.Id:Describe(site);Draw();
    }
    string Kind(Site s){return labels[Array.IndexOf(keys,s.Type)];}
    string Describe(Site s){
        string info=s.Region+" · "+s.Id+"  /  "+Kind(s);
        if(s.Type=="grub")info+=world.Rescued.Contains(s.Id)?" · 已救援":" · 无救援记录";
        return info+(world.Visited.Contains(s.Id)?" · 已到访":" · 无到访记录")+(world.Mapped.Contains(s.Id)?" · 已绘制":" · 未绘制");
    }
    bool Matches(Site s,int filter=-1){
        if(filter<0)filter=mode.SelectedIndex;
        if(filter>0&&filter<5&&s.Type!="room")return false;
        if(!InRegion(s))return false;
        string q=search.Text.Trim().Replace((char)0x2019,(char)39);
        if(q.Length>0&&(s.Region+" "+Hallownest.AreaNames[s.Area]+" "+s.Id+" "+Kind(s)).IndexOf(q,StringComparison.OrdinalIgnoreCase)<0)return false;
        switch(filter){
            case 6:return s.Type=="grub"&&world.Rescued.Contains(s.Id);
            case 1:return world.Visited.Contains(s.Id);
            case 2:return !world.Visited.Contains(s.Id);
            case 3:return world.Mapped.Contains(s.Id);
            case 4:return !world.Mapped.Contains(s.Id);
            case 5:return s.Type=="grub"&&!world.Rescued.Contains(s.Id);
        }
        return true;
    }
    void Refresh(){
        if(world==null)return;
        focus=null;relatedRooms=new Site[0];
        bool searching=search.Text.Trim().Length>0;
        visible=Hallownest.Sites.Where(s=>Matches(s)&&(s.Type=="room"||searching||layers.Includes(Array.IndexOf(keys,s.Type))))
            .OrderBy(s=>s.Type=="room").ThenBy(s=>s.Area).ThenBy(s=>s.Id).ToList();
        choices[0].Count=Hallownest.Sites.Count(s=>Matches(s,0)&&(s.Type=="room"||searching||layers.Includes(Array.IndexOf(keys,s.Type))));
        for(int i=1;i<choices.Length;i++)choices[i].Count=Hallownest.Sites.Count(s=>Matches(s,i));
        detail.Text="金色菱形标记重生房间。双击点位查看详情。";
        Draw();
    }
    void Place(FrameworkElement el,double x,double y){
        Canvas.SetLeft(el,x);Canvas.SetTop(el,y);drawing.Children.Add(el);
    }
    void Draw(){
        if(world==null||terrain==null)return;
        details.BeginDraw();
        drawing.Children.Clear();
        var image=new Image{Source=terrain,Stretch=Stretch.Fill,Width=4498*scale,Height=2901*scale,IsHitTestVisible=false};
        RenderOptions.SetBitmapScalingMode(image,BitmapScalingMode.HighQuality);
        Place(image,dx-2210*scale,dy-1360*scale);
        foreach(var s in rooms){
            double w=Math.Max(3,s.W*scale-1),h=Math.Max(3,s.H*scale-1),x=s.X*scale+dx-w*.5,y=s.Y*scale+dy-h*.5;

            // Invisible hit regions only. The raster supplies all room outlines.
            var tile=new Border{Width=w,Height=h,Tag=s,ToolTip=Describe(s),Background=Brushes.Transparent};
            Place(tile,x,y);
            if((mode.SelectedIndex>0&&mode.SelectedIndex<5||search.Text.Trim().Length>0)&&Matches(s)){
                Place(new Ellipse{Width=7,Height=7,Fill=Brushes.Aquamarine,Stroke=Brushes.Black,IsHitTestVisible=false},s.X*scale+dx-3.5,s.Y*scale+dy-3.5);
            }
        }
        var home=world.Find(world.Respawn);
        // Convert pixels to percent for the shared typography and zoom thresholds.
        foreach(var room in relatedRooms){
            double width=Math.Max(6,room.W*scale),height=Math.Max(6,room.H*scale);
            var box=new Rectangle{Width=width,Height=height,Stroke=room==focus?Brushes.LightGoldenrodYellow:Brushes.Gold,
                StrokeThickness=room==focus?3:2,Fill=Ink("#24FFD366"),IsHitTestVisible=false};
            System.Windows.Automation.AutomationProperties.SetName(box,"相关房间 "+room.Id);
            Place(box,room.X*scale+dx-width/2,room.Y*scale+dy-height/2);
        }
        double zoom=scale<1?scale*60:scale*100;
        if(SilkMapLabels.Enabled(zoom,areasOn.IsChecked==true,roomsOn.IsChecked==true)){
            var names=new Canvas{Width=canvas.ActualWidth,Height=canvas.ActualHeight,IsHitTestVisible=false};
            Func<double,double> px=x=>(x*scale+dx)/zoom,py=y=>(y*scale+dy)/zoom;
            var areas=rooms.Where(InRegion).GroupBy(r=>r.Area).Select(g=>new SilkMapLabels.Label(
                Hallownest.AreaNames[g.Key],px(anchors[g.Key].X),py(anchors[g.Key].Y),-1)).ToArray();
            var ids=visible.Where(s=>s.Type=="room"&&s.X*scale+dx>=0&&s.X*scale+dx<=canvas.ActualWidth&&
                s.Y*scale+dy>=0&&s.Y*scale+dy<=canvas.ActualHeight).GroupBy(s=>new{s.X,s.Y})
                .Select((g,i)=>new SilkMapLabels.Label(g.First().Id,px(g.Key.X),py(g.Key.Y)+(home!=null&&g.Key.X==home.X&&g.Key.Y==home.Y?20/zoom:0),i)).ToArray();
            var captions=new SilkMapLabels(zoom,new SilkMapLabels.Catalog(areas,ids)){AvoidPins=true};
            if(home!=null)captions.Reserve(home.X*scale+dx-10,home.Y*scale+dy-10,20,20);
            foreach(var pin in visible.Where(s=>s.Type!="room"))captions.Reserve(pin.X*scale+dx-9,pin.Y*scale+dy-9,18,18);
            MapChrome.DrawNames(names,captions,zoom,areasOn.IsChecked==true,roomsOn.IsChecked==true,focus==null?null:focus.Id);
            Place(names,0,0);
        }
        foreach(var s in visible.Where(r=>r.Type!="room")){
            bool grub=s.Type=="grub",rescued=grub&&world.Rescued.Contains(s.Id);
            string color=grub?(rescued?"#93E7B2":"#FFD47E"):s.Type=="stag"?"#F0CAFF":"#BCE8FF";
            double size=scale<.32?15:21;
            string shape=rescued?"M1,6 L4,9 11,2":Shapes[Array.IndexOf(keys,s.Type)];
            var art=rescued?null:HallownestIcons.Load(pinIcons[Array.IndexOf(keys,s.Type)]);
            UIElement glyph=art!=null?(UIElement)new Image{Source=art,Stretch=Stretch.Uniform,Margin=new Thickness(1)}:new System.Windows.Shapes.Path{Data=Geometry.Parse(shape),Stretch=Stretch.Uniform,Stroke=Ink(color),StrokeThickness=1.4,Margin=new Thickness(size*.18)};
            glyph.IsHitTestVisible=false;
            var mark=new Border{Width=size,Height=size,CornerRadius=new CornerRadius(size/2),Background=Ink("#0A1020"),
                BorderThickness=new Thickness(.7),BorderBrush=Ink(color),Child=glyph,ToolTip=Describe(s),Tag=s};
            double left=s.X*scale+dx-size/2,top=s.Y*scale+dy-size/2;
            Place(mark,left,top);
            var dot=new Ellipse{Width=size,Height=size,Fill=Brushes.Transparent};
            Place(dot,left,top);
            details.Add(dot,s.Type+"/"+s.Id+"/"+s.X+"/"+s.Y,Kind(s),s.Region,s.Id,
                grub?(rescued?"有救援记录":"无救援记录"):(world.Visited.Contains(s.Id)?"房间已到访":"无到访记录"),
                world.Mapped.Contains(s.Id)?"房间已绘制":"房间未绘制",null);
        }
        if(home!=null&&InRegion(home))Place(new TextBlock{Text="◆",Foreground=Brushes.Gold,FontSize=22,ToolTip="重生点 · "+world.Location(),Tag=home},home.X*scale+dx-11,home.Y*scale+dy-14);
        if(trackedEnemy!=null)foreach(var room in relatedRooms.Where(InRegion)){
            var bounds=new Rect(dx+(room.X-room.W*.5)*scale,dy+(room.Y-room.H*.5)*scale,room.W*scale,room.H*scale);
            foreach(var spot in EnemyPositions.In(trackedEnemy,room.Id,false)){
                var pos=spot.Project(bounds);
                var marker=SilkMap.SpawnMarker(spot,14);
                marker.ToolTip=room.Id+" · "+spot.TypeLabel+" "+spot.Condition+"\n"+spot.Label;
                Place(marker,pos.X-7,pos.Y-7);
            }
        }
        details.EndDraw();
        if(focus!=null)Place(new Ellipse{Width=32,Height=32,Stroke=Brushes.White,StrokeThickness=2,IsHitTestVisible=false},focus.X*scale+dx-16,focus.Y*scale+dy-16);
    }
}
