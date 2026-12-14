using System;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Shapes;
using System.Windows.Threading;

// A sibling of the ScrollViewer, never part of its measured extent. Empty
// canvas space lets mouse input reach the existing pan, wheel and note handlers.
internal sealed class SilkPointDetails {
    readonly ScrollViewer view;
    readonly TextBlock summary;
    readonly Canvas overlay=new Canvas{ClipToBounds=true};
    readonly Ellipse ring=new Ellipse{IsHitTestVisible=false,Stroke=AppWindow.Brush("#FFE58A"),StrokeThickness=2,Visibility=Visibility.Collapsed};
    readonly Border card=new Border{Padding=new Thickness(14,10,10,12),Visibility=Visibility.Collapsed};
    readonly TextBlock heading=Line(18,"Theme1D1D1F"),location=Line(15,"Theme58677A"),state=Line(16,"Theme104C97"),
        reason=Line(14,"Theme58677A"),note=Line(15,"Theme1D1D1F");
    readonly ScrollViewer body=new ScrollViewer{VerticalScrollBarVisibility=ScrollBarVisibility.Auto,HorizontalScrollBarVisibility=ScrollBarVisibility.Disabled,Focusable=false};
    readonly List<Ellipse> dots=new List<Ellipse>();
    sealed class Item {
        internal string Id,Title,Area,Scene,Status,Reason,Note;
    }
    Ellipse selected;
    bool pending,closed;
    static TextBlock Line(int size,string key){
        var t=new TextBlock{FontSize=size,TextWrapping=TextWrapping.Wrap,Margin=new Thickness(0,3,4,2)};
        t.SetResourceReference(TextBlock.ForegroundProperty,key);
        return t;
    }
    internal SilkPointDetails(Window owner,DockPanel panel,ScrollViewer scroll,TextBlock info){
        view=scroll;view.Focusable=true;summary=info;
        var host=new Grid();
        host.Children.Add(view);host.Children.Add(overlay);panel.Children.Add(host);
        overlay.Children.Add(ring);overlay.Children.Add(card);
        card.SetResourceReference(Border.BackgroundProperty,"ThemeFFFFFF");
        card.SetResourceReference(Border.BorderBrushProperty,"MapEdge");
        card.SetResourceReference(Border.CornerRadiusProperty,"MapCorners");
        card.SetResourceReference(Border.BorderThicknessProperty,"MapFrame");
        card.SetResourceReference(System.Windows.Media.TextOptions.TextFormattingModeProperty,"MapFormat");
        var root=new DockPanel();card.Child=root;
        var close=new Button{Content="×",Width=28,Height=28,FontSize=18,Padding=new Thickness(0),BorderThickness=new Thickness(0),ToolTip="关闭详情 (Esc)",Focusable=false};
        close.SetResourceReference(Button.TemplateProperty,"MapCompact");
        close.SetResourceReference(Button.BorderBrushProperty,"MapEdge");
        close.SetResourceReference(Button.ForegroundProperty,"Theme1D1D1F");
        close.SetResourceReference(Button.BackgroundProperty,"ThemeE8EBF0");
        System.Windows.Automation.AutomationProperties.SetName(close,"关闭点位详情");
        close.Click+=(s,e)=>Hide();
        DockPanel.SetDock(close,Dock.Right);close.VerticalAlignment=VerticalAlignment.Top;root.Children.Add(close);
        var lines=new StackPanel();
        heading.SetResourceReference(TextBlock.FontWeightProperty,"SettingsWeight");
        heading.SetResourceReference(TextBlock.FontFamilyProperty,"Heading");
        heading.SetResourceReference(TextBlock.ForegroundProperty,"MapTitle");
        note.Margin=new Thickness(0,9,4,3);
        foreach(var line in new[]{heading,location,state,reason,note})lines.Children.Add(line);
        body.Content=lines;root.Children.Add(body);
        view.ScrollChanged+=(s,e)=>QueuePosition();
        overlay.SizeChanged+=(s,e)=>QueuePosition();
        view.PreviewKeyDown+=(s,e)=>{
            if(e.Key==Key.Enter&&selected!=null&&view.IsKeyboardFocused){Show();e.Handled=true;}
        };
        owner.PreviewKeyDown+=(s,e)=>{
            if(e.Key==Key.Escape&&card.IsVisible){Hide();e.Handled=true;}
        };
        // Delay outside dismissal until release: a drag or held-button wheel
        // must continue to move the anchor without losing the card.
        Point? blank=null;
        view.PreviewMouseWheel+=(s,e)=>blank=null;
        view.PreviewMouseMove+=(s,e)=>{
            if(blank.HasValue&&(e.GetPosition(view)-blank.Value).Length>=4)blank=null;
        };
        view.PreviewMouseLeftButtonUp+=(s,e)=>{
            if(blank.HasValue&&(e.GetPosition(view)-blank.Value).Length<4)Hide();
            blank=null;
        };
        owner.PreviewMouseDown+=(s,e)=>{
            blank=e.ChangedButton==MouseButton.Left&&e.OriginalSource==view.Content?(Point?)e.GetPosition(view):null;
            if(!card.IsMouseOver&&(e.ChangedButton==MouseButton.Right||!view.IsMouseOver))Hide();
        };
        owner.Closed+=(s,e)=>{closed=true;Clear();dots.Clear();overlay.Children.Clear();};
    }
    internal void Add(Ellipse dot,string id,string title,string area,string scene,string status,string why,string text){
        dot.Tag=new Item{Id=id,Title=title,Area=area,Scene=scene,Status=status,Reason=why,Note=text};
        dots.Add(dot);
        dot.ToolTip=title+" · "+scene;
        dot.MouseLeftButtonDown+=(s,e)=>{
            e.Handled=true;
            bool open=e.ClickCount==2&&selected==dot;
            Select(dot);
            if(open)Show();
        };
        // Rebind by snapshot-independent point ID when zoom recreates the dots.
        if(selected!=null&&((Item)selected.Tag).Id==id)selected=dot;
    }
    internal void BeginDraw(){dots.Clear();}
    internal void EndDraw(){
        if(selected==null)return;
        if(selected.Parent==null){Clear();return;}
        if(card.Visibility==Visibility.Visible)ToolTipService.SetIsEnabled(selected,false);
        Describe();
        QueuePosition();
    }
    internal void Jump(int index){
        if(index>=0&&index<dots.Count)Select(dots[index]);
    }
    void Select(Ellipse dot){
        Hide();selected=dot;Describe();view.Focus();QueuePosition();
    }
    static string Area(string code){
        // Only the atlas area field, never infer from a room ID prefix.
        switch(code){
            case "Wisp":return "火灵竹丛";case "Blasted_Steps":return "蚀阶";case "Coral_Caves":return "卡拉卡沙川";
            case "Tut":return "苔藓洞穴";case "Bone":return "髓骨洞窟";case "Wilds":return "远野";
            case "Greymoor":return "灰沼";case "Shellwood":return "壳木林";case "Swamp":return "腐汁泽";
            case "Abyss":return "深渊";case "Peak":return "雪灵山";case "Ward":return "白愈厅";
            case "Song":return "圣歌盟地";case "Under":return "圣堡工厂";case "Clover":return "翠庭";
            case "Cog":return "机枢核心";case "Cradle":return "摇篮圣所";case "Hang":return "高庭";
            case "Library":return "低语书库";case "Arborium":return "忆廊";case "Slab":return "罪石牢狱";
            case "Belltown":return "钟心镇";case "Bonetown":return "骸底镇";case "Dock":return "深坞";
            case "Weavehome":return "织巢";case "Crawl":return "沙噬虫道";case "Dust Maze":return "迷瘴";
            case "Pharloom_Bay":return "纺络湾";case "Undersea":return "悲恸之海";case "BlueIsland":return "蓝岛";
            case "Bay_Fort":return "堡垒";case "Kelp_Forest":return "海藻林";case "Galleon":return "旗舰";
            case "Song_Gate":return "圣堡大门";case "Ant":return "猎者小径";default:return code;
        }
    }
    void Describe(){
        var item=(Item)selected.Tag;
        summary.Text=item.Title+"\n"+item.Scene+" · "+item.Status;
        heading.Text=item.Title;location.Text=Area(item.Area)+" · "+SilkMapLabels.Describe(item.Scene);
        state.Text=item.Status;
        reason.Text=item.Reason;reason.Visibility=String.IsNullOrWhiteSpace(item.Reason)?Visibility.Collapsed:Visibility.Visible;
        note.Text="笔记　"+item.Note;note.Visibility=String.IsNullOrWhiteSpace(item.Note)?Visibility.Collapsed:Visibility.Visible;
    }
    void Hide(){
        if(selected!=null)ToolTipService.SetIsEnabled(selected,true);
        card.Visibility=Visibility.Collapsed;
    }
    void Clear(){Hide();selected=null;ring.Visibility=Visibility.Collapsed;}
    void Show(){
        ToolTipService.SetIsEnabled(selected,false);
        card.Visibility=Visibility.Visible;body.ScrollToTop();Position();
    }
    void QueuePosition(){
        if(selected==null||pending||closed)return;
        pending=true;
        overlay.Dispatcher.BeginInvoke(DispatcherPriority.Loaded,new Action(()=>{pending=false;Position();}));
    }
    void Position(){
        if(closed||selected==null||selected.Parent==null||!overlay.IsVisible)return;
        var viewport=view.Template.FindName("PART_ScrollContentPresenter",view) as FrameworkElement??view;
        var p=selected.TranslatePoint(new Point(selected.Width/2,selected.Height/2),viewport);
        var origin=viewport.TranslatePoint(new Point(),overlay);
        double w=viewport.ActualWidth,h=viewport.ActualHeight;
        if(p.X<0||p.Y<0||p.X>=w||p.Y>=h){Clear();return;}
        double d=selected.Width+10;ring.Width=ring.Height=d;
        Canvas.SetLeft(ring,origin.X+p.X-d/2);Canvas.SetTop(ring,origin.Y+p.Y-d/2);
        ring.Visibility=Visibility.Visible;
        if(card.Visibility!=Visibility.Visible)return;
        var box=new SilkPointPlacement();
        if(!box.Place(w,h,p.X,p.Y,320)){Hide();return;}
        card.Width=box.Width;card.MaxHeight=box.Height;
        card.Measure(new Size(box.Width,box.Height));
        box.Place(w,h,p.X,p.Y,card.DesiredSize.Height);
        Canvas.SetLeft(card,origin.X+box.Left);Canvas.SetTop(card,origin.Y+box.Top);
    }
}
