using System;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

public partial class AppWindow {
    void GlobalSettings(){StorageOptions();}
    void StorageOptions(){
        var game=LibraryGame;
        var rows=SettingsPage("存档与备份",game==null?"添加游戏后可配置存档位置和备份规则。":"更改仅应用于 "+game.Name+"。",0,ReturnToApp);
        if(game==null){
            rows.Children.Add(SettingsButton("添加游戏",()=>{Edit(null);GlobalSettings();}));
            return;
        }
        var paths=new StackPanel{Orientation=Orientation.Horizontal};
        string sourcePath=game.Source??"";
        var copy=SettingsButton("复制",()=>{try{Clipboard.SetText(sourcePath);}catch(Exception ex){MessageBox.Show(this,ex.Message,"无法复制位置");}});
        copy.IsEnabled=sourcePath.Length>0;copy.Margin=new Thickness(0,0,6,0);paths.Children.Add(copy);
        var open=SettingsButton("打开",()=>OpenSettingsFolder(sourcePath,false));open.IsEnabled=sourcePath.Length>0;paths.Children.Add(open);
        var shortened=SettingsText(sourcePath.Length>0?sourcePath:"尚未设置存档位置",12,false,true);
        shortened.TextWrapping=TextWrapping.NoWrap;shortened.TextTrimming=TextTrimming.CharacterEllipsis;shortened.ToolTip=shortened.Text;
        shortened.Margin=new Thickness(0,3,0,0);
        SettingsRow(rows,"存档位置",null,paths,shortened);

        bool compressed=game.Compress;
        bool isAutomatic=game.Minutes>0;
        TextBlock status=null;
        Button apply=null;
        var format=new StackPanel{Orientation=Orientation.Horizontal};
        Button plain=null,zip=null;
        var automatic=SettingsToggle("自动备份",isAutomatic);
        var minutes=SettingsNumber("每隔多少分钟",isAutomatic?game.Minutes:30);
        var keep=SettingsNumber("恢复前保留多少份",game.RecoveryKeep);
        Func<bool> dirty=()=>compressed!=game.Compress||(automatic.IsChecked==true)!=isAutomatic||
            (automatic.IsChecked==true&&minutes.Text!=game.Minutes.ToString())||keep.Text!=game.RecoveryKeep.ToString();
        Action refresh=()=>{
            bool zipped=compressed;
            plain.SetResourceReference(Control.BackgroundProperty,zipped?"ThemeFFFFFF":"ThemeE5F0FF");
            zip.SetResourceReference(Control.BackgroundProperty,zipped?"ThemeE5F0FF":"ThemeFFFFFF");
            plain.SetResourceReference(Control.BorderBrushProperty,zipped?"ThemeCAD3DE":"Theme3974B4");
            zip.SetResourceReference(Control.BorderBrushProperty,zipped?"Theme3974B4":"ThemeCAD3DE");
            plain.Content=zipped?"原文件":"✓ 原文件";zip.Content=zipped?"✓ 独立 ZIP":"独立 ZIP";
            minutes.IsEnabled=automatic.IsChecked==true;
            apply.IsEnabled=dirty();status.Text=apply.IsEnabled?"有未应用的更改":"更改仅影响当前游戏";
        };
        plain=SettingsButton("原文件",()=>{compressed=false;refresh();});plain.Margin=new Thickness(0,0,6,0);
        zip=SettingsButton("独立 ZIP",()=>{compressed=true;refresh();});format.Children.Add(plain);format.Children.Add(zip);
        SettingsRow(rows,"备份格式","仅影响新备份。独立 ZIP 支持逐份校验。",format);

        var interval=new StackPanel{Orientation=Orientation.Horizontal};
        interval.Children.Add(automatic);
        minutes.Margin=new Thickness(12,0,6,0);interval.Children.Add(minutes);
        var unit=SettingsText("分钟",12,false,true);unit.VerticalAlignment=VerticalAlignment.Center;interval.Children.Add(unit);
        SettingsRow(rows,"自动备份","开启后，程序运行时按设定间隔保存。",interval);
        SettingsRow(rows,"恢复前保留份数","仅限制回档前的安全副本，普通备份不限量。",keep);
        string directory=Current==null?game.Vault:Current.Vault;
        var folder=SettingsButton("打开备份目录",()=>OpenSettingsFolder(directory,true));
        SettingsRow(rows,"备份文件夹",game.Preset=="silksong"?"仅备份槽位主存档，不复制游戏自带的恢复点。":"备份与游戏原存档分开保存。",folder);

        SettingsFooter("",out status,out apply,()=>{
            int m=0,r;
            if((automatic.IsChecked==true&&(!Int32.TryParse(minutes.Text,out m)||m<1||m>525600))||
                !Int32.TryParse(keep.Text,out r)||r<1){
                status.Text="间隔须为 1–525600 分钟，恢复前备份至少保留 1 份。";return;
            }
            int oldM=game.Minutes,oldR=game.RecoveryKeep;bool oldC=game.Compress;
            game.Minutes=m;game.RecoveryKeep=r;game.Compress=compressed;
            try{SaveConfig(games);}
            catch(Exception ex){game.Minutes=oldM;game.RecoveryKeep=oldR;game.Compress=oldC;status.Text="保存失败："+ex.Message;return;}
            isAutomatic=m>0;
            if(isAutomatic)minutes.Text=m.ToString();
            keep.Text=r.ToString();
            Schedule(game);Scan(true);refresh();status.Text="已应用";
        });
        automatic.Checked+=(s,e)=>refresh();automatic.Unchecked+=(s,e)=>refresh();
        minutes.TextChanged+=(s,e)=>refresh();keep.TextChanged+=(s,e)=>refresh();
        leaveSettings=()=>!dirty()||ConfirmSettingsDiscard();
        refresh();
    }
    static CheckBox SettingsToggle(string name,bool enabled){
        var box=new CheckBox{Content=enabled?"已开启":"已关闭",IsChecked=enabled,Padding=new Thickness(5,2,2,2),
            VerticalContentAlignment=VerticalAlignment.Center,VerticalAlignment=VerticalAlignment.Center,MinWidth=78};
        box.SetResourceReference(Control.ForegroundProperty,"Theme1D1D1F");
        System.Windows.Automation.AutomationProperties.SetName(box,name);
        box.Checked+=(s,e)=>box.Content="已开启";
        box.Unchecked+=(s,e)=>box.Content="已关闭";
        return box;
    }
    void OpenSettingsFolder(string path,bool create){
        try{
            if(String.IsNullOrWhiteSpace(path))return;
            if(create)Directory.CreateDirectory(path);
            string folder=Directory.Exists(path)?path:File.Exists(path)?Path.GetDirectoryName(path):null;
            if(folder==null){MessageBox.Show(this,"找不到这个位置。","打开文件夹");return;}
            System.Diagnostics.Process.Start("explorer.exe",File.Exists(path)?"/select,\""+path+"\"":"\""+folder+"\"");
        }catch(Exception ex){MessageBox.Show(this,ex.Message,"无法打开文件夹");}
    }
    void StartupOptions(){
        var game=LibraryGame;
        if(game==null){GlobalSettings();return;}
        var rows=SettingsPage("启动","选择打开程序时，当前游戏进入哪个页面。",2,ReturnToApp);
        bool saved=SkipHome;
        var toggle=SettingsToggle("启动时显示主界面",!saved);
        SettingsRow(rows,"启动时显示主界面","关闭后，启动程序直接进入存档库。",toggle);
        TextBlock status=null;Button apply=null;
        Func<bool> pending=()=>saved!=(toggle.IsChecked!=true);
        Action refresh=()=>{apply.IsEnabled=pending();status.Text=pending()?"有未应用的更改":"更改仅影响当前游戏";};
        SettingsFooter("",out status,out apply,()=>{
            skipHome=toggle.IsChecked!=true;
            if(!SaveSettingsProfile(game,status)){skipHome=saved;return;}
            saved=skipHome;refresh();status.Text="已应用";
        });
        toggle.Checked+=(s,e)=>refresh();toggle.Unchecked+=(s,e)=>refresh();
        leaveSettings=()=>!pending()||ConfirmSettingsDiscard();
        refresh();
    }
    bool SaveSettingsProfile(Game game,TextBlock status){
        var previous=game.Video;game.Video=CaptureVideo();
        try{SaveConfig(games);return true;}
        catch(Exception ex){game.Video=previous;status.Text="保存失败："+ex.Message;return false;}
    }
    static bool SameVideo(VideoProfile left,VideoProfile right){
        return left.Theme==right.Theme&&left.Scene==right.Scene&&left.Frost==right.Frost&&left.Blur==right.Blur
            &&left.Brightness==right.Brightness&&left.Duration==right.Duration;
    }
    static string DefaultScene(string theme){return theme=="noita"?"星夜山谷":theme=="spire"?"暮色塔城":"素夜";}
    void VideoOptions(){
        var game=LibraryGame;
        if(game==null){GlobalSettings();return;}
        var saved=CaptureVideo();
        var rows=SettingsPage("外观","主题和背景可实时预览，点「应用」后才保存。",1,ReturnToApp);
        var themes=new System.Windows.Controls.Primitives.UniformGrid{Columns=4,Margin=new Thickness(0,3,0,9)};
        rows.Children.Add(SettingsText("界面主题",15,true));rows.Children.Add(themes);
        var chips=new Button[themeIds.Length];
        var palettes=new[]{"#CADFF4","#313B50","#6F565F","#567A85"};
        TextBlock note=null;Button apply=null;TextBlock scene=null;
        Action update=()=>{
            for(int i=0;i<chips.Length;i++){
                chips[i].SetResourceReference(Control.BorderBrushProperty,themeIds[i]==Appearance.Theme?"Theme3974B4":"ThemeCAD3DE");
                ((TextBlock)((StackPanel)chips[i].Content).Children[1]).Text=(themeIds[i]==Appearance.Theme?"✓ ":"")+themeNames[i];
            }
            scene.Text=Appearance.Scene;
            apply.IsEnabled=!SameVideo(saved,CaptureVideo());
            note.Text=apply.IsEnabled?"有未应用的更改":"更改仅影响当前游戏";
        };
        for(int i=0;i<themeIds.Length;i++){
            string id=themeIds[i];
            var chip=SettingsButton(themeNames[i],()=>{
                if(Appearance.Theme==id)return;
                Transitions.Before(this);
                var draft=CaptureVideo();draft.Theme=id;draft.Scene=DefaultScene(id);
                Appearance.LoadProfile(draft);update();
            });
            var tile=new StackPanel();
            tile.Children.Add(new Border{Height=17,MinWidth=43,CornerRadius=new CornerRadius(3),Background=Brush(palettes[i]),Margin=new Thickness(0,0,0,3)});
            tile.Children.Add(new TextBlock{Text=themeNames[i],FontSize=12,TextAlignment=TextAlignment.Center});
            chip.Content=tile;chip.Padding=new Thickness(4);chip.Margin=new Thickness(0,3,5,0);
            System.Windows.Automation.AutomationProperties.SetName(chip,themeNames[i]);
            chips[i]=chip;themes.Children.Add(chip);
        }

        var preview=new Border{Height=88,CornerRadius=new CornerRadius(8),Margin=new Thickness(0,1,0,0)};
        preview.SetResourceReference(Border.BackgroundProperty,"HomeScene");
        rows.Children.Add(preview);
        var sceneControls=new StackPanel{Orientation=Orientation.Horizontal};
        Action<int> move=direction=>{
            var list=Appearance.Scenes;
            string next=list[(Array.IndexOf(list,Appearance.Scene)+list.Length+direction)%list.Length];
            Appearance.Preview(next,Appearance.Frost,Appearance.Blur,Appearance.Brightness);update();
        };
        var previous=SettingsButton("‹",()=>move(-1));previous.ToolTip="上一张背景";sceneControls.Children.Add(previous);
        scene=SettingsText(Appearance.Scene,13,true);scene.MinWidth=73;scene.TextAlignment=TextAlignment.Center;scene.VerticalAlignment=VerticalAlignment.Center;sceneControls.Children.Add(scene);
        var nextScene=SettingsButton("›",()=>move(1));nextScene.ToolTip="下一张背景";sceneControls.Children.Add(nextScene);
        System.Windows.Automation.AutomationProperties.SetName(previous,"上一张背景");
        System.Windows.Automation.AutomationProperties.SetName(nextScene,"下一张背景");
        SettingsRow(rows,"背景","使用左右箭头切换。",sceneControls);
        var frost=new OptionSlider("磨砂度","%",0,100,1,Appearance.Frost,0,25,50,75,100);
        var blur=new OptionSlider("模糊半径","px",0,32,1,Appearance.Blur,0,8,16,24,32);
        var light=new OptionSlider("亮度","%",30,130,1,Appearance.Brightness,30,50,75,100,125,130);
        var duration=new OptionSlider("过渡时长","秒",0,1,.01,Transitions.Milliseconds/1000.0,0,.25,.5,.75,1);
        var timer=new System.Windows.Threading.DispatcherTimer{Interval=TimeSpan.FromMilliseconds(50)};
        settings.Unloaded+=(s,e)=>timer.Stop();
        Action draw=()=>{
            timer.Stop();
            Appearance.Preview(Appearance.Scene,(int)frost.Value,(int)blur.Value,(int)light.Value);
            Transitions.Milliseconds=(int)Math.Round(duration.Value*1000);update();
        };
        timer.Tick+=(s,e)=>draw();
        foreach(var slider in new[]{frost,blur,light,duration}){
            rows.Children.Add(slider);
            slider.Changed=v=>{if(!timer.IsEnabled)timer.Start();};
            slider.Committed=v=>draw();
        }
        var reset=SettingsButton("恢复外观默认值",()=>{
            frost.Value=0;blur.Value=0;light.Value=100;duration.Value=.25;
            Appearance.Preview(DefaultScene(Appearance.Theme),0,0,100);draw();
        });
        reset.HorizontalAlignment=HorizontalAlignment.Left;reset.Margin=new Thickness(0,5,0,0);rows.Children.Add(reset);
        SettingsFooter("",out note,out apply,()=>{
            draw();
            if(!SaveSettingsProfile(game,note))return;
            saved=CaptureVideo();update();note.Text="已应用";
        });
        leaveSettings=()=>{
            draw();
            if(SameVideo(saved,CaptureVideo()))return true;
            if(!ConfirmSettingsDiscard())return false;
            Appearance.LoadProfile(saved);Transitions.Milliseconds=saved.Duration;
            return true;
        };
        update();
    }
}
