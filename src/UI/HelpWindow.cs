using System;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Documents;
using System.Windows.Input;

public partial class AppWindow {
    void ShowHelpPage(int initial,Window owner=null){
        var w=new Window{Owner=owner??this,Icon=Icon,Title="帮助 · 归线",Width=660,Height=570,MinWidth=410,MinHeight=320,
            WindowStartupLocation=WindowStartupLocation.CenterOwner,FontSize=16};
        JournalSkin.Bind(w);
        w.SetResourceReference(BackgroundProperty,"JournalSheet");
        var root=new DockPanel();
        w.Content=root;
        var tabs=new UniformGrid{Rows=1,Margin=new Thickness(22,14,22,4)};
        DockPanel.SetDock(tabs,Dock.Top);
        root.Children.Add(tabs);
        var scroll=new ScrollViewer{VerticalScrollBarVisibility=ScrollBarVisibility.Auto,HorizontalScrollBarVisibility=ScrollBarVisibility.Disabled};
        root.Children.Add(scroll);
        var headers=new[]{"使用教程","引用","许可"};
        var pages=new StackPanel[headers.Length];
        Action<int> select=index=>{
            if(pages[index]!=null&&scroll.Content==pages[index])return;
            if(pages[index]==null){
                var panel=new StackPanel{Margin=new Thickness(28,8,28,24)};
                if(index==0)GuideContent(panel);
                else if(index==1)References(panel,w);
                else Licenses(panel);
                pages[index]=panel;
            }
            if(scroll.Content!=null)Transitions.Before(w);
            scroll.Content=pages[index];
            scroll.ScrollToTop();
            for(int i=0;i<tabs.Children.Count;i++){
                var tab=(Border)tabs.Children[i];
                tab.SetResourceReference(BorderBrushProperty,i==index?"JournalAccent":"JournalLine");
                ((Button)tab.Child).FontWeight=i==index?FontWeights.Bold:FontWeights.Normal;
            }
        };
        for(int i=0;i<headers.Length;i++){
            int page=i;
            var button=Choice(headers[i],()=>select(page));
            button.Width=double.NaN;
            button.HorizontalAlignment=HorizontalAlignment.Stretch;
            button.FontSize=18;
            var tab=new Border{Child=button,Margin=new Thickness(3,0,3,0),BorderThickness=new Thickness(0,0,0,2)};
            tabs.Children.Add(tab);
        }
        select(initial);
        w.PreviewKeyDown+=(s,e)=>{if(e.Key==Key.Escape)w.Close();};
        w.ShowDialog();
    }
    static void References(StackPanel panel,Window owner){
        Action<string> group=title=>{
            var h=Heading(title,19);
            h.Margin=new Thickness(0,16,0,4);
            panel.Children.Add(h);
        };
        Action<string,string,string> cite=(name,use,url)=>{
            var line=new TextBlock{TextWrapping=TextWrapping.Wrap,Margin=new Thickness(0,6,0,5),LineHeight=24};
            var link=new Hyperlink(new Run(name+" ↗")){ToolTip=url,TextDecorations=null};
            link.SetResourceReference(TextElement.ForegroundProperty,"JournalAccent");
            link.Click+=(s,e)=>{
                try{System.Diagnostics.Process.Start(url);}
                catch(Exception ex){MessageBox.Show(owner,ex.Message,"无法打开链接");}
            };
            line.Inlines.Add(link);
            line.Inlines.Add(new Run("　"+use));
            line.SetResourceReference(TextBlock.ForegroundProperty,"JournalQuiet");
            panel.Children.Add(line);
        };
        group("空洞骑士：丝之歌");
        cite("SilksongCompletionMap","mrtinotano · 房间边界和物品坐标","https://github.com/mrtinotano/SilksongCompletionMap");
        cite("Pharloom Calculator","Albert（betorzdev）· 地图数据上游项目","https://github.com/betorzdev/pharloom-calculator");
        cite("Hollow Knight Wiki","完成度与计分项目","https://hollowknight.wiki/w/Completion_(Silksong)");
        cite("Output Lag","钓鱼日志的鱼种、水域和鱼饵对照","https://outputlag.com/guides/silksong-sea-of-sorrow-fishing-reelbugs/");
        cite("北墨舟_mokuto · bmz233","丝之歌大地图查看器 · 内置渲染源码、场景数据与标点","https://github.com/bmz233/silksong-world-map");
        cite("北墨舟_mokuto · 原视频","丝之歌大地图查看器 · Bilibili","https://www.bilibili.com/video/BV1QbUDzKEAJ/");
        cite("MapGenie","纺络在线地图","https://mapgenie.io/hollow-knight-silksong/maps/pharloom");
        group("空洞骑士");
        cite("Hollow Knight Wiki","圣巢高清地图原图与作者信息","https://hollowknight.wiki/w/File:Clean_map_updated.png");
        group("Noita");
        cite("Noita · 怪物详情","基础生命与伤害倍率取自 data.wak 中的实体配置及继承项","https://noita.wiki.gg/wiki/The_alchemist");
        cite("Noita Map","acidflow-noita · 地形瓦片、生物群系和地点","https://github.com/acidflow-noita/noitamap");
        cite("Noita Wiki","存档格式和世界种子解析","https://noita.wiki.gg/wiki/Technical%3A_File_Formats");
        cite("Noitool","种子查询工具","https://noitool.com/");
        group("星露谷物语");
        cite("Stardew Valley Wiki · 行程","村民日程与位置","https://stardewvalleywiki.com/Modding:Schedule_data");
        cite("Stardew Valley Wiki · 礼物","村民喜好与礼物数据","https://stardewvalleywiki.com/Modding:Gift_taste_data");
        group("亵渎");
        cite("Blasphemous Randomizer","BrandenEK · 物品资料","https://github.com/BrandenEK/Blasphemous.Randomizer");
        cite("Map Tracker","BrandenEK · 地图位置","https://github.com/BrandenEK/Blasphemous.Randomizer.MapTracker");
        group("UNDERTALE · DELTARUNE");
        cite("Flowey’s Time Machine","UNDERTALE 存档字段","https://crumblingstatue.github.io/FloweysTimeMachine/");
        cite("Tenna Editor","DELTARUNE 存档结构","https://github.com/tennaproject/tenna-editor/tree/main/src/data");
        cite("Undertale Wiki","场景图片","https://undertale.wiki/");
        cite("Deltarune Wiki","场景图片","https://deltarune.wiki/");
        group("字体");
        cite("缝合像素字体 · Fusion Pixel","TakWolf · 归线像素字体的基础字形","https://github.com/TakWolf/fusion-pixel-font");
    }
    static void Licenses(StackPanel panel){
        var assembly=typeof(AppWindow).Assembly;
        Action<string,string> add=(title,text)=>{
            panel.Children.Add(Heading(title,18));
            panel.Children.Add(new TextBlock{Text=text.Trim(),FontSize=14,TextWrapping=TextWrapping.Wrap,LineHeight=21});
        };
        foreach(string key in new[]{"MapLicense","NoitaLicense"}){
            using(var stream=assembly.GetManifestResourceStream(key)){
                if(stream==null)continue;
                using(var reader=new StreamReader(stream))add(key=="MapLicense"?"纺络地图 · MIT":"Noita 地图 · GPL 3.0",reader.ReadToEnd());
            }
        }
        foreach(string key in new[]{"NoitaFont","EmberFont","SummitFont","ThornFont","MercyFont","RuneFont"}){
            using(var stream=assembly.GetManifestResourceStream(key)){
                if(stream==null)continue;
                using(var zip=new System.IO.Compression.ZipArchive(stream)){
                    foreach(var file in zip.Entries){
                        if(file.Name.Length==0||file.Name.EndsWith(".otf",StringComparison.OrdinalIgnoreCase))continue;
                        using(var reader=new StreamReader(file.Open()))add("Fusion Pixel · "+file.FullName,reader.ReadToEnd());
                    }
                }
                break;
            }
        }
    }
}
