using System;
using System.IO.Compression;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media.Imaging;

internal partial class SilkWindow {
    static BitmapSource Portrait(int index){
        using(var input=typeof(SilkWindow).Assembly.GetManifestResourceStream("JournalArt"))
        using(var archive=new ZipArchive(input,ZipArchiveMode.Read))
        using(var compressed=archive.GetEntry(index+".png").Open())
        using(var stream=new System.IO.MemoryStream()){
            compressed.CopyTo(stream);stream.Position=0;
            var picture=BitmapFrame.Create(stream,BitmapCreateOptions.None,BitmapCacheOption.OnLoad);
            picture.Freeze();
            return picture;
        }
    }
    static TextBlock JournalText(string text,double size,string ink,bool bold=false){
        var t=new TextBlock{Text=text,FontSize=size,TextWrapping=TextWrapping.Wrap,
            Margin=new Thickness(0,3,0,4),LineHeight=Math.Max(24,size*1.5)};
        t.SetResourceReference(TextBlock.ForegroundProperty,"Journal"+ink);
        if(bold)t.SetResourceReference(TextBlock.FontWeightProperty,"SettingsWeight");
        if(size>=20)t.SetResourceReference(TextBlock.FontFamilyProperty,"Heading");
        if(size<=14)t.SetResourceReference(TextBlock.FontSizeProperty,"JournalSmall");
        else if(size==15)t.SetResourceReference(TextBlock.FontSizeProperty,"JournalStatus");
        return t;
    }
    static Border JournalRule(){
        var rule=new Border{Height=1,Margin=new Thickness(0,9,0,9)};
        rule.SetResourceReference(Border.BackgroundProperty,"JournalLine");
        return rule;
    }
    static StackPanel Section(Panel host){
        if(host.Children.Count>0)host.Children.Add(JournalRule());
        var section=new StackPanel{Margin=new Thickness(0,3,0,3)};
        host.Children.Add(section);
        return section;
    }
    void ShowJournal(SilkChecklist.Item row,bool fromTracker=false){
        if(journalDetail!=null)journalDetail.Close();
        var w=new Window{Owner=fromTracker?tracker:this,Title=row.Name+" · "+(row.Journal==0?"探索详情":row.Journal==3?"猎人日志":"钓鱼日志"),
            Icon=Icon,FontSize=16,
            WindowStartupLocation=fromTracker?WindowStartupLocation.CenterScreen:WindowStartupLocation.CenterOwner,Width=550,MinWidth=390,
            Height=Math.Min(760,SystemParameters.WorkArea.Height-24),MinHeight=360};
        JournalSkin.Bind(w);
        w.SetResourceReference(BackgroundProperty,"Page");
        w.Resources[typeof(System.Windows.Controls.Primitives.ScrollBar)]=layout.FindResource(typeof(System.Windows.Controls.Primitives.ScrollBar));
        journalDetail=w;
        w.Closed+=(s,e)=>journalDetail=null;
        var main=new StackPanel{Margin=new Thickness(22,14,22,14)};
        w.Content=new ScrollViewer{Content=main,VerticalScrollBarVisibility=ScrollBarVisibility.Auto,HorizontalScrollBarVisibility=ScrollBarVisibility.Disabled};
        main.Children.Add(JournalText(Part<TextBlock>("VersionTitle").Text,13,"Quiet"));
        // One continuous page; another independent opaque panel per paragraph
        // would obscure the scene and make the bilingual notes harder to scan.
        var page=new StackPanel();
        var sheet=new Border{Padding=new Thickness(19,12,19,15),Child=page,BorderThickness=new Thickness(1),Margin=new Thickness(0,6,0,4)};
        sheet.SetResourceReference(Border.BackgroundProperty,"PanelFill");
        sheet.SetResourceReference(Border.BorderBrushProperty,"JournalLine");
        sheet.SetResourceReference(Border.CornerRadiusProperty,"PanelRadius");
        main.Children.Add(sheet);
        var top=Section(page);
        var crest=new Image{Height=21,Margin=new Thickness(0,0,0,8)};
        crest.SetResourceReference(Image.SourceProperty,"HollowTop");
        crest.SetResourceReference(VisibilityProperty,"NightOnly");
        top.Children.Add(crest);
        var line=new DockPanel();
        string progress=row.State;
        if(row.Unavailable||(fromTracker&&row.TargetCount>0))progress=row.TrackerState;
        else if(!hk&&row.Hunter&&!row.Unseen)progress=(row.Done?"已完成":"未完成")+"  "+row.State;
        var status=JournalText(progress,14,row.Done?"Done":"Quiet",true);
        DockPanel.SetDock(status,Dock.Right);line.Children.Add(status);
        line.Children.Add(JournalText(row.Name,23,"Accent",true));
        top.Children.Add(line);
        if(row.Journal==0){
            w.MinHeight=250;w.Height=Math.Min(340,w.Height);
            top.Children.Add(JournalText(row.Group,16,"Quiet"));
            if(!String.IsNullOrEmpty(row.Area))top.Children.Add(JournalText(row.Area,15,"Ink"));
            top.Children.Add(JournalText(row.Key,14,"Quiet"));
            if(row.Location>=0)top.Children.Add(AppWindow.Button("地图位置  ↗",false,()=>OpenMap(row.Location,null,row.Rooms)));
            w.Show();
            return;
        }
        top.Children.Add(JournalText(row.English,16,"Quiet"));
        if(row.Unavailable)top.Children.Add(JournalText("本档不可收集 · "+row.UnavailableReason,15,"Accent",true));
        if(row.Bait!=null)top.Children.Add(JournalText("鱼饵　"+row.BaitHint,15,"Accent",true));
        var image=new Image{Source=hk?(HallownestIcons.Load(row.Key+"-full")??row.Icon):Portrait(row.Index),Height=row.Journal==3?202:130,Margin=new Thickness(0,6,0,4),Stretch=System.Windows.Media.Stretch.Uniform};
        System.Windows.Media.RenderOptions.SetBitmapScalingMode(image,System.Windows.Media.BitmapScalingMode.HighQuality);
        var portrait=new Border{Child=image,Margin=new Thickness(0,6,0,3)};
        portrait.SetResourceReference(Border.BackgroundProperty,"JournalPortrait");
        portrait.SetResourceReference(Border.CornerRadiusProperty,"JournalRadius");
        if(image.Source!=null)top.Children.Add(portrait);
        var text=Section(page);
        if(row.Journal==3)text.Children.Add(JournalText("怪物描述",13,"Accent",true));
        text.Children.Add(JournalText(row.Description,15,"Ink"));
        text.Children.Add(JournalRule());
        text.Children.Add(JournalText(row.Original,14,"Quiet"));
        if(row.Journal==3&&(!hk||!String.IsNullOrWhiteSpace(row.NoteChinese))){
            var notes=Section(page);
            notes.Children.Add(JournalText(hk?"猎人笔记":"大黄蜂的观察笔记",13,"Accent",true));
            notes.Children.Add(JournalText(row.NoteChinese,15,"Ink"));
            notes.Children.Add(JournalRule());
            notes.Children.Add(JournalText(row.NoteEnglish,14,"Quiet"));
        }
        var where=Section(page);
        where.Children.Add(JournalText("地图位置",16,"Ink",true));
        where.Children.Add(JournalText(row.Area,14,"Quiet"));
        var links=new WrapPanel();
        Button actTwo=null,actThree=null;
        bool third=row.ThirdAct;
        Action populate=()=>{
            links.Children.Clear();
            var ids=row.EnemyId==null?row.Rooms.Split(new[]{'·'},StringSplitOptions.RemoveEmptyEntries).Select(x=>x.Trim()).Distinct(StringComparer.OrdinalIgnoreCase):
                EnemyPositions.Rooms(row.EnemyId,row.AllRooms,third);
            if(row.EnemyId!=null){
                actTwo.SetResourceReference(Control.ForegroundProperty,third?"JournalQuiet":"JournalAccent");
                actThree.SetResourceReference(Control.ForegroundProperty,third?"JournalAccent":"JournalQuiet");
                actTwo.FontWeight=third?FontWeights.Normal:FontWeights.Bold;
                actThree.FontWeight=third?FontWeights.Bold:FontWeights.Normal;
            }
            foreach(string id in ids.OrderBy(x=>!hk&&SilkMap.RoomIndex(x)<0)){
                string room=id;
                var site=hk?world.Find(room):null;
                bool known=hk?site!=null:SilkMap.RoomIndex(room)>=0;
                var spots=hk?EnemyPositions.In(row.Key,room,false).ToArray():row.EnemyId==null?new EnemyPositions[0]:EnemyPositions.In(row.EnemyId,room,third).ToArray();
                int count=spots.Length;
                string label=count>0?" · "+count+" 处":"";
                var link=AppWindow.Button(room+((hk||row.EnemyId!=null)&&count==0?"":known?label+"  ↗":"  · 暂无坐标"),false,()=>{
                    if(hk){OpenMap(Hallownest.Sites.IndexOf(site),null,row.Rooms,row.Key);return;}
                    OpenMap(-1);
                    if(map!=null)map.ShowRooms(new SilkChecklist.Item{Name=row.Name,EnemyId=row.EnemyId,
                        ThirdAct=third,Rooms=room+" · "+(row.AllRooms??row.Rooms)});
                });
                if(count>0)link.ToolTip=String.Join("\n",spots.GroupBy(p=>p.TypeLabel+(p.Condition.Length==0?"":" · "+p.Condition))
                    .Select(g=>g.Key+" · "+g.Count()+" 处"));
                link.IsEnabled=known;link.Margin=new Thickness(0,6,7,0);
                links.Children.Add(link);
            }
            if(links.Children.Count==0)links.Children.Add(JournalText(row.EnemyId==null?"暂无已核实的房间编号":"本幕暂无已核实的位置",13,"Quiet"));
        };
        if(row.EnemyId!=null){
            var acts=new WrapPanel();
            actTwo=AppWindow.Button("第二幕",false,()=>{third=false;populate();});
            actThree=AppWindow.Button("第三幕",false,()=>{third=true;populate();});
            acts.Children.Add(actTwo);acts.Children.Add(actThree);
            where.Children.Add(acts);
        }
        where.Children.Add(links);populate();
        var tail=new Image{Height=17,Margin=new Thickness(0,12,0,0)};
        tail.SetResourceReference(Image.SourceProperty,"HollowBottom");
        tail.SetResourceReference(VisibilityProperty,"NightOnly");
        page.Children.Add(tail);
        w.Show();
    }
}
