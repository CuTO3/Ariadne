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
        public FrameworkElement Preview {get{return WandCard.Summary(Wand);}}
        internal bool Matches(string q){
            return (Wand.Name+" "+Wand.Note+" "+String.Join(" ",Wand.Cards.Select(c=>c.Name+" "+c.Id+" "+OtherChecklists.SpellAlias(c.Id)))).IndexOf(q,StringComparison.OrdinalIgnoreCase)>=0;
        }
    }
    readonly Grid root;
    readonly ListBox list;
    readonly TextBox search;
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
        Content=root;list=Part<ListBox>("Shelf");search=Part<TextBox>("Search");
        search.TextChanged+=(s,e)=>Filter(null);
        list.PreviewMouseLeftButtonUp+=(s,e)=>{
            var container=ItemsControl.ContainerFromElement(list,e.OriginalSource as DependencyObject) as ListBoxItem;
            if(container!=null&&container.IsSelected){e.Handled=true;Inspect();}
        };
        PreviewKeyDown+=(s,e)=>{
            if(e.Key==Key.Escape){Close();e.Handled=true;}
            if(e.Key==Key.Enter){e.Handled=true;Inspect();}
            if(e.Key==Key.F && Keyboard.Modifiers==ModifierKeys.Control){search.Focus();search.SelectAll();e.Handled=true;}
        };
        LoadEntries(path);
    }
    void Inspect(){
        var item=Current;if(item==null)return;
        var dialog=new WandWindow(this,item.Wand,item.File.FullName);
        dialog.ShowDialog();
        if(dialog.SavedPath!=null)LoadEntries(dialog.SavedPath);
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
                    if(String.IsNullOrWhiteSpace(wand.Name)||(wand.Note==null&&System.Text.RegularExpressions.Regex.IsMatch(wand.Name,@"^法杖 ?[0-9]+$")))
                        wand.Name=WandAnalysis.Name(wand.Sprite);
                    foreach(var card in wand.Cards)card.Name=OtherChecklists.SpellName(card.Id,card.Name);
                    entries.Add(new Entry{File=file,Wand=wand});
                }catch(Exception){errors++;}
            }
        }catch(IOException){errors++;}catch(UnauthorizedAccessException){errors++;}
        Part<TextBlock>("Status").Text=errors>0?errors+" 项无法读取，已保留原文件":"悬停查看属性   ·   单击查看解析与编辑备注   ·   最近保存优先";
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
        Part<TextBlock>("Empty").Text=found.Count>0?"":entries.Count==0?"在图鉴中单击法杖，选择「保存到库」。":"没有匹配的法杖";
    }
}
