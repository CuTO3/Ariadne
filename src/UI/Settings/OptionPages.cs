using System;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Threading;

public partial class AppWindow {
    Border gamePreferences;
    Button chooseGame;
    Grid settings;
    Action goBack;
    Func<bool> leaveOptionPage;
    bool CanLeaveOptionPage(){return leaveOptionPage==null||leaveOptionPage();}
    bool fromHome;
    void ReturnToApp(){
        Transitions.Before(this);
        body.Children.Remove(settings);settings=null;goBack=null;leaveOptionPage=null;
        if(chooseGame.Parent is Panel)((Panel)chooseGame.Parent).Children.Remove(chooseGame);
        if(gamePreferences.Parent is Panel)((Panel)gamePreferences.Parent).Children.Remove(gamePreferences);
        AllowDrop=!fromHome;
        foreach(UIElement child in body.Children)if(child!=landing&&child!=body.FindName("WindowActions")){
            child.Opacity=fromHome?0:1;child.IsEnabled=!fromHome;
        }
        landing.Visibility=fromHome?Visibility.Visible:Visibility.Collapsed;
        if(fromHome)landing.Focus();else slotList.Focus();
    }
    Button Choice(string name,Action action){
        var b=Button(name,false,action);
        b.FontSize=19;b.Height=41;b.Width=242;b.Margin=new Thickness(0,2,0,2);
        return b;
    }
    StackPanel Page(string title,Action back){
        Transitions.Before(this);
        if(settings==null)fromHome=landing.Visibility==Visibility.Visible;
        else body.Children.Remove(settings);
        if(chooseGame.Parent is Panel)((Panel)chooseGame.Parent).Children.Remove(chooseGame);
        if(gamePreferences.Parent is Panel)((Panel)gamePreferences.Parent).Children.Remove(gamePreferences);
        landing.Visibility=Visibility.Collapsed;AllowDrop=false;
        foreach(UIElement child in body.Children)if(child!=landing&&child!=body.FindName("WindowActions")){
            child.Opacity=0;child.IsEnabled=false;
        }
        goBack=back;leaveOptionPage=null;
        settings=new Grid{Focusable=true,FocusVisualStyle=null,Margin=new Thickness(-28,-20,-28,-20)};
        Panel.SetZIndex(settings,10);Grid.SetRowSpan(settings,4);body.Children.Add(settings);
        settings.SetResourceReference(BackgroundProperty,"Page");
        var art=new Border{IsHitTestVisible=false};
        art.SetResourceReference(OpacityProperty,"SettingsArtOpacity");
        art.SetResourceReference(RenderOptions.BitmapScalingModeProperty,"ScenerySampling");
        art.SetResourceReference(BackgroundProperty,"HomeScene");art.SetResourceReference(VisibilityProperty,"DarkArt");settings.Children.Add(art);
        var dock=new DockPanel{Margin=new Thickness(34,48,34,12)};
        settings.Children.Add(dock);
        var top=new StackPanel{Margin=new Thickness(0,0,0,12)};
        var caption=new TextBlock{Text=title,FontSize=32,HorizontalAlignment=HorizontalAlignment.Center};
        caption.SetResourceReference(FontWeightProperty,"SettingsWeight");
        caption.SetResourceReference(ForegroundProperty,"SettingsTitleInk");
        caption.SetResourceReference(EffectProperty,"SettingsShadow");
        caption.SetResourceReference(FontFamilyProperty,"Heading");top.Children.Add(caption);
        var ornament=new Image{Height=28,Margin=new Thickness(0,2,0,0)};
        ornament.SetResourceReference(Image.SourceProperty,"HollowTop");ornament.SetResourceReference(VisibilityProperty,"NightOnly");
        top.Children.Add(ornament);DockPanel.SetDock(top,Dock.Top);dock.Children.Add(top);
        var exit=Choice("返回",back);DockPanel.SetDock(exit,Dock.Bottom);dock.Children.Add(exit);
        var rows=new StackPanel{Width=570,HorizontalAlignment=HorizontalAlignment.Center,VerticalAlignment=VerticalAlignment.Top};
        rows.SetResourceReference(EffectProperty,"SettingsShadow");
        var scroll=new ScrollViewer{Content=rows,VerticalContentAlignment=VerticalAlignment.Top,HorizontalScrollBarVisibility=ScrollBarVisibility.Disabled,VerticalScrollBarVisibility=ScrollBarVisibility.Auto};
        var frame=new Border{Child=scroll,Padding=new Thickness(8),MaxWidth=628,BorderBrush=Brush("#DEE3EA"),CornerRadius=new CornerRadius(4),VerticalAlignment=VerticalAlignment.Top};
        frame.SetResourceReference(Border.BackgroundProperty,"SettingsFill");
        frame.SetResourceReference(Border.BorderThicknessProperty,"SettingsEdge");
        dock.Children.Add(frame);
        settings.PreviewKeyDown+=(s,e)=>{
            if(e.OriginalSource is TextBox||e.OriginalSource is ComboBox)return;
            if(e.Key==Key.Escape){e.Handled=true;goBack();}
            else if(e.Key==Key.Up||e.Key==Key.Down){
                e.Handled=true;
                var focus=Keyboard.FocusedElement as UIElement;
                if(focus==settings)rows.MoveFocus(new TraversalRequest(FocusNavigationDirection.First));
                else if(focus!=null)focus.MoveFocus(new TraversalRequest(e.Key==Key.Up?FocusNavigationDirection.Up:FocusNavigationDirection.Down));
            }
        };
        settings.Focus();
        return rows;
    }
    void GlobalSettings(){
        var rows=Page("设置",ReturnToApp);
        rows.Children.Add(chooseGame);
        var video=Choice("视频",VideoOptions);
        video.IsEnabled=LibraryGame!=null;
        rows.Children.Add(video);
        var storage=Choice("储存",StorageOptions);
        storage.IsEnabled=LibraryGame!=null;
        rows.Children.Add(storage);
        rows.Children.Add(Choice("通用",GeneralOptions));
        foreach(var item in rows.Children.OfType<Button>()){
            item.Width=540;item.FontSize=21;item.Height=50;item.Margin=new Thickness(0,2,0,6);
        }
    }
    Button SettingRow(string title,string hint,Func<string> value,Action<int> change,Func<bool> canCycle=null,Func<string> description=null){
        var label=new TextBlock{FontSize=19,VerticalAlignment=VerticalAlignment.Center};
        var row=new DockPanel{Width=500};
        DockPanel.SetDock(label,Dock.Right);row.Children.Add(label);
        row.Children.Add(new TextBlock{Text=title,FontSize=19,FontWeight=FontWeights.SemiBold});
        Action refresh=null;
        Action<int> move=amount=>{
            try{change(amount);refresh();}
            catch(Exception ex){MessageBox.Show(this,ex.Message,"无法更改设置");}
        };
        var button=Choice("",()=>move(1));
        button.Template=OptionHover.RowTemplate;
        button.Width=560;button.Height=Double.NaN;button.MinHeight=58;
        button.Margin=new Thickness(0,2,0,2);button.Padding=new Thickness(0);
        var stack=new StackPanel();
        var heading=new Grid();
        heading.Children.Add(row);
        OptionHover.Decorate(heading,button);
        stack.Children.Add(heading);
        var note=OptionHover.Hint(button,hint);
        note.Width=500;
        stack.Children.Add(note);
        button.Content=stack;
        refresh=()=>{
            label.Text=value();
            System.Windows.Automation.AutomationProperties.SetName(button,title+" "+label.Text);
            button.IsEnabled=canCycle==null||canCycle();
            note.Text=button.IsEnabled?(description==null?hint:description()):"当前主题仅有这一张背景。";
            System.Windows.Automation.AutomationProperties.SetHelpText(button,note.Text);
        };
        button.Tag=refresh;
        refresh();
        button.PreviewKeyDown+=(s,e)=>{
            if(e.Key!=Key.Left&&e.Key!=Key.Right)return;
            e.Handled=true;move(e.Key==Key.Left?-1:1);
        };
        button.MouseRightButtonUp+=(s,e)=>{e.Handled=true;move(-1);};
        return button;
    }
    void StorageOptions(){
        var g=LibraryGame;if(g==null)return;
        var rows=Page("储存",()=>{if(CanLeaveOptionPage())GlobalSettings();});
        Section(rows,"存档位置");
        gamePreferences.Margin=new Thickness(0,0,0,8);
        rows.Children.Add(gamePreferences);
        Section(rows,"备份规则");
        var selected=g.Format;
        var names=new[]{"源文件","ZIP","高效压缩"};
        var descriptions=new[]{
            "直接复制存档，不压缩。可直接查看文件，占用空间通常较大。",
            "每份独立压成 ZIP，优先保证速度。恢复前自动校验并解压。",
            "同槽位重复块只存一次。共享块损坏会影响多份备份，可导出独立 ZIP。"
        };
        Func<int> formatIndex=()=>selected==BackupFormat.OptimalZip?1:(int)selected;
        var format=SettingRow("备份格式","",()=>names[formatIndex()],
            d=>selected=(BackupFormat)((formatIndex()+d+names.Length)%names.Length),
            description:()=>descriptions[formatIndex()]);
        rows.Children.Add(format);
        bool asFiles=g.ExportAsFiles;
        var export=SettingRow("导出格式","",()=>asFiles?"源文件":"ZIP",d=>asFiles=!asFiles,
            description:()=>asFiles?"在所选目录新建文件夹，保留原始文件名和目录结构。":"将存档文件打包为独立 ZIP，可直接解压。");
        rows.Children.Add(export);
        Func<string,string,int,TextBox> input=(name,tip,value)=>{
            var box=new TextBox{Width=112,FontSize=18,Text=value.ToString(),Padding=new Thickness(6,4,6,4),TextAlignment=TextAlignment.Center,
                Background=Brush("#FFFFFF"),Foreground=Foreground,BorderBrush=Brush("#CAD3DE"),VerticalAlignment=VerticalAlignment.Center};
            System.Windows.Automation.AutomationProperties.SetName(box,name);
            var line=new DockPanel{Width=500,Background=Brushes.Transparent,Margin=new Thickness(0,8,0,8)};
            DockPanel.SetDock(box,Dock.Right);line.Children.Add(box);
            var text=new StackPanel();
            text.Children.Add(new TextBlock{Text=name,FontSize=19});
            text.Children.Add(OptionHover.Hint(line,tip));
            System.Windows.Automation.AutomationProperties.SetHelpText(box,tip);
            line.Children.Add(text);rows.Children.Add(line);
            return box;
        };
        var minutes=input("自动备份间隔（分钟）","设置为 0 时关闭自动备份。",g.Minutes);
        var intervalRow=(DockPanel)minutes.Parent;
        var menu=new ContextMenu{PlacementTarget=minutes,Placement=System.Windows.Controls.Primitives.PlacementMode.Bottom};
        var presets=Choice("⌄",()=>{menu.IsOpen=true;});
        presets.Width=35;presets.Height=32;presets.Padding=new Thickness(0);presets.Margin=new Thickness(0);
        presets.ToolTip="选择常用间隔，或直接输入分钟数";
        DockPanel.SetDock(presets,Dock.Right);intervalRow.Children.Insert(0,presets);
        foreach(int amount in new[]{0,5,10,15,30,60}){
            var item=new MenuItem{Header=amount==0?"关闭":amount+" 分钟"};
            item.Click+=(sender,args)=>minutes.Text=amount==0?"已关闭":amount.ToString();
            menu.Items.Add(item);
        }
        presets.ContextMenu=menu;
        Section(rows,"恢复与目录");
        var keep=input("恢复前备份保留份数","仅限制回档前的安全副本，普通备份不限量。",g.RecoveryKeep);
        // Keep the editable value numeric, but show a plain off state between edits.
        const string off="已关闭";
        Action formatInterval=()=>{
            int value;
            if(int.TryParse(minutes.Text,out value)&&value==0)minutes.Text=off;
        };
        formatInterval();
        minutes.GotKeyboardFocus+=(s,e)=>{
            if(minutes.Text==off){minutes.Text="0";minutes.SelectAll();}
        };
        minutes.LostKeyboardFocus+=(s,e)=>formatInterval();
        Func<string> intervalText=()=>minutes.Text==off?"0":minutes.Text;
        Func<bool> save=null;
        leaveOptionPage=()=>{
            int interval,count;
            if(asFiles==g.ExportAsFiles&&selected==g.Format&&int.TryParse(intervalText(),out interval)&&interval==g.Minutes&&
                int.TryParse(keep.Text,out count)&&count==g.RecoveryKeep)return true;
            var response=MessageBox.Show(this,"是否保存当前游戏的储存设置？","未保存的设置",
                MessageBoxButton.YesNoCancel,MessageBoxImage.Question,MessageBoxResult.Cancel);
            if(response==MessageBoxResult.Cancel)return false;
            if(response==MessageBoxResult.Yes)return save();
            // The game editor can be cancelled without rebuilding this page.
            selected=g.Format;((Action)format.Tag)();
            asFiles=g.ExportAsFiles;((Action)export.Tag)();
            minutes.Text=g.Minutes.ToString();formatInterval();
            keep.Text=g.RecoveryKeep.ToString();
            return true;
        };
        string directory=Current==null?g.Vault:Current.Vault;
        var actions=new StackPanel{Orientation=Orientation.Horizontal,HorizontalAlignment=HorizontalAlignment.Center,Margin=new Thickness(0,8,0,0)};
        var open=Choice("打开备份目录",()=>{
            try{Directory.CreateDirectory(directory);System.Diagnostics.Process.Start(directory);}
            catch(Exception ex){MessageBox.Show(this,ex.Message);}
        });
        open.ToolTip=directory;open.Margin=new Thickness(0,2,12,2);actions.Children.Add(open);
        save=()=>{
            int m,r;
            if(!int.TryParse(intervalText(),out m)||m<0||m>525600||!int.TryParse(keep.Text,out r)||r<1){
                MessageBox.Show(this,"间隔请输入 0 到 525600 之间的整数，恢复前备份至少保留 1 份。");return false;
            }
            int oldM=g.Minutes,oldR=g.RecoveryKeep;var oldC=g.Format;bool oldExport=g.ExportAsFiles;
            if(m==oldM&&r==oldR&&selected==oldC&&asFiles==oldExport)return true;
            g.Minutes=m;g.RecoveryKeep=r;g.Format=selected;g.ExportAsFiles=asFiles;
            try{SaveConfig(games);}
            catch(Exception ex){g.Minutes=oldM;g.RecoveryKeep=oldR;g.Format=oldC;g.ExportAsFiles=oldExport;MessageBox.Show(this,ex.Message);return false;}
            if(m!=oldM){
                if(m>0)Schedule(g);
                else due.Remove(g);
            }
            Scan(true);return true;
        };
        actions.Children.Add(Choice("保存",()=>{if(save())GlobalSettings();}));
        rows.Children.Add(actions);
    }

