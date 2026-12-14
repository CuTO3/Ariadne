using System;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

public partial class AppWindow {
    static readonly string[] themeIds={"light","hollow","noita","spire"};
    static readonly string[] themeNames={"晴昼","空洞骑士","Noita","杀戮尖塔"};
    bool skipHome;
    VideoProfile defaults;
    VideoProfile CaptureVideo(){
        return new VideoProfile{Theme=Appearance.Theme,Scene=Appearance.Scene,Frost=Appearance.Frost,Blur=Appearance.Blur,
            Brightness=Appearance.Brightness,Duration=Transitions.Milliseconds,SkipHome=skipHome};
    }
    void LoadVideo(Game game){
        var v=game.Video;
        if(v==null){
            if(game.Preset=="noita")v=new VideoProfile{Theme="noita",Scene="星夜山谷",SkipHome=defaults.SkipHome};
            else if((game.Preset??"").StartsWith("spire"))v=new VideoProfile{Theme="spire",Scene="暮色塔城",SkipHome=defaults.SkipHome};
            else if(game.Preset=="silksong"&&defaults.Theme!="hollow"&&defaults.Theme!="light")v=new VideoProfile{SkipHome=defaults.SkipHome};
            else v=defaults;
        }
        skipHome=v.SkipHome;
        Transitions.Milliseconds=Math.Max(0,Math.Min(1000,v.Duration));
        Appearance.LoadProfile(v);
    }
    void GamePicker(Button title){ListGames(false);}
    void ListGames(bool manage){
        var rows=SettingsPage("切换游戏","选择当前游戏，或管理哪些游戏显示在存档库。",-1,manage?(Action)GlobalSettings:ReturnToApp,manage);
        var available=games.Where(x=>!x.Removed&&(manage||!x.Hidden)).ToList();
        if(!manage&&available.Count==0)rows.Children.Add(SettingsButton("管理游戏",()=>ListGames(true)));
        foreach(Game target in available){
            var group=new StackPanel{Orientation=Orientation.Horizontal,HorizontalAlignment=HorizontalAlignment.Center};
            var line=new DockPanel{Width=285};
            line.Children.Add(new Image{Width=30,Height=30,Source=GameIcons.Find(target)??Icon,Margin=new Thickness(0,0,14,0)});
            string hint=available.Count(x=>x.Name==target.Name)>1?(String.IsNullOrEmpty(target.Preset)?"自定义":"预设"):"";
            var mark=new TextBlock{Text=hint+(target==LibraryGame?"  ✓":""),VerticalAlignment=VerticalAlignment.Center,FontSize=15,Opacity=.85};
            DockPanel.SetDock(mark,Dock.Right);line.Children.Add(mark);
            line.Children.Add(new TextBlock{Text=target.Name,VerticalAlignment=VerticalAlignment.Center,TextTrimming=TextTrimming.CharacterEllipsis,FontSize=18});
            var b=SettingsButton("",()=>{
                if(target.Hidden&&!ToggleHidden(target))return;
                if(LibraryGame!=target)Bind(target);
                if(manage)GlobalSettings();else ReturnToApp();
            });
            b.Content=line;b.Width=328;b.Height=48;b.ToolTip=target.Hidden?"切换并在存档库显示":target.Source;
            group.Children.Add(b);
            if(manage){
                var eye=SettingsButton("",()=>{if(ToggleHidden(target))ListGames(true);});
                eye.Width=64;eye.Height=44;eye.Padding=new Thickness(0);eye.Margin=new Thickness(8,0,0,0);
                var shape=new System.Windows.Shapes.Path{Stroke=Foreground,StrokeThickness=1.8,Width=24,Height=20,
                    StrokeStartLineCap=PenLineCap.Round,StrokeEndLineCap=PenLineCap.Round,VerticalAlignment=VerticalAlignment.Center,
                    Data=Geometry.Parse(target.Hidden?"M1,7 Q12,20 23,7 M5,11 L2,15 M12,13 L12,18 M19,11 L22,15":
                        "M1,10 Q12,-4 23,10 Q12,24 1,10 Z M8.5,10 A3.5,3.5 0 1 0 15.5,10 A3.5,3.5 0 1 0 8.5,10 Z")};
                eye.Content=shape;
                eye.ToolTip=target.Hidden?"已隐藏，点击显示":"已显示，点击隐藏";
                System.Windows.Automation.AutomationProperties.SetName(eye,target.Name+" "+eye.ToolTip);
                group.Children.Add(eye);
            }
            rows.Children.Add(group);
        }
        if(manage){
            var add=SettingsButton("添加游戏",()=>{Edit(null);ListGames(true);});
            add.Width=300;add.Margin=new Thickness(0,10,0,2);
            rows.Children.Add(add);
        }
    }
    bool ToggleHidden(Game target){
        target.Hidden=!target.Hidden;
        try{SaveConfig(games);}catch(Exception ex){target.Hidden=!target.Hidden;MessageBox.Show(this,ex.Message);return false;}
        if(target==LibraryGame||LibraryGame==null)Bind(null);
        return true;
    }
}
