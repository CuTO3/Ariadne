using System;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Collections.Generic;
using System.Web.Script.Serialization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Automation;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Input;

// Read the same pin sheet and category order as the local WebGL renderer.
internal sealed class WorldPins {
    sealed class Entry {
        internal string Id,Label,Group;
        internal ImageSource Icon;
        internal int[] Acts;
    }
    static readonly List<Entry> entries=Read();
    static readonly Dictionary<string,string> aliases=new Dictionary<string,string>{
        {"mask","mask_shard"},{"spool","silk_spool"},{"tool","tools"},{"ability","skill"},
        {"map","area_map"},{"bellway","station"},{"relic","relics"},{"locket","memory_locket"},
        {"shards","shell_satchel"},{"lock","locked_door"},{"string","rosary_string"},{"cache","rosary_pile"}
    };
    static string Id(string type){string id;return aliases.TryGetValue(type,out id)?id:type;}
    internal static ImageSource Icon(string type){
        string id=Id(type);
        var entry=entries.FirstOrDefault(e=>e.Id==id);
        return entry==null?null:entry.Icon;
    }
    static List<Entry> Read(){
        var assembly=typeof(WorldPins).Assembly;
        foreach(string name in assembly.GetManifestResourceNames().Where(x=>x.StartsWith("WorldPart",StringComparison.Ordinal))){
            using(var stream=assembly.GetManifestResourceStream(name))
            using(var zip=new ZipArchive(stream)){
                var file=zip.GetEntry("data/map_pins.js");
                if(file==null)continue;
                string script;
                using(var reader=new StreamReader(file.Open()))script=reader.ReadToEnd();
                var data=(Dictionary<string,object>)new JavaScriptSerializer().DeserializeObject(script.Substring(script.IndexOf('=')+1).Trim().TrimEnd(';'));
                var uri=(string)data["atlas"];
                var uv=(Dictionary<string,object>)data["uv"];
                var marks=(Dictionary<string,object>)data["markers"];
                int cell=Convert.ToInt32(data["cell"]);
                var result=new List<Entry>();
                using(var bytes=new MemoryStream(Convert.FromBase64String(uri.Substring(uri.IndexOf(',')+1)))){
                    var sheet=BitmapFrame.Create(bytes,BitmapCreateOptions.None,BitmapCacheOption.OnLoad);
                    foreach(Dictionary<string,object> group in (object[])data["groups"]){
                        foreach(object[] cat in (object[])group["cats"]){
                            var id=(string)cat[0];
                            var pos=(object[])uv[id];
                            var rect=new Int32Rect(Convert.ToInt32(pos[4])*cell,Convert.ToInt32(pos[5])*cell,cell,cell);
                            var icon=new CroppedBitmap(sheet,rect);icon.Freeze();
                            result.Add(new Entry{Id=id,Label=(string)cat[1],Group=(string)group["cn"],Icon=icon,
                                Acts=((object[])marks[id]).Cast<object[]>().Select(m=>m.Length>5?Convert.ToInt32(m[5]):0).ToArray()});
                        }
                    }
                }
                return result;
            }
        }
        return new List<Entry>();
    }

