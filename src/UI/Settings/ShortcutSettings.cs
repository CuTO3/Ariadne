using System;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;

public partial class AppWindow {
    string[] shortcutKeys=ShortcutBindings.Load(AppPaths.Shortcuts);
    Action<KeyEventArgs> recordShortcut;

    static string ShortcutName(Key key){
        var mods=Keyboard.Modifiers;
        if(mods==ModifierKeys.None&&key>=Key.F1&&key<=Key.F12)return key.ToString();
        if(key==Key.OemComma&&mods==ModifierKeys.Control)return "Ctrl+,";
        if(key<Key.A||key>Key.Z)return null;
        if(mods==ModifierKeys.Control)return "Ctrl+"+key;
        return mods==(ModifierKeys.Control|ModifierKeys.Shift)?"Ctrl+Shift+"+key:null;
    }
    void InstallShortcuts(){
        PreviewKeyDown+=(s,e)=>{
            if(e.Handled||!IsActive||!IsEnabled||busy||!body.IsEnabled)return;
            var focus=Keyboard.FocusedElement as DependencyObject;
            if(focus==null||Window.GetWindow(focus)!=this||focus is TextBoxBase||
                focus is PasswordBox||focus is ComboBox||library.IsDropDownOpen)return;
            if(recordShortcut!=null){recordShortcut(e);return;}
            if(e.IsRepeat||!IsActiveDialogClosed())return;
            int action=Array.IndexOf(shortcutKeys,ShortcutName(e.Key));
            if(action==ShortcutBindings.Settings){
                e.Handled=true;GlobalSettings();return;
            }
            if(landing.Visibility==Visibility.Visible||LibraryGame==null)return;
            if(action==ShortcutBindings.Refresh){e.Handled=true;RefreshLibrary();}
            else if(action==ShortcutBindings.Backup&&Current!=null&&Current.Live&&backup.IsEnabled&&backup.IsVisible){
                e.Handled=true;NoteDialog(null);
            }
        };
    }
    void GeneralOptions(){
        var rows=Page("通用",GlobalSettings);
        Section(rows,"启动");
        var game=LibraryGame;
        var startup=SettingRow("启动时显示主界面","仅对当前游戏生效。关闭后启动时直接进入存档库。",()=>SkipHome?"关闭":"开启",d=>{
            var previous=game.Video;
            skipHome=!skipHome;
            game.Video=CaptureVideo();
            try{SaveConfig(games);}
            catch{skipHome=!skipHome;game.Video=previous;throw;}
        });
        startup.IsEnabled=game!=null;
        rows.Children.Add(startup);
        rows.Children.Add(SettingRow("时长显示秒数","对所有游戏的游玩时长与关卡计时生效。",()=>PlayClock.ShowSeconds?"开启":"关闭",d=>{
            var selected=history.SelectedValue;
            PlayClock.Toggle();
            Refresh();
            if(selected!=null)history.SelectedValue=selected;
        }));
        rows.Children.Add(SettingRow("显示回档次数","每份备份单独计数，关闭显示后仍会记录。",()=>BackupEntry.ShowCounts?"开启":"关闭",d=>{
            BackupEntry.ToggleCounts();
            history.Items.Refresh();
        }));
        rows.Children.Add(Choice("查看回档日志",ShowRestoreJournal));
        Section(rows,"快捷键");
        var titles=new[]{"新建备份","刷新存档列表","打开设置"};
        var labels=new TextBlock[titles.Length];
        var hint=new TextBlock{TextAlignment=TextAlignment.Center,FontSize=15,Margin=new Thickness(4,12,4,12)};
        hint.Visibility=Visibility.Collapsed;
        Action<string> feedback=text=>{
            hint.Text=text;
            hint.Visibility=String.IsNullOrEmpty(text)?Visibility.Collapsed:Visibility.Visible;
        };
        Action<string[],string> save=(keys,message)=>{
            try{
                ShortcutBindings.Save(AppPaths.Shortcuts,keys);
                shortcutKeys=keys;UpdateRefreshHint();
                for(int i=0;i<keys.Length;i++)labels[i].Text=keys[i];
                feedback(message);
            }catch(IOException){feedback("无法保存快捷键，已保留原设置");}
             catch(UnauthorizedAccessException){feedback("配置目录不可写，已保留原设置");}
        };
        for(int i=0;i<titles.Length;i++){
            int index=i;
            var line=new DockPanel{Width=500};
            var label=labels[i]=new TextBlock{Text=shortcutKeys[i]};
            DockPanel.SetDock(label,Dock.Right);line.Children.Add(label);
            line.Children.Add(new TextBlock{Text=titles[i],FontWeight=FontWeights.SemiBold});
            Button button=null;
            Action cancel=()=>{
                recordShortcut=null;label.Text=shortcutKeys[index];feedback("");
            };
            button=Choice(titles[i],()=>{
                if(!button.IsKeyboardFocused&&!button.Focus())return;
                label.Text="请按键…";
                feedback("Ctrl 或 Ctrl+Shift 加字母、Ctrl+, 或功能键，Esc 取消");
                recordShortcut=e=>{
                    if(e.Key==Key.System||e.Key==Key.Tab||e.Key==Key.ImeProcessed)return;
                    e.Handled=true;
                    if(e.IsRepeat||e.Key==Key.LeftCtrl||e.Key==Key.RightCtrl||e.Key==Key.LeftShift||e.Key==Key.RightShift)return;
                    if(e.Key==Key.Escape){cancel();return;}
                    string key=ShortcutName(e.Key);
                    if(!ShortcutBindings.Supported(key)){feedback("该按键不可用，请换一个或按 Esc 取消");return;}
                    int other=Array.IndexOf(shortcutKeys,key);
                    if(other>=0&&other!=index){feedback(key+" 已用于「"+titles[other]+"」，请换一个或按 Esc 取消");return;}
                    cancel();
                    if(other==index)return;
                    var keys=(string[])shortcutKeys.Clone();keys[index]=key;
                    save(keys,"已保存「"+titles[index]+"」的快捷键");
                };
            });
            button.Width=540;button.Height=36;button.Content=line;
            button.LostKeyboardFocus+=(s,e)=>{if(recordShortcut!=null)cancel();};
            rows.Children.Add(button);
        }
        rows.Children.Add(hint);
        rows.Children.Add(Choice("恢复默认快捷键",()=>save(ShortcutBindings.Defaults(),"已恢复默认快捷键")));
        Section(rows,"帮助");
        var help=new StackPanel{Orientation=Orientation.Horizontal,HorizontalAlignment=HorizontalAlignment.Center};
        help.Children.Add(Choice("使用教程",ShowGuide));
        help.Children.Add(Choice("引用",()=>ShowHelpPage(1)));
        help.Children.Add(Choice("关于归线",ShowAbout));
        foreach(Button button in help.Children)button.Width=164;
        rows.Children.Add(help);
    }
}
