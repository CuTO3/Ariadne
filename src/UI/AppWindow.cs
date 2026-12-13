using System;
using System.IO;
using System.Linq;
using System.Xml.Serialization;
using System.Collections.Generic;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Markup;
using Forms = System.Windows.Forms;

public partial class AppWindow : Window {
    static string root=Path.GetDirectoryName(typeof(AppWindow).Assembly.Location);
    static string home=Path.Combine(root,"data");
    static string config=Path.Combine(root,"var","games.xml");
    List<Game> games=new List<Game>();
    ComboBox library=new ComboBox();ListBox history=new ListBox();TextBlock source=new TextBlock(),status=new TextBlock();
    Grid body;
    TextBlock policy,count,empty;
    Button restore,backup,liveDetails;
    bool busy;
    Dictionary<Game,DateTime> due=new Dictionary<Game,DateTime>();
    System.Windows.Threading.DispatcherTimer timer=new System.Windows.Threading.DispatcherTimer();
    internal static System.Windows.Media.Brush Brush(string s){return (System.Windows.Media.Brush)new System.Windows.Media.BrushConverter().ConvertFromString(s);}
    internal static Button Button(string title,bool primary,Action click){
        var b=new Button{Content=title,Foreground=Brush(primary?"White":"#263344"),Background=Brush(primary?"#007AFF":"#E8EBF0"),Padding=new Thickness(15,8,15,8),Margin=new Thickness(0,0,8,0),Cursor=System.Windows.Input.Cursors.Hand};
        b.Template=(ControlTemplate)XamlReader.Parse("<ControlTemplate xmlns='http://schemas.microsoft.com/winfx/2006/xaml/presentation' TargetType='Button'><Border x:Name='box' xmlns:x='http://schemas.microsoft.com/winfx/2006/xaml' CornerRadius='9' Background='{TemplateBinding Background}' Padding='{TemplateBinding Padding}'><ContentPresenter HorizontalAlignment='Center'/></Border><ControlTemplate.Triggers><Trigger Property='IsEnabled' Value='False'><Setter TargetName='box' Property='Opacity' Value='0.45'/></Trigger><Trigger Property='IsMouseOver' Value='True'><Setter TargetName='box' Property='Opacity' Value='0.8'/></Trigger></ControlTemplate.Triggers></ControlTemplate>");
        b.Click+=(s,e)=>click();return b;
    }
    static TextBlock Heading(string s,int size){return new TextBlock{Text=s,FontSize=size,FontWeight=FontWeights.SemiBold,Margin=new Thickness(0,12,0,9)};}
    ListBox slotList;
    Game LibraryGame {get{return library.SelectedItem as Game;}}
    Game Current {get{return slotList.SelectedItem as Game;}}
    void Scan(bool preserve){
        var previous=preserve?Current:null;
        bool keepRecovery=preserve&&recoveryMode;
        try{
            var slots=LibraryGame==null?new List<Game>():Slots.Read(LibraryGame);

            slotList.ItemsSource=slots;
            slotList.SelectedItem=previous==null?null:slots.FirstOrDefault(x=>x.Vault==previous.Vault);
            recoveryMode=keepRecovery&&Current!=null;
            ((TextBlock)body.FindName("SlotCount")).Text=slots.Count(x=>x.Live)+" / "+slots.Count;
        }catch(Exception ex){slotList.ItemsSource=null;status.Text=ex.Message;}
        Refresh();
    }
    public AppWindow(){
        using(var stream=typeof(AppWindow).Assembly.GetManifestResourceStream("AppIcon")){
            var decoder=new System.Windows.Media.Imaging.IconBitmapDecoder(stream,System.Windows.Media.Imaging.BitmapCreateOptions.None,System.Windows.Media.Imaging.BitmapCacheOption.OnLoad);
            Icon=decoder.Frames[decoder.Frames.Count-1];
        }
        Title="SavingController · 存档库";Width=Math.Min(1040,SystemParameters.WorkArea.Width);Height=670;MinWidth=790;MinHeight=530;WindowStartupLocation=WindowStartupLocation.CenterScreen;
        Background=Brush("#F5F5F7");Foreground=Brush("#1D1D1F");FontFamily=new System.Windows.Media.FontFamily("Microsoft YaHei UI");FontSize=14;
        using(var stream=typeof(AppWindow).Assembly.GetManifestResourceStream("LibraryLayout"))
            body=(Grid)XamlReader.Load(stream);
        Content=body;
        ((Button)body.FindName("HelpButton")).Click+=(s,e)=>ShowGuide();
        ((Image)body.FindName("Brand")).Source=Icon;
        library=(ComboBox)body.FindName("Library");history=(ListBox)body.FindName("History");
        source=(TextBlock)body.FindName("Source");status=(TextBlock)body.FindName("Status");
        policy=(TextBlock)body.FindName("Policy");count=(TextBlock)body.FindName("Count");empty=(TextBlock)body.FindName("Empty");
        slotList=(ListBox)body.FindName("Slots");
        slotList.SelectionChanged+=(s,e)=>{recoveryMode=false;Refresh();};
        var gameActions=(StackPanel)body.FindName("GameActions");
        gameActions.Children.Add(Button("添加游戏",false,()=>Edit(null)));
        gameActions.Children.Add(Button("设置",false,()=>{if(LibraryGame!=null)Edit(LibraryGame);}));
        gameActions.Children.Add(Button("刷新",false,()=>Scan(true)));
        var actions=(StackPanel)body.FindName("Actions");
        restore=Button("恢复选中备份",false,ConfirmRestore);
        backup=Button("新建备份",true,()=>NoteDialog(null));
        backup.Margin=new Thickness(0);
        actions.Children.Add(restore);actions.Children.Add(backup);
        liveDetails=Button("选择显示字段",false,()=>ShowDetails(false));
        var infoActions=(WrapPanel)body.FindName("LiveDetailsAction");
        silkButton=Button("探索清单",true,()=>ShowSilkChecklist(false));
        infoActions.Children.Add(silkButton);
        infoActions.Children.Add(liveDetails);
        SetupLibraryActions(gameActions);
        history.SelectionChanged+=(sender,args)=>restore.IsEnabled=history.SelectedItem!=null;
        if(File.Exists(config))using(var f=File.OpenRead(config))games=(List<Game>)new XmlSerializer(typeof(List<Game>)).Deserialize(f);
        foreach(var game in games){
            if(!ValidFolder(game.GameFolder))throw new InvalidDataException("配置中的游戏目录名称无效。");
            game.Vault=Path.Combine(home,game.GameFolder);
        }
        Presets.Load(games,home);
        if(!File.Exists(config))SaveConfig(games);
        library.SelectionChanged+=(s,e)=>{UpdateGameIcon();Scan(false);};Bind(games.FirstOrDefault());
        foreach(var g in games)Schedule(g);
        timer.Interval=TimeSpan.FromSeconds(10);timer.Tick+=(s,e)=>{if(!busy){var g=games.FirstOrDefault(x=>!x.Removed && x.Minutes>0 && due.ContainsKey(x)&&due[x]<=DateTime.Now);if(g!=null && IsEnabled && IsActiveDialogClosed())Run(g,null,true);}};timer.Start();
        Closing+=(s,e)=>{if(busy)e.Cancel=true;};
    }
    bool IsActiveDialogClosed(){return OwnedWindows.Count==0;}
    static bool ValidFolder(string name){
        return !String.IsNullOrWhiteSpace(name)&&name.IndexOfAny(Path.GetInvalidFileNameChars())<0
            &&!name.EndsWith(".")&&!name.EndsWith(" ")&&!System.Text.RegularExpressions.Regex.IsMatch(name,@"^(CON|PRN|AUX|NUL|COM[1-9]|LPT[1-9])(\.|$)",System.Text.RegularExpressions.RegexOptions.IgnoreCase);
    }
    static void SaveConfig(List<Game> updated){
        Directory.CreateDirectory(Path.GetDirectoryName(config));
        string temp=config+".tmp";
        using(var f=File.Create(temp))new XmlSerializer(typeof(List<Game>)).Serialize(f,updated);
        if(File.Exists(config))File.Replace(temp,config,null);else File.Move(temp,config);
    }
    void Schedule(Game g){due[g]=DateTime.Now.AddMinutes(g.Minutes);}
    void Bind(Game g){
        var visible=games.Where(x=>!x.Removed).ToList();
        library.ItemsSource=null;library.ItemsSource=visible;
        library.SelectedItem=visible.Contains(g)?g:visible.FirstOrDefault();Refresh();
    }
    void Refresh(){
        var g=LibraryGame;
        deleteCustom.Visibility=g!=null&&String.IsNullOrEmpty(g.Preset)?Visibility.Visible:Visibility.Collapsed;
        source.Text=g==null?"添加游戏，选择要保护的存档。":g.Source+(g.Preset!=null&&!Directory.Exists(g.Source)?"  ·  未找到目录，可在设置中选择位置":"");
        source.ToolTip=source.Text;
        policy.Text=g==null?"":(g.Minutes>0?"每 "+g.Minutes+" 分钟自动备份":"手动备份");
        g=Current;
        switchList.Content=g==null?"槽位备份":g.SlotName+(recoveryMode?" · 恢复备份":" · 备份");
        empty.Text=g==null?"先选择左侧槽位":g.Live?"暂无备份，点击「新建备份」保存进度。":"此槽位暂无备份";

        switchList.IsEnabled=g!=null;
        switchList.ToolTip=recoveryMode?"点击查看普通备份":"点击查看回档前自动保存的恢复备份";
        if(g!=null)empty.Text=recoveryMode?"回档前自动保存的进度会显示在这里":"拖入存档文件、文件夹或 ZIP 导入备份";
        empty.TextWrapping=TextWrapping.Wrap;
        try{history.ItemsSource=g==null?null:Saves.History(g).Where(p=>Saves.IsRecovery(p)==recoveryMode).Select(BackupEntry.Read).ToList();}
        catch(Exception ex){history.ItemsSource=null;status.Text=ex.Message;}
        history.SelectedIndex=0;
        count.Text=history.Items.Count+(recoveryMode&&g!=null?" / "+g.RecoveryKeep:" 份");
        empty.Visibility=history.Items.Count==0?Visibility.Visible:Visibility.Collapsed;
        restore.IsEnabled=history.SelectedItem!=null;
        silkButton.Visibility=LibraryGame!=null&&LibraryGame.Preset=="silksong"?Visibility.Visible:Visibility.Collapsed;
        silkButton.IsEnabled=g!=null&&g.Live;
        liveDetails.IsEnabled=g!=null&&g.Live;
        LoadInfo(g);
        backup.IsEnabled=g!=null&&g.Live;
    }
    void UpdateGameIcon(){
        var img=(Image)body.FindName("GameIcon");
        img.Source=Icon;
        if(LibraryGame==null)return;
        img.ToolTip=LibraryGame.Name;
        img.Source=GameIcons.Find(LibraryGame)??Icon;
    }
    int infoRequest;
    static bool VisibleField(Game game,ProgressInfo.Detail row){
        return game.FieldsConfigured?(game.VisibleFields??new string[0]).Contains(row.FieldId):row.DefaultVisible;
    }
    static void ApplyLabels(Game owner,IEnumerable<ProgressInfo.Detail> rows){
        var aliases=owner.Aliases();
        foreach(var row in rows){
            string name;
            row.Alias=aliases.TryGetValue(row.FieldId,out name)?name:"";
        }
    }
    async void LoadInfo(Game slot){
        int request=++infoRequest;
        var owner=LibraryGame;
        var label=(TextBlock)body.FindName("InfoSlot");
        var list=(ListBox)body.FindName("InfoRows");
        list.ItemsSource=null;
        label.Text=slot==null?"请选择槽位":slot.SlotName+(slot.Live?"":" · 空槽位");
        if(slot==null||!slot.Live)return;
        try{
            var rows=await Task.Run(()=>ProgressInfo.All(slot,slot.Source));
            if(request!=infoRequest)return;
            var selected=rows.Where(r=>VisibleField(owner,r)).ToList();
            ApplyLabels(owner,selected);
            list.ItemsSource=selected;
            if(selected.Count==0)label.Text=slot.SlotName+" · 尚无可显示的字段";
        }catch(Exception ex){if(request==infoRequest)label.Text="读取失败 · "+ex.Message;}
    }
    void ShowDetails(bool snapshot,Window parent=null){
        Game game=Current;
        var entry=history.SelectedItem as BackupEntry;
        if(game==null || (snapshot && entry==null))return;
        string root=snapshot?Path.Combine(entry.Path,"data"):game.Source;
        var window=new Window{Owner=parent??this,Icon=Icon,Title=snapshot?"备份详情":"存档详情",Width=820,Height=600,MinWidth=460,MinHeight=350,
            WindowStartupLocation=WindowStartupLocation.CenterOwner,FontFamily=FontFamily,FontSize=14,Background=Background};
        var screen=new DockPanel{Margin=new Thickness(20)};
        window.Content=screen;
        var head=new StackPanel();DockPanel.SetDock(head,Dock.Top);screen.Children.Add(head);
        head.Children.Add(Heading(game.Name,22));
        if(snapshot)head.Children.Add(new TextBlock{Text=entry.Details+"  ·  "+entry.Caption});
        var label=new TextBlock{Text="正在读取存档…",Margin=new Thickness(0,8,0,4)};
        head.Children.Add(label);
        var search=new TextBox{Padding=new Thickness(8),Margin=new Thickness(0,0,0,10)};
        head.Children.Add(search);
        var owner=LibraryGame;
        List<ProgressInfo.Detail> choices=null;
        if(!snapshot){
            var apply=Button("应用到此游戏",true,()=>{
                if(choices==null)return;
                var ids=new HashSet<string>(owner.VisibleFields??new string[0]);
                foreach(var row in choices){if(row.Checked)ids.Add(row.FieldId);else ids.Remove(row.FieldId);}
                var aliases=owner.Aliases();
                foreach(var row in choices){
                    string alias=(row.Alias??"").Trim();
                    if(alias.Length==0||alias==row.Key)aliases.Remove(row.FieldId);
                    else aliases[row.FieldId]=alias;
                }
                var oldNames=owner.FieldNames;
                owner.FieldNames=aliases.Select(x=>new FieldAlias{Id=x.Key,Name=x.Value}).ToArray();
                var old=owner.VisibleFields;bool configured=owner.FieldsConfigured;
                owner.FieldsConfigured=true;owner.VisibleFields=ids.OrderBy(x=>x).ToArray();
                try{SaveConfig(games);}catch(Exception ex){owner.FieldNames=oldNames;owner.FieldsConfigured=configured;owner.VisibleFields=old;MessageBox.Show(window,ex.Message);return;}
                LoadInfo(Current);window.Close();
            });
            apply.HorizontalAlignment=HorizontalAlignment.Right;apply.Margin=new Thickness(0,12,0,0);
            DockPanel.SetDock(apply,Dock.Bottom);screen.Children.Add(apply);
        }
        var list=new DataGrid{IsReadOnly=true,AutoGenerateColumns=false,CanUserAddRows=false,HeadersVisibility=DataGridHeadersVisibility.Column,
            GridLinesVisibility=DataGridGridLinesVisibility.Horizontal,HorizontalGridLinesBrush=Brush("#EEF1F5"),
            Background=Brush("White"),BorderThickness=new Thickness(0),RowHeight=30,EnableRowVirtualization=true};
        if(!snapshot){
            var template=(DataTemplate)XamlReader.Parse("<DataTemplate xmlns='http://schemas.microsoft.com/winfx/2006/xaml/presentation'><CheckBox HorizontalAlignment='Center' VerticalAlignment='Center' IsChecked='{Binding Checked, Mode=TwoWay, UpdateSourceTrigger=PropertyChanged}'/></DataTemplate>");
            list.Columns.Add(new DataGridTemplateColumn{Header="显示",CellTemplate=template,Width=54});
        }
        list.Columns.Add(new DataGridTextColumn{Header="原始字段",Binding=new System.Windows.Data.Binding("Key"),Width=new DataGridLength(1.35,DataGridLengthUnitType.Star)});
        if(!snapshot){
            var editor=(DataTemplate)XamlReader.Parse("<DataTemplate xmlns='http://schemas.microsoft.com/winfx/2006/xaml/presentation'><TextBox AutomationProperties.Name='显示名称' MaxLength='100' Margin='2' Padding='4,1' BorderBrush='#CFD4DC' ToolTip='留空时使用原始字段名' Text='{Binding Alias, Mode=TwoWay, UpdateSourceTrigger=PropertyChanged}'/></DataTemplate>");
            list.Columns.Add(new DataGridTemplateColumn{Header="显示名称（可修改）",CellTemplate=editor,Width=new DataGridLength(1,DataGridLengthUnitType.Star)});
        }else list.Columns.Add(new DataGridTextColumn{Header="显示名称",Binding=new System.Windows.Data.Binding("DisplayName"),Width=new DataGridLength(1,DataGridLengthUnitType.Star)});
        list.Columns.Add(new DataGridTextColumn{Header="值",Binding=new System.Windows.Data.Binding("Value"),Width=new DataGridLength(1,DataGridLengthUnitType.Star)});
        screen.Children.Add(list);
        window.Loaded+=async (sender,args)=>{
            try{
                var rows=await Task.Run(()=>ProgressInfo.All(game,root));
                if(!window.IsVisible)return;
                ApplyLabels(owner,rows);
                choices=rows;
                foreach(var row in rows)row.Checked=VisibleField(owner,row);
                var view=new System.Windows.Data.ListCollectionView(rows);
                list.ItemsSource=view;
                Action filter=()=>{
                    string term=search.Text.Trim();
                    view.Filter=item=>{
                        var row=(ProgressInfo.Detail)item;
                        return row.DisplayName.IndexOf(term,StringComparison.OrdinalIgnoreCase)>=0||row.Key.IndexOf(term,StringComparison.OrdinalIgnoreCase)>=0||row.Value.IndexOf(term,StringComparison.OrdinalIgnoreCase)>=0;
                    };
                    label.Text="搜索字段或值  ·  "+view.Count+" / "+rows.Count+" 项";
                };
                search.TextChanged+=(s,e)=>filter();filter();search.Focus();
            }catch(Exception ex){label.Text="读取失败 · "+ex.Message;}
        };
        window.ShowDialog();
    }
    void NoteDialog(BackupEntry entry){
        var game=Current;
        if(game==null||busy)return;
        bool creating=entry==null;
        var dialog=new Window{Owner=this,Icon=Icon,Title=creating?"新建备份":"备份设置",Width=creating?440:500,
            SizeToContent=SizeToContent.Height,ResizeMode=ResizeMode.NoResize,WindowStartupLocation=WindowStartupLocation.CenterOwner,
            Background=Background,FontFamily=FontFamily,FontSize=FontSize};
        var panel=new StackPanel{Margin=new Thickness(24,10,24,20)};
        dialog.Content=panel;
        panel.Children.Add(Heading(creating?game.Name:"备份设置",22));
        if(!creating){
            var details=new StackPanel();
            details.Children.Add(new TextBlock{Text=game.Name,FontSize=16,FontWeight=FontWeights.SemiBold,TextWrapping=TextWrapping.Wrap});
            details.Children.Add(new TextBlock{Text=entry.Details+"  ·  "+entry.Kind,Foreground=Brush("#58677A"),Margin=new Thickness(0,6,0,12)});
            var tools=new WrapPanel();
            tools.Children.Add(Button("备份详情",false,()=>ShowDetails(true,dialog)));
            if(game.Preset=="silksong")tools.Children.Add(Button("备份清单",false,()=>ShowSilkChecklist(true,dialog)));
            tools.Children.Add(Button("打开文件夹",false,()=>{
                try{System.Diagnostics.Process.Start(entry.Path);}
                catch(Exception ex){MessageBox.Show(dialog,ex.Message);}
            }));
            details.Children.Add(tools);
            panel.Children.Add(new Border{Background=Brush("White"),CornerRadius=new CornerRadius(12),Padding=new Thickness(16),Child=details});
        }
        panel.Children.Add(Heading("进度备注（可选）",14));
        var input=new TextBox{Text=creating?"":entry.Note,MaxLength=240,TextWrapping=TextWrapping.Wrap,
            MinHeight=62,Padding=new Thickness(9),BorderBrush=Brush("#CCD4DE")};
        panel.Children.Add(input);
        input.Margin=new Thickness(0,0,0,18);
        var footer=new DockPanel();
        panel.Children.Add(footer);
        if(!creating){
            var remove=Button("删除备份",false,()=>ConfirmDelete(dialog,game,entry));
            remove.Foreground=Brush("#AA2C35");remove.Background=Brush("#FCE7E9");
            footer.Children.Add(remove);
        }
        var buttons=new StackPanel{Orientation=Orientation.Horizontal,HorizontalAlignment=HorizontalAlignment.Right};
        footer.Children.Add(buttons);
        var cancel=Button("取消",false,()=>dialog.DialogResult=false);
        cancel.IsCancel=true;buttons.Children.Add(cancel);
        var save=Button(creating?"创建备份":"保存备注",true,()=>dialog.DialogResult=true);
        save.IsDefault=true;buttons.Children.Add(save);
        dialog.ContentRendered+=(sender,args)=>{input.Focus();input.SelectAll();};
        timer.Stop();
        try{
            if(dialog.ShowDialog()!=true)return;
            string note=input.Text.Trim();
            if(creating){Run(game,null,false,note);return;}
            Saves.SetNote(entry.Path,note);
            Refresh();history.SelectedValue=entry.Path;history.ScrollIntoView(history.SelectedItem);
            status.Text=note.Length==0?"备注已清除":"备注已保存";
        }catch(Exception ex){status.Text="操作失败 · "+ex.Message;}
        finally{timer.Start();}
    }
    void ConfirmDelete(Window dialog,Game slot,BackupEntry entry){
        if(slot==null||entry==null||busy)return;
        busy=true;
        try{
            string message=slot.Name+"\n"+entry.Details+" · "+entry.Caption+"\n\n删除这份备份？";
            if(MessageBox.Show(dialog,message,"删除备份",MessageBoxButton.OKCancel,MessageBoxImage.Warning,MessageBoxResult.Cancel)!=MessageBoxResult.OK)return;
            Saves.DeleteSnapshot(slot,entry.Path);
            dialog.DialogResult=false;status.Text="备份已删除";Refresh();
        }catch(OperationCanceledException){status.Text="已取消删除";}
        catch(Exception ex){MessageBox.Show(dialog,ex.Message,"删除失败");}
        finally{busy=false;}
    }
    void SetRemoved(Game game,bool removed,Window dialog){
        game.Removed=removed;
        try{SaveConfig(games);}catch(Exception ex){game.Removed=!removed;MessageBox.Show(dialog,ex.Message);return;}
        if(removed)due.Remove(game);else Schedule(game);
        Bind(removed?null:game);
        dialog.Close();
        status.Text=game.Name+(removed?" · 已从列表移除":" · 已重新加入");
    }
    void ConfirmRestore(){
        var entry=history.SelectedItem as BackupEntry;var g=Current;
        if(entry==null||g==null)return;
        string message="将 "+g.Name+" 恢复到 "+entry.Date+" "+entry.Time+"（"+entry.Kind+"）。"+(entry.Note.Length==0?"":"\n备注："+entry.Note)+"\n\n请先退出游戏。现有进度会在替换前备份。";
        if(entry.Kind=="导入备份")message+="\n导入备份只替换其中包含的文件。";
        if(MessageBox.Show(this,message,"确认恢复存档",MessageBoxButton.OKCancel,MessageBoxImage.Question,MessageBoxResult.Cancel)==MessageBoxResult.OK)Run(g,entry.Path);
    }
    async void Run(Game g,string snapshot,bool automatic=false,string note=""){
        if(g==null||busy)return;
        if(snapshot==null&&!automatic)recoveryMode=false;
        busy=true;body.IsEnabled=false;status.Text=g.Name+" · 正在处理…";
        try{await Task.Run(()=>Saves.Run(g,snapshot,automatic,note));status.Text=g.Name+(snapshot==null?" · 备份完成":" · 已恢复");}
        catch(Exception ex){status.Text="操作失败 · "+ex.Message;}finally{if(automatic)Schedule(g);busy=false;body.IsEnabled=true;Scan(true);}
    }
    void ShowGuide(){
        var window=new Window{Title="使用教程",Owner=this,Icon=Icon,Width=540,Height=530,MinWidth=380,MinHeight=320,
            WindowStartupLocation=WindowStartupLocation.CenterOwner,Background=Background,FontFamily=FontFamily,FontSize=14};
        var panel=new StackPanel{Margin=new Thickness(24,10,24,20)};
        window.Content=new ScrollViewer{Content=panel,VerticalScrollBarVisibility=ScrollBarVisibility.Auto};
        Action<string,string> section=(title,text)=>{
            panel.Children.Add(Heading(title,17));
            panel.Children.Add(new TextBlock{Text=text,TextWrapping=TextWrapping.Wrap,LineHeight=23});
        };
        section("选择游戏与档案","先选游戏，再点左侧槽位。中间显示当前进度，右侧列出该槽位的备份。杀戮尖塔 2 的原版和 Mod 版请分别选择对应的游戏预设。");
        section("备份与回档","点击「新建备份」，可填写进度备注。回档前先退出游戏，再选中右侧记录并点击「恢复选中备份」。在「设置」里可调整自动备份间隔和恢复备份上限。");
        section("导入与恢复备份","将 ZIP、文件夹或存档文件拖入窗口，多个槽位时请先选择目标。点击列表左上角标题切换普通备份和恢复备份，超出上限后自动清理最早记录。");
        section("备份设置","双击备份或按 F2，修改备注、查看详情、打开文件夹或删除备份。丝之歌还可查看该版本的探索清单。");
        section("自定义信息","点击「选择显示字段」，勾选要看的字段，可修改显示名称，再点「应用到此游戏」。");
        section("添加其他游戏","单个文件或整个文件夹可设为一个槽位。多个独立存档可选多槽位模式，输入 *.sav 或 slot*，预览并勾选要管理的项目。");
        section("找不到存档时","先在游戏中保存一次。点击「设置」修改存档位置，再点「刷新」。杀戮尖塔 2 请选包含账号目录的 steam 文件夹，密教模拟器请选择 save.json。");
        window.ShowDialog();
    }
    void Edit(Game g){
        var w=new Window{Owner=this,Icon=Icon,Title=g==null?"添加游戏":"游戏设置",Width=560,MaxHeight=SystemParameters.WorkArea.Height,SizeToContent=SizeToContent.Height,ResizeMode=ResizeMode.CanResizeWithGrip,MinWidth=430,WindowStartupLocation=WindowStartupLocation.CenterOwner,Background=Background,FontFamily=FontFamily,FontSize=14};
        var shell=new DockPanel();w.Content=shell;
        var footer=new StackPanel{Orientation=Orientation.Horizontal,HorizontalAlignment=HorizontalAlignment.Right,Margin=new Thickness(24,14,16,16)};
        var bar=new Border{Child=footer,Background=Brush("White"),BorderBrush=Brush("#DFE2E7"),BorderThickness=new Thickness(0,1,0,0)};
        DockPanel.SetDock(bar,Dock.Bottom);shell.Children.Add(bar);
        var p=new StackPanel{Margin=new Thickness(24,6,24,22)};
        shell.Children.Add(new ScrollViewer{Content=p,VerticalScrollBarVisibility=ScrollBarVisibility.Auto});
        Func<Panel,string,string,TextBox> field=(parent,label,value)=>{
            var group=new StackPanel{Margin=new Thickness(0,14,0,0)};parent.Children.Add(group);
            group.Children.Add(new TextBlock{Text=label,FontWeight=FontWeights.SemiBold,Margin=new Thickness(0,0,0,6)});
            var t=new TextBox{Text=value,Padding=new Thickness(9,6,9,6),BorderThickness=new Thickness(0),Background=Brush("White")};
            group.Children.Add(new Border{Child=t,Background=Brush("White"),Padding=new Thickness(3),CornerRadius=new CornerRadius(8),BorderBrush=Brush("#CFD4DC"),BorderThickness=new Thickness(1)});
            return t;
        };
        if(g==null&&games.Any(x=>x.Removed)){
            p.Children.Add(Heading("重新加入已移除的游戏",14));
            var rowRemoved=new StackPanel{Orientation=Orientation.Horizontal};
            var removed=new ComboBox{Width=240,ItemsSource=games.Where(x=>x.Removed).ToList(),SelectedIndex=0};
            rowRemoved.Children.Add(removed);
            rowRemoved.Children.Add(Button("重新加入",false,()=>{var selected=removed.SelectedItem as Game;if(selected!=null)SetRemoved(selected,false,w);}));
            p.Children.Add(rowRemoved);
        }
        var name=field(p,"游戏或槽位名称",g==null?"":g.Name);
        var path=field(p,"存档位置",g==null?"":g.Source);
        System.Windows.Automation.AutomationProperties.SetName(path,"存档位置");
        var row=new StackPanel{Orientation=Orientation.Horizontal,Margin=new Thickness(0,7,0,0)};
        p.Children.Add(row);
        if(g==null || g.Preset==null || g.Folder)row.Children.Add(Button("选择文件夹",false,()=>{
            using(var d=new Forms.FolderBrowserDialog()){
                if(Directory.Exists(path.Text))d.SelectedPath=path.Text;
                if(d.ShowDialog()==Forms.DialogResult.OK)path.Text=d.SelectedPath;
            }
        }));
        if(g==null || g.Preset==null || !g.Folder)row.Children.Add(Button("选择文件",false,()=>{
            var d=new Microsoft.Win32.OpenFileDialog();
            if(File.Exists(path.Text))d.FileName=path.Text;
            if(d.ShowDialog(w)==true)path.Text=d.FileName;
        }));
        SlotSetup setup=null;
        if(g==null||g.Preset==null){setup=new SlotSetup(g,path);p.Children.Add(setup);}
        var options=new Grid();options.ColumnDefinitions.Add(new ColumnDefinition());options.ColumnDefinitions.Add(new ColumnDefinition());p.Children.Add(options);
        var left=new StackPanel{Margin=new Thickness(0,0,8,0)};var right=new StackPanel{Margin=new Thickness(8,0,0,0)};
        options.Children.Add(left);Grid.SetColumn(right,1);options.Children.Add(right);
        var recoveryLimit=field(left,"恢复备份上限",(g==null?5:g.RecoveryKeep).ToString());
        var mins=field(right,"自动备份间隔（分钟）",(g==null?0:g.Minutes).ToString());
        right.Children.Add(new TextBlock{Text="设为 0 可关闭自动备份",FontSize=12,Foreground=Brush("#646A73"),Margin=new Thickness(2,5,0,0)});
        if(g!=null){
            var remove=Button("移除游戏",false,()=>{
                if(MessageBox.Show(w,"从列表移除 "+g.Name+" 并停止其自动备份？已有备份和游戏进度会保留。","移除游戏",MessageBoxButton.OKCancel,MessageBoxImage.Question,MessageBoxResult.Cancel)==MessageBoxResult.OK)
                    SetRemoved(g,true,w);
            });
            remove.Foreground=Brush("#A33531");footer.Children.Add(remove);
        }
        var cancel=Button("取消",false,()=>w.Close());cancel.IsCancel=true;footer.Children.Add(cancel);
        footer.Children.Add(Button("保存",true,()=>{
            int m,r;
            if(!int.TryParse(recoveryLimit.Text,out r)||r<1){MessageBox.Show(w,"恢复备份至少保留一份。");return;}
            if(name.Text.Trim()==""||!int.TryParse(mins.Text,out m)||m<0||m>525600){
                MessageBox.Show(w,"请填写名称和有效间隔。");return;
            }
            string src=Environment.ExpandEnvironmentVariables(path.Text.Trim().Trim('"'));
            try{
                if(!Path.IsPathRooted(src)||Path.GetPathRoot(src).TrimEnd('\\').Length<2)throw new ArgumentException();
                if(src.Length>=2 && src[1]==':' && (src.Length<3 || (src[2]!='\\' && src[2]!='/')))throw new ArgumentException();
                src=Path.GetFullPath(src).TrimEnd('\\');
                if(src==Path.GetPathRoot(src).TrimEnd('\\'))throw new ArgumentException();
            }catch(Exception){MessageBox.Show(w,"请输入完整的存档文件或文件夹路径。");return;}
            if(g==null || !String.Equals(src,g.Source,StringComparison.OrdinalIgnoreCase)){
                bool valid=g==null||g.Preset==null?(Directory.Exists(src)||File.Exists(src)):g.Folder?Directory.Exists(src):File.Exists(src);
                if(!valid){MessageBox.Show(w,g==null?"找不到所选文件或文件夹。":g.Folder?"请选择存在的存档文件夹。":"请选择存在的存档文件。");return;}
            }
            string folder=g==null?name.Text.Trim():g.GameFolder;
            if(!ValidFolder(folder)||(g==null&&games.Any(x=>String.Equals(x.GameFolder,folder,StringComparison.OrdinalIgnoreCase)))){
                MessageBox.Show(w,"请输入可用且唯一的游戏目录名。");return;
            }
            var n=new Game{FieldNames=g==null?null:g.FieldNames,FieldsConfigured=g!=null&&g.FieldsConfigured,VisibleFields=g==null?null:g.VisibleFields,GameFolder=folder,Preset=g==null?null:g.Preset,Name=name.Text.Trim(),Source=src,Folder=Directory.Exists(src)?true:File.Exists(src)?false:g!=null&&g.Folder,Vault=Path.Combine(home,folder),RecoveryKeep=r,Minutes=m};
            if(Saves.Full(n.Vault).StartsWith(Saves.Full(src),StringComparison.OrdinalIgnoreCase)||Saves.Full(src).StartsWith(Saves.Full(home),StringComparison.OrdinalIgnoreCase)){MessageBox.Show(w,"请选择与程序数据和备份分开的存档位置。");return;}
            if(setup!=null){
                try{setup.Apply(n);}catch(ArgumentException ex){MessageBox.Show(w,ex.Message);return;}
                if(g!=null && !n.MultipleSlots && n.Folder!=g.Folder && !g.MultipleSlots && Slots.Read(g).Any(x=>Saves.History(x).Length>0)){
                    MessageBox.Show(w,"此槽位已有备份。文件和文件夹需要分别建立配置，以便正确恢复。");return;
                }
            }
            var updated=new List<Game>(games);if(g==null)updated.Add(n);else updated[updated.IndexOf(g)]=n;
            try{SaveConfig(updated);}catch(Exception ex){MessageBox.Show(w,ex.Message);return;}
            games=updated;Schedule(n);Bind(n);w.Close();
        }));w.ShowDialog();
    }
    [STAThread] public static void Main(){bool first;using(var mutex=new System.Threading.Mutex(true,"Local\\SavingControllerPortable",out first)){if(!first)return;try{new Application().Run(new AppWindow());}catch(Exception ex){MessageBox.Show(ex.Message,"SavingController");}}}
}
