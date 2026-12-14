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
    static TextBlock JournalText(string text,double size,string color,bool bold=false){
        return new TextBlock{Text=text,FontSize=size,Foreground=AppWindow.Brush(color),
            FontWeight=bold?FontWeights.SemiBold:FontWeights.Normal,TextWrapping=TextWrapping.Wrap,
            Margin=new Thickness(0,3,0,4),LineHeight=size*1.5};
    }
    static StackPanel DetailCard(Panel host){
        var panel=new StackPanel();
        host.Children.Add(new Border{Background=AppWindow.Brush("#FFFFFF"),CornerRadius=new CornerRadius(15),
            Margin=new Thickness(0,0,0,12),Padding=new Thickness(18,14,18,14),Child=panel});
        return panel;
    }
    void ShowJournal(SilkChecklist.Item row){
        if(journalDetail!=null)journalDetail.Close();
        var w=new Window{Owner=this,Title=row.Name+" · "+(row.Journal==3?"猎人日志":"钓鱼日志"),
            Icon=Icon,FontFamily=FontFamily,FontSize=16,Background=AppWindow.Brush("#F4F5F8"),
            WindowStartupLocation=WindowStartupLocation.CenterOwner,Width=550,MinWidth=390,
            Height=Math.Min(760,SystemParameters.WorkArea.Height-24),MinHeight=360};
        journalDetail=w;
        w.Closed+=(s,e)=>journalDetail=null;
        var main=new StackPanel{Margin=new Thickness(22,14,22,14)};
        w.Content=new ScrollViewer{Content=main,VerticalScrollBarVisibility=ScrollBarVisibility.Auto,HorizontalScrollBarVisibility=ScrollBarVisibility.Disabled};
        main.Children.Add(JournalText(Part<TextBlock>("VersionTitle").Text,13,"#566880"));
        var top=DetailCard(main);
        var line=new DockPanel();
        var status=JournalText(row.Journal==4||row.Unseen?row.State:(row.Done?"已完成":"未完成")+"  "+row.State,14,row.Tint,true);
        DockPanel.SetDock(status,Dock.Right);line.Children.Add(status);
        line.Children.Add(JournalText(row.Name,23,"#132B49",true));
        top.Children.Add(line);
        top.Children.Add(JournalText(row.English,16,"#526885"));
        var image=new Image{Source=Portrait(row.Index),Height=row.Journal==3?202:130,Margin=new Thickness(0,6,0,4),Stretch=System.Windows.Media.Stretch.Uniform};
        System.Windows.Media.RenderOptions.SetBitmapScalingMode(image,System.Windows.Media.BitmapScalingMode.HighQuality);
        top.Children.Add(image);
        var text=DetailCard(main);
        if(row.Journal==3)text.Children.Add(JournalText("怪物描述",13,"#2564AF",true));
        text.Children.Add(JournalText(row.Description,15,"#182F4E"));
        text.Children.Add(new Border{Height=1,Background=AppWindow.Brush("#E6ECF4"),Margin=new Thickness(0,8,0,8)});
        text.Children.Add(JournalText(row.Original,14,"#435E7B"));
        if(row.Journal==3){
            var notes=DetailCard(main);
            notes.Children.Add(JournalText("大黄蜂的观察笔记",13,"#2564AF",true));
            notes.Children.Add(JournalText(row.NoteChinese,15,"#182F4E"));
            notes.Children.Add(new Border{Height=1,Background=AppWindow.Brush("#E6ECF4"),Margin=new Thickness(0,8,0,8)});
            notes.Children.Add(JournalText(row.NoteEnglish,14,"#435E7B"));
        }
        var where=DetailCard(main);
        where.Children.Add(JournalText("地图位置",16,"#182F4E",true));
        where.Children.Add(JournalText(row.Area,14,"#526885"));
        var links=new WrapPanel();
        where.Children.Add(links);
        foreach(string id in row.Rooms.Split(new[]{'·'},StringSplitOptions.RemoveEmptyEntries).Select(x=>x.Trim()).Distinct(StringComparer.OrdinalIgnoreCase).OrderBy(x=>SilkMap.RoomIndex(x)<0)){
            string room=id;
            bool known=SilkMap.RoomIndex(room)>=0;
            var link=AppWindow.Button(room+(known?"  ↗":"  · 暂无坐标"),false,()=>{
                OpenMap(-1);
                if(map!=null)map.ShowRooms(new SilkChecklist.Item{Name=row.Name,Rooms=room+" · "+row.Rooms});
            });
            link.IsEnabled=known;link.Margin=new Thickness(0,6,7,0);
            links.Children.Add(link);
        }
        if(links.Children.Count==0)where.Children.Add(JournalText("暂无已核实的房间编号",13,"#637994"));
        w.Show();
    }
}
