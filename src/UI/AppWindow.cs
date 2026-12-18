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
    static string home=AppPaths.Backups;
    static string config=AppPaths.Games;
    List<Game> games=new List<Game>();
    ComboBox library=new ComboBox();ListBox history=new ListBox();TextBlock source=new TextBlock();
    Grid body;
    TextBlock count,empty;
    Button restore,backup,liveDetails;
    uint scannedSteam;
    bool busy;
    Dictionary<Game,DateTime> due=new Dictionary<Game,DateTime>();
    System.Windows.Threading.DispatcherTimer timer=new System.Windows.Threading.DispatcherTimer();
    internal static System.Windows.Media.Brush Brush(string s){return Appearance.Ink(s);}
    internal static Button Button(string title,bool primary,Action click){
        var b=new Button{Content=title,Padding=new Thickness(15,8,15,8),Margin=new Thickness(0,0,8,0),Cursor=System.Windows.Input.Cursors.Hand};
        b.SetResourceReference(Control.ForegroundProperty,primary?"PrimaryInk":"Theme263344");
        b.SetResourceReference(Control.BackgroundProperty,primary?"PrimaryFill":"SecondaryFill");
        b.SetResourceReference(Control.TemplateProperty,"ActionTemplate");
        b.Click+=(s,e)=>click();return b;
    }
    static TextBlock Heading(string s,int size){return new TextBlock{Text=s,FontSize=size,FontWeight=FontWeights.SemiBold,Margin=new Thickness(0,12,0,9)};}
    ListBox slotList;
    ComboBox deltaChapter;
    bool changingChapter;
    Game LibraryGame {get{return library.SelectedItem as Game;}}
    Game Current {get{return slotList.SelectedItem as Game;}}
    bool scanningSlots;
    void Scan(bool preserve,LibraryPosition position=null){
        var previous=preserve?Current:null;
        string vault=position==null?(previous==null?null:previous.Vault):position.Slot;
        bool keepRecovery=position==null?preserve&&recoveryMode:position.Recovery;
        scanningSlots=true;
        try{
            scannedSteam=Slots.ActiveSteam();
            var slots=LibraryGame==null?new List<Game>():Slots.Read(LibraryGame);

            if(LibraryGame!=null&&LibraryGame.Preset=="silksong"&&slots.Count==0)Log("检测到多个账号，请登录 Steam 后刷新");
            bool dr=LibraryGame!=null&&LibraryGame.Preset=="deltarune";
            deltaChapter.Visibility=dr?Visibility.Visible:Visibility.Collapsed;
            if(dr){
                int index=slots.FindIndex(x=>x.Vault==vault);
                int chapter=index<0?deltaChapter.SelectedIndex:index/3;
                if(chapter<0||chapter==5&&slots.Count==15){
                    var latest=slots.LastOrDefault(s=>s.Live);
                    chapter=latest==null?0:(latest.Number-1)/3;
                }
                changingChapter=true;
                try{
                    deltaChapter.ItemsSource=new[]{"第 1 章","第 2 章","第 3 章","第 4 章","第 5 章","旧版整目录"}.Take(slots.Count>15?6:5).ToArray();
                    deltaChapter.SelectedIndex=chapter;
                }finally{changingChapter=false;}
                slots=slots.Skip(chapter*3).Take(3).ToList();
            }
            slotList.ItemsSource=slots;
            slotList.SelectedItem=vault==null?null:slots.FirstOrDefault(x=>x.Vault==vault);
            if(Current==null&&LibraryGame!=null)slotList.SelectedItem=slots.FirstOrDefault(x=>x.Live)??slots.FirstOrDefault();
            recoveryMode=keepRecovery&&Current!=null&&Current.Vault==vault;
            ((TextBlock)body.FindName("SlotCount")).Text=slots.Count(x=>x.Live)+" / "+slots.Count;
        }catch(Exception ex){slotList.ItemsSource=null;recoveryMode=false;Log(ex.Message);}
        finally{scanningSlots=false;}
        Refresh();
        if(position!=null&&Current!=null&&Current.Vault==vault){
            slotList.ScrollIntoView(Current);
            var match=history.Items.Cast<BackupEntry>().FirstOrDefault(x=>x.Path==position.Backup);
            if(match!=null){history.SelectedItem=match;history.ScrollIntoView(match);}
        }
    }
    void InstallFrame(){
        System.Windows.Shell.WindowChrome.SetWindowChrome(this,new System.Windows.Shell.WindowChrome{
            CaptionHeight=58,ResizeBorderThickness=new Thickness(6),GlassFrameThickness=new Thickness(0),
            CornerRadius=new CornerRadius(16),UseAeroCaptionButtons=false
        });
        foreach(string name in new[]{"GlobalSettings","HelpButton","RefreshLibrary","WindowActions","HomeLink","GameTitle"})
            System.Windows.Shell.WindowChrome.SetIsHitTestVisibleInChrome((UIElement)body.FindName(name),true);
        var maximize=(Button)body.FindName("MaximizeWindow");
        ((Button)body.FindName("MinimizeWindow")).Click+=(s,e)=>SystemCommands.MinimizeWindow(this);
        ((Button)body.FindName("CloseWindow")).Click+=(s,e)=>Close();
        maximize.Click+=(s,e)=>{
            if(WindowState==WindowState.Maximized)SystemCommands.RestoreWindow(this);
            else SystemCommands.MaximizeWindow(this);
        };
        StateChanged+=(s,e)=>{
            bool big=WindowState==WindowState.Maximized;
            var label=big?"还原":"最大化";
            maximize.ToolTip=label;
            System.Windows.Automation.AutomationProperties.SetName(maximize,label);
            ((System.Windows.Shapes.Path)body.FindName("MaxGlyph")).Data=System.Windows.Media.Geometry.Parse(
                big?"M1,4 H9 V12 H1 Z M4,4 V1 H12 V9 H9":"M1,1 H11 V11 H1 Z");
        };
    }
    public AppWindow(){
        Appearance.Init();
        skipHome=File.Exists(StartupFile);defaults=CaptureVideo();
        using(var stream=typeof(AppWindow).Assembly.GetManifestResourceStream("AppIcon")){
            var decoder=new System.Windows.Media.Imaging.IconBitmapDecoder(stream,System.Windows.Media.Imaging.BitmapCreateOptions.None,System.Windows.Media.Imaging.BitmapCacheOption.OnLoad);
            Icon=decoder.Frames[decoder.Frames.Count-1];
        }
        Title="归线 Ariadne · 存档库";Width=Math.Min(1040,SystemParameters.WorkArea.Width);Height=670;MinWidth=790;MinHeight=530;WindowStartupLocation=WindowStartupLocation.CenterScreen;
        SetResourceReference(BackgroundProperty,"Page");SetResourceReference(ForegroundProperty,"Theme1D1D1F");SetResourceReference(FontFamilyProperty,"BodyFont");FontSize=16;
        using(var stream=typeof(AppWindow).Assembly.GetManifestResourceStream("LibraryLayout"))
            body=(Grid)XamlReader.Load(stream);
        Content=body;
        InstallFrame();
        ((Button)body.FindName("GlobalSettings")).Click+=(s,e)=>GlobalSettings();
        ((Button)body.FindName("HelpButton")).Click+=(s,e)=>ShowGuide();
        gamePreferences=(Border)body.FindName("GamePreferences");
        body.Children.Remove(gamePreferences);
        chooseGame=(Button)body.FindName("ChooseGame");
        body.Children.Remove(chooseGame);
        var titleButton=(Button)body.FindName("GameTitle");
        titleButton.Click+=(s,e)=>GamePicker(titleButton);
        library=(ComboBox)body.FindName("Library");history=(ListBox)body.FindName("History");
        source=(TextBlock)body.FindName("Source");InitLog();
        count=(TextBlock)body.FindName("Count");empty=(TextBlock)body.FindName("Empty");
        slotList=(ListBox)body.FindName("Slots");
        deltaChapter=(ComboBox)body.FindName("DeltaChapter");
        MapChrome.StylePicker(deltaChapter);
        deltaChapter.SelectionChanged+=(s,e)=>{if(!changingChapter&&deltaChapter.SelectedIndex>=0)Scan(false);};
        slotList.SelectionChanged+=(s,e)=>{
            if(scanningSlots)return;
            if(IsLoaded&&Current!=null&&slotList.IsKeyboardFocusWithin){
                Transitions.Before(this);Log(Current.Name+" · 已切换槽位");
            }
            recoveryMode=false;Refresh();
        };
        var gameActions=(WrapPanel)body.FindName("GameActions");
        chooseGame.Click+=(s,e)=>ListGames(true);
        gameActions.Children.Add(Button("打开存档目录",false,()=>{
            var game=LibraryGame;if(game==null)return;
            string path=game.Folder?game.Source:Path.GetDirectoryName(game.Source);
            if(!Directory.Exists(path)){MessageBox.Show(this,"尚未找到存档目录。");return;}
            try{System.Diagnostics.Process.Start(path);}catch(Exception ex){MessageBox.Show(this,ex.Message);}
        }));
        gameActions.Children.Add(Button("更改存档位置",false,()=>{if(LibraryGame!=null&&CanLeaveOptionPage())ChooseLocation(LibraryGame);}));
        source.MouseLeftButtonUp+=(s,e)=>{
            if(LibraryGame==null)return;
            try{Clipboard.SetText(LibraryGame.Source);source.ToolTip="已复制 · "+LibraryGame.Source;}
            catch(System.Runtime.InteropServices.ExternalException){MessageBox.Show(this,"剪贴板暂时不可用。");}
        };
        var actions=(StackPanel)body.FindName("Actions");
        restore=Button("恢复选中备份",false,ConfirmRestore);
        backup=Button("新建备份",true,()=>NoteDialog(null));
        backup.Margin=new Thickness(0);
        actions.Children.Add(restore);actions.Children.Add(backup);
        liveDetails=(Button)body.FindName("FieldsButton");liveDetails.Click+=(s,e)=>ShowDetails(false);
        var infoActions=(WrapPanel)body.FindName("LiveDetailsAction");
        silkButton=Button("探索清单",true,()=>{
            if(Explorer.Supports(LibraryGame)){
                var available=Explorer.Profiles(LibraryGame,slotList.Items.Cast<Game>().ToList());
                if(available.Count>0)Track(Explorer.Create(this,available,Current??available[0],null));
            }
            else ShowSilkChecklist(false);
        });
        infoActions.Children.Add(silkButton);
        foreach(var button in new[]{silkButton,restore,backup,liveDetails})button.FontSize=19;
        silkButton.Margin=new Thickness(0);
        InstallRefreshButton();
        foreach(Button b in gameActions.Children.OfType<Button>())b.FontSize=17;
        SetupLibraryActions(gameActions);
        history.SelectionChanged+=(sender,args)=>{if(history.IsKeyboardFocusWithin)Transitions.Before(this);restore.IsEnabled=history.SelectedItem!=null;};
        if(File.Exists(config))using(var f=File.OpenRead(config))games=(List<Game>)new XmlSerializer(typeof(List<Game>)).Deserialize(f);
        foreach(var game in games){
            if(!ValidFolder(game.GameFolder))throw new InvalidDataException("配置中的游戏目录名称无效。");
            game.Vault=Path.Combine(home,game.GameFolder);
        }
        Presets.Load(games,home);
        if(!File.Exists(config))SaveConfig(games);
        library.SelectionChanged+=(s,e)=>{
            if(e.RemovedItems.Count>0)CaptureLibrary(e.RemovedItems[0] as Game);
            LibraryPosition saved=null;
            if(LibraryGame!=null&&LibraryGame.GameFolder!=null)positions.TryGetValue(LibraryGame.GameFolder,out saved);
            if(IsLoaded&&LibraryGame!=null){
                Transitions.Before(this);Log(LibraryGame.Name+" · 已切换游戏");
            }
            if(LibraryGame!=null)LoadVideo(LibraryGame);
            UpdateGameIcon();Scan(false,saved);
        };var last=ReadSession();
        LoadPositions(last);
        Bind(games.FirstOrDefault(x=>x.GameFolder==last.Game&&!x.Removed)??games.FirstOrDefault());
        Resume(last);
        SetupLanding();ShowLanding(!SkipHome);InstallShortcuts();
        foreach(var g in games)Schedule(g);
        timer.Tick+=(s,e)=>{if(!busy&&IsEnabled&&LibraryGame!=null&&LibraryGame.Preset=="silksong"&&scannedSteam!=Slots.ActiveSteam())Scan(false);};
        timer.Interval=TimeSpan.FromSeconds(10);timer.Tick+=(s,e)=>{if(!busy){var g=games.FirstOrDefault(x=>!x.Removed && x.Minutes>0 && due.ContainsKey(x)&&due[x]<=DateTime.Now);if(g!=null && IsEnabled && IsActiveDialogClosed())Run(g,null,true);}};timer.Start();
        Closing+=(s,e)=>{if(busy||!CanLeaveOptionPage())e.Cancel=true;else Remember();};
    }
    bool IsActiveDialogClosed(){return settings==null&&OwnedWindows.Count==0;}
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
    void Schedule(Game g){BackupSchedule.Replace(due,null,g,DateTime.Now);}
    void Bind(Game g){
        var visible=games.Where(x=>!x.Removed&&!x.Hidden).ToList();
        library.ItemsSource=null;library.ItemsSource=visible;
        library.SelectedItem=visible.Contains(g)?g:visible.FirstOrDefault();if(LibraryGame==null){UpdateGameIcon();Refresh();}
        // Editing can replace the game object or remove it from the library.
        if(gamePreferences.Parent!=null){
            if(LibraryGame==null)GlobalSettings();else StorageOptions();
        }
    }
    void Refresh(){
        var g=LibraryGame;
        deleteCustom.Visibility=g!=null&&String.IsNullOrEmpty(g.Preset)?Visibility.Visible:Visibility.Collapsed;
        string location=g==null?"":g.Source??"";
        source.Text=location.Length<=40?location:location.Substring(0,14)+"…"+location.Substring(location.Length-24);
        source.ToolTip=location+"  ·  单击复制";
        g=Current;
        switchList.Content=g==null?"槽位备份":g.SlotName+(recoveryMode?" · 恢复备份":" · 备份");
        empty.Text=g==null?"先选择左侧槽位":g.Live?"暂无备份，点击「新建备份」保存进度。":"此槽位暂无备份";

        switchList.IsEnabled=g!=null;
        switchList.ToolTip=recoveryMode?"点击查看普通备份":"点击查看回档前自动保存的恢复备份";
        if(g!=null)empty.Text=recoveryMode?"回档前自动保存的进度会显示在这里":"拖入存档文件、文件夹或 ZIP 导入备份";
        if(g!=null&&g.Preset==StardewFarms.Preset&&!recoveryMode)empty.Text="点击「新建备份」保存当前农场的完整存档。";
        if(VanillaSlots.Supports(g)&&!recoveryMode)empty.Text="点击「新建备份」保存此槽位的原版主档。";
        empty.TextWrapping=TextWrapping.Wrap;
        try{history.ItemsSource=g==null?null:Saves.History(g).Where(p=>Saves.IsRecovery(p)==recoveryMode).Select(p=>BackupEntry.TimelineRow(g,p)).ToList();}
        catch(Exception ex){history.ItemsSource=null;Log(ex.Message);}
        history.SelectedIndex=0;
        count.Text=history.Items.Count+(recoveryMode&&g!=null?" / "+g.RecoveryKeep:" 份");
        empty.Visibility=history.Items.Count==0?Visibility.Visible:Visibility.Collapsed;
        restore.IsEnabled=history.SelectedItem!=null;
        bool noita=LibraryGame!=null&&LibraryGame.Preset=="noita";
        bool hallownest=LibraryGame!=null&&LibraryGame.Preset==VanillaSlots.HollowKnight;
        silkButton.Content="探索清单";
        silkButton.Visibility=hallownest||Explorer.Supports(LibraryGame)||LibraryGame!=null&&LibraryGame.Preset=="silksong"?Visibility.Visible:Visibility.Collapsed;
        silkButton.IsEnabled=g!=null&&(g.Live||noita)||LibraryGame!=null&&LibraryGame.Preset==VanillaSlots.Celeste&&Explorer.Profiles(LibraryGame,new List<Game>()).Count>0;
        liveDetails.IsEnabled=g!=null&&g.Live||slotList.Items.Cast<Game>().Any(x=>x.Live);
        LoadInfo(g);
        backup.IsEnabled=g!=null&&g.Live;
    }
    void UpdateGameIcon(){
        var title=(TextBlock)body.FindName("GameName");
        title.Text=LibraryGame==null?"切换游戏":LibraryGame.Name;
        ((TextBlock)body.FindName("PrefName")).Text=LibraryGame==null?"暂无可见游戏":LibraryGame.Name;
        var brand=(Image)body.FindName("Brand");
        brand.Source=Icon;
        var img=(Image)body.FindName("GameIcon");
        img.Source=Icon;
        if(LibraryGame==null)return;
        img.ToolTip=LibraryGame.Name;
        brand.Source=img.Source=GameIcons.Find(LibraryGame)??Icon;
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
    void LoadInfo(Game slot){
        int request=++infoRequest;
        var owner=LibraryGame;
        var label=(TextBlock)body.FindName("InfoSlot");
        var list=(ListBox)body.FindName("InfoRows");
        list.ItemsSource=null;
        label.Text=slot==null?"请选择槽位":slot.SlotName+(slot.Live?"":" · 空槽位");
        if(slot==null||!slot.Live)return;
        // Selection can change during construction, before Application.Run installs
        // the WPF synchronization context. Coalesce startup requests on the UI queue.
        Dispatcher.BeginInvoke(System.Windows.Threading.DispatcherPriority.Background,new Action(()=>{
            if(request!=infoRequest||!IsLoaded)return;
            Task.Run(()=>{
                List<ProgressInfo.Detail> rows=null;
                string failure=null;
                try{rows=ProgressInfo.All(slot,slot.Source);}
                catch(Exception ex){failure=ex.Message;}
                if(Dispatcher.HasShutdownStarted)return;
                Dispatcher.BeginInvoke(new Action(()=>{
                    if(request!=infoRequest||!IsLoaded)return;
                    if(failure!=null){label.Text="读取失败 · "+failure;return;}
                    try{
                        var selected=rows.Where(r=>VisibleField(owner,r)).ToList();
                        ApplyLabels(owner,selected);
                        list.ItemsSource=selected;
                        if(selected.Count==0)label.Text=slot.SlotName+" · 尚无可显示的字段";
                    }catch(Exception ex){label.Text="读取失败 · "+ex.Message;}
                }));
            });
        }));
    }
    void ShowDetails(bool snapshot,Window parent=null){
        Game game=Current;
        if(!snapshot&&(game==null||!game.Live))game=slotList.Items.Cast<Game>().FirstOrDefault(x=>x.Live);
        var entry=history.SelectedItem as BackupEntry;
        if(game==null || (snapshot && entry==null))return;
        string root=snapshot?Path.Combine(entry.Path,"data"):game.Source;
        var window=new Window{Owner=parent??this,Icon=Icon,Title=snapshot?"备份详情":"存档详情",Width=820,Height=600,MinWidth=460,MinHeight=350,
            WindowStartupLocation=WindowStartupLocation.CenterOwner,FontFamily=FontFamily,FontSize=16,Background=Background};
        var screen=new DockPanel{Margin=new Thickness(20)};
        window.Content=screen;
        var head=new StackPanel();DockPanel.SetDock(head,Dock.Top);screen.Children.Add(head);
        head.Children.Add(Heading(game.Name,22));
        if(snapshot)head.Children.Add(new TextBlock{Text=entry.Details+"  ·  "+entry.Caption});
        window.Foreground=Foreground;
        var bar=new DockPanel{Margin=new Thickness(0,16,0,14)};
        var label=new TextBlock{Text="读取中…",Foreground=Brush("#58677A"),VerticalAlignment=VerticalAlignment.Center,Margin=new Thickness(16,0,0,0)};
        DockPanel.SetDock(label,Dock.Right);bar.Children.Add(label);
        var search=new TextBox{Padding=new Thickness(10,7,10,7),BorderThickness=new Thickness(0),Foreground=Foreground,Background=System.Windows.Media.Brushes.Transparent};
        var input=new Grid();
        input.Children.Add(search);
        var hint=new TextBlock{Text="搜索字段、原名或值",VerticalAlignment=VerticalAlignment.Center,Margin=new Thickness(12,0,0,0),IsHitTestVisible=false,Opacity=.65};
        input.Children.Add(hint);
        search.TextChanged+=(s,e)=>hint.Visibility=search.Text.Length==0?Visibility.Visible:Visibility.Collapsed;
        bar.Children.Add(new Border{Child=input,Background=Brush("#FFFFFF"),BorderBrush=Brush("#CAD3DE"),BorderThickness=new Thickness(1),CornerRadius=new CornerRadius(7)});
        head.Children.Add(bar);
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
            Background=Brush("#FFFFFF"),BorderThickness=new Thickness(0),RowHeight=36,EnableRowVirtualization=true,RowBackground=Brush("#FFFFFF"),Foreground=Foreground};
        var header=new Style(typeof(System.Windows.Controls.Primitives.DataGridColumnHeader));
        header.Setters.Add(new Setter(Control.BackgroundProperty,Brush("#E8EBF0")));
        header.Setters.Add(new Setter(Control.ForegroundProperty,Foreground));
        header.Setters.Add(new Setter(Control.PaddingProperty,new Thickness(12,9,12,9)));
        header.Setters.Add(new Setter(Control.BorderThicknessProperty,new Thickness(0)));
        list.ColumnHeaderStyle=header;
        var scrollStyle=body.TryFindResource(typeof(System.Windows.Controls.Primitives.ScrollBar));
        if(scrollStyle!=null)list.Resources[typeof(System.Windows.Controls.Primitives.ScrollBar)]=scrollStyle;
        Func<string,string,DataGridTextColumn> column=(name,key)=>{
            var style=new Style(typeof(TextBlock));
            style.Setters.Add(new Setter(FrameworkElement.MarginProperty,new Thickness(10,0,10,0)));
            style.Setters.Add(new Setter(FrameworkElement.VerticalAlignmentProperty,VerticalAlignment.Center));
            style.Setters.Add(new Setter(TextBlock.TextTrimmingProperty,TextTrimming.CharacterEllipsis));
            style.Setters.Add(new Setter(FrameworkElement.ToolTipProperty,new System.Windows.Data.Binding(key=="DisplayName"?"Key":key)));
            return new DataGridTextColumn{Header=name,ElementStyle=style,Binding=new System.Windows.Data.Binding(key),Width=new DataGridLength(1,DataGridLengthUnitType.Star)};
        };
        if(!snapshot){
            var template=(DataTemplate)XamlReader.Parse("<DataTemplate xmlns='http://schemas.microsoft.com/winfx/2006/xaml/presentation'><CheckBox HorizontalAlignment='Center' VerticalAlignment='Center' IsChecked='{Binding Checked, Mode=TwoWay, UpdateSourceTrigger=PropertyChanged}'/></DataTemplate>");
            list.Columns.Add(new DataGridTemplateColumn{Header="显示",CellTemplate=template,Width=54});
        }
        list.Columns.Add(column(snapshot?"字段":"原始字段",snapshot?"DisplayName":"Key"));
        if(!snapshot){
            var editor=(DataTemplate)XamlReader.Parse("<DataTemplate xmlns='http://schemas.microsoft.com/winfx/2006/xaml/presentation'><TextBox AutomationProperties.Name='显示名称' MaxLength='100' Margin='2' Padding='4,1' BorderBrush='#CFD4DC' ToolTip='留空时使用原始字段名' Text='{Binding Alias, Mode=TwoWay, UpdateSourceTrigger=PropertyChanged}'/></DataTemplate>");
            list.Columns.Add(new DataGridTemplateColumn{Header="显示名称（可修改）",CellTemplate=editor,Width=new DataGridLength(1,DataGridLengthUnitType.Star)});
        }
        list.Columns.Add(column("值","Value"));
        screen.Children.Add(list);
        window.Loaded+=async (sender,args)=>{
            try{
                var rows=await Task.Run(()=>snapshot?SnapshotData.Read(entry.Path,path=>ProgressInfo.All(game,Path.Combine(path,"data"))):ProgressInfo.All(game,root));
                if(snapshot)foreach(var row in rows)if(row.Key=="读取位置")row.Value=File.Exists(root+".zip")?root+".zip":root;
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
                    label.Text=term.Length==0?rows.Count.ToString("N0")+" 项":view.Count+" / "+rows.Count+" 项";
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
            details.Children.Add(new TextBlock{Text=game.Name,FontSize=18,FontWeight=FontWeights.SemiBold,TextWrapping=TextWrapping.Wrap});
            details.Children.Add(new TextBlock{Text=entry.Details+"  ·  "+entry.Kind,Foreground=Brush("#58677A"),Margin=new Thickness(0,6,0,0)});
            var tools=new WrapPanel();
            tools.Children.Add(Button("备份详情",false,()=>ShowDetails(true,dialog)));
            if(Explorer.Supports(game))tools.Children.Add(Button("备份清单",false,()=>Track(Explorer.Create(this,slotList.Items.Cast<Game>().ToList(),game,entry.Path))));
            if(game.Preset=="noita")tools.Children.Add(Button("备份地图",false,()=>Track(new NoitaMap(this,game,entry))));
            if(game.Preset=="silksong"||game.Preset==VanillaSlots.HollowKnight)tools.Children.Add(Button("备份清单",false,()=>ShowSilkChecklist(true,dialog)));
            bool asFiles=LibraryGame.ExportAsFiles;
            var portable=Button("导出备份",false,async ()=>{
                string directory;
                using(var picker=new Forms.FolderBrowserDialog()){
                    picker.Description=asFiles?"选择导出目录，将新建存档文件夹":"选择导出目录，将生成独立 ZIP 文件";
                    if(picker.ShowDialog()!=Forms.DialogResult.OK)return;
                    directory=picker.SelectedPath;
                }
                busy=true;dialog.IsEnabled=false;
                try{
                    string result=await Task.Run(()=>BackupExport.Write(game,entry.Path,directory,asFiles));
                    MessageBox.Show(dialog,"备份已导出至"+Environment.NewLine+result,"导出完成");
                }catch(Exception ex){MessageBox.Show(dialog,ex.Message,"导出失败");}
                finally{busy=false;dialog.IsEnabled=true;}
            });
            portable.ToolTip="导出格式 · "+(asFiles?"源文件":"ZIP")+"（设置 → 储存）";
            tools.Children.Add(portable);
            if(ChunkSnapshot.Present(entry.Path)){
                var export=Button("库内另存 ZIP",false,async ()=>{
                    dialog.IsEnabled=false;
                    busy=true;
                    try{
                        string path=await Task.Run(()=>Saves.ExportZip(game,entry.Path));
                        Scan(true);
                        MessageBox.Show(dialog,"已在当前槽位创建独立 ZIP 备份。"+Environment.NewLine+path,"导出完成");
                    }catch(Exception ex){MessageBox.Show(dialog,ex.Message,"导出失败");}
                    finally{busy=false;dialog.IsEnabled=true;}
                });
                export.ToolTip="在当前槽位生成无需共享数据块即可恢复的副本";
                tools.Children.Add(export);
            }
            tools.Children.Add(Button("打开文件夹",false,()=>{
                try{System.Diagnostics.Process.Start(entry.Path);}
                catch(Exception ex){MessageBox.Show(dialog,ex.Message);}
            }));
            panel.Children.Add(new Border{Background=Brush("#FFFFFF"),CornerRadius=new CornerRadius(12),Padding=new Thickness(16),Child=details});
            tools.Margin=new Thickness(0,10,0,0);
            tools.HorizontalAlignment=HorizontalAlignment.Center;
            panel.Children.Add(tools);
        }
        panel.Children.Add(Heading("进度备注（可选）",14));
        var input=new TextBox{Text=creating?"":entry.Note,MaxLength=240,TextWrapping=TextWrapping.Wrap,
            MinHeight=62,Padding=new Thickness(9),BorderBrush=Brush("#CCD4DE")};
        input.BorderThickness=new Thickness(0);input.FocusVisualStyle=null;
        input.Foreground=Brush("#1D1D1F");input.Background=System.Windows.Media.Brushes.Transparent;
        input.CaretBrush=Brush("#1D1D1F");
        var noteFrame=new Border{Child=input,Padding=new Thickness(3),Margin=new Thickness(0,0,0,18),
            CornerRadius=new CornerRadius(9),BorderThickness=new Thickness(1),BorderBrush=Brush("#CCD4DE"),Background=Brush("#FFFFFF")};
        input.GotKeyboardFocus+=(s,e)=>noteFrame.BorderBrush=Brush("#83A9DC");
        input.LostKeyboardFocus+=(s,e)=>noteFrame.BorderBrush=Brush("#CCD4DE");
        panel.Children.Add(noteFrame);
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
            Log(note.Length==0?"备注已清除":"备注已保存");
        }catch(Exception ex){Log("操作失败 · "+ex.Message);}
        finally{timer.Start();}
    }
    void ConfirmDelete(Window dialog,Game slot,BackupEntry entry){
        if(slot==null||entry==null||busy)return;
        busy=true;
        try{
            string message=slot.Name+"\n"+entry.Details+" · "+entry.Caption+"\n\n删除这份备份？";
            if(MessageBox.Show(dialog,message,"删除备份",MessageBoxButton.OKCancel,MessageBoxImage.Warning,MessageBoxResult.Cancel)!=MessageBoxResult.OK)return;
            Saves.DeleteSnapshot(slot,entry.Path);
            dialog.DialogResult=false;Log("备份已删除");Refresh();
        }catch(OperationCanceledException){Log("已取消删除");}
        catch(Exception ex){MessageBox.Show(dialog,ex.Message,"删除失败");}
        finally{busy=false;}
    }
    void SetRemoved(Game game,bool removed,Window dialog){
        game.Removed=removed;
        try{SaveConfig(games);}catch(Exception ex){game.Removed=!removed;MessageBox.Show(dialog,ex.Message);return;}
        if(removed)due.Remove(game);else Schedule(game);
        Bind(removed?null:game);
        dialog.Close();
        Log(game.Name+(removed?" · 已从列表移除":" · 已重新加入"));
    }
    bool ConfirmReplacement(string message){
        var confirm=new Window{Title="确认恢复存档",Owner=this,Icon=Icon,Width=462,SizeToContent=SizeToContent.Height,
            FontFamily=FontFamily,FontSize=17,Foreground=Foreground,Background=Background,ShowInTaskbar=false,
            WindowStartupLocation=WindowStartupLocation.CenterOwner,ResizeMode=ResizeMode.NoResize};
        var panel=new StackPanel{Margin=new Thickness(24,20,24,22)};
        confirm.Content=panel;
        panel.Children.Add(new TextBlock{Text="恢复此备份？",FontSize=24,FontWeight=FontWeights.SemiBold});
        panel.Children.Add(new TextBlock{Text=message,TextWrapping=TextWrapping.Wrap,LineHeight=24,Margin=new Thickness(0,16,0,20)});
        var line=new StackPanel{Orientation=Orientation.Horizontal,HorizontalAlignment=HorizontalAlignment.Right};
        var cancel=Button("取消",false,()=>confirm.DialogResult=false);cancel.IsCancel=true;
        var accept=Button("确认恢复",true,()=>confirm.DialogResult=true);
        accept.SetResourceReference(Control.TemplateProperty,"DayButton");
        accept.Background=new System.Windows.Media.SolidColorBrush(System.Windows.Media.Color.FromRgb(255,187,94));
        accept.Foreground=System.Windows.Media.Brushes.Black;
        accept.FontWeight=FontWeights.Bold;
        accept.Margin=new Thickness(8,0,0,0);
        line.Children.Add(cancel);line.Children.Add(accept);
        panel.Children.Add(line);
        confirm.Loaded+=(s,e)=>cancel.Focus();
        return confirm.ShowDialog()==true;
    }
    void ConfirmRestore(){
        var entry=history.SelectedItem as BackupEntry;var g=Current;
        if(entry==null||g==null)return;
        string message="将 "+g.Name+" 恢复到 "+entry.Date+" "+entry.Time+"（"+entry.Kind+"）。"+(entry.Note.Length==0?"":"\n备注："+entry.Note)+"\n\n请先退出游戏。现有进度会在替换前备份。";
        if(entry.Kind=="导入备份")message+="\n导入备份只替换其中包含的文件。";
        if(g.Preset=="deltarune")message+=g.Number==0?"\n旧版整目录备份会替换全部章节、槽位和共享文件。":"\n仅恢复本槽位文件。其他槽位和共享文件保持不变。";
        if(ConfirmReplacement(message))Run(g,entry.Path);
    }
    async void Run(Game g,string snapshot,bool automatic=false,string note=""){
        if(g==null||busy)return;
        if(!automatic&&g.Preset=="silksong"&&scannedSteam!=Slots.ActiveSteam()){
            Scan(false);Log("Steam 账号已切换，请重新选择槽位");return;
        }
        if(snapshot==null&&!automatic)recoveryMode=false;
        busy=true;body.IsEnabled=false;Log(g.Name+(snapshot==null?" · 正在备份…":" · 正在恢复备份…"));
        try{await Task.Run(()=>Saves.Run(g,snapshot,automatic,note));Log(g.Name+(snapshot==null?" · 备份完成":" · 已恢复"));}
        catch(Exception ex){Log("操作失败 · "+ex.Message);}finally{if(automatic)Schedule(g);busy=false;body.IsEnabled=true;Scan(true);}
    }
    void ShowGuide(){
        var window=new Window{Title="使用教程",Owner=this,Icon=Icon,Width=540,Height=530,MinWidth=380,MinHeight=320,
            WindowStartupLocation=WindowStartupLocation.CenterOwner,Background=Background,FontFamily=FontFamily,FontSize=16};
        var panel=new StackPanel{Margin=new Thickness(24,10,24,20)};
        window.Content=new ScrollViewer{Content=panel,VerticalScrollBarVisibility=ScrollBarVisibility.Auto};
        Action<string,string> section=(title,text)=>{
            panel.Children.Add(Heading(title,17));
            panel.Children.Add(new TextBlock{Text=text,TextWrapping=TextWrapping.Wrap,LineHeight=23});
        };
        section("选择游戏与档案","先选游戏，再点左侧槽位。中间显示当前进度，右侧列出该槽位的备份。杀戮尖塔 2 的原版和 Mod 版请分别选择对应的游戏预设。");
        section("备份与回档","点击「新建备份」，可填写进度备注。回档前先退出游戏，再选中右侧记录并点击「恢复选中备份」。在「设置」的「储存」里调整自动备份间隔和恢复前备份上限。");
        section("导入与恢复备份","将 ZIP、文件夹或存档文件拖入窗口，多个槽位时请先选择目标。点击列表左上角标题切换普通备份和恢复备份，超出上限后自动清理最早记录。");
        section("备份设置","双击备份或按 F2，修改备注、查看详情、导出备份、打开文件夹或删除备份。支持探索清单的游戏还可查看该版本的进度。");
        section("自定义信息","点击「存档信息」右侧的字段图标，勾选要看的字段，可修改显示名称，再点「应用到此游戏」。");
        section("添加其他游戏","单个文件或整个文件夹可设为一个槽位。多个独立存档可选多槽位模式，输入 *.sav 或 slot*，预览并勾选要管理的项目。");
        section("找不到存档时","先在游戏中保存一次。在「设置 → 储存」更改存档位置，再点击问号右侧的刷新图标。杀戮尖塔 2 请选包含账号目录的 steam 文件夹，密教模拟器请选择 save.json。");
        window.ShowDialog();
    }
    void ChooseLocation(Game g){
        if(g.Folder){
            using(var picker=new Forms.FolderBrowserDialog()){
                if(Directory.Exists(g.Source))picker.SelectedPath=g.Source;
                if(picker.ShowDialog()==Forms.DialogResult.OK)Edit(g,picker.SelectedPath);
            }
        }else{
            var picker=new Microsoft.Win32.OpenFileDialog{FileName=g.Source};
            if(picker.ShowDialog(this)==true)Edit(g,picker.FileName);
        }
    }
    void Edit(Game g,string location=null){
        var w=new Window{Owner=this,Icon=Icon,Title=g==null?"添加游戏":"游戏设置",Width=560,MaxHeight=SystemParameters.WorkArea.Height,SizeToContent=SizeToContent.Height,ResizeMode=ResizeMode.CanResizeWithGrip,MinWidth=430,WindowStartupLocation=WindowStartupLocation.CenterOwner,Background=Background,FontFamily=FontFamily,FontSize=16};
        var shell=new DockPanel();w.Content=shell;
        var footer=new StackPanel{Orientation=Orientation.Horizontal,HorizontalAlignment=HorizontalAlignment.Right,Margin=new Thickness(24,14,16,16)};
        var bar=new Border{Child=footer,Background=Brush("#FFFFFF"),BorderBrush=Brush("#DFE2E7"),BorderThickness=new Thickness(0,1,0,0)};
        DockPanel.SetDock(bar,Dock.Bottom);shell.Children.Add(bar);
        var p=new StackPanel{Margin=new Thickness(24,6,24,22)};
        shell.Children.Add(new ScrollViewer{Content=p,VerticalScrollBarVisibility=ScrollBarVisibility.Auto});
        Func<Panel,string,string,TextBox> field=(parent,label,value)=>{
            var group=new StackPanel{Margin=new Thickness(0,14,0,0)};parent.Children.Add(group);
            group.Children.Add(new TextBlock{Text=label,FontWeight=FontWeights.SemiBold,Margin=new Thickness(0,0,0,6)});
            var t=new TextBox{Text=value,Padding=new Thickness(9,6,9,6),BorderThickness=new Thickness(0),Background=Brush("#FFFFFF")};
            group.Children.Add(new Border{Child=t,Background=Brush("#FFFFFF"),Padding=new Thickness(3),CornerRadius=new CornerRadius(8),BorderBrush=Brush("#CFD4DC"),BorderThickness=new Thickness(1)});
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
        var path=field(p,"存档位置",location??(g==null?"":g.Source));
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
        if(g!=null){
            var remove=Button("移除游戏",false,()=>{
                if(MessageBox.Show(w,"从列表移除 "+g.Name+" 并停止其自动备份？已有备份和游戏进度会保留。","移除游戏",MessageBoxButton.OKCancel,MessageBoxImage.Question,MessageBoxResult.Cancel)==MessageBoxResult.OK)
                    SetRemoved(g,true,w);
            });
            remove.Foreground=Brush("#A33531");footer.Children.Add(remove);
        }
        var cancel=Button("取消",false,()=>w.Close());cancel.IsCancel=true;footer.Children.Add(cancel);
        footer.Children.Add(Button("保存",true,()=>{
            if(name.Text.Trim()==""){MessageBox.Show(w,"请填写游戏名称。");return;}
            string src=Environment.ExpandEnvironmentVariables(path.Text.Trim().Trim('"'));
            try{
                if(!Path.IsPathRooted(src)||Path.GetPathRoot(src).TrimEnd('\\').Length<2)throw new ArgumentException();
                if(src.Length>=2 && src[1]==':' && (src.Length<3 || (src[2]!='\\' && src[2]!='/')))throw new ArgumentException();
                src=Path.GetFullPath(src).TrimEnd('\\');
                if(src==Path.GetPathRoot(src).TrimEnd('\\'))throw new ArgumentException();
            }catch(Exception){MessageBox.Show(w,"请输入完整的存档文件或文件夹路径。");return;}
            if(VanillaSlots.Supports(g)){
                try{
                    if(!VanillaSlots.LocalRoot(src,g.Preset)){MessageBox.Show(w,g.Preset==VanillaSlots.Celeste?@"请选择本机 steamapps\common\Celeste\Saves 目录。":@"请选择本机 Team Cherry\Hollow Knight 目录。");return;}
                }catch(Exception ex){MessageBox.Show(w,ex.Message);return;}
            }
            if(g==null || !String.Equals(src,g.Source,StringComparison.OrdinalIgnoreCase)){
                bool valid=g==null||g.Preset==null?(Directory.Exists(src)||File.Exists(src)):g.Folder?Directory.Exists(src):File.Exists(src);
                if(!valid){MessageBox.Show(w,g==null?"找不到所选文件或文件夹。":g.Folder?"请选择存在的存档文件夹。":"请选择存在的存档文件。");return;}
            }
            string folder=g==null?name.Text.Trim():g.GameFolder;
            if(!ValidFolder(folder)||(g==null&&games.Any(x=>String.Equals(x.GameFolder,folder,StringComparison.OrdinalIgnoreCase)))){
                MessageBox.Show(w,"请输入可用且唯一的游戏目录名。");return;
            }
            var n=new Game{FieldNames=g==null?null:g.FieldNames,FieldsConfigured=g!=null&&g.FieldsConfigured,VisibleFields=g==null?null:g.VisibleFields,GameFolder=folder,Preset=g==null?null:g.Preset,Name=name.Text.Trim(),Source=src,Folder=Directory.Exists(src)?true:File.Exists(src)?false:g!=null&&g.Folder,Vault=Path.Combine(home,folder),Format=g==null?BackupFormat.Original:g.Format,ExportAsFiles=g!=null&&g.ExportAsFiles,RecoveryKeep=g==null?5:g.RecoveryKeep,Minutes=g==null?0:g.Minutes,Hidden=g!=null&&g.Hidden,Video=g==null?null:g.Video};
            if(Saves.Full(n.Vault).StartsWith(Saves.Full(src),StringComparison.OrdinalIgnoreCase)||Saves.Full(src).StartsWith(Saves.Full(home),StringComparison.OrdinalIgnoreCase)){MessageBox.Show(w,"请选择与程序数据和备份分开的存档位置。");return;}
            if(setup!=null){
                try{setup.Apply(n);}catch(ArgumentException ex){MessageBox.Show(w,ex.Message);return;}
                if(g!=null && !n.MultipleSlots && n.Folder!=g.Folder && !g.MultipleSlots && Slots.Read(g).Any(x=>Saves.History(x).Length>0)){
                    MessageBox.Show(w,"此槽位已有备份。文件和文件夹需要分别建立配置，以便正确恢复。");return;
                }
            }
            var updated=new List<Game>(games);if(g==null)updated.Add(n);else updated[updated.IndexOf(g)]=n;
            try{SaveConfig(updated);}catch(Exception ex){MessageBox.Show(w,ex.Message);return;}
            games=updated;BackupSchedule.Replace(due,g,n,DateTime.Now);Bind(n);w.Close();
        }));w.ShowDialog();
    }
    [STAThread] public static void Main(){bool first;using(var mutex=new System.Threading.Mutex(true,"Local\\SavingControllerPortable",out first)){if(!first)return;try{new Application().Run(new AppWindow());}catch(Exception ex){MessageBox.Show(ex.Message,"SavingController");}}}
}
