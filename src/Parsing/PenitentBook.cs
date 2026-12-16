using System;
using System.IO;
using System.Linq;
using System.Text;
using System.Collections.Generic;
using System.Web.Script.Serialization;
using JsonMap = System.Collections.Generic.Dictionary<string,object>;

internal static class PenitentBook {
    const string World="Cvstodia";
    const double Width=92, Height=56, Top=68;
    static object Get(object obj,string key){
        var map=obj as JsonMap;
        object value;
        return map!=null && map.TryGetValue(key,out value)?value:null;
    }
    static object[] Items(object obj,string key){ return Get(obj,key) as object[] ?? new object[0]; }
    static bool Position(object cell,out int x,out int y){
        x=y=0;
        return Int32.TryParse(Convert.ToString(Get(cell,"X")),out x) &&
            Int32.TryParse(Convert.ToString(Get(cell,"Y")),out y) &&
            x>=0 && x<Width && y<=Top && y>Top-Height;
    }
    static IEnumerable<string> Profiles(string root){
        foreach(var dir in new[]{root}.Concat(Directory.EnumerateDirectories(root))){
            if((File.GetAttributes(dir)&FileAttributes.ReparsePoint)!=0)continue;
            foreach(var path in Directory.EnumerateFiles(dir,"savegame_*.save")){
                int slot;
                if((File.GetAttributes(path)&FileAttributes.ReparsePoint)==0 &&
                    Int32.TryParse(Path.GetFileNameWithoutExtension(path).Substring(9),out slot) && slot>=0)
                    yield return path.Substring(root.Length);
            }
        }
    }
    internal static void Read(Game game,string root,AdventureBook book){
        root=Path.GetFullPath(root).TrimEnd(Path.DirectorySeparatorChar)+Path.DirectorySeparatorChar;
        var key=book.Choose(Profiles(root).OrderBy(s=>s).ToArray());
        if(key==null)throw new InvalidDataException("未找到亵渎存档 savegame_*.save");
        var path=Path.Combine(root,key);
        const int limit=16*1024*1024;
        if(new FileInfo(path).Length>limit)throw new InvalidDataException("亵渎存档过大");
        var text=File.ReadAllText(path).Trim();
        if(!text.StartsWith("{"))text=Encoding.UTF8.GetString(Convert.FromBase64String(text)).TrimStart('\uFEFF');
        var data=new JavaScriptSerializer{MaxJsonLength=limit,RecursionLimit=128}.DeserializeObject(text);
        var m=Get(data,"commonElements");
        var state=Get(m,"ID_PERSISTENT_MANAGER");
        var inventory=Get(m,"ID_INVENTORY");
        var flags=Get(Get(m,"ID_EVENT_MANAGER"),"flags");
        if(!(state is JsonMap)||!(inventory is JsonMap)||Equals(Get(state,"Corrupted"),true))
            throw new InvalidDataException("亵渎存档损坏或版本不支持");
        book.Field("存档",key);
        if(Get(state,"Percent")!=null)book.Field("完成度",String.Format("{0:0.##}%",Get(state,"Percent")));
        if(Get(state,"Time")!=null){
            var t=TimeSpan.FromSeconds(Convert.ToDouble(Get(state,"Time")));
            book.Field("游玩",(long)t.TotalHours+" 小时 "+t.Minutes+" 分");
        }
        if(Get(state,"Purge")!=null)book.Field("赎罪之泪",Math.Floor(Convert.ToDouble(Get(state,"Purge"))).ToString());
        book.Field("祈祷台",Convert.ToString(Get(Get(m,"ID_CHECKPOINT_MANAGER"),"activePrieDieuScene")));
        if(Get(state,"IsNewGamePlus")!=null)book.Field("真苦难模式",Equals(Get(state,"IsNewGamePlus"),true)?"是":"否");
        var maps=Get(m,"ID_NEW_MAPS");
        var map=Get(Get(maps,"Maps"),Convert.ToString(Get(maps,"currentMapId")));
        int x,y;
        foreach(var cell in Items(map,"RevealedCells"))
            if(Position(cell,out x,out y))book.Room(World,x+", "+y,x/Width,(Top-y)/Height,1/Width,1/Height);
        if(map!=null)book.Field("已探索地图格",book.Rooms.Count.ToString(),false);
        foreach(var mark in Items(map,"Marks"))
            if(Position(Get(mark,"Key"),out x,out y))
                book.Add("地图标记",Convert.ToString(Get(mark,"Value")),x+", "+y,null,"⚑",World,(x+.5)/Width,(Top-y+.5)/Height);

        var owned=new HashSet<string>();
        foreach(var field in new[]{"ownRellics","ownBeads","ownQuestItems","ownCollectibleItems","ownPrayers","ownSwords"})
            foreach(var item in Items(inventory,field))if(item is string)owned.Add((string)item);
        ReadCatalog(book,owned,flags);
        var skills=Get(Get(m,"ID_SKILLS"),"Skills") as JsonMap;
        if(skills!=null)foreach(var pair in skills.OrderBy(p=>p.Key))
            if(pair.Value is bool)book.Add("技能",pair.Key,"Mea Culpa",(bool)pair.Value,"✦");
    }

    // Vanilla item IDs and cell coordinates from BrandenEK's public data:
    // https://github.com/BrandenEK/Blasphemous.Randomizer (resources/data/Randomizer/items.json)
    // https://github.com/BrandenEK/Blasphemous.Randomizer.MapTracker (resources/data/Rando Map/locations.json)
    static void ReadCatalog(AdventureBook book,HashSet<string> owned,object flags){
        var groups=new Dictionary<string,string>{{"RB","念珠"},{"RE","圣物"},{"QI","任务物品"},{"HE","剑心"},{"PR","祷文"},{"CO","遗骨"}};
        var icons=new Dictionary<string,string>{{"RB","◉"},{"RE","♜"},{"QI","◆"},{"HE","♥"},{"PR","✧"},{"CO","☠"}};
        using(var reader=new StreamReader(typeof(PenitentBook).Assembly.GetManifestResourceStream("Penitent"))){
            string line;
            int rescued=0;
            while((line=reader.ReadLine())!=null){
                var row=line.Split('\t');
                var id=row[0];
                bool child=id.StartsWith("RESCUED_CHERUB_");
                var type=id.Substring(0,2);
                bool? done=child && flags==null?(bool?)null:owned.Contains(id)||Equals(Get(flags,child?id:id+"_OWNED"),true);
                if(child && done==true)rescued++;
                string detail=row.Length==5?row[2]+" · "+row[3]+", "+row[4]:id;
                if(type=="QI")detail+=" · 仅统计当前持有，已交付物品可能不在背包中";
                book.Add(child?"月光之子":groups[type],row[1],detail,done,child?"☼":icons[type],
                    row.Length==5?World:null,row.Length==5?(Int32.Parse(row[3])+.5)/Width:-1,
                    row.Length==5?(Top-Int32.Parse(row[4])+.5)/Height:-1);
            }
            if(flags!=null)book.Field("月光之子",rescued+" / 38");
        }
    }
}