    void VideoOptions(){
        var game=LibraryGame;if(game==null)return;
        var saved=CaptureVideo();
        var timer=new DispatcherTimer{Interval=TimeSpan.FromMilliseconds(50)};
        var sliders=new OptionSlider[3];
        OptionSlider duration=null;
        Button theme=null,background=null;
        bool restoring=false;
        Func<bool> commit=()=>{
            var draft=CaptureVideo();
            if(SameVideo(saved,draft))return true;
            var prior=game.Video;
            game.Video=draft;
            try{SaveConfig(games);saved=draft;return true;}
            catch(Exception ex){
                game.Video=prior;timer.Stop();
                restoring=true;
                try{
                    Appearance.LoadProfile(saved);
                    Transitions.Milliseconds=saved.Duration;skipHome=saved.SkipHome;
                    sliders[0].Value=saved.Frost;sliders[1].Value=saved.Blur;sliders[2].Value=saved.Brightness;
                    duration.Value=saved.Duration/1000.0;
                    foreach(var option in new[]{theme,background})((Action)option.Tag)();
                }finally{restoring=false;}
                MessageBox.Show(this,ex.Message,"无法保存视频设置");
                return false;
            }
        };
        Action preview=()=>{
            timer.Stop();
            Appearance.Preview(Appearance.Scene,(int)sliders[0].Value,(int)sliders[1].Value,(int)sliders[2].Value);
        };
        var rows=Page("视频",()=>{if(CanLeaveOptionPage())GlobalSettings();});
        leaveOptionPage=()=>{
            // Closing (Alt+F4) can precede the number box losing focus.
            if(!duration.FinishNumber())return false;
            foreach(var slider in sliders)if(!slider.FinishNumber())return false;
            Transitions.Milliseconds=(int)Math.Round(duration.Value*1000);
            preview();return commit();
        };
        settings.Unloaded+=(s,e)=>timer.Stop();
        ((Border)settings.Children[0]).Opacity=1;
        Section(rows,"主题与背景");
        theme=SettingRow("界面主题","为当前游戏选择界面，切换时同时载入配套背景。",()=>themeNames[Array.IndexOf(themeIds,Appearance.Theme)],d=>{
            int index=(Array.IndexOf(themeIds,Appearance.Theme)+themeIds.Length+d)%themeIds.Length;
            Transitions.Before(this);preview();
            var v=CaptureVideo();v.Theme=themeIds[index];
            v.Scene=ThemeScenes.Resolve(v.Theme,v.Theme=="noita"?v.NoitaScene:v.Theme=="stardew"?v.FarmScene:v.Theme=="light"?v.LightScene:v.Theme=="spire"?v.SpireScene:v.HollowScene);
            Appearance.LoadProfile(v);commit();((Action)background.Tag)();
        });
        rows.Children.Add(theme);
        background=SettingRow("背景","单击切换到下一张，右键返回上一张。",()=>Appearance.Scene,d=>{
            var next=ThemeScenes.Step(Appearance.Theme,Appearance.Scene,d);
            if(next==Appearance.Scene)return;
            Transitions.Before(this);preview();
            Appearance.Preview(next,Appearance.Frost,Appearance.Blur,Appearance.Brightness);
            commit();
        },()=>ThemeScenes.Step(Appearance.Theme,Appearance.Scene,1)!=Appearance.Scene);
        rows.Children.Add(background);
        duration=new OptionSlider("过渡时长","秒",0,1,.01,Transitions.Milliseconds/1000.0,0,.25,.5,.75,1);
        duration.Committed=v=>{preview();Transitions.Milliseconds=(int)Math.Round(v*1000);commit();};
        Section(rows,"画面效果");
        sliders[0]=new OptionSlider("磨砂度","%",0,100,1,Appearance.Frost,0,25,50,75,100);
        sliders[1]=new OptionSlider("模糊半径","px",0,32,1,Appearance.Blur,0,8,16,24,32);
        sliders[2]=new OptionSlider("亮度","%",30,130,1,Appearance.Brightness,30,50,75,100,125,130);
        timer.Tick+=(s,e)=>preview();
        foreach(var slider in sliders){
            rows.Children.Add(slider);
            slider.Changed=v=>{if(!restoring&&!timer.IsEnabled)timer.Start();};
            slider.Committed=v=>{preview();commit();};
        }
        Section(rows,"过渡");
        rows.Children.Add(duration);
        rows.Children.Add(Choice("恢复默认",()=>{
            Transitions.Before(this);timer.Stop();
            Appearance.Preview(ThemeScenes.Default(Appearance.Theme),0,0,100);
            Transitions.Milliseconds=250;
            if(commit())VideoOptions();
        }));
    }
    void GamePicker(Button title){ListGames(false);}
    void ListGames(bool manage){
        var rows=Page("切换游戏",manage?(Action)GlobalSettings:ReturnToApp);
        var available=games.Where(x=>!x.Removed&&(manage||!x.Hidden)).ToList();
        if(!manage&&available.Count==0)rows.Children.Add(Choice("管理游戏",()=>ListGames(true)));
        foreach(Game target in available){
            var group=new StackPanel{Orientation=Orientation.Horizontal,HorizontalAlignment=HorizontalAlignment.Center};
            var line=new DockPanel{Width=380};
            line.Children.Add(new Image{Width=30,Height=30,Source=GameIcons.Find(target)??Icon,Margin=new Thickness(0,0,14,0)});
            string hint=available.Count(x=>x.Name==target.Name)>1?(String.IsNullOrEmpty(target.Preset)?"自定义":"预设"):"";
            string currentMark=Appearance.Theme=="noita"?"  ◆":"  ✓";
            var mark=new TextBlock{Text=hint+(target==LibraryGame?currentMark:""),VerticalAlignment=VerticalAlignment.Center,FontSize=15,Opacity=.85};
            DockPanel.SetDock(mark,Dock.Right);line.Children.Add(mark);
            line.Children.Add(new TextBlock{Text=target.Name,VerticalAlignment=VerticalAlignment.Center,TextTrimming=TextTrimming.CharacterEllipsis,FontSize=18});
            var b=Choice("",()=>{
                if(target.Hidden&&!ToggleHidden(target))return;
                if(LibraryGame!=target)Bind(target);
                if(manage)GlobalSettings();else ReturnToApp();
            });
            b.Content=line;b.Width=436;b.Height=48;b.ToolTip=target.Hidden?"切换并在存档库显示":target.Source;
            if(manage){
                b.ToolTip+="  ·  右键管理游戏";
                b.MouseRightButtonUp+=(sender,args)=>{args.Handled=true;Edit(target);ListGames(true);};
            }
            group.Children.Add(b);
            if(manage){
                var eye=Choice("",()=>{if(ToggleHidden(target))ListGames(true);});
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
            var add=Choice("添加游戏",()=>{Edit(null);ListGames(true);});
            add.Width=508;add.Margin=new Thickness(0,10,0,2);
            rows.Children.Add(add);
        }
    }
    bool ToggleHidden(Game target){
        target.Hidden=!target.Hidden;
        try{SaveConfig(games);}catch(Exception ex){target.Hidden=!target.Hidden;MessageBox.Show(this,ex.Message);return false;}
        if(target==LibraryGame||LibraryGame==null)Bind(null);
        return true;
    }
    static readonly string[] themeIds={"light","hollow","noita","spire","stardew","hollowknight","cultist","celeste","blasphemous","undertale","deltarune"};
    static readonly string[] themeNames={"晴昼","丝之歌","Noita","杀戮尖塔","星露谷物语","空洞骑士","密教模拟器","蔚蓝","亵渎","UNDERTALE","DELTARUNE"};
    bool skipHome;
    VideoProfile defaults;
    VideoProfile CaptureVideo(){
        var previous=LibraryGame==null?null:LibraryGame.Video;
        var profile=new VideoProfile{Theme=Appearance.Theme,Scene=Appearance.Scene,Frost=Appearance.Frost,Blur=Appearance.Blur,
            LightScene=previous==null?null:previous.LightScene,SpireScene=previous==null?null:previous.SpireScene,
            FarmScene=previous==null?null:previous.FarmScene,
            HollowScene=previous==null?null:previous.HollowScene,NoitaScene=previous==null?null:previous.NoitaScene,
            Brightness=Appearance.Brightness,Duration=Transitions.Milliseconds,SkipHome=skipHome};
        if(previous!=null&&previous.Theme!=profile.Theme){
            if(previous.Theme=="light")profile.LightScene=previous.Scene;
            if(previous.Theme=="spire")profile.SpireScene=previous.Scene;
            if(previous.Theme=="hollow")profile.HollowScene=previous.Scene;
            if(previous.Theme=="stardew")profile.FarmScene=previous.Scene;
            if(previous.Theme=="noita")profile.NoitaScene=previous.Scene;
        }
        profile.RememberScene();
        return profile;
    }
    void LoadVideo(Game game){
        var v=game.Video;
        if(v==null){
            if(game.Preset==StardewFarms.Preset)v=new VideoProfile{Theme="stardew",Scene=ThemeScenes.Default("stardew"),SkipHome=defaults.SkipHome};
            else if(game.Preset=="noita")v=new VideoProfile{Theme="noita",Scene=ThemeScenes.Default("noita"),SkipHome=defaults.SkipHome};
            else if((game.Preset??"").StartsWith("spire"))v=new VideoProfile{Theme="spire",Scene=ThemeScenes.Default("spire"),SkipHome=defaults.SkipHome};
            else if(game.Preset=="silksong"&&defaults.Theme!="hollow"&&defaults.Theme!="light")v=new VideoProfile{SkipHome=defaults.SkipHome};
            else if(AdventureTheme.Has(game.Preset))v=new VideoProfile{Theme=game.Preset,Scene=ThemeScenes.Default(game.Preset),SkipHome=defaults.SkipHome};
            else v=defaults;
        }
        skipHome=v.SkipHome;
        Transitions.Milliseconds=Math.Max(0,Math.Min(1000,v.Duration));
        Appearance.LoadProfile(v);
    }
    static bool SameVideo(VideoProfile a,VideoProfile b){
        return a.Theme==b.Theme&&a.Scene==b.Scene&&a.Frost==b.Frost&&a.Blur==b.Blur
            &&a.Brightness==b.Brightness&&a.Duration==b.Duration&&a.SkipHome==b.SkipHome;
    }
}
