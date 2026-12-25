using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Threading;

internal partial class SilkWindow {
    Window tracker;
    TextBlock trackTitle,trackStatus,trackTotal;
    ListBox trackList;
    CheckBox followArea;
    SilkRegions trackerRegions;
    bool checking;
    string lastStamp;

    void ToggleTracker(){
        if(tracker!=null){tracker.Close();return;}
        var w=new Window{Title="归线 · 探索追踪",Icon=Icon,Topmost=true,ShowActivated=false,
            Width=330,Height=365,MinHeight=180,MinWidth=265,FontSize=15,Opacity=.96,
            WindowStartupLocation=WindowStartupLocation.Manual,ResizeMode=ResizeMode.CanResizeWithGrip};
        var area=SystemParameters.WorkArea;
        w.Left=area.Right-w.Width-18;w.Top=area.Top+36;
        JournalSkin.Bind(w);
        w.SetResourceReference(BackgroundProperty,"JournalSheet");
        tracker=w;
        var panel=new DockPanel{Margin=new Thickness(14,10,14,12)};
        w.Content=panel;
        trackTitle=new TextBlock{FontSize=19,FontWeight=FontWeights.Bold,TextTrimming=TextTrimming.CharacterEllipsis};
        trackTitle.SetResourceReference(ForegroundProperty,"JournalAccent");
        trackTotal=new TextBlock{TextWrapping=TextWrapping.Wrap,Margin=new Thickness(0,5,0,8)};
        trackStatus=new TextBlock{FontSize=13,Margin=new Thickness(0,8,0,0),TextWrapping=TextWrapping.Wrap};
        trackStatus.SetResourceReference(ForegroundProperty,"JournalQuiet");
        foreach(var line in new[]{trackTitle,trackTotal,trackStatus}){
            DockPanel.SetDock(line,line==trackStatus?Dock.Bottom:Dock.Top);
            panel.Children.Add(line);
        }
        followArea=new CheckBox{Content="跟随存档区域",IsChecked=true,Margin=new Thickness(0,0,0,7),
            ToolTip="游戏写入存档后自动换区。关闭后跟随清单分类。"};
        followArea.SetResourceReference(ForegroundProperty,"JournalInk");
        followArea.Click+=(s,e)=>UpdateResults();
        DockPanel.SetDock(followArea,Dock.Top);
        panel.Children.Add(followArea);
        trackList=new ListBox{BorderThickness=new Thickness(0),Background=System.Windows.Media.Brushes.Transparent,
            HorizontalContentAlignment=HorizontalAlignment.Stretch};
        trackList.SetResourceReference(ForegroundProperty,"JournalInk");
        ScrollViewer.SetHorizontalScrollBarVisibility(trackList,ScrollBarVisibility.Disabled);
        panel.Children.Add(trackList);
        var timer=new DispatcherTimer{Interval=TimeSpan.FromSeconds(1)};
        timer.Tick+=(s,e)=>CheckLiveSave();
        w.Closed+=(s,e)=>{
            timer.Stop();tracker=null;trackTitle=trackTotal=trackStatus=null;trackList=null;followArea=null;
            Part<Button>("TrackProgress").Content="追踪浮窗";
        };
        Part<Button>("TrackProgress").Content="关闭浮窗";
        ResetTracker();UpdateResults();w.Show();timer.Start();CheckLiveSave();
    }
    void ResetTracker(){
        lastStamp=null;
        if(tracker==null)return;
        followArea.Visibility=Visibility.Collapsed;
        trackList.Items.Clear();
        trackTitle.Text="探索追踪";trackTotal.Text="";
        trackStatus.Text=versions.SelectedItem==null?"等待选择存档":"正在读取存档…";
    }
    static bool InRegion(SilkChecklist.Item item,SilkRegions.Region region){
        if(item.EnemyId!=null&&item.Rooms!=item.AllRooms)
            return item.Rooms.Split('·').Any(room=>region.Rooms.Contains(room.Trim()));
        if((item.Area??"").Split('、').Any(a=>a.Split('·')[0].Trim()==region.Title))return true;
        if((item.Rooms??"").Split('·').Any(room=>region.Rooms.Contains(room.Trim())))return true;
        return item.Location>=0&&region.Rooms.Contains((string)((object[])SilkMap.Points[item.Location])[1]);
    }
    void RenderTracker(string title,List<SilkChecklist.Item> found,IEnumerable<SilkChecklist.Item> matches){
        if(tracker==null)return;
        var choice=versions.SelectedItem as VersionChoice;
        if(choice==null)return;
        bool live=choice.Path==null&&(hk?world!=null:mapProgress!=null);
        followArea.Visibility=live?Visibility.Visible:Visibility.Collapsed;
        if(live&&followArea.IsChecked==true&&hk){
            int area=world.SavedArea();
            var site=area<0?world.Find(world.Respawn):Hallownest.Sites.FirstOrDefault(r=>r.Area==area);
            followArea.Content=site==null?"区域未知 · 暂用清单分类":area<0?"跟随存档重生区":"跟随存档区域";
            if(site!=null){
                title=site.Region+" · "+scopes[scope].Content;
                found=matches.Where(x=>(x.Rooms??"").Split('·').Any(id=>{
                    var room=world.Find(id.Trim());return room!=null&&room.Area==site.Area;
                })).ToList();
            }
        }else if(live&&followArea.IsChecked==true){
            if(trackerRegions==null){
                using(var stream=new StreamReader(typeof(SilkWindow).Assembly.GetManifestResourceStream("MapRegions")))
                    trackerRegions=new SilkRegions(stream.ReadToEnd());
            }
            var region=trackerRegions.ForSave(mapProgress.CurrentArea);
            followArea.Content=region==null?"区域未知 · 暂用清单分类":"跟随存档区域";
            if(region!=null){
                title=region.Title+" · "+scopes[scope].Content;
                found=matches.Where(item=>InRegion(item,region)).ToList();
            }
        }
        if(!String.IsNullOrWhiteSpace(search.Text))title+=" · 搜索中";
        found=found.Where(x=>!x.Unavailable).ToList();
        var pending=found.Where(x=>!x.Done).ToList();
        trackTitle.Text=title+" · "+((Game)profiles.SelectedItem).SlotCaption;
        trackTotal.Text=found.Count==0?"没有匹配项目":"已完成 "+(found.Count-pending.Count)+"/"+found.Count;
        if(scope==4&&found.Count>0)
            trackTotal.Text="已交付 "+found.Count(x=>x.Done)+"　已取得 "+pending.Count(x=>!x.Unseen)+"　未取得 "+pending.Count(x=>x.Unseen);
        if(scope==3&&found.Any(x=>x.TargetCount>0))
            trackTotal.Text+="　击杀 "+found.Sum(x=>Math.Min(x.CurrentCount,x.TargetCount))+"/"+found.Sum(x=>x.TargetCount);
        trackList.Items.Clear();
        foreach(var item in pending){
            var line=new DockPanel{Margin=new Thickness(0,3,0,3)};
            var progress=new TextBlock{Text=item.TrackerState,VerticalAlignment=VerticalAlignment.Center,Margin=new Thickness(6,0,0,0)};
            progress.SetResourceReference(ForegroundProperty,"JournalAccent");
            DockPanel.SetDock(progress,Dock.Right);line.Children.Add(progress);
            if(item.Journal!=0)line.Children.Add(new Image{Source=item.Icon,Width=25,Height=25,Margin=new Thickness(0,0,7,0)});
            line.Children.Add(new TextBlock{Text=scope==4&&item.Unseen&&item.Bait!=null?item.Name+" · "+item.Bait:item.Name,VerticalAlignment=VerticalAlignment.Center,TextTrimming=TextTrimming.CharacterEllipsis});
            var entry=new ListBoxItem{Content=line,ToolTip=item.OverviewTip+" · 点击查看详情",
                Cursor=System.Windows.Input.Cursors.Hand,HorizontalContentAlignment=HorizontalAlignment.Stretch,
                Background=System.Windows.Media.Brushes.Transparent};
            entry.MouseLeftButtonUp+=(s,e)=>{e.Handled=true;ShowJournal(item,true);};
            entry.KeyDown+=(s,e)=>{if(e.Key==System.Windows.Input.Key.Enter){e.Handled=true;ShowJournal(item,true);}};
            trackList.Items.Add(entry);
        }
        if(choice.Path!=null)trackStatus.Text="历史备份 · "+choice.Label+" · 静态记录";
        else if(lastStamp==null)trackStatus.Text="当前存档 · 等待同步";
    }
    static string Stamp(string file){
        var info=new FileInfo(file);
        return info.LastWriteTimeUtc.Ticks+"|"+info.Length;
    }
    async void CheckLiveSave(){
        var choice=versions.SelectedItem as VersionChoice;
        var game=profiles.SelectedItem as Game;
        if(checking||tracker==null||game==null||choice==null||choice.Path!=null)return;
        var target=tracker;int generation=request;
        string file=hk?choice.Root:System.IO.Path.Combine(choice.Root,"user"+game.Number+".dat");
        checking=true;
        try{
            string stamp=await Task.Run(()=>Stamp(file));
            if(generation!=request||tracker!=target||stamp==lastStamp)return;
            var report=await Task.Run(()=>hk?HallownestChecklist.Read(choice.Root):SilkChecklist.Read(game,choice.Root));
            if(generation!=request||tracker!=target||Stamp(file)!=stamp)return;
            string previous=categories.SelectedItem is Category?((Category)categories.SelectedItem).Name:null;
            world=report.World;mapProgress=report.Map;
            records=report.Items.OrderBy(x=>x.Group=="其他标记").ToList();
            Part<TextBlock>("Total").Text=report.Completion;
            if(!hk)LinkLocations();
            ShowScope(previous);
            lastStamp=stamp;trackStatus.ToolTip=null;
            trackStatus.Text="当前存档 · "+DateTime.Now.ToString("HH:mm:ss")+" 已同步";
        }catch(Exception ex){
            if(generation==request&&tracker==target){
                lastStamp=null;trackStatus.Text="等待读取存档 · 自动重试";trackStatus.ToolTip=ex.Message;
            }
        }finally{checking=false;}
    }
}
