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
    public SilkMap(Window owner,List<SilkChecklist.Item> rows,int scope,string version){
        Owner=owner;Icon=owner.Icon;Title="纺络 · 交互地图   /   "+version;
        Width=1100;Height=750;MinWidth=740;MinHeight=460;WindowStartupLocation=WindowStartupLocation.CenterOwner;
        FontFamily=owner.FontFamily;FontSize=14;
        var panel=new DockPanel{Background=AppWindow.Brush("#F4F5F8")};Content=panel;
        Border bar;
        using(var stream=GetType().Assembly.GetManifestResourceStream("MapSidebar"))
            bar=(Border)System.Windows.Markup.XamlReader.Load(stream);
        panel.Children.Add(bar);
        var subtitle=(TextBlock)bar.FindName("Version");
        subtitle.Text=version;subtitle.ToolTip=version;
        var search=(TextBox)bar.FindName("Search");
        var filter=(ComboBox)bar.FindName("Filter");
        filter.ItemsSource=labels;filter.SelectedIndex=scope==0?1:0;
        var status=(ListBox)bar.FindName("Status");
        var names=new[]{"全部状态","未达成","已达成","未知"};
        var colors=new[]{"#E5F0FF","#FFB259","#49D6A3","#79BAFA"};
        var counts=new TextBlock[4];
        for(int i=0;i<4;i++){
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
        object[] data;
        using(var reader=new StreamReader(GetType().Assembly.GetManifestResourceStream("Points")))
            data=(object[])new JavaScriptSerializer().DeserializeObject(reader.ReadToEnd());
        var states=rows.GroupBy(i=>i.Key).ToDictionary(g=>g.Key,g=>g.First());
        var background=SilkArt.Load("map.webp")??SilkArt.Load("map.png");
        double scale=12;
        Action draw=()=>{
            canvas.Children.Clear();canvas.Width=70*scale;canvas.Height=53*scale;
            if(background!=null){
                var art=new Image{Source=background,Width=68.432*scale,Height=47.11*scale,
                    Stretch=System.Windows.Media.Stretch.Fill,IsHitTestVisible=false};
                Canvas.SetLeft(art,.254*scale);Canvas.SetTop(art,4.347*scale);
                canvas.Children.Add(art);
            }else foreach(object[] b in (object[])data[0]){
                var rect=new Rectangle{Width=N(b[2])*scale,Height=N(b[3])*scale,RadiusX=3,RadiusY=3,
                    Fill=AppWindow.Brush("#293E57"),Stroke=AppWindow.Brush("#536880"),IsHitTestVisible=false};
                Canvas.SetLeft(rect,(N(b[0])+418)*scale);Canvas.SetTop(rect,(88-N(b[1])-N(b[3]))*scale);
                canvas.Children.Add(rect);
            }
            var totals=new int[4];
            info.Text="点击点位查看详情";
            foreach(object[] p in (object[])data[1]){
                string type=(string)p[0],key=(string)p[5],tool=(string)p[6];
                if(filter.SelectedIndex>0&&type!=types[filter.SelectedIndex])continue;
                if(tool!=null)key="Tools · "+(tool=="Cogfly"?"Cogwork Flier":tool=="Pimpillo"?"Pimpilo":tool)+" · IsUnlocked";
                SilkChecklist.Item item;
                int state=key!=null&&states.TryGetValue(key,out item)?(item.Done?2:1):3;
                string label=labels[Array.IndexOf(types,type)]+" "+tool+"\n"+p[2]+" · "+p[1]+"\n"+names[state];
                if((label+" "+key).IndexOf(search.Text.Trim(),StringComparison.OrdinalIgnoreCase)<0)continue;
                totals[0]++;totals[state]++;
                if(status.SelectedIndex>0&&status.SelectedIndex!=state)continue;
                var icon=scale>=30&&p.Length>7&&p[7]!=null?SilkArt.Load(p[7]+".png"):null;
                double size=icon==null?Math.Min(16,scale*.56):Math.Min(34,scale*.8);
                var dot=new Ellipse{Width=size,Height=size,Cursor=Cursors.Hand,ToolTip=label,Stroke=canvas.Background,
                    Fill=AppWindow.Brush(colors[state])};
                if(icon!=null){
                    dot.Stroke=dot.Fill;dot.StrokeThickness=2;
                    dot.Fill=new System.Windows.Media.ImageBrush(icon){Stretch=System.Windows.Media.Stretch.Uniform};
                }
                Canvas.SetLeft(dot,(N(p[3])+418)*scale-size/2);Canvas.SetTop(dot,(88-N(p[4]))*scale-size/2);
                dot.MouseLeftButtonDown+=(s,e)=>{info.Text=label;e.Handled=true;};
                canvas.Children.Add(dot);
            }
            for(int i=0;i<4;i++)counts[i].Text=totals[i].ToString();
            if(totals[Math.Max(0,status.SelectedIndex)]==0)info.Text="没有匹配的点位";
        };
        Action fit=()=>{scale=Math.Max(3,Math.Min((view.ActualWidth-4)/70,(view.ActualHeight-4)/53));draw();};
        ((Button)bar.FindName("Fit")).Click+=(s,e)=>fit();
        ((Button)bar.FindName("Online")).Click+=(s,e)=>{
            try{System.Diagnostics.Process.Start("https://mapgenie.io/hollow-knight-silksong/maps/pharloom");}
            catch(Exception ex){MessageBox.Show(this,ex.Message);}
        };
        Loaded+=(s,e)=>fit();search.TextChanged+=(s,e)=>draw();
        filter.SelectionChanged+=(s,e)=>draw();status.SelectionChanged+=(s,e)=>draw();
        view.PreviewMouseWheel+=(s,e)=>{
            Point pos=e.GetPosition(view);double old=scale;
            scale=Math.Max(4,Math.Min(240,scale*(e.Delta>0?1.35:1/1.35)));
            double x=(view.HorizontalOffset+pos.X)*scale/old-pos.X,y=(view.VerticalOffset+pos.Y)*scale/old-pos.Y;
            draw();view.UpdateLayout();view.ScrollToHorizontalOffset(x);view.ScrollToVerticalOffset(y);e.Handled=true;
        };
        Point start=new Point();
        canvas.MouseLeftButtonDown+=(s,e)=>{start=e.GetPosition(view);start.Offset(view.HorizontalOffset,view.VerticalOffset);canvas.CaptureMouse();};
        canvas.MouseMove+=(s,e)=>{if(canvas.IsMouseCaptured){var p=e.GetPosition(view);view.ScrollToHorizontalOffset(start.X-p.X);view.ScrollToVerticalOffset(start.Y-p.Y);}};
        canvas.MouseLeftButtonUp+=(s,e)=>canvas.ReleaseMouseCapture();
    }
}
