using System;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Shapes;
using System.Windows.Controls.Primitives;
using Media=System.Windows.Media;
using System.Windows.Input;
using System.Collections.Generic;
using System.Web.Script.Serialization;

// Coordinates only: mrtinotano/SilksongCompletionMap @ 1bc0157ba007f84daa1178f9ec0a2d8475e57cc1
// web/data/{rooms,items}.json. See Pharloom.LICENSE. Room bounds are schematic.
internal class SilkMap : Window {
    static double N(object value){return Convert.ToDouble(value);}
    static readonly string[] types="all flea mask spool tool ability crest bench map bellway memento relic misc rosary mapper locket key craftmetal shards melody silkheart paleoil gate lock".Split();
    static readonly string[] labels="全部点位 跳蚤 面具碎片 丝轴碎片 工具 能力与丝技 纹章 长椅 区域地图 钟道站 纪念品 遗物 其他 念珠 制图师 记忆吊坠 钥匙 制作金属 碎片 旋律 丝心 苍白矿油 大门 门锁".Split();
    static readonly object[] Atlas=LoadAtlas();
    static object[] LoadAtlas(){
        using(var reader=new StreamReader(typeof(SilkMap).Assembly.GetManifestResourceStream("Points")))
            return (object[])new JavaScriptSerializer().DeserializeObject(reader.ReadToEnd());
    }
    static SilkMapLabels.Catalog LoadCatalog(bool updated){
        using(var reader=new StreamReader(typeof(SilkMap).Assembly.GetManifestResourceStream("MapLabels")))
            return new SilkMapLabels.Catalog(reader.ReadToEnd(),(object[])Atlas[0],(object[])Atlas[3],updated);
    }
    static readonly SilkMapLabels.Catalog baseLabels=LoadCatalog(false),fallenLabels=LoadCatalog(true);
    internal static object[] Points {get{return (object[])Atlas[1];}}
    internal static string PointKey(object[] p){
        string tool=(string)p[6];
        if(tool==null)return (string)p[5];
        if(tool=="Cogfly")tool="Cogwork Flier";
        if(tool=="Pimpillo")tool="Pimpilo";
        return "Tools · "+tool+" · IsUnlocked";
    }
    internal readonly Action<int> Locate;
    internal readonly Action<SilkChecklist.Item> ShowRooms;
    static readonly Dictionary<string,int> RoomIds=((object[])Atlas[3]).Select((name,i)=>new {name,i})
        .ToDictionary(x=>(string)x.name,x=>x.i,StringComparer.OrdinalIgnoreCase);
    internal static int RoomIndex(string name){
        int i;
        if(RoomIds.TryGetValue(name,out i))return i;
        // Separate encounters share an entrance with a mapped room.
        var parent=System.Text.RegularExpressions.Regex.Replace(name,"(_boss(_golem)?|_memory)$","",System.Text.RegularExpressions.RegexOptions.IgnoreCase);
        return RoomIds.TryGetValue(parent,out i)?i:-1;
    }
    internal readonly Func<Viewport> CaptureView;
    internal readonly Action<Viewport> RestorePosition;
    public class Mark { public string Note=""; public bool Found; public double X,Y; }
    public SilkMap(Window owner,SilkMapProgress progress,List<SilkChecklist.Item> rows,int scope,string version,string identity){
        Icon=owner.Icon;Title="纺络 · 交互地图   /   "+version;
        Width=1100;Height=750;MinWidth=740;MinHeight=460;WindowStartupLocation=WindowStartupLocation.CenterScreen;
        MapChrome.Install(this);FontSize=16;
        var panel=new DockPanel{Background=AppWindow.Brush("#F4F5F8")};Content=panel;
        Border bar;
        using(var stream=GetType().Assembly.GetManifestResourceStream("MapSidebar"))
            bar=(Border)System.Windows.Markup.XamlReader.Load(stream);
        panel.Children.Add(bar);
        var subtitle=(TextBlock)bar.FindName("Version");
        subtitle.Text=version;subtitle.ToolTip=version;
        var search=(TextBox)bar.FindName("Search");
        var layers=new MapLayers(panel,labels,n=>{
            foreach(object[] point in Points)
                if((string)point[0]==types[n]&&point.Length>7&&point[7]!=null){
                    var image=SilkArt.Load(point[7]+".png");
                    if(image!=null)return image;
                }
            return null;
        },scope==0?1:0);
        var status=(Button)bar.FindName("Status");
        var names=new[]{"全部状态","未达成","已达成","待核实","房间已到访","房间未到访"};
        var colors=new[]{"#E5F0FF","#FFB259","#49D6A3","#79BAFA","#B3A1EC","#9BADBF"};
        int currentStatus=0;
        var indicator=new Ellipse{Width=9,Height=9,Stroke=AppWindow.Brush("#58677A"),Margin=new Thickness(0,0,10,0)};
        var value=new TextBlock{VerticalAlignment=VerticalAlignment.Center};
        var count=new TextBlock{VerticalAlignment=VerticalAlignment.Center};
        count.SetResourceReference(TextBlock.ForegroundProperty,"Theme58677A");
        var line=new DockPanel{Margin=new Thickness(28,0,28,0)};
        DockPanel.SetDock(count,Dock.Right);
        line.Children.Add(count);line.Children.Add(indicator);line.Children.Add(value);
        var row=new Grid();row.Children.Add(line);
        status.Template=OptionHover.RowTemplate;status.Content=row;
        OptionHover.Decorate(row,status);
        var info=(TextBlock)bar.FindName("Info");
        var view=new ScrollViewer{HorizontalScrollBarVisibility=ScrollBarVisibility.Auto,VerticalScrollBarVisibility=ScrollBarVisibility.Auto};
        // Keep the pale atlas legible on a dark mat in daylight as well.
        var canvas=new Canvas();canvas.SetResourceReference(Panel.BackgroundProperty,"MapMat");
        view.SetResourceReference(Control.BackgroundProperty,"MapMat");view.Content=canvas;
        var details=new SilkPointDetails(this,panel,view,info);
        var data=Atlas;
        var states=rows.GroupBy(i=>i.Key).ToDictionary(g=>g.Key,g=>g.First());
        var terrain=SilkTerrainImages.Load((object[])data[2]);
        bool updated=false;
        var background=terrain==null?null:terrain.Before;
        Predicate<string> visibleRoom=id=>terrain==null||SilkTerrain.Visible(id,updated);
        var catalog=baseLabels;
        var regions=(ComboBox)bar.FindName("Region");
        SilkRegions regionData;
        using(var stream=new StreamReader(typeof(SilkMap).Assembly.GetManifestResourceStream("MapRegions")))
            regionData=new SilkRegions(stream.ReadToEnd());
        regions.Items.Add("全图");
        foreach(var item in regionData.All)regions.Items.Add(item.Title);
        regions.SelectedIndex=0;
        SilkRegions.Region region=null;
        var footprints=new List<Rect>();
        Rect extent=Rect.Empty;
        Action refreshTerrain=()=>{
            background=terrain==null?null:terrain.Filter(updated,region);
            footprints.Clear();extent=Rect.Empty;
            if(region==null)return;
            var cells=(object[])data[2];
            foreach(object[] cell in updated?SilkTerrain.Updated(cells):cells){
                if(!region.Includes(cell))continue;
                var tile=new Rect(N(cell[0])/48,N(cell[1])/48,N(cell[2])/48,N(cell[3])/48);
                footprints.Add(tile);extent.Union(tile);
            }
        };
        Func<double,double,bool> inMap=(x,y)=>region==null||footprints.Any(tile=>tile.Contains(x,y));
        var json=new JavaScriptSerializer();
        string hash;
        using(var sha=System.Security.Cryptography.SHA256.Create())
            hash=BitConverter.ToString(sha.ComputeHash(System.Text.Encoding.UTF8.GetBytes(identity))).Replace("-","");
        string file=AppPaths.MapMarks(hash);
        var marks=File.Exists(file)?json.Deserialize<Dictionary<string,Mark>>(File.ReadAllText(file)):new Dictionary<string,Mark>();
        double scale=12;
        var pointsOn=(ToggleButton)bar.FindName("PointLayer");
        var areasOn=(ToggleButton)bar.FindName("AreaLayer");
        var roomsOn=(ToggleButton)bar.FindName("RoomLayer");
        var hide=(CheckBox)bar.FindName("HideDone");
        var only=(CheckBox)bar.FindName("NotesOnly");
        var matches=new List<Point>();
        int cursor=-1;
        var jump=(Button)bar.FindName("Jump");
        var picker=(ComboBox)bar.FindName("RoomPicker");
        var roomTitle=(TextBlock)bar.FindName("RoomTitle");
        var roomPanel=(StackPanel)bar.FindName("RoomPanel");
        int selectedRoom=-1;bool positioned=false;
        Action draw=null;
        Action<string,string,double,double> edit=(id,title,x,y)=>{
            Mark old;
            if(!marks.TryGetValue(id,out old))old=new Mark();
            var w=new Window{Owner=this,Title="地图笔记",Width=410,SizeToContent=SizeToContent.Height,WindowStartupLocation=WindowStartupLocation.CenterOwner,FontSize=16};
            MapChrome.Install(w);
            var box=new StackPanel{Margin=new Thickness(20)};w.Content=box;
            box.Children.Add(new TextBlock{Text=title,TextWrapping=TextWrapping.Wrap});
            var note=new TextBox{Text=old.Note,AcceptsReturn=true,TextWrapping=TextWrapping.Wrap,Height=92,MaxLength=500,Padding=new Thickness(8),Margin=new Thickness(0,12,0,12)};
            box.Children.Add(note);
            var found=new CheckBox{Content="手动标为已找到（仅影响本地图）",IsChecked=old.Found};
            box.Children.Add(found);
            var buttons=new WrapPanel{Margin=new Thickness(0,16,0,0)};box.Children.Add(buttons);
            buttons.Children.Add(AppWindow.Button("保存",true,()=>w.DialogResult=true));
            buttons.Children.Add(AppWindow.Button("清除标记",false,()=>{note.Clear();found.IsChecked=false;w.DialogResult=true;}));
            buttons.Children.Add(AppWindow.Button("取消",false,()=>w.Close()));
            w.Loaded+=(s,e)=>note.Focus();
            if(w.ShowDialog()!=true)return;
            var next=new Dictionary<string,Mark>(marks);
            if(note.Text.Trim()==""&&found.IsChecked!=true)next.Remove(id);
            else next[id]=new Mark{Note=note.Text.Trim(),Found=found.IsChecked==true,X=x,Y=y};
            try{
                Directory.CreateDirectory(System.IO.Path.GetDirectoryName(file));
                File.WriteAllText(file+".tmp",json.Serialize(next));
                if(File.Exists(file))File.Replace(file+".tmp",file,null);else File.Move(file+".tmp",file);
                marks=next;draw();
            }catch(Exception ex){MessageBox.Show(this,ex.Message);}
        };
        canvas.MouseRightButtonDown+=(s,e)=>{
            if(e.OriginalSource!=canvas||canvas.IsMouseCaptured)return;
            var pt=e.GetPosition(canvas);
            if(!inMap(pt.X/scale,pt.Y/scale))return;
            edit("pin-"+Guid.NewGuid().ToString("N"),"自定义地点",pt.X/scale,pt.Y/scale);
        };
        draw=()=>{
            matches.Clear();details.BeginDraw();
            canvas.Children.Clear();canvas.Width=80*scale;canvas.Height=53*scale;
            if(background!=null){
                var art=new Image{Source=background,Width=canvas.Width,Height=canvas.Height,
                    Stretch=System.Windows.Media.Stretch.Fill,IsHitTestVisible=false};
                System.Windows.Media.RenderOptions.SetBitmapScalingMode(art,System.Windows.Media.BitmapScalingMode.HighQuality);

                canvas.Children.Add(art);
            }else for(int n=0;n<((object[])data[0]).Length;n++){
                if(region!=null&&!region.Rooms.Contains((string)((object[])data[3])[n]))continue;
                var b=(object[])((object[])data[0])[n];
                var rect=new Rectangle{Width=N(b[2])*scale,Height=N(b[3])*scale,RadiusX=3,RadiusY=3,
                    Fill=AppWindow.Brush("#293E57"),Stroke=AppWindow.Brush("#536880"),IsHitTestVisible=false};
                Canvas.SetLeft(rect,(N(b[0])+418)*scale);Canvas.SetTop(rect,(88-N(b[1])-N(b[3]))*scale);
                canvas.Children.Add(rect);
            }
            bool hidden=pointsOn.IsChecked!=true;
            var captions=new SilkMapLabels(scale,catalog);
            if(region!=null)captions.Include=region.Label;
            areasOn.ToolTip=areasOn.IsChecked!=true?"显示区域名 · 缩放小于 38":
                scale>=SilkMapLabels.AreaLimit?"区域名已开启 · 缩小至 38 以下可见":"隐藏区域名";
            roomsOn.ToolTip=roomsOn.IsChecked!=true?"显示房间名 · 缩放达到 100 后可见":
                scale<SilkMapLabels.DetailScale?"房间名已开启 · 缩放达到 100 后显示场景编号":"隐藏房间名";
            var totals=new int[names.Length];
            info.Text="单击选中，双击或回车查看详情，右键添加笔记或标记已找到。右键空白处可插旗。";
            int index=0;
            foreach(var pair in marks.Where(m=>m.Key.StartsWith("pin-"))){
                var mark=pair.Value;
                if(!inMap(mark.X,mark.Y))continue;
                if(hidden||only.IsChecked==true&&mark.Note==""||hide.IsChecked==true&&mark.Found||mark.Note.IndexOf(search.Text.Trim(),StringComparison.OrdinalIgnoreCase)<0)continue;
                matches.Add(new Point(mark.X,mark.Y));
                var pin=new TextBlock{Text="⚑",FontSize=27,Foreground=AppWindow.Brush(mark.Found?"#49D6A3":"#FFD366"),Cursor=Cursors.Hand,ToolTip=mark.Note};
                Canvas.SetLeft(pin,mark.X*scale-4);Canvas.SetTop(pin,mark.Y*scale-26);
                pin.MouseDown+=(s,e)=>{e.Handled=true;edit(pair.Key,"自定义地点",mark.X,mark.Y);};
                captions.Reserve(mark.X*scale-4,mark.Y*scale-26,28,30);
                Panel.SetZIndex(pin,3);canvas.Children.Add(pin);
            }
            foreach(object[] p in (object[])data[1]){
                string id="point-"+index++;
                if(region!=null&&!region.Rooms.Contains((string)p[1]))continue;
                string type=(string)p[0],key=(string)p[5],tool=(string)p[6];
                if(!layers.Includes(Array.IndexOf(types,type)))continue;
                key=PointKey(p);
                string reason;
                int state=progress.Resolve(p,key,states,out reason);
                Mark mark;
                if(!marks.TryGetValue(id,out mark))mark=new Mark();
                if(mark.Found)state=2;
                if(only.IsChecked==true&&mark.Note=="")continue;
                string title=key=="MushroomSeries"?"蘑菇先生":key!=null&&key.StartsWith("QuestCompletionData")?key.Split('·')[1].Trim():tool??(string)p[7];
                string pointTitle=(labels[Array.IndexOf(types,type)]+" "+title).Trim();
                string label=pointTitle+"\n"+p[2]+" · "+SilkMapLabels.Describe((string)p[1])+"\n"+names[state]+(mark.Found?" · 手动":"")+"\n"+reason+(mark.Note==""?"":"\n"+mark.Note);
                if((label+" "+key).IndexOf(search.Text.Trim(),StringComparison.OrdinalIgnoreCase)<0)continue;
                totals[0]++;totals[state]++;
                if(hidden||hide.IsChecked==true&&state==2||currentStatus>0&&currentStatus!=state)continue;
                matches.Add(new Point(N(p[3])+418,88-N(p[4])));
                var icon=scale>=22&&p.Length>7&&p[7]!=null?SilkArt.Load(p[7]+".png"):null;
                double size=icon==null?Math.Min(16,scale*.5):Math.Min(34,scale*.8);
                var dot=new Ellipse{Width=size,Height=size,Cursor=Cursors.Hand,Stroke=canvas.Background,
                    Fill=AppWindow.Brush(colors[state])};
                if(icon!=null){
                    dot.Stroke=dot.Fill;dot.StrokeThickness=2;
                    dot.Fill=new System.Windows.Media.ImageBrush(icon){Stretch=System.Windows.Media.Stretch.Uniform};
                }
                Canvas.SetLeft(dot,(N(p[3])+418)*scale-size/2);Canvas.SetTop(dot,(88-N(p[4]))*scale-size/2);
                if(mark.Note!=""){dot.Stroke=AppWindow.Brush("#FFD366");dot.StrokeThickness=2;}
                dot.MouseRightButtonDown+=(s,e)=>{e.Handled=true;edit(id,pointTitle+" · "+p[1],0,0);};
                details.Add(dot,id,pointTitle,(string)p[2],(string)p[1],
                    names[state]+(mark.Found?" · 手动":""),reason,mark.Note);
                captions.Reserve(Canvas.GetLeft(dot),Canvas.GetTop(dot),size,size);
                canvas.Children.Add(dot);
            }
            bool inactive=selectedRoom>=0&&!visibleRoom((string)((object[])data[3])[selectedRoom]);
            if(selectedRoom>=0&&!inactive){
                var b=(object[])data[0];
                var bounds=(object[])b[selectedRoom];
                var box=new Rectangle{Width=Math.Max(6,N(bounds[2])*scale),Height=Math.Max(6,N(bounds[3])*scale),
                    Fill=AppWindow.Brush("#33FFD366"),Stroke=AppWindow.Brush("#FFD366"),StrokeThickness=2,IsHitTestVisible=false};
                Canvas.SetLeft(box,(N(bounds[0])+418)*scale);Canvas.SetTop(box,(88-N(bounds[1])-N(bounds[3]))*scale);
                canvas.Children.Add(box);
            }
            DrawNames(canvas,captions,scale,areasOn.IsChecked==true,roomsOn.IsChecked==true,selectedRoom);
            details.EndDraw();
            jump.IsEnabled=matches.Count>0;
            jump.Content="定位下一处  ·  "+matches.Count;
            indicator.Fill=AppWindow.Brush(colors[currentStatus]);
            value.Text=names[currentStatus];count.Text=totals[currentStatus].ToString();
            System.Windows.Automation.AutomationProperties.SetName(status,"显示状态 "+value.Text+" "+count.Text);
            if(inactive)info.Text=picker.SelectedItem+" · 当前形态不显示该房间";
            else if(hidden)info.Text="点位与标记已隐藏，筛选条件保留。";
            else if(matches.Count==0)info.Text="没有匹配的点位";
        };
        Resources["MapRepaint"]=draw;
        var chooseTerrain=layers.AddTerrain(terrain!=null,after=>{
            updated=after;refreshTerrain();
            catalog=after?fallenLabels:baseLabels;
            // Both drawings use identical world bounds. Retain scroll, scale, filters and notes.
            draw();
        });
        hide.Click+=(s,e)=>{
            if(hide.IsChecked==true&&currentStatus==2){currentStatus=0;}
            cursor=-1;draw();
        };
        only.Click+=(s,e)=>{cursor=-1;draw();};
        pointsOn.Click+=(s,e)=>{cursor=-1;draw();};
        areasOn.Click+=(s,e)=>draw();roomsOn.Click+=(s,e)=>draw();
        Action fit=()=>{scale=Math.Max(3,Math.Min((view.ActualWidth-4)/80,(view.ActualHeight-4)/53));draw();};
        regions.SelectionChanged+=(s,e)=>{
            region=regions.SelectedIndex<=0?null:regionData.All[regions.SelectedIndex-1];
            cursor=-1;selectedRoom=-1;picker.ItemsSource=null;roomPanel.Visibility=Visibility.Collapsed;
            refreshTerrain();
            if(region==null||extent.IsEmpty){fit();return;}
            scale=Math.Max(3,Math.Min(240,Math.Min((view.ActualWidth-56)/extent.Width,(view.ActualHeight-56)/extent.Height)));
            draw();view.UpdateLayout();
            view.ScrollToHorizontalOffset((extent.Left+extent.Width/2)*scale-view.ViewportWidth/2);
            view.ScrollToVerticalOffset((extent.Top+extent.Height/2)*scale-view.ViewportHeight/2);
        };
        Action<Point> focus=target=>{
            scale=Math.Max(55,scale);draw();view.UpdateLayout();
            view.ScrollToHorizontalOffset(target.X*scale-view.ViewportWidth/2);
            view.ScrollToVerticalOffset(target.Y*scale-view.ViewportHeight/2);
            var halo=new Ellipse{Width=48,Height=48,Stroke=AppWindow.Brush("#FFE58A"),StrokeThickness=2,IsHitTestVisible=false};
            Canvas.SetLeft(halo,target.X*scale-24);Canvas.SetTop(halo,target.Y*scale-24);
            if(SilkMapLabels.Enabled(scale,areasOn.IsChecked==true,roomsOn.IsChecked==true))canvas.Children.Insert(canvas.Children.Count-1,halo);
            else canvas.Children.Add(halo);
        };
        Action clearRooms=()=>{selectedRoom=-1;roomPanel.Visibility=Visibility.Collapsed;picker.ItemsSource=null;};
        picker.SelectionChanged+=(s,e)=>{
            var id=picker.SelectedItem as string;
            if(id==null)return;
            Transitions.Before(this);selectedRoom=RoomIndex(id);
            if(selectedRoom<0){draw();info.Text=id+" · 独立场景，暂无地图边界";return;}
            if(region!=null&&!region.Rooms.Contains((string)((object[])data[3])[selectedRoom])){
                selectedRoom=-1;draw();info.Text=id+" · 不在当前区域，请切换全图。";return;
            }
            if(!visibleRoom((string)((object[])data[3])[selectedRoom])){draw();return;}
            positioned=true;
            var b=(object[])((object[])data[0])[selectedRoom];
            var actual=(string)((object[])data[3])[selectedRoom];
            scale=120;
            var anchor=catalog.Room(actual);
            focus(anchor==null?new Point(N(b[0])+418+N(b[2])/2,88-N(b[1])-N(b[3])/2):
                new Point(anchor.X,anchor.Y));
            info.Text=SilkMapLabels.Describe(actual)+(actual.Equals(id,StringComparison.OrdinalIgnoreCase)?" · 房间范围":" · 对应主图房间")+
                (anchor==null?"\n仅显示房间边界，暂无可靠的标注位置。":"\n黄框表示房间边界，圆圈为定位点。");
        };
        ShowRooms=item=>{
            clearRooms();search.Clear();
            var ids=item.Rooms.Split(new[]{'·'},StringSplitOptions.RemoveEmptyEntries).Select(x=>x.Trim()).Distinct(StringComparer.OrdinalIgnoreCase).OrderBy(x=>RoomIndex(x)<0).ToList();
            roomTitle.Text=item.Name+" · "+ids.Count+" 个相关场景";
            roomPanel.Visibility=Visibility.Visible;picker.ItemsSource=ids;picker.SelectedIndex=0;
        };
        search.KeyDown+=(s,e)=>{
            if(e.Key!=Key.Enter)return;
            var q=search.Text.Trim();
            if(RoomIndex(q)>=0){
                e.Handled=true;ShowRooms(new SilkChecklist.Item{Name="房间定位",Rooms=q});return;
            }
            var area=catalog.Area(q);
            if(area==null)return;
            if(region!=null&&!region.Areas.Contains(area.Text)){
                e.Handled=true;info.Text=area.Alias+" · 不在当前区域，请切换全图。";return;
            }
            e.Handled=true;clearRooms();positioned=true;scale=26;
            search.Clear();
            view.UpdateLayout();
            view.ScrollToHorizontalOffset(area.X*scale-view.ViewportWidth/2);
            view.ScrollToVerticalOffset(area.Y*scale-view.ViewportHeight/2);
            info.Text=area.Text+" · "+area.Alias;
        };
        search.ToolTip="输入中英文区域名或完整房间号，按回车定位。同名区域可用 area:Shellgrave";
        jump.Click+=(s,e)=>{
            clearRooms();
            if(matches.Count==0)return;
            cursor=(cursor+1)%matches.Count;
            focus(matches[cursor]);details.Jump(cursor);
            jump.Content="定位下一处  ·  "+(cursor+1)+" / "+matches.Count;
        };
        ((Button)bar.FindName("Online")).Click+=(s,e)=>{
            try{System.Diagnostics.Process.Start("https://mapgenie.io/hollow-knight-silksong/maps/pharloom");}
            catch(Exception ex){MessageBox.Show(this,ex.Message);}
        };

        CaptureView=()=>new Viewport{X=view.HorizontalOffset,Y=view.VerticalOffset,Scale=scale,Search=search.Text,
            Layers=layers.Mask,Status=currentStatus,Hide=hide.IsChecked==true,Notes=only.IsChecked==true,
            Region=region==null?null:region.Id,UpdatedTerrain=updated,HideAreas=areasOn.IsChecked!=true,HideRooms=roomsOn.IsChecked!=true,HidePoints=pointsOn.IsChecked!=true};
        RestorePosition=state=>{
            positioned=true;
            chooseTerrain(state.UpdatedTerrain);
            regions.SelectedIndex=1+Array.FindIndex(regionData.All,r=>r.Id==state.Region);
            search.Text=state.Search??"";
            layers.Select(state.Filter,state.Layers);
            currentStatus=Math.Max(0,Math.Min(names.Length-1,state.Status));
            hide.IsChecked=state.Hide&&currentStatus!=2;only.IsChecked=state.Notes;
            areasOn.IsChecked=!state.HideAreas;roomsOn.IsChecked=!state.HideRooms;pointsOn.IsChecked=!state.HidePoints;
            scale=Math.Max(3,Math.Min(240,state.Scale));draw();view.UpdateLayout();
            view.ScrollToHorizontalOffset(state.X);view.ScrollToVerticalOffset(state.Y);
        };
        Loaded+=(s,e)=>{if(!positioned)fit();};
        Locate=index=>{
            clearRooms();
            positioned=true;
            pointsOn.IsChecked=true;
            search.Clear();hide.IsChecked=false;only.IsChecked=false;currentStatus=0;
            var point=(object[])Points[index];
            if(region!=null&&!region.Rooms.Contains((string)point[1]))regions.SelectedIndex=0;
            int category=Array.IndexOf(types,(string)point[0]);layers.Select(category);
            var position=new Point(N(point[3])+418,88-N(point[4]));
            focus(position);
            cursor=matches.IndexOf(position);
            string reason;
            int state=progress.Resolve(point,PointKey(point),states,out reason);
            info.Text=labels[category]+" · "+point[1]+"\n"+names[state]+" · "+reason;
        };
        search.TextChanged+=(s,e)=>{cursor=-1;draw();};
        layers.Changed=()=>{pointsOn.IsChecked=true;cursor=-1;draw();};
        Action<int> cycle=step=>{
            Transitions.Before(this);
            currentStatus=(currentStatus+names.Length+step)%names.Length;
            if(currentStatus==2)hide.IsChecked=false;
            cursor=-1;draw();
        };
        status.Click+=(s,e)=>cycle(1);
        status.MouseRightButtonUp+=(s,e)=>{e.Handled=true;cycle(-1);};
        status.PreviewKeyDown+=(s,e)=>{
            if(e.Key!=Key.Left&&e.Key!=Key.Right)return;
            e.Handled=true;cycle(e.Key==Key.Left?-1:1);
        };
        var pan=new SilkMapPan();
        Action endPan=()=>{
            pan.End();
            if(canvas.IsMouseCaptured)canvas.ReleaseMouseCapture();
        };
        // Physical scrolling: write to the presenter directly so successive wheel
        // events cannot read stale offsets from ScrollViewer's queued commands.
        Func<IScrollInfo> content=()=>view.Template.FindName("PART_ScrollContentPresenter",view) as IScrollInfo;
        Func<Point> offset=()=>{
            var presenter=content();
            return presenter==null?new Point(view.HorizontalOffset,view.VerticalOffset):
                new Point(presenter.HorizontalOffset,presenter.VerticalOffset);
        };
        Action<double,double> scroll=(x,y)=>{
            var presenter=content();
            if(presenter!=null){
                presenter.SetHorizontalOffset(x);presenter.SetVerticalOffset(y);
            }else{
                view.ScrollToHorizontalOffset(x);view.ScrollToVerticalOffset(y);
            }
        };
        Action<Point> move=pos=>{
            if(pan.Move(pos.X,pos.Y,view.ScrollableWidth,view.ScrollableHeight))scroll(pan.X,pan.Y);
        };
        Action<Point,double> zoom=(pos,factor)=>{
            if(pan.Active)move(pos);
            double next=SilkMapPan.Scale(scale,factor);
            if(next==scale)return;
            view.UpdateLayout();
            var before=view.TranslatePoint(pos,canvas);
            double ratio=next/scale;
            scale=next;draw();view.UpdateLayout();
            var after=view.TranslatePoint(pos,canvas);
            var current=offset();
            double x=SilkMapPan.Anchor(before.X,ratio,after.X,current.X,view.ScrollableWidth);
            double y=SilkMapPan.Anchor(before.Y,ratio,after.Y,current.Y,view.ScrollableHeight);
            scroll(x,y);view.UpdateLayout();
            if(pan.Active){
                var actual=offset();
                pan.Begin(pos.X,pos.Y,actual.X,actual.Y);
            }
        };
        view.PreviewMouseWheel+=(s,e)=>{
            if(e.Delta==0)return;
            if(pan.Active&&(!canvas.IsMouseCaptured||e.LeftButton!=MouseButtonState.Pressed))endPan();
            zoom(e.GetPosition(view),e.Delta>0?1.35:1/1.35);e.Handled=true;
        };
        ((Button)bar.FindName("Fit")).Click+=(s,e)=>{if(region==null)fit();else regions.SelectedIndex=0;};
        ((Button)bar.FindName("ZoomIn")).Click+=(s,e)=>zoom(new Point(view.ViewportWidth/2,view.ViewportHeight/2),1.5);
        ((Button)bar.FindName("ZoomOut")).Click+=(s,e)=>zoom(new Point(view.ViewportWidth/2,view.ViewportHeight/2),1/1.5);
        canvas.MouseLeftButtonDown+=(s,e)=>{
            if(e.OriginalSource!=canvas||!canvas.CaptureMouse())return;
            view.UpdateLayout();
            var pos=e.GetPosition(view);
            var actual=offset();
            if(canvas.IsMouseCaptured)pan.Begin(pos.X,pos.Y,actual.X,actual.Y);
        };
        canvas.MouseMove+=(s,e)=>{
            if(!pan.Active)return;
            if(!canvas.IsMouseCaptured||e.LeftButton!=MouseButtonState.Pressed){endPan();return;}
            move(e.GetPosition(view));
        };
        canvas.MouseLeftButtonUp+=(s,e)=>endPan();
        canvas.LostMouseCapture+=(s,e)=>pan.End();
        Deactivated+=(s,e)=>endPan();
    }

