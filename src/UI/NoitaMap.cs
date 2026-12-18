using System;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Xml;
using System.Web.Script.Serialization;
using System.Globalization;

// Biome paths and regular map locations adapted from acidflow-noita/noitamap
// commit 7db8c87de2c42303ce3df974ad08f8ea26557a24, GPL-3.0, see Noita.LICENSE.
internal class NoitaMap:Window {
    internal string Slot,Backup;
    internal readonly Func<Viewport> CaptureView;
    static string RegionName(string id){
        switch(id){
            case "mountain tree":return "巨树";
            case "mountain top":return "山顶";
            case "coalmine":return "矿井";
            case "excavationsite":return "煤矿";
            case "snowcave":return "积雪深渊";
            case "snowcastle":return "希西基地";
            case "rainforest":return "地下丛林";
            case "vault":return "金库";
            case "crypt":return "艺术神殿";
            case "lavalake":return "熔岩湖";
            case "desert":return "沙漠";
            case "lake":return "湖泊";
            case "fungicave":return "真菌洞穴";
            case "sandcave":return "沙穴";
            case "pyramid":return "金字塔";
            case "wizardcave":return "巫师巢穴";
            default:return null;
        }
    }
    static bool Player(Stream input,out double x,out double y){
        x=y=0;
        try{
            using(var r=XmlReader.Create(input,new XmlReaderSettings{DtdProcessing=DtdProcessing.Prohibit,XmlResolver=null,MaxCharactersInDocument=67108864})){
                while(r.Read())if(r.NodeType==XmlNodeType.Element){
                    if(r.Name=="Transform"||r.Name=="_Transform")return double.TryParse(r.GetAttribute("x")??r.GetAttribute("position.x"),NumberStyles.Float,CultureInfo.InvariantCulture,out x)
                        &&double.TryParse(r.GetAttribute("y")??r.GetAttribute("position.y"),NumberStyles.Float,CultureInfo.InvariantCulture,out y)
                        &&Math.Abs(x)<1e10&&Math.Abs(y)<1e10;
                    if(r.Depth>0&&r.Name=="Entity")break;
                }
            }
        }catch(IOException){}catch(XmlException){}catch(UnauthorizedAccessException){}
        return false;
    }
    public NoitaMap(Window owner,Game game,BackupEntry backup,Viewport resume=null){
        Slot=game.Vault;Backup=backup==null?null:backup.Path;
        Title="Noita · 世界地图  /  "+(backup==null?game.SlotName:backup.Caption);
        MapChrome.Install(this);
        Resources["BodyFont"]=Resources["Heading"]=NoitaTypography.Ember;
        TextOptions.SetTextRenderingMode(this,TextRenderingMode.Grayscale);
        FontSize=15;Icon=owner.Icon;Width=1050;Height=720;MinWidth=680;MinHeight=450;
        WindowStartupLocation=WindowStartupLocation.CenterScreen;
        var pane=new DockPanel();Content=pane;
        var side=new StackPanel{Margin=new Thickness(16)};
        var rail=new Border{Width=266,Child=new ScrollViewer{Content=side,VerticalScrollBarVisibility=ScrollBarVisibility.Auto,HorizontalScrollBarVisibility=ScrollBarVisibility.Disabled}};
        rail.SetResourceReference(Border.BorderBrushProperty,"MapEdge");
        rail.SetResourceReference(Border.BorderThicknessProperty,"MapSidebarEdge");
        rail.SetResourceReference(TextOptions.TextFormattingModeProperty,"MapFormat");
        pane.Children.Add(rail);
        Action<string,int> text=(s,n)=>{
            var block=new TextBlock{Text=s,FontSize=n,TextWrapping=TextWrapping.Wrap,Margin=new Thickness(0,6,0,8)};
            block.SetResourceReference(TextBlock.ForegroundProperty,n>=20?"MapTitle":n<=13?"Theme58677A":"Theme1D1D1F");
            if(n>=20){
                block.SetResourceReference(TextBlock.FontFamilyProperty,"Heading");
                block.SetResourceReference(TextBlock.FontWeightProperty,"SettingsWeight");
                block.SetResourceReference(EffectProperty,"SettingsShadow");
            }
            side.Children.Add(block);
        };
        text("Noita · 世界地图",22);
        text(backup==null?"当前存档":backup.Caption,15);
        var seedPanel=new StackPanel();
        side.Children.Add(seedPanel);
        var terrainStatus=new TextBlock{Text="正在加载地形…",FontSize=14,TextWrapping=TextWrapping.Wrap,Margin=new Thickness(0,8,0,0)};
        terrainStatus.SetResourceReference(TextBlock.ForegroundProperty,"MapTitle");side.Children.Add(terrainStatus);
        text("普通世界 · 参考种子 78633191\n地形随种子变化，平行世界折回主世界。",13);
        var ornament=new Image{Height=18,Stretch=Stretch.Uniform,IsHitTestVisible=false};
        ornament.SetResourceReference(Image.SourceProperty,"HollowTop");
        ornament.SetResourceReference(VisibilityProperty,"NightOnly");side.Children.Add(ornament);
        var bar=new WrapPanel();side.Children.Add(bar);
        var search=new TextBox{Padding=new Thickness(8),Margin=new Thickness(0,12,0,8)};
        System.Windows.Automation.AutomationProperties.SetName(search,"搜索地点或区域");
        text("搜索地点或区域",13);side.Children.Add(search);
        var regions=new ComboBox{MaxDropDownHeight=300};
        System.Windows.Automation.AutomationProperties.SetName(regions,"显示区域");
        text("显示区域",13);side.Children.Add(regions);
        var layers=new MapLayers(pane,new[]{"全部","真理魔球","首领","地标","区域","玩家位置"},null,0);
        var list=new ListBox{Margin=new Thickness(0,10,0,0),Height=225,Background=Brushes.Transparent,BorderThickness=new Thickness(1),DisplayMemberPath="Key"};
        list.SetResourceReference(Control.BorderBrushProperty,"MapEdge");
        list.SetResourceReference(Control.ForegroundProperty,"Theme1D1D1F");
        side.Children.Add(list);
        var view=new ScrollViewer{HorizontalScrollBarVisibility=ScrollBarVisibility.Hidden,VerticalScrollBarVisibility=ScrollBarVisibility.Hidden};
        pane.Children.Add(view);
        var map=new Canvas{Width=2800,Height=5760};
        map.SetResourceReference(Panel.BackgroundProperty,"MapMat");
        view.SetResourceReference(Control.BackgroundProperty,"MapMat");view.Content=map;
        var transform=new ScaleTransform(1,1);map.LayoutTransform=transform;
        object[] data;
        using(var reader=new StreamReader(GetType().Assembly.GetManifestResourceStream("NoitaData")))data=(object[])new JavaScriptSerializer().DeserializeObject(reader.ReadToEnd());
        var places=new System.Collections.Generic.List<Tuple<int,string,Point>>();
        var shapes=new System.Collections.Generic.List<System.Windows.Shapes.Path>();
        foreach(object[] zone in (object[])data[0]){
            var shape=Geometry.Parse((string)zone[2]);
            var name=((string)zone[0]).Replace('_',' ');
            var path=new System.Windows.Shapes.Path{Data=shape,Fill=AppWindow.Brush((string)zone[1]),Stroke=Brushes.Black,StrokeThickness=.025,RenderTransform=new ScaleTransform(40,40),ToolTip=name};
            shapes.Add(path);Canvas.SetTop(path,1920);map.Children.Add(path);
            var b=shape.Bounds;
            places.Add(Tuple.Create(4,name,new Point((b.Left+b.Width/2)*40,1920+(b.Top+b.Height/2)*40)));
        }
        regions.Items.Add("全图");
        foreach(var name in shapes.Select(path=>(string)path.ToolTip).Distinct().OrderBy(n=>n))regions.Items.Add(name);
        regions.SelectedIndex=0;
        string region=null;
        var terrain=new NoitaTerrain(this,view,transform,terrainStatus);
        map.Children.Add(terrain);
        Button switchMap=null;
        switchMap=AppWindow.Button("查看区域示意图",false,()=>{
            terrain.Toggle();
            switchMap.Content=terrain.Visibility==Visibility.Visible?"查看区域示意图":"查看实景地图";
        });
        side.Children.Insert(side.Children.IndexOf(terrainStatus)+1,switchMap);
        foreach(object[] p in (object[])data[1])places.Add(Tuple.Create((int)p[0]+1,(string)p[1],new Point((Convert.ToDouble(p[2])/512+35)*40,(Convert.ToDouble(p[3])/512+62)*40)));
        double x=0,y=0;Point start=new Point(1430,2500);
        string seed=null;
        bool found=false;
        try{
            if(Backup!=null&&ChunkSnapshot.Present(Backup)){
                found=SnapshotData.Read(Backup,root=>{
                    seed=NoitaSeed.FromFolder(Path.Combine(root,"data"));
                    string xml=Path.Combine(root,"data","player.xml");
                    if(!File.Exists(xml))return false;
                    using(var input=File.OpenRead(xml))return Player(input,out x,out y);
                });
            }else if(Backup!=null&&File.Exists(Path.Combine(Backup,"data.zip"))){
                using(var zip=System.IO.Compression.ZipFile.OpenRead(Path.Combine(Backup,"data.zip"))){
                    var streamInfo=zip.Entries.FirstOrDefault(e=>e.FullName.Replace('\\','/')=="data/world/.stream_info");
                    if(streamInfo!=null)using(var input=streamInfo.Open())seed=NoitaSeed.Read(input,streamInfo.Length);
                    foreach(var e in zip.Entries)if(e.FullName.Replace('\\','/')=="data/player.xml"){
                        using(var input=e.Open())found=Player(input,out x,out y);
                        break;
                    }
                }
            }else{
                string folder=Backup==null?game.Source:Path.Combine(Backup,"data");
                seed=NoitaSeed.FromFolder(folder);
                string xml=Path.Combine(folder,"player.xml");
                if(File.Exists(xml))using(var input=File.OpenRead(xml))found=Player(input,out x,out y);
            }
        }
        catch(Exception ex){text(ex.Message,13);}
        var seedLabel=new TextBlock{Text=seed==null?"未读到世界种子":"世界种子   "+seed,FontSize=16,Margin=new Thickness(0,4,0,6)};
        seedLabel.SetResourceReference(TextBlock.ForegroundProperty,"MapTitle");
        seedPanel.Children.Add(seedLabel);
        if(seed!=null){
            var actions=new WrapPanel();
            Button copy=null;
            copy=AppWindow.Button("复制种子",false,()=>{
                try{Clipboard.SetText(seed);copy.Content="已复制";}
                catch(System.Runtime.InteropServices.COMException){copy.Content="重试复制";}
            });
            var analyze=AppWindow.Button("Noitool 解析 ↗",false,()=>{
                try{System.Diagnostics.Process.Start("https://noitool.com/info?seed="+seed);}
                catch(System.ComponentModel.Win32Exception ex){MessageBox.Show(this,ex.Message);}
            });
            analyze.ToolTip="在浏览器中打开 Noitool，仅传递世界种子";
            actions.Children.Add(copy);actions.Children.Add(analyze);seedPanel.Children.Add(actions);
        }
        if(found){
            start=new Point(((x/512+35)%70+70)%70*40,(y/512+62)*40);
            places.Add(Tuple.Create(5,"玩家位置  "+(int)x+", "+(int)y,start));
        }else text("本存档没有可读取的玩家坐标",13);
        var pins=new Canvas();map.Children.Add(pins);
        Action<Point> center=p=>{view.UpdateLayout();view.ScrollToHorizontalOffset(p.X*transform.ScaleX-view.ViewportWidth/2);view.ScrollToVerticalOffset(p.Y*transform.ScaleY-view.ViewportHeight/2);};
        var ring=new System.Windows.Shapes.Ellipse{Stroke=Brushes.White,StrokeThickness=2,Width=42,Height=42,Visibility=Visibility.Hidden,IsHitTestVisible=false};
        map.Children.Add(ring);
        Action refresh=()=>{
            list.Items.Clear();pins.Children.Clear();ring.Visibility=Visibility.Hidden;
            foreach(var p in places){
                if(region!=null){
                    var local=new Point(p.Item3.X/40,(p.Item3.Y-1920)/40);
                    if(p.Item1==4?p.Item2!=region:!shapes.Any(path=>path.Visibility==Visibility.Visible&&path.Data.FillContains(local)))continue;
                }
                var translated=p.Item1==4?RegionName(p.Item2):null;
                string title=translated==null?p.Item2:translated+" · "+p.Item2;
                if(!layers.Includes(p.Item1)||title.IndexOf(search.Text.Trim(),StringComparison.OrdinalIgnoreCase)<0)continue;
                var row=new System.Collections.Generic.KeyValuePair<string,Point>(title,p.Item3);list.Items.Add(row);

                FrameworkElement dot;
                if(p.Item1==4){
                    if(translated==null&&region==null&&String.IsNullOrWhiteSpace(search.Text))continue;
                    var label=new TextBlock{Text=translated??p.Item2,FontSize=13,Foreground=Brushes.White,FontWeight=FontWeights.Bold};
                    dot=new Border{Child=label,Background=new SolidColorBrush(Color.FromArgb(165,16,11,24)),Padding=new Thickness(4,1,4,1)};
                }else{
                    int size=p.Item1==5?18:13;
                    dot=new System.Windows.Shapes.Ellipse{Width=size,Height=size,Stroke=Brushes.Black,StrokeThickness=2,
                        Fill=new Brush[]{null,Brushes.Gold,Brushes.Salmon,Brushes.LightSkyBlue,Brushes.White,Brushes.SpringGreen}[p.Item1]};
                }
                dot.ToolTip=title;dot.Cursor=Cursors.Hand;
                dot.RenderTransformOrigin=new Point(.5,.5);
                dot.RenderTransform=new ScaleTransform(1/transform.ScaleX,1/transform.ScaleY);
                dot.Measure(new Size(double.PositiveInfinity,double.PositiveInfinity));
                Canvas.SetLeft(dot,p.Item3.X-dot.DesiredSize.Width/2);Canvas.SetTop(dot,p.Item3.Y-dot.DesiredSize.Height/2);pins.Children.Add(dot);
                dot.MouseLeftButtonDown+=(s,e)=>{e.Handled=true;list.SelectedItem=row;list.ScrollIntoView(row);};
            }
        };
        list.SelectionChanged+=(s,e)=>{if(list.SelectedIndex<0)return;var p=((System.Collections.Generic.KeyValuePair<string,Point>)list.SelectedItem).Value;
            Canvas.SetLeft(ring,p.X-21);Canvas.SetTop(ring,p.Y-21);ring.Visibility=Visibility.Visible;center(p);};
        transform.Changed+=(s,e)=>{
            foreach(FrameworkElement pin in pins.Children){
                pin.RenderTransform=new ScaleTransform(1/transform.ScaleX,1/transform.ScaleY);
                pin.Visibility=pin is Border&&transform.ScaleX<.55&&region==null&&String.IsNullOrWhiteSpace(search.Text)?Visibility.Hidden:Visibility.Visible;
            }
        };
        layers.Changed=refresh;search.TextChanged+=(s,e)=>refresh();refresh();
        Action reset=()=>{transform.ScaleX=transform.ScaleY=Math.Max(.1,view.ActualWidth/2800);center(new Point(1400,2880));};
        regions.SelectionChanged+=(s,e)=>{
            region=regions.SelectedIndex<=0?null:(string)regions.SelectedItem;
            var bounds=Rect.Empty;
            foreach(var path in shapes){
                bool show=region==null||(string)path.ToolTip==region;
                path.Visibility=show?Visibility.Visible:Visibility.Collapsed;
                if(show)bounds.Union(path.Data.Bounds);
            }
            refresh();
            if(region==null||bounds.IsEmpty){reset();return;}
            transform.ScaleX=transform.ScaleY=Math.Max(.06,Math.Min(4,Math.Min(
                (view.ActualWidth-48)/(bounds.Width*40),(view.ActualHeight-48)/(bounds.Height*40))));
            center(new Point((bounds.Left+bounds.Width/2)*40,1920+(bounds.Top+bounds.Height/2)*40));
        };
        bar.Children.Add(AppWindow.Button("主世界",false,()=>{if(region==null)reset();else regions.SelectedIndex=0;}));bar.Children.Add(AppWindow.Button("起始视角",false,()=>{regions.SelectedIndex=0;transform.ScaleX=transform.ScaleY=1;center(start);}));
        CaptureView=()=>new Viewport{Region=region,Scale=transform.ScaleX,X=view.HorizontalOffset,Y=view.VerticalOffset,Layers=layers.Mask,Search=search.Text};
        Loaded+=(s,e)=>{
            if(resume==null){center(start);return;}
            if(resume.Region!=null&&regions.Items.Contains(resume.Region))regions.SelectedItem=resume.Region;
            layers.Select(resume.Filter,resume.Layers);search.Text=resume.Search??"";
            transform.ScaleX=transform.ScaleY=Math.Max(.06,Math.Min(12.8,resume.Scale));view.UpdateLayout();
            view.ScrollToHorizontalOffset(resume.X);view.ScrollToVerticalOffset(resume.Y);
        };
        view.PreviewMouseWheel+=(s,e)=>{var pos=e.GetPosition(map);var mouse=e.GetPosition(view);
            double z=Math.Min(12.8,Math.Max(.06,transform.ScaleX*(e.Delta>0?1.25:.8)));transform.ScaleX=transform.ScaleY=z;view.UpdateLayout();
            view.ScrollToHorizontalOffset(pos.X*z-mouse.X);view.ScrollToVerticalOffset(pos.Y*z-mouse.Y);e.Handled=true;};
        Point drag=new Point();
        map.MouseLeftButtonDown+=(s,e)=>{drag=e.GetPosition(view);drag.Offset(view.HorizontalOffset,view.VerticalOffset);map.CaptureMouse();};
        map.MouseMove+=(s,e)=>{if(map.IsMouseCaptured){var p=e.GetPosition(view);view.ScrollToHorizontalOffset(drag.X-p.X);view.ScrollToVerticalOffset(drag.Y-p.Y);}};
        map.MouseLeftButtonUp+=(s,e)=>map.ReleaseMouseCapture();
    }
}
