using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using System.Web.Script.Serialization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Markup;
using System.Windows.Media;
using System.Windows.Input;

internal sealed class WandLibrary:Window {
    sealed class Entry {
        public WandConfig Wand;
        public FileInfo File;
        public ImageSource Icon {get{return OtherChecklists.noitaArt.Value.Get(Wand.Sprite);}}
        public string Name {get{return Wand.Name;}}
        public string Summary {get{return "容量 "+Wand.Slots+"   法力 "+Wand.MaxMana;}}
        internal bool Matches(string q){
            return (Name+" "+String.Join(" ",Wand.Cards.Select(c=>c.Name+" "+c.Id))).IndexOf(q,StringComparison.OrdinalIgnoreCase)>=0;
        }
    }
    readonly Grid root;
    readonly ListBox list;
    readonly TextBox search,edit;
    readonly List<Entry> entries=new List<Entry>();
    readonly JavaScriptSerializer json=new JavaScriptSerializer();
    T Part<T>(string name) where T:FrameworkElement{return (T)root.FindName(name);}
    Entry Current {get{return list.SelectedItem as Entry;}}
    internal static void Open(Window owner,string path){
        var library=owner.OwnedWindows.OfType<WandLibrary>().FirstOrDefault();
        if(library==null){library=new WandLibrary(owner,path);library.Show();}
        else{
            library.LoadEntries(path);
            if(library.WindowState==WindowState.Minimized)library.WindowState=WindowState.Normal;
            library.Activate();
        }
    }
    internal WandLibrary(Window owner,string path){
        Title="Noita · 法杖保存库";Owner=owner;Icon=owner.Icon;
        WindowStartupLocation=WindowStartupLocation.CenterOwner;Width=954;Height=640;MinWidth=840;MinHeight=480;
        FontFamily=NoitaTypography.Ember;FontSize=16;TextOptions.SetTextRenderingMode(this,TextRenderingMode.Grayscale);
        using(var input=GetType().Assembly.GetManifestResourceStream("WandLibrary"))root=(Grid)XamlReader.Load(input);
        Content=root;list=Part<ListBox>("Shelf");search=Part<TextBox>("Search");edit=Part<TextBox>("Edit");
        Part<Image>("EmptyIcon").Source=OtherChecklists.noitaArt.Value.Get("data/items_gfx/handgun.png");
        list.SelectionChanged+=(s,e)=>Display();
        search.TextChanged+=(s,e)=>Filter(null);
        Part<Button>("Remove").Click+=(s,e)=>Remove();
        Part<Button>("Rename").Click+=(s,e)=>Rename();
        edit.KeyDown+=(s,e)=>{if(e.Key==Key.Enter){Rename();e.Handled=true;}};
        PreviewKeyDown+=(s,e)=>{
            if(e.Key==Key.Escape){if(edit.IsVisible)Display();else Close();e.Handled=true;}
            if(e.Key==Key.F && Keyboard.Modifiers==ModifierKeys.Control){search.Focus();search.SelectAll();e.Handled=true;}
        };
        LoadEntries(path);
    }
    void LoadEntries(string path){
        entries.Clear();int errors=0;
        try{
            if(Directory.Exists(WandWindow.Folder))
            foreach(var file in new DirectoryInfo(WandWindow.Folder).GetFiles("*.json").OrderByDescending(x=>x.LastWriteTimeUtc)){
                try{
                    if(file.Length>json.MaxJsonLength)throw new InvalidDataException();
                    var wand=json.Deserialize<WandConfig>(File.ReadAllText(file.FullName));
                    if(wand==null||wand.Cards==null||wand.Cards.Any(c=>c==null))throw new InvalidDataException();
                    entries.Add(new Entry{File=file,Wand=wand});
                }catch(Exception){errors++;}
            }
        }catch(IOException){errors++;}catch(UnauthorizedAccessException){errors++;}
        Part<TextBlock>("Status").Text=errors>0?errors+" 项无法读取，已保留原文件":"最近保存优先";
        if(path!=null)search.Clear();
        Filter(path);
    }
    void Filter(string path){
        string term=search.Text.Trim();
        Part<TextBlock>("Placeholder").Visibility=search.Text.Length==0?Visibility.Visible:Visibility.Collapsed;
        var found=entries.Where(x=>x.Matches(term)).ToList();
        Part<TextBlock>("Count").Text=(term==""?"":found.Count+" / ")+entries.Count+" 把";
        list.ItemsSource=found;
        list.SelectedItem=found.FirstOrDefault(x=>x.File.FullName==path)??found.FirstOrDefault();
        if(Current!=null)list.ScrollIntoView(Current);
        Display();
    }
    void Display(){
        var item=Current;
        Part<DockPanel>("Details").Visibility=item==null?Visibility.Collapsed:Visibility.Visible;
        Part<StackPanel>("Empty").Visibility=item==null?Visibility.Visible:Visibility.Collapsed;
        Part<TextBlock>("EmptyTitle").Text=entries.Count==0?"还没有收藏法杖":"未找到匹配的法杖";
        Part<TextBlock>("EmptyHint").Text=entries.Count==0?"在图鉴中单击法杖，选择「保存到库」。":"试试法术名或英文 ID。";
        edit.Visibility=Visibility.Collapsed;
        Part<Button>("Rename").Content="重命名";
        Part<TextBlock>("Notice").Text="";
        if(item==null)return;
        var w=item.Wand;
        var caption=Part<TextBlock>("Caption");caption.Visibility=Visibility.Visible;caption.Text=w.Name;caption.ToolTip=w.Name;
        Part<Image>("Portrait").Source=item.Icon;
        Part<TextBlock>("Timestamp").Text=item.File.CreationTime.ToString("yyyy-MM-dd  HH:mm")+"  收藏";
        var stats=Part<StackPanel>("Stats");stats.Children.Clear();
        WandWindow.Attributes(stats,w,true);
        Part<TextBlock>("Sequence").Text=String.Join("  ·  ",w.Cards.OrderByDescending(c=>c.Permanent).ThenBy(c=>c.Slot)
            .Select(c=>(c.Permanent?"常驻":(c.Slot+1).ToString())+"  "+c.Name));
        Part<ScrollViewer>("Scroll").ScrollToTop();
    }
    void Rename(){
        var item=Current;if(item==null)return;
        if(!edit.IsVisible){
            Part<TextBlock>("Caption").Visibility=Visibility.Collapsed;
            edit.Visibility=Visibility.Visible;edit.Text=item.Name;edit.Focus();edit.SelectAll();
            Part<Button>("Rename").Content="保存名称";Part<TextBlock>("Notice").Text="Esc 取消";return;
        }
        if(String.IsNullOrWhiteSpace(edit.Text)){edit.Focus();return;}
        string path=item.File.FullName,temp=path+"."+Guid.NewGuid().ToString("N")+".tmp";
        try{
            var copy=json.Deserialize<WandConfig>(json.Serialize(item.Wand));copy.Name=edit.Text.Trim();
            File.WriteAllText(temp,json.Serialize(copy));File.Replace(temp,path,null);LoadEntries(path);
        }catch(Exception ex){MessageBox.Show(this,ex.Message,"重命名失败");}
    }
    void Remove(){
        var item=Current;if(item==null)return;
        if(MessageBox.Show(this,"从保存库删除「"+item.Name+"」？游戏存档不受影响。","删除配置",MessageBoxButton.YesNo,MessageBoxImage.Warning,MessageBoxResult.No)!=MessageBoxResult.Yes)return;
        try{item.File.Delete();LoadEntries(null);}catch(Exception ex){MessageBox.Show(this,ex.Message,"删除失败");}
    }
}