    // A single non-interactive vector layer scrolls with the map. Never create a
    // hit target over a marker, and never remeasure labels during drag-panning.
    void DrawNames(Canvas canvas,SilkMapLabels captions,double scale,bool areas,bool rooms,int selected){
        if(!SilkMapLabels.Enabled(scale,areas,rooms))return;
        // The map mat is dark even in the daylight theme. Use pale ink with
        // theme-specific hues instead of the sidebar's dark daylight text.
        var profile=MapProfile.For(Appearance.Theme);
        var areaInk=AppWindow.Brush(profile.Area);
        var roomInk=AppWindow.Brush(profile.Room);
        var heading=profile.Pixel?new Media.Typeface(NoitaTypography.Family,FontStyles.Normal,FontWeights.Normal,FontStretches.Normal):
            new Media.Typeface(new Media.FontFamily("Georgia, Times New Roman"),FontStyles.Italic,FontWeights.Normal,FontStretches.Normal);
        var roomFace=profile.Pixel?heading:new Media.Typeface("Arial, Segoe UI");
        double dpi=Media.VisualTreeHelper.GetDpi(canvas).PixelsPerDip;
        var art=new Media.DrawingGroup();
        using(var dc=art.Open()){
            // Clip any edge overhang so the DrawingImage cannot rescale the anchors.
            var extent=new Rect(0,0,canvas.Width,canvas.Height);
            dc.PushClip(new Media.RectangleGeometry(extent));
            dc.DrawRectangle(Media.Brushes.Transparent,null,extent);
            Media.FormattedText text=null;
            captions.Place(areas,rooms,selected<0?null:(string)((object[])Atlas[3])[selected],
                (name,area,font)=>{
                    text=new Media.FormattedText(name,System.Globalization.CultureInfo.CurrentUICulture,
                        FlowDirection.LeftToRight,area?heading:roomFace,font,Media.Brushes.Black,dpi);
                    return new SilkMapLabels.Box(0,0,text.Width+(area?12:4),Math.Max(area?22:16,text.Height));
                },(name,area,box,alpha)=>{
                    var at=new Point(box.X+(box.W-text.Width)/2,box.Y+(box.H-text.Height)/2);
                    dc.PushOpacity(alpha*(area ? .65 : .34));
                    dc.DrawText(text,new Point(at.X,at.Y+1));dc.Pop();
                    text.SetForegroundBrush(area?areaInk:roomInk);
                    dc.PushOpacity(alpha);dc.DrawText(text,at);dc.Pop();
                });
            dc.Pop();
        }
        canvas.Children.Add(new Image{Source=new Media.DrawingImage(art),Width=canvas.Width,Height=canvas.Height,
            Stretch=Media.Stretch.Fill,IsHitTestVisible=false});
    }
}
