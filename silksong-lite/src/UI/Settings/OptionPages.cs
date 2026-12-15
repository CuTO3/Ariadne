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
    Grid settings;
    Action goBack;
    Func<bool> leaveOptionPage;
    bool CanLeaveOptionPage(){return leaveOptionPage==null||leaveOptionPage();}
    bool fromHome;
    void ReturnToApp(){
        Transitions.Before(this);
        body.Children.Remove(settings);settings=null;goBack=null;leaveOptionPage=null;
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
        if(gamePreferences.Parent is Panel)((Panel)gamePreferences.Parent).Children.Remove(gamePreferences);
        landing.Visibility=Visibility.Collapsed;AllowDrop=false;
        foreach(UIElement child in body.Children)if(child!=landing&&child!=body.FindName("WindowActions")){
            child.Opacity=0;child.IsEnabled=false;
        }
        goBack=back;leaveOptionPage=null;
        settings=new Grid{Focusable=true,FocusVisualStyle=null,Margin=new Thickness(-28,-20,-28,-20)};
        Panel.SetZIndex(settings,10);Grid.SetRowSpan(settings,4);body.Children.Add(settings);
        settings.SetResourceReference(BackgroundProperty,"Page");
        var art=new Border{IsHitTestVisible=false,Opacity=.52};
        art.SetResourceReference(BackgroundProperty,"HomeScene");art.SetResourceReference(VisibilityProperty,"NightOnly");settings.Children.Add(art);
        var dock=new DockPanel{Margin=new Thickness(34,48,34,12)};
        settings.Children.Add(dock);
        var top=new StackPanel{Margin=new Thickness(0,0,0,12)};
        var caption=new TextBlock{Text=title,FontSize=32,HorizontalAlignment=HorizontalAlignment.Center,FontWeight=FontWeights.SemiBold};
        caption.SetResourceReference(FontFamilyProperty,"Heading");top.Children.Add(caption);
        var ornament=new Image{Height=28,Margin=new Thickness(0,2,0,0)};
        ornament.SetResourceReference(Image.SourceProperty,"HollowTop");ornament.SetResourceReference(VisibilityProperty,"NightOnly");
        top.Children.Add(ornament);DockPanel.SetDock(top,Dock.Top);dock.Children.Add(top);
        var exit=Choice("返回",back);DockPanel.SetDock(exit,Dock.Bottom);dock.Children.Add(exit);
        var rows=new StackPanel{Width=570,HorizontalAlignment=HorizontalAlignment.Center,VerticalAlignment=VerticalAlignment.Top};
        var scroll=new ScrollViewer{Content=rows,VerticalContentAlignment=VerticalAlignment.Top,HorizontalScrollBarVisibility=ScrollBarVisibility.Disabled,VerticalScrollBarVisibility=ScrollBarVisibility.Auto};
        dock.Children.Add(scroll);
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
        var storage=Choice("储存",StorageOptions);
        storage.IsEnabled=LibraryGame!=null;

        var video=Choice("视频",VideoOptions);
        video.IsEnabled=LibraryGame!=null;
        rows.Children.Add(video);
        rows.Children.Add(storage);
        rows.Children.Add(Choice("通用",GeneralOptions));
        foreach(var item in rows.Children.OfType<Button>()){
            item.Width=540;item.FontSize=21;item.Height=50;item.Margin=new Thickness(0,2,0,6);
        }
    }
    Button SettingRow(string title,string hint,Func<string> value,Action<int> change,Func<string> description=null){
        var label=new TextBlock{FontSize=19,VerticalAlignment=VerticalAlignment.Center};
        var row=new DockPanel{Width=500};
        DockPanel.SetDock(label,Dock.Right);row.Children.Add(label);
        row.Children.Add(new TextBlock{Text=title,FontSize=19,FontWeight=FontWeights.SemiBold});
        var stack=new StackPanel();
        stack.Children.Add(row);
        var note=new TextBlock{FontSize=14,Margin=new Thickness(0,3,0,0),Opacity=.76};
        stack.Children.Add(note);
        Action refresh=()=>{label.Text=value();note.Text=description==null?hint:description();};
        Action<int> move=amount=>{
            try{change(amount);refresh();}
            catch(Exception ex){MessageBox.Show(this,ex.Message,"无法更改设置");}
        };
        var button=Choice("",()=>move(1));
        button.Tag=refresh;refresh();button.Content=stack;button.Width=560;button.Height=58;
        button.Margin=new Thickness(0,2,0,2);button.Padding=new Thickness(15,2,15,2);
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
            text.Children.Add(new TextBlock{Text=tip,FontSize=14,Opacity=.8});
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
        var timer=new DispatcherTimer{Interval=TimeSpan.FromMilliseconds(50)};
        var sliders=new OptionSlider[3];
        Action preview=()=>{
            timer.Stop();
            Appearance.Preview(Appearance.Scene,(int)sliders[0].Value,(int)sliders[1].Value,(int)sliders[2].Value);
        };
        var rows=Page("视频",()=>{preview();SaveVideo();GlobalSettings();});
        settings.Unloaded+=(s,e)=>timer.Stop();
        ((Border)settings.Children[0]).Opacity=1;

        Section(rows,"主题与背景");
        var background=SettingRow("背景","单击切换到下一张，右键返回上一张。",()=>Appearance.Scene,d=>{
            Transitions.Before(this);
            var scenes=Appearance.Scenes;
            var next=scenes[(Array.IndexOf(scenes,Appearance.Scene)+scenes.Length+d)%scenes.Length];
            Appearance.Preview(next,Appearance.Frost,Appearance.Blur,Appearance.Brightness);
            SaveVideo();
        });
        rows.Children.Add(background);
        var duration=new OptionSlider("过渡时长","秒",0,1,.01,Transitions.Milliseconds/1000.0,0,.25,.5,.75,1);
        duration.Committed=v=>{Transitions.Milliseconds=(int)Math.Round(v*1000);SaveVideo();};
        Section(rows,"画面效果");
        sliders[0]=new OptionSlider("磨砂度","%",0,100,1,Appearance.Frost,0,25,50,75,100);
        sliders[1]=new OptionSlider("模糊半径","px",0,32,1,Appearance.Blur,0,8,16,24,32);
        sliders[2]=new OptionSlider("亮度","%",30,130,1,Appearance.Brightness,30,50,75,100,125,130);
        timer.Tick+=(s,e)=>preview();
        foreach(var slider in sliders){
            rows.Children.Add(slider);
            slider.Changed=v=>{if(!timer.IsEnabled)timer.Start();};
            slider.Committed=v=>{preview();SaveVideo();};
        }
        Section(rows,"过渡");
        rows.Children.Add(duration);
        rows.Children.Add(Choice("恢复默认",()=>{
            Transitions.Before(this);timer.Stop();
            Appearance.Preview("素夜",0,0,100);Transitions.Milliseconds=250;SaveVideo();
            VideoOptions();
        }));
    }
    void GamePicker(Button title){GlobalSettings();}
    void SaveVideo(){
        try{Appearance.Commit();Transitions.Save(Transitions.Milliseconds);}
        catch(Exception ex){MessageBox.Show(this,ex.Message,"无法保存视频设置");}
    }
}
