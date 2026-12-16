using System;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Shapes;
using System.Collections.Generic;

internal sealed partial class AdventureMap:Window {
    readonly AdventureBook book;
    readonly bool route;
    readonly ComboBox zones=new ComboBox{MaxDropDownHeight=320};
    readonly TextBox search=new TextBox{Margin=new Thickness(0,9,0,9),ToolTip="搜索名称、地点或说明"};
    readonly ComboBox status=new ComboBox{ItemsSource=new[]{"全部状态","未达成","已达成","记录"},SelectedIndex=0};
    readonly ListBox list=new ListBox{Background=Brushes.Transparent,BorderThickness=new Thickness(0),Margin=new Thickness(0,6,0,0)};
    readonly TextBlock info=new TextBlock{TextWrapping=TextWrapping.Wrap,Margin=new Thickness(0,10,0,0)};
    readonly Canvas canvas=new Canvas{Background=new RadialGradientBrush(Color.FromRgb(29,44,67),Color.FromRgb(9,12,23))};
    readonly ScrollViewer view=new ScrollViewer{HorizontalScrollBarVisibility=ScrollBarVisibility.Hidden,VerticalScrollBarVisibility=ScrollBarVisibility.Hidden};
    readonly MapLayers layers;
    readonly string[] groups;
    readonly Dictionary<ExploreRow,Border> markers=new Dictionary<ExploreRow,Border>();
    double scale=1;
    string[] regions=new string[0];
    ImageSource artwork;
    int revision;
    async void ChangeRegion(){
        if(Delta){CenterSheet(zones.SelectedIndex);return;}
        int ticket=++revision;
        scale=1;artwork=null;Draw();
        view.ScrollToHorizontalOffset(0);view.ScrollToVerticalOffset(0);
        string region=zones.SelectedItem as string;
        if(!regions.Contains(region))return;
        info.Text="正在加载地图…";
        try{
            var result=await System.Threading.Tasks.Task.Run(()=>TaleAtlas.Load(book.Preset,region));
            if(ticket!=revision)return;
            artwork=result;Draw();
        }catch(Exception ex){if(ticket==revision)info.Text="地图加载失败 · "+ex.Message+"\n可切换至区域示意。";}
    }
    Point origin,offset;
    const double Pad=34;
    double W {get{return canvas.Width-2*Pad;}}
    double H {get{return canvas.Height-2*Pad;}}
    public AdventureMap(Window owner,AdventureBook source,string heading,ExploreRow target){
        book=source;Owner=owner;Icon=owner.Icon;
        route=book.Preset=="undertale"||book.Preset=="deltarune";
        string title=Delta?"第 "+book.Chapter+" 章 · 地图":route?"分区地图":"房间与收集";
        Title=heading+" · "+title;
        MapChrome.Install(this);FontSize=15;Width=1100;Height=720;MinWidth=720;MinHeight=470;
        WindowStartupLocation=WindowStartupLocation.CenterScreen;
        var pane=new DockPanel();Content=pane;
        var side=new DockPanel{Margin=new Thickness(15)};
        var rail=new Border{Width=255,Child=side};
        rail.SetResourceReference(Border.BorderBrushProperty,"MapEdge");
        rail.SetResourceReference(Border.BorderThicknessProperty,"MapSidebarEdge");
        pane.Children.Add(rail);
        var top=new StackPanel();DockPanel.SetDock(top,Dock.Top);side.Children.Add(top);
        var label=new TextBlock{Text=title,FontSize=23,Margin=new Thickness(0,5,0,12)};
        label.SetResourceReference(TextBlock.ForegroundProperty,"MapTitle");top.Children.Add(label);
        if(route)regions=TaleAtlas.Regions(book);
        zones.ItemsSource=regions.Concat(source.Rooms.Select(x=>x.Zone).Concat(book.Rows.Select(x=>x.Zone)).Where(x=>x!=null)).Distinct().ToArray();
        if(Delta){
            sheets=Plan(book.Chapter);
            zones.ItemsSource=new[]{Overview}.Concat(regions).ToArray();
            Closed+=(s,e)=>closed=true;
            view.ScrollChanged+=(s,e)=>FocusDetail();
        }
        top.Children.Add(zones);
        top.Children.Add(new TextBlock{Text="搜索点位",Margin=new Thickness(0,12,0,0)});
        top.Children.Add(search);top.Children.Add(status);
        var controls=new StackPanel{Orientation=Orientation.Horizontal,Margin=new Thickness(0,8,0,0)};
        controls.Children.Add(AppWindow.Button("−",false,()=>Zoom(.8)));
        controls.Children.Add(AppWindow.Button("+",false,()=>Zoom(1.25)));
        controls.Children.Add(AppWindow.Button("全图",false,()=>{if(Delta)Jump(-1);else{scale=1;Draw();}}));
        top.Children.Add(controls);
        DockPanel.SetDock(info,Dock.Bottom);side.Children.Add(info);
        ScrollViewer.SetHorizontalScrollBarVisibility(list,ScrollBarVisibility.Disabled);
        list.SetResourceReference(Control.ForegroundProperty,"Theme1D1D1F");
        side.Children.Add(list);
        groups=book.Rows.Where(HasPoint).Select(x=>x.Group).Distinct().ToArray();
        layers=new MapLayers(pane,new[]{"全部"}.Concat(groups).ToArray(),null,0);
        view.Content=canvas;pane.Children.Add(view);
        view.SizeChanged+=(s,e)=>Draw();
        zones.SelectionChanged+=(s,e)=>ChangeRegion();
        layers.Changed=Draw;search.TextChanged+=(s,e)=>Draw();status.SelectionChanged+=(s,e)=>Draw();
        list.SelectionChanged+=(s,e)=>SelectPoint();
        view.PreviewMouseWheel+=(s,e)=>{Zoom(e.Delta>0?1.25:.8,e.GetPosition(view));e.Handled=true;};
        canvas.MouseLeftButtonDown+=(s,e)=>{origin=e.GetPosition(view);offset=new Point(view.HorizontalOffset,view.VerticalOffset);canvas.CaptureMouse();};
        canvas.MouseMove+=(s,e)=>{
            if(!canvas.IsMouseCaptured)return;
            Vector delta=e.GetPosition(view)-origin;
            view.ScrollToHorizontalOffset(offset.X-delta.X);view.ScrollToVerticalOffset(offset.Y-delta.Y);
        };
        canvas.MouseLeftButtonUp+=(s,e)=>canvas.ReleaseMouseCapture();
        Loaded+=(s,e)=>{
            if(Delta)LoadChapter();
            zones.SelectedItem=Delta?Overview:route?(target==null?regions[0]:TaleAtlas.Region(target)??target.Zone):book.Rows.Where(HasPoint).Select(x=>x.Zone).FirstOrDefault();
            if(zones.SelectedIndex<0)zones.SelectedIndex=0;
            Locate(target);
        };
    }
    static bool HasPoint(ExploreRow r){return r.Zone!=null&&r.X>=0&&r.Y>=0&&r.X<=1&&r.Y<=1;}
    void Zoom(double factor,Point? anchor=null){
        var p=anchor??new Point(view.ViewportWidth/2,view.ViewportHeight/2);
        double u=(view.HorizontalOffset+p.X)/canvas.Width,v=(view.VerticalOffset+p.Y)/canvas.Height;
        scale=Math.Max(1,Math.Min(route?32:10,scale*factor));Draw();
        view.ScrollToHorizontalOffset(u*canvas.Width-p.X);view.ScrollToVerticalOffset(v*canvas.Height-p.Y);
    }
    internal void Locate(ExploreRow target){
        if(target==null)return;
        if(Delta)Jump(Array.IndexOf(regions,TaleAtlas.Region(target)));
        else zones.SelectedItem=route?TaleAtlas.Region(target)??target.Zone:target.Zone;
        search.Clear();status.SelectedIndex=0;layers.Select(0);
        var entry=list.Items.Cast<ListBoxItem>().FirstOrDefault(i=>i.Tag==target);
        if(entry!=null){list.SelectedItem=entry;list.ScrollIntoView(entry);}
    }
    void SelectPoint(){
        var entry=list.SelectedItem as ListBoxItem;
        if(entry==null)return;
        var row=(ExploreRow)entry.Tag;
        info.Text=row.ShortName+"\n"+row.Area;
        if(Delta){
            int n=Array.IndexOf(regions,TaleAtlas.Region(row));
            if(zones.SelectedIndex!=n+1)Jump(n);
            return;
        }
        if(regions.Contains(zones.SelectedItem as string))return;
        foreach(var pair in markers){
            bool active=pair.Key==row;
            pair.Value.BorderBrush=active?Brushes.White:Brushes.Transparent;
            Panel.SetZIndex(pair.Value,active?2:1);
        }
        view.ScrollToHorizontalOffset(Pad+row.X*W-view.ViewportWidth/2);
        view.ScrollToVerticalOffset(Pad+row.Y*H-view.ViewportHeight/2);
    }
    void Put(UIElement child,double x,double y){
        Canvas.SetLeft(child,x);Canvas.SetTop(child,y);canvas.Children.Add(child);
    }
    readonly Dictionary<AdventureBook.Chamber,Brush> terrain=new Dictionary<AdventureBook.Chamber,Brush>();
    Brush RoomFill(AdventureBook.Chamber room){
        Brush fill;
        if(terrain.TryGetValue(room,out fill))return fill;
        fill=AppWindow.Brush("#243B55");
        if(!String.IsNullOrEmpty(room.Tiles)){
            var lines=room.Tiles.TrimEnd('\r','\n').Replace("\r","").Split('\n');
            var drawing=new DrawingGroup();
            using(var dc=drawing.Open()){
                dc.DrawRectangle(AppWindow.Brush("#17263D"),null,new Rect(0,0,lines.Max(line=>line.Length),lines.Length));
                var wall=AppWindow.Brush("#486887");
                for(int y=0;y<lines.Length;y++){
                    var line=lines[y];
                    for(int x=0;x<line.Length;){
                        if(line[x]=='0'){x++;continue;}
                        int start=x++;
                        while(x<line.Length&&line[x]!='0')x++;
                        dc.DrawRectangle(wall,null,new Rect(start,y,x-start,1));
                    }
                }
            }
            fill=new DrawingBrush(drawing){Stretch=Stretch.Fill};
        }
        fill.Freeze();terrain[room]=fill;return fill;
    }
    void Draw(){
        string area=zones.SelectedItem as string;
        if(area==null||view.ActualWidth<100||view.ActualHeight<100)return;
        canvas.Width=view.ActualWidth*scale;canvas.Height=view.ActualHeight*scale;
        canvas.Children.Clear();markers.Clear();
        if(Delta){
            DrawChapter();
            string key=layers.Mask+"|"+status.SelectedIndex+"|"+search.Text;
            if(lastFilter==key)return;
            lastFilter=key;
        }
        list.Items.Clear();
        bool atlas=Delta||regions.Contains(area);
        if(atlas&&artwork!=null){
            var picture=new Image{Source=artwork,Width=canvas.Width,Height=canvas.Height,Stretch=Stretch.Uniform};
            RenderOptions.SetBitmapScalingMode(picture,BitmapScalingMode.NearestNeighbor);
            Put(picture,0,0);
        }
        var rooms=book.Rooms.Where(r=>r.Zone==area).ToArray();
        Point? prev=null;
        if(route&&!Delta)foreach(var r in rooms){
            double w=r.W*W,h=r.H*H,x=Pad+r.X*W,y=Pad+r.Y*H;
            var middle=new Point(x+w/2,y+h/2);
            if(prev.HasValue)Put(new Line{X1=prev.Value.X,Y1=prev.Value.Y,X2=middle.X,Y2=middle.Y,Stroke=Brushes.Wheat,StrokeDashArray=new DoubleCollection{4,4}},0,0);
            prev=middle;
        }
        foreach(var r in rooms){
            double w=Math.Max(1,r.W*W),h=Math.Max(1,r.H*H);
            var cell=new Border{Width=w,Height=h,CornerRadius=new CornerRadius(route?12:1),ToolTip=r.Name,
                Background=RoomFill(r),BorderBrush=AppWindow.Brush("#618BA6"),BorderThickness=new Thickness(w<12?.45:1)};
            if(w>40&&h>30)cell.Child=new TextBlock{Text=r.Name,TextAlignment=TextAlignment.Center,TextTrimming=TextTrimming.CharacterEllipsis,Margin=new Thickness(3,5,3,0),FontSize=13,Foreground=Brushes.LightBlue};
            Put(cell,Pad+r.X*W,Pad+r.Y*H);
        }
        foreach(var r in book.Rows.Where(r=>HasPoint(r)&&(Delta|| (atlas?TaleAtlas.Region(r)==area:r.Zone==area)))){
            int layer=Array.IndexOf(groups,r.Group)+1;
            int filter=status.SelectedIndex;
            if(!layers.Includes(layer)||filter==1&&r.Done!=false||filter==2&&r.Done!=true||filter==3&&r.Done!=null||
                (r.Name+" "+r.Area).IndexOf(search.Text.Trim(),StringComparison.OrdinalIgnoreCase)<0)continue;
            var entry=new ListBoxItem{Content=new TextBlock{Text=(r.Progress??r.Mark)+" "+r.ShortName,TextTrimming=TextTrimming.CharacterEllipsis,FontWeight=FontWeights.Normal},ToolTip=r.Area,Tag=r};list.Items.Add(entry);
            if(Delta){
                var card=new DockPanel{LastChildFill=true,Margin=new Thickness(0,3,0,3)};
                if(r.Icon!=null)card.Children.Add(Sprite(r.Icon,23));
                var line=new StackPanel();
                var name=new TextBlock{Text=r.Name,TextTrimming=TextTrimming.CharacterEllipsis};
                name.SetResourceReference(TextBlock.ForegroundProperty,r.Done==true?"Theme104C97":"Theme1D1D1F");
                line.Children.Add(name);
                var hint=new TextBlock{Text=(r.Done==true?"✓ ":"○ ")+(TaleAtlas.Region(r)??r.Area.Split('·')[0]+" · 待定位"),FontSize=13};
                hint.SetResourceReference(TextBlock.ForegroundProperty,"Theme58677A");line.Children.Add(hint);
                card.Children.Add(line);entry.Content=card;
                entry.PreviewMouseLeftButtonDown+=(s,e)=>{if(entry.IsSelected)Jump(Array.IndexOf(regions,TaleAtlas.Region(r)));};
            }
            if(atlas)continue;
            double size=route?28:Math.Min(28,13+scale*2);
            var pin=new Border{Width=size,Height=size,Background=MapLayers.ColorFor(layer),CornerRadius=new CornerRadius(size/2),
                BorderBrush=Brushes.Transparent,BorderThickness=new Thickness(2),Cursor=Cursors.Hand,ToolTip=r.Name+" · "+r.Group+"\n"+r.Area,
                Child=new Viewbox{Child=new TextBlock{Text=r.Done==true?"✓":r.Glyph??"·",FontFamily=new FontFamily("Segoe UI Emoji, Segoe UI Symbol"),Foreground=Brushes.Black}}};
            pin.MouseLeftButtonDown+=(s,e)=>{e.Handled=true;list.SelectedItem=entry;list.ScrollIntoView(entry);};
            Put(pin,Pad+r.X*W-size/2,Pad+r.Y*H-size/2);markers[r]=pin;
        }
        if(Delta){
            info.Text="收集 "+list.Items.Count+" 项 · 虚线示意路线\n双击分区放大，拖动浏览全章。";
            return;
        }
        if(atlas){
            if(artwork!=null)info.Text=book.Preset+".wiki · "+list.Items.Count+" 个关联条目\n按区域关联，精确位置未标注。";
            return;
        }
        info.Text=markers.Count+" 个点位 · "+rooms.Length+" 个区域\n滚轮缩放，拖动平移";
    }
}