    readonly HashSet<string> active=new HashSet<string>();
    readonly Dictionary<Entry,Button> buttons=new Dictionary<Entry,Button>();
    readonly TextBlock summary=new TextBlock{VerticalAlignment=VerticalAlignment.Center,Margin=new Thickness(10,0,6,0),FontSize=14};
    readonly Button names;
    readonly Action changed;
    bool third;
    internal bool ShowNames {get;private set;}
    internal string[] Selected {get{return active.ToArray();}}
    internal readonly StackPanel Bar=new StackPanel();
    internal readonly StackPanel Header=new StackPanel{Orientation=Orientation.Horizontal};
    internal WorldPins(FrameworkElement parent,Action notify){
        changed=notify;
        var template=(ControlTemplate)parent.FindResource("MapCompact");
        var actions=new WrapPanel();
        actions.Children.Add(Header);
        foreach(string title in new[]{"全选","清空","名称"}){
            var button=new Button{Content=title,Height=30,Margin=new Thickness(2,1,2,1),Padding=new Thickness(7,1,7,1),Template=template,Cursor=Cursors.Hand,FontSize=14};
            MapChrome.Paint(button,false);
            if(title=="名称"){names=button;button.ToolTip="放大地图后显示点位名称";}
            button.Click+=(s,e)=>{
                if(title=="名称")ShowNames=!ShowNames;
                else{
                    active.Clear();
                    if(title=="全选")active.UnionWith(entries.Select(x=>x.Id));
                }
                Refresh();changed();
            };
            actions.Children.Add(button);
        }
        summary.SetResourceReference(TextBlock.ForegroundProperty,"Theme58677A");
        actions.Children.Add(summary);
        Bar.Children.Add(actions);
        var symbolTemplate=(ControlTemplate)parent.FindResource("MapSymbol");
        var groups=new WrapPanel{Margin=new Thickness(0,4,0,1)};
        Bar.Children.Add(groups);
        foreach(var group in entries.GroupBy(x=>x.Group)){
            var line=new StackPanel{Orientation=Orientation.Horizontal,Margin=new Thickness(0,1,5,1)};
            var title=new TextBlock{Text=group.Key,FontSize=13,VerticalAlignment=VerticalAlignment.Center,
                Margin=new Thickness(6,0,4,3),Opacity=.88};
            title.SetResourceReference(TextBlock.ForegroundProperty,"Theme58677A");
            line.Children.Add(title);
            groups.Children.Add(line);
            foreach(var item in group){
                var image=new Image{Source=item.Icon,Width=29,Height=29};
                RenderOptions.SetBitmapScalingMode(image,BitmapScalingMode.HighQuality);
                var b=new Button{Template=symbolTemplate,Content=image,Width=34,Height=36,Margin=new Thickness(1),Padding=new Thickness(1),Cursor=Cursors.Hand};
                AutomationProperties.SetName(b,item.Label);
                ToolTipService.SetInitialShowDelay(b,100);
                b.Click+=(s,e)=>{
                    if((Keyboard.Modifiers&ModifierKeys.Shift)!=0){
                        bool add=!group.All(x=>active.Contains(x.Id));
                        foreach(var x in group)if(add)active.Add(x.Id);else active.Remove(x.Id);
                    }else if(!active.Add(item.Id))active.Remove(item.Id);
                    Refresh();changed();
                };
                b.MouseRightButtonUp+=(s,e)=>{e.Handled=true;active.Clear();active.Add(item.Id);Refresh();changed();};
                buttons.Add(item,b);line.Children.Add(b);
            }
        }
    }
    internal void Select(string[] types,MapLayers source){
        active.Clear();
        if(source.Mask==(1<<(types.Length-1))-1)active.UnionWith(entries.Select(x=>x.Id));
        else for(int i=1;i<types.Length;i++){
            if(!source.Includes(i))continue;
            var id=Id(types[i]);
            if(entries.Any(x=>x.Id==id))active.Add(id);
            else if(types[i]=="misc")active.Add("poi");
            else if(types[i]=="gate")active.Add("lever");
            else if(types[i]=="memento")active.Add("quest_item");
        }
        Refresh();
    }
    internal void SetAct(bool after){third=after;Refresh();}
    void Refresh(){
        int total=0;
        foreach(var pair in buttons){
            var item=pair.Key;var button=pair.Value;
            int count=item.Acts.Count(a=>a==0||a==(third?3:2));
            bool on=active.Contains(item.Id);
            if(on)total+=count;
            button.Tag=on?"on":"off";
            AutomationProperties.SetItemStatus(button,on?"已显示":"已隐藏");
            button.ToolTip=item.Group+"  ·  "+item.Label+"    "+count+" 处\n右键仅看此类，Shift + 单击切换整组";
        }
        MapChrome.Paint(names,ShowNames);
        summary.Text=active.Count+" / "+entries.Count+" 类   ·   "+total+" 处";
    }
}
