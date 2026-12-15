using System;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Shapes;
using System.Windows.Input;
using System.Collections.Generic;
using System.Web.Script.Serialization;

// Coordinates only: mrtinotano/SilksongCompletionMap @ 1bc0157ba007f84daa1178f9ec0a2d8475e57cc1
// web/data/{rooms,items}.json. See Pharloom.LICENSE. Room bounds are schematic.
internal class SilkMap : Window {
    static double N(object value){return Convert.ToDouble(value);}
    static readonly string[] types="all flea mask spool tool ability crest bench map bellway memento relic misc rosary mapper locket key craftmetal shards melody silkheart paleoil gate lock".Split();
    static readonly string[] labels="全部点位 跳蚤 面具碎片 丝轴碎片 工具 能力与丝技 纹章 长椅 区域地图 钟道站 纪念品 遗物 其他 念珠 制图师 记忆吊坠 钥匙 制作金属 碎片 旋律 丝心 苍白矿油 大门 门锁".Split();
    // Full (w) sprite cells from betorzdev/pharloom-calculator js/map.js
    // aad18023b2032249d4b61d228c71371fcb1f3eb3. Never use rough (r) cells.
    static System.Windows.Media.ImageSource fullMap;
    static System.Windows.Media.ImageSource FullMap(object[] cells){
        if(fullMap!=null)return fullMap;
        var atlas=SilkArt.Load("pieces-hd.webp");
        if(atlas==null||atlas.PixelWidth!=4096||atlas.PixelHeight!=4112)return null;
        var group=new System.Windows.Media.DrawingGroup();
        using(var dc=group.Open()){
            dc.DrawRectangle(System.Windows.Media.Brushes.Transparent,null,new Rect(0,0,3840,2544));
            foreach(object[] b in cells){
                var crop=new Int32Rect((int)b[4]*2,(int)b[5]*2,(int)b[2]*2,(int)b[3]*2);
                var tile=new System.Windows.Media.Imaging.CroppedBitmap(atlas,crop);
                tile.Freeze();
                dc.DrawImage(tile,new Rect(N(b[0]),N(b[1]),N(b[2]),N(b[3])));
            }
        }
        group.Freeze();
        fullMap=new System.Windows.Media.DrawingImage(group);
        fullMap.Freeze();
        return fullMap;
    }
    static readonly object[] Atlas=LoadAtlas();
    static object[] LoadAtlas(){
        using(var reader=new StreamReader(typeof(SilkMap).Assembly.GetManifestResourceStream("Points")))
            return (object[])new JavaScriptSerializer().DeserializeObject(reader.ReadToEnd());
    }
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
        FontFamily=owner.FontFamily;FontSize=16;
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
        var status=(ListBox)bar.FindName("Status");
        var names=new[]{"全部状态","未达成","已达成","待核实","房间已到访","房间未到访"};
        var colors=new[]{"#E5F0FF","#FFB259","#49D6A3","#79BAFA","#B3A1EC","#9BADBF"};
        var counts=new TextBlock[names.Length];
        for(int i=0;i<names.Length;i++){
            var row=new DockPanel();
            row.Children.Add(new Ellipse{Width=9,Height=9,Fill=AppWindow.Brush(colors[i]),Margin=new Thickness(0,0,12,0)});
            counts[i]=new TextBlock{Foreground=AppWindow.Brush("#BCD2EB")};
            DockPanel.SetDock(counts[i],Dock.Right);row.Children.Add(counts[i]);
            row.Children.Add(new TextBlock{Text=names[i],Foreground=AppWindow.Brush("#F0F6FF")});
            System.Windows.Automation.AutomationProperties.SetName(row,names[i]);
            status.Items.Add(row);
        }
        status.SelectedIndex=0;
        var info=(TextBlock)bar.FindName("Info");
        var view=new ScrollViewer{HorizontalScrollBarVisibility=ScrollBarVisibility.Auto,VerticalScrollBarVisibility=ScrollBarVisibility.Auto};
        var canvas=new Canvas{Background=AppWindow.Brush("#101C2B")};view.Background=canvas.Background;view.Content=canvas;panel.Children.Add(view);
        var data=Atlas;
        var states=rows.GroupBy(i=>i.Key).ToDictionary(g=>g.Key,g=>g.First());
        var full=FullMap((object[])data[2]);
        // Legacy single-sheet maps stack the independent islands at the same origin.
        var background=full;
        var json=new JavaScriptSerializer();
        string hash;
        using(var sha=System.Security.Cryptography.SHA256.Create())
            hash=BitConverter.ToString(sha.ComputeHash(System.Text.Encoding.UTF8.GetBytes(identity))).Replace("-","");
        string file=System.IO.Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"SavingControllerMaps",hash+".json");
        var marks=File.Exists(file)?json.Deserialize<Dictionary<string,Mark>>(File.ReadAllText(file)):new Dictionary<string,Mark>();
        double scale=12;
        var stack=(StackPanel)info.Parent;
        var controls=new WrapPanel{Margin=new Thickness(0,8,0,0)};
        stack.Children.Insert(3,controls);
        var hide=new CheckBox{Content="隐藏已达成",Foreground=AppWindow.Brush("#D3E4FD"),Margin=new Thickness(0,10,10,4)};
        var only=new CheckBox{Content="仅看笔记",Foreground=hide.Foreground,Margin=hide.Margin};
        var flags=new WrapPanel();flags.Children.Add(hide);flags.Children.Add(only);stack.Children.Insert(4,flags);
        bool hidden=false;
        var matches=new List<Point>();
        int cursor=-1;
        var jump=(Button)bar.FindName("Fit");
        var picker=new ComboBox{Margin=new Thickness(0,6,0,8),MaxDropDownHeight=280};
        var roomTitle=new TextBlock{Foreground=AppWindow.Brush("#FFE58A"),TextWrapping=TextWrapping.Wrap};
        var roomPanel=new StackPanel{Visibility=Visibility.Collapsed};
        roomPanel.Children.Add(roomTitle);roomPanel.Children.Add(picker);
        stack.Children.Insert(2,roomPanel);
        int selectedRoom=-1;bool positioned=false;
        Action draw=null;
        Action<string,string,double,double> edit=(id,title,x,y)=>{
            Mark old;
            if(!marks.TryGetValue(id,out old))old=new Mark();
            var w=new Window{Owner=this,Title="地图笔记",Width=410,SizeToContent=SizeToContent.Height,WindowStartupLocation=WindowStartupLocation.CenterOwner,FontFamily=FontFamily,FontSize=16};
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
            if(e.OriginalSource!=canvas)return;
            var pt=e.GetPosition(canvas);
            edit("pin-"+Guid.NewGuid().ToString("N"),"自定义地点",pt.X/scale,pt.Y/scale);
        };
        draw=()=>{
            matches.Clear();
            canvas.Children.Clear();canvas.Width=80*scale;canvas.Height=53*scale;
            if(background!=null){
                var art=new Image{Source=background,Width=canvas.Width,Height=canvas.Height,
                    Stretch=System.Windows.Media.Stretch.Fill,IsHitTestVisible=false};
                System.Windows.Media.RenderOptions.SetBitmapScalingMode(art,System.Windows.Media.BitmapScalingMode.HighQuality);

                canvas.Children.Add(art);
            }else foreach(object[] b in (object[])data[0]){
                var rect=new Rectangle{Width=N(b[2])*scale,Height=N(b[3])*scale,RadiusX=3,RadiusY=3,
                    Fill=AppWindow.Brush("#293E57"),Stroke=AppWindow.Brush("#536880"),IsHitTestVisible=false};
                Canvas.SetLeft(rect,(N(b[0])+418)*scale);Canvas.SetTop(rect,(88-N(b[1])-N(b[3]))*scale);
                canvas.Children.Add(rect);
            }
            // Each sea destination has its own local origin in game. Labels sit in the water.
            Action<string,double,double> caption=(name,x,y)=>{
                var text=new TextBlock{Text=name,Foreground=AppWindow.Brush("#A3C4CD"),FontSize=Math.Max(10,Math.Min(16,scale*.95)),
                    Width=104,TextAlignment=TextAlignment.Center,IsHitTestVisible=false};
                Canvas.SetLeft(text,x*scale/48-52);Canvas.SetTop(text,y*scale/48-10);canvas.Children.Add(text);
            };
            caption("悲恸之海",3180,102);
            if(scale>=10){
                caption("蓝岛",3463,178);caption("堡垒",3459,625);
                caption("旗舰",3458,1110);caption("海藻林",3095,1692);
                caption("石柱岛",3003,208);caption("酒馆",3005,479);
                caption("双子岛",2998,696);caption("巨蚌",3005,927);
                caption("礁区",3012,1212);caption("宅邸",3005,1403);
            }
            var totals=new int[names.Length];
            info.Text="左键查看详情，右键添加笔记或标记已找到。右键空白处可插旗。";
            int index=0;
            foreach(var pair in marks.Where(m=>m.Key.StartsWith("pin-"))){
                var mark=pair.Value;
                if(hidden||hide.IsChecked==true&&mark.Found||mark.Note.IndexOf(search.Text.Trim(),StringComparison.OrdinalIgnoreCase)<0)continue;
                matches.Add(new Point(mark.X,mark.Y));
                var pin=new TextBlock{Text="⚑",FontSize=27,Foreground=AppWindow.Brush(mark.Found?"#49D6A3":"#FFD366"),Cursor=Cursors.Hand,ToolTip=mark.Note};
                Canvas.SetLeft(pin,mark.X*scale-4);Canvas.SetTop(pin,mark.Y*scale-26);
                pin.MouseDown+=(s,e)=>{e.Handled=true;edit(pair.Key,"自定义地点",mark.X,mark.Y);};
                Panel.SetZIndex(pin,3);canvas.Children.Add(pin);
            }
            foreach(object[] p in (object[])data[1]){
                string id="point-"+index++;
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
                string label=labels[Array.IndexOf(types,type)]+" "+title+"\n"+p[2]+" · "+p[1]+"\n"+names[state]+(mark.Found?" · 手动":"")+"\n"+reason+(mark.Note==""?"":"\n"+mark.Note);
                if((label+" "+key).IndexOf(search.Text.Trim(),StringComparison.OrdinalIgnoreCase)<0)continue;
                totals[0]++;totals[state]++;
                if(hidden||hide.IsChecked==true&&state==2||status.SelectedIndex>0&&status.SelectedIndex!=state)continue;
                matches.Add(new Point(N(p[3])+418,88-N(p[4])));
                var icon=scale>=22&&p.Length>7&&p[7]!=null?SilkArt.Load(p[7]+".png"):null;
                double size=icon==null?Math.Min(16,scale*.5):Math.Min(34,scale*.8);
                var dot=new Ellipse{Width=size,Height=size,Cursor=Cursors.Hand,ToolTip=label,Stroke=canvas.Background,
                    Fill=AppWindow.Brush(colors[state])};
                if(icon!=null){
                    dot.Stroke=dot.Fill;dot.StrokeThickness=2;
                    dot.Fill=new System.Windows.Media.ImageBrush(icon){Stretch=System.Windows.Media.Stretch.Uniform};
                }
                Canvas.SetLeft(dot,(N(p[3])+418)*scale-size/2);Canvas.SetTop(dot,(88-N(p[4]))*scale-size/2);
                if(mark.Note!=""){dot.Stroke=AppWindow.Brush("#FFD366");dot.StrokeThickness=2;}
                dot.MouseRightButtonDown+=(s,e)=>{e.Handled=true;edit(id,label.Split('\n')[0]+" · "+p[1],0,0);};
                dot.MouseLeftButtonDown+=(s,e)=>{info.Text=label;e.Handled=true;};
                canvas.Children.Add(dot);
            }
            if(selectedRoom>=0){
                var b=(object[])data[0];
                var bounds=(object[])b[selectedRoom];
                var box=new Rectangle{Width=Math.Max(6,N(bounds[2])*scale),Height=Math.Max(6,N(bounds[3])*scale),
                    Fill=AppWindow.Brush("#33FFD366"),Stroke=AppWindow.Brush("#FFD366"),StrokeThickness=2,IsHitTestVisible=false};
                Canvas.SetLeft(box,(N(bounds[0])+418)*scale);Canvas.SetTop(box,(88-N(bounds[1])-N(bounds[3]))*scale);
                canvas.Children.Add(box);
            }
            jump.IsEnabled=matches.Count>0;
            jump.Content="定位下一处  ·  "+matches.Count;
            for(int i=0;i<names.Length;i++)counts[i].Text=totals[i].ToString();
            if(totals[Math.Max(0,status.SelectedIndex)]==0)info.Text="没有匹配的点位";
        };
        hide.Click+=(s,e)=>draw();only.Click+=(s,e)=>draw();
        var toggle=new Button{Content="隐藏点位"};
        toggle.Click+=(s,e)=>{hidden=!hidden;toggle.Content=hidden?"显示点位":"隐藏点位";draw();};
        controls.Children.Add(toggle);
        Action fit=()=>{scale=Math.Max(3,Math.Min((view.ActualWidth-4)/80,(view.ActualHeight-4)/53));draw();};
        Action<Point> focus=target=>{
            scale=Math.Max(55,scale);draw();view.UpdateLayout();
            view.ScrollToHorizontalOffset(target.X*scale-view.ViewportWidth/2);
            view.ScrollToVerticalOffset(target.Y*scale-view.ViewportHeight/2);
            var halo=new Ellipse{Width=48,Height=48,Stroke=AppWindow.Brush("#FFE58A"),StrokeThickness=2,IsHitTestVisible=false};
            Canvas.SetLeft(halo,target.X*scale-24);Canvas.SetTop(halo,target.Y*scale-24);
            canvas.Children.Add(halo);
        };
        Action clearRooms=()=>{selectedRoom=-1;roomPanel.Visibility=Visibility.Collapsed;picker.ItemsSource=null;};
        picker.SelectionChanged+=(s,e)=>{
            var id=picker.SelectedItem as string;
            if(id==null)return;
            Transitions.Before(this);selectedRoom=RoomIndex(id);
            if(selectedRoom<0){draw();info.Text=id+" · 独立场景，暂无地图边界";return;}
            positioned=true;
            var b=(object[])((object[])data[0])[selectedRoom];
            var actual=(string)((object[])data[3])[selectedRoom];
            scale=55;
            focus(new Point(N(b[0])+418+N(b[2])/2,88-N(b[1])-N(b[3])/2));
            info.Text=actual+(actual.Equals(id,StringComparison.OrdinalIgnoreCase)?" · 房间范围":" · 对应主图房间")+"\n黄框表示房间边界，圆圈为房间中心。";
        };
        ShowRooms=item=>{
            clearRooms();search.Clear();
            var ids=item.Rooms.Split(new[]{'·'},StringSplitOptions.RemoveEmptyEntries).Select(x=>x.Trim()).Distinct(StringComparer.OrdinalIgnoreCase).OrderBy(x=>RoomIndex(x)<0).ToList();
            roomTitle.Text=item.Name+" · "+ids.Count+" 个相关场景";
            roomPanel.Visibility=Visibility.Visible;picker.ItemsSource=ids;picker.SelectedIndex=0;
        };
        search.KeyDown+=(s,e)=>{
            if(e.Key!=Key.Enter||RoomIndex(search.Text.Trim())<0)return;
            e.Handled=true;ShowRooms(new SilkChecklist.Item{Name="房间定位",Rooms=search.Text.Trim()});
        };
        search.ToolTip="输入完整房间号，按回车定位";
        jump.Click+=(s,e)=>{
            clearRooms();
            if(matches.Count==0)return;
            cursor=(cursor+1)%matches.Count;
            focus(matches[cursor]);
            jump.Content="定位下一处  ·  "+(cursor+1)+" / "+matches.Count;
        };
        ((Button)bar.FindName("Online")).Click+=(s,e)=>{
            try{System.Diagnostics.Process.Start("https://mapgenie.io/hollow-knight-silksong/maps/pharloom");}
            catch(Exception ex){MessageBox.Show(this,ex.Message);}
        };

        CaptureView=()=>new Viewport{X=view.HorizontalOffset,Y=view.VerticalOffset,Scale=scale,Search=search.Text,
            Layers=layers.Mask,Status=status.SelectedIndex,Hide=hide.IsChecked==true,Notes=only.IsChecked==true};
        RestorePosition=state=>{
            positioned=true;
            search.Text=state.Search??"";
            layers.Select(state.Filter,state.Layers);
            status.SelectedIndex=Math.Max(0,Math.Min(names.Length-1,state.Status));
            hide.IsChecked=state.Hide;only.IsChecked=state.Notes;
            scale=Math.Max(3,Math.Min(240,state.Scale));draw();view.UpdateLayout();
            view.ScrollToHorizontalOffset(state.X);view.ScrollToVerticalOffset(state.Y);
        };
        Loaded+=(s,e)=>{if(!positioned)fit();};
        Locate=index=>{
            clearRooms();
            positioned=true;
            hidden=false;toggle.Content="隐藏点位";
            search.Clear();hide.IsChecked=false;only.IsChecked=false;status.SelectedIndex=0;
            var point=(object[])Points[index];
            int category=Array.IndexOf(types,(string)point[0]);layers.Select(category);
            var position=new Point(N(point[3])+418,88-N(point[4]));
            focus(position);
            cursor=matches.IndexOf(position);
            string reason;
            int state=progress.Resolve(point,PointKey(point),states,out reason);
            info.Text=labels[category]+" · "+point[1]+"\n"+names[state]+" · "+reason;
        };
        search.TextChanged+=(s,e)=>{cursor=-1;draw();};
        layers.Changed=()=>{hidden=false;toggle.Content="隐藏点位";cursor=-1;draw();};status.SelectionChanged+=(s,e)=>{Transitions.Before(this);cursor=-1;draw();};
        Action<Point,double> zoom=(pos,factor)=>{
            double old=scale;
            scale=Math.Max(4,Math.Min(240,scale*factor));
            double x=(view.HorizontalOffset+pos.X)*scale/old-pos.X,y=(view.VerticalOffset+pos.Y)*scale/old-pos.Y;
            draw();view.UpdateLayout();view.ScrollToHorizontalOffset(x);view.ScrollToVerticalOffset(y);
        };
        view.PreviewMouseWheel+=(s,e)=>{zoom(e.GetPosition(view),e.Delta>0?1.35:1/1.35);e.Handled=true;};
        foreach(string title in new[]{"＋","－","全图"}){
            var b=new Button{Content=title};controls.Children.Add(b);
            b.Click+=(s,e)=>{if(title=="全图")fit();else zoom(new Point(view.ActualWidth/2,view.ActualHeight/2),title=="＋"?1.5:1/1.5);};
        };
        Point start=new Point();
        canvas.MouseLeftButtonDown+=(s,e)=>{start=e.GetPosition(view);start.Offset(view.HorizontalOffset,view.VerticalOffset);canvas.CaptureMouse();};
        canvas.MouseMove+=(s,e)=>{if(canvas.IsMouseCaptured){var p=e.GetPosition(view);view.ScrollToHorizontalOffset(start.X-p.X);view.ScrollToVerticalOffset(start.Y-p.Y);}};
        canvas.MouseLeftButtonUp+=(s,e)=>canvas.ReleaseMouseCapture();
    }
}
