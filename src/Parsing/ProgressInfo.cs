using System;
using System.IO;
using System.Xml;
using System.Linq;
using System.Text;
using System.Globalization;
using System.Collections.Generic;
using System.Security.Cryptography;
using System.Web.Script.Serialization;

public static class ProgressInfo {
    const int Limit=24*1024*1024;
    static byte[] Bytes(string path){
        using(var file=File.Open(path,FileMode.Open,FileAccess.Read,FileShare.ReadWrite|FileShare.Delete)){
            if(file.Length>Limit)throw new InvalidDataException();
            using(var reader=new BinaryReader(file))return reader.ReadBytes((int)file.Length);
        }
    }
    static Dictionary<string,object> Json(string text){
        var parser=new JavaScriptSerializer{MaxJsonLength=Limit,RecursionLimit=200};
        return parser.Deserialize<Dictionary<string,object>>(text.TrimStart('\uFEFF',' ','\t','\n','\r'));
    }
    static string Field(Dictionary<string,object> data,string key){
        object value;
        return data!=null&&data.TryGetValue(key,out value)?Convert.ToString(value,CultureInfo.InvariantCulture):"";
    }
    static void Add(List<string> fields,string label,string value){
        if(!String.IsNullOrWhiteSpace(value))fields.Add(label+" "+value);
    }
    static string Hours(string raw){
        double seconds;
        if(!double.TryParse(raw,NumberStyles.Float,CultureInfo.InvariantCulture,out seconds)||seconds<0||seconds>1e10)return "";
        return PlayClock.Format((long)seconds);
    }
    internal static Dictionary<string,object> SilkData(Game g,string root){
        return TeamCherryData(Path.Combine(root,"user"+g.Number+".dat"));
    }
    internal static Dictionary<string,object> TeamCherryData(string path){
        var bytes=Bytes(path);
        string json;
        if(bytes.Length>22&&bytes[0]==0&&bytes[17]==6){
            int offset=22;
            while(offset<27 && offset<bytes.Length && (bytes[offset++]&128)!=0){}
            if(offset>=bytes.Length-1 || bytes[bytes.Length-1]!=11)throw new InvalidDataException();
            var cipher=Convert.FromBase64String(Encoding.ASCII.GetString(bytes,offset,bytes.Length-offset-1));
            using(var aes=Aes.Create()){
                aes.Mode=CipherMode.ECB;aes.Key=Encoding.ASCII.GetBytes("UKu52ePUBwetZ9wNX88o54dnfKRu0T1l");
                using(var decrypt=aes.CreateDecryptor())json=Encoding.UTF8.GetString(decrypt.TransformFinalBlock(cipher,0,cipher.Length));
            }
        }else json=Encoding.UTF8.GetString(bytes);
        return Json(json);
    }
    internal static string SilkCompletion(Dictionary<string,object> data){
        decimal value;
        string raw=Field(data,"completionPercentage");
        if(!decimal.TryParse(raw,NumberStyles.Float,CultureInfo.InvariantCulture,out value)||value<0)return "未记录";
        return value.ToString("0.############################",CultureInfo.InvariantCulture)+"%";
    }
    static void Silksong(Game g,string root,List<string> fields){
        var data=SilkData(g,root)["playerData"] as Dictionary<string,object>;
        Add(fields,"游玩",Hours(Field(data,"playTime")));
        Add(fields,"完成度",SilkCompletion(data));
        Add(fields,"面具上限",Field(data,"maxHealth"));
        Add(fields,"重生点",Field(data,"respawnScene"));
    }
    static void Spire(Game g,string root,List<string> fields){
        string prefix=g.Number<=1?"":(g.Number-1)+"_";
        string prefs=Path.Combine(root,"preferences",prefix+"STSPlayer");
        if(File.Exists(prefs))Add(fields,"档案",Field(Json(Encoding.UTF8.GetString(Bytes(prefs))),"name"));
        string dir=Path.Combine(root,"saves");
        string path=Directory.Exists(dir)?Directory.GetFiles(dir,"*.autosave")
            .Where(p=>g.Number==1?!System.Text.RegularExpressions.Regex.IsMatch(Path.GetFileName(p),@"^\d+_"):Path.GetFileName(p).StartsWith(prefix,StringComparison.Ordinal))
            .OrderByDescending(File.GetLastWriteTimeUtc).FirstOrDefault():null;
        if(path==null){fields.Add("无进行中的对局");return;}
        string name=Path.GetFileNameWithoutExtension(path).Substring(prefix.Length);
        Add(fields,"最近对局",name);
        var data=SpireData(path);
        Add(fields,"用时",Hours(Field(data,"play_time")));
        Add(fields,"层数",Field(data,"floor_num"));Add(fields,"进阶",Field(data,"ascension_level"));
        string hp=Field(data,"current_health"),max=Field(data,"max_health");
        if(hp!=""&&max!="")Add(fields,"生命",hp+"/"+max);
        Add(fields,"金币",Field(data,"gold"));
    }
    static Dictionary<string,object> SpireData(string path){
        var text=Encoding.UTF8.GetString(Bytes(path)).TrimStart('\uFEFF',' ','\t','\n','\r');
        if(!text.StartsWith("{")){
            var bytes=Convert.FromBase64String(text);
            for(int i=0;i<bytes.Length;i++)bytes[i]^=(byte)"key"[i%3];
            text=Encoding.UTF8.GetString(bytes);
        }
        return Json(text);
    }
    static void Noita(string root,List<string> fields){
        bool active=File.Exists(Path.Combine(root,"player.xml"));
        fields.Add(active?"有进行中的探索":"无进行中的探索");
        string seed=NoitaSeed.FromFolder(root);
        Add(fields,"世界种子",seed);
        string sessions=Path.Combine(root,"stats","sessions");
        string path=Directory.Exists(sessions)?Directory.GetFiles(sessions,"*_stats.xml").OrderByDescending(p=>p,StringComparer.OrdinalIgnoreCase).FirstOrDefault():null;
        if(path==null)return;
        using(var xml=XmlReader.Create(path,new XmlReaderSettings{DtdProcessing=DtdProcessing.Prohibit,XmlResolver=null,MaxCharactersInDocument=Limit})){
            if(!xml.ReadToFollowing("stats"))return;
            if(seed==null)Add(fields,"最近记录种子",xml.GetAttribute("world_seed"));
            Add(fields,"击杀",xml.GetAttribute("enemies_killed"));
            Add(fields,"金币",xml.GetAttribute("gold"));
            Add(fields,"用时",Hours(xml.GetAttribute("playtime")));
        }
    }
    public class Detail {
        public string Key {get;set;}
        public string Value {get;set;}
        public string Alias {get;set;}
        public string DisplayName {get{return String.IsNullOrWhiteSpace(Alias)?Key:Alias;}}
        public bool Checked {get;set;}
        public bool DefaultVisible {get;set;}
        public string FieldId {get;set;}
        public Detail(string key,string value){Key=key;Value=value;FieldId=key;}
    }
    static void Flatten(List<Detail> rows,string key,object value){
        var map=value as Dictionary<string,object>;
        if(map!=null && map.Count>0){
            foreach(var pair in map)Flatten(rows,key.Length==0?pair.Key:key+"."+pair.Key,pair.Value);
            return;
        }
        var array=value as System.Collections.IList;
        if(array!=null && array.Count>0){
            for(int i=0;i<array.Count;i++)Flatten(rows,key+"["+i+"]",array[i]);
            return;
        }
        rows.Add(new Detail(key,map!=null?"{}":array!=null?"[]":value==null?"null":Convert.ToString(value,CultureInfo.InvariantCulture)));
    }
    static void XmlFields(List<Detail> rows,string file){
        using(var xml=XmlReader.Create(file,new XmlReaderSettings{DtdProcessing=DtdProcessing.Prohibit,XmlResolver=null,MaxCharactersInDocument=Limit})){
            var nodes=new List<string>();
            while(xml.Read()){
                if(xml.NodeType!=XmlNodeType.Element)continue;
                while(nodes.Count>xml.Depth)nodes.RemoveAt(nodes.Count-1);
                nodes.Add(xml.Name);
                string path=Path.GetFileName(file)+"/"+String.Join("/",nodes);
                if(xml.MoveToFirstAttribute()){
                    do{rows.Add(new Detail(path+"/@"+xml.Name,xml.Value));}while(xml.MoveToNextAttribute());
                    xml.MoveToElement();
                }
            }
        }
    }
    static void Summary(List<Detail> rows,string key,string value){
        if(!String.IsNullOrWhiteSpace(value))rows.Add(new Detail(key,value){DefaultVisible=true});
    }
    public static List<Detail> All(Game g,string root){
        var rows=new List<Detail>();
        rows.Add(new Detail("游戏与槽位",g.Name));
        rows.Add(new Detail("读取位置",root));
        if(g.Preset==VanillaSlots.HollowKnight){
            try{
                var world=new Hallownest(root);
                Summary(rows,"游玩",Hours(world.Get("playTime")));
                Summary(rows,"完成度",SilkCompletion(world.Player));
                Summary(rows,"面具上限",world.Get("maxHealthBase"));
                Summary(rows,"吉欧",world.Get("geo"));
                Summary(rows,"重生点",world.Location());
                Summary(rows,"幼虫",world.Get("grubsCollected"));
                Summary(rows,"护符",world.Get("charmsOwned"));
                Summary(rows,"精华",world.Get("dreamOrbs"));
                Summary(rows,"骨钉伤害",world.Get("nailDamage"));
                Flatten(rows,"",world.Data);
            }catch(Exception ex){Summary(rows,"解析失败",ex.Message);}
        }
        if(AdventureBook.Supports(g)){
            try{rows.AddRange(AdventureBook.Read(g,root,null).Fields);}
            catch(Exception ex){Summary(rows,"解析失败",ex.Message);}
        }
        if(VanillaSlots.Supports(g))Summary(rows,"主档",g.SlotName);
        if(g.Preset==StardewFarms.Preset){
            try{
                var farm=new ValleyFarm(g,root);
                Summary(rows,"农场",farm.Farm);
                Summary(rows,"农场主",farm.Player);
                Summary(rows,"农场日期",farm.Date);
                Summary(rows,"游玩",farm.PlayTime);
                Summary(rows,"持有金币",farm.Money);
                Summary(rows,"累计收入",farm.Earnings);
                Summary(rows,"矿井最深层数",farm.Mine);
                if(farm.Spouse!=""&&farm.LivesHere(farm.Spouse))
                    Summary(rows,"同住村民",ValleyArt.Name(farm.Spouse));
                rows.Add(new Detail("农舍升级等级",farm.House));
                foreach(var skill in farm.Skills)rows.Add(new Detail(skill.Key+"等级",skill.Value.ToString()));
                rows.Add(new Detail("精通等级",farm.MasteryLevel+" / 5"));
                rows.Add(new Detail("精通经验",farm.MasteryXp.ToString()));
                rows.Add(new Detail("已领取精通",farm.Mastered.Count.ToString()));
                rows.Add(new Detail("已学食谱",farm.Recipes.Count.ToString()));
                rows.Add(new Detail("已烹饪种类",farm.Cooked.Count(k=>k.Value>0).ToString()));
                rows.Add(new Detail("已学制作配方",farm.Crafted.Count.ToString()));
                rows.Add(new Detail("已制作种类",farm.Crafted.Count(k=>k.Value>0).ToString()));
                foreach(var friend in farm.Hearts)rows.Add(new Detail("好感点数 · "+ValleyArt.Name(friend.Key),friend.Value.ToString()));
            }catch(Exception ex){Summary(rows,"解析失败",ex.Message);}
            rows.Add(new Detail("存档目录",g.SlotName));
        }
        if(g.Preset==null && (File.Exists(root)||Directory.Exists(root))){
            var file=new FileInfo(root);
            bool directory=Directory.Exists(root);
            rows.Add(new Detail("存档类型",directory?"文件夹":"文件"){DefaultVisible=true});
            rows.Add(new Detail("修改时间",File.GetLastWriteTime(root).ToString("yyyy-MM-dd HH:mm:ss")){DefaultVisible=true});
            if(!directory)rows.Add(new Detail("文件大小",file.Length.ToString("N0")+" 字节"){DefaultVisible=true});
        }
        foreach(var field in Read(g,root).Split(new[]{"  ·  "},StringSplitOptions.RemoveEmptyEntries)){
            int cut=field.IndexOf(' ');
            rows.Add(new Detail(cut<0?"状态":field.Substring(0,cut),cut<0?field:field.Substring(cut+1)){DefaultVisible=true});
        }
        Action<string,Action> read=(label,action)=>{
            try{action();}catch(Exception ex){rows.Add(new Detail(label+" · 读取失败",ex.Message));}
        };
        if(g.Preset=="spire2"||g.Preset=="spire2mod"){
            foreach(string name in new[]{"progress","current_run","current_run_mp","prefs"}){
                string file=Path.Combine(root,"saves",name+".save");
                if(!File.Exists(file))continue;
                read(name,()=>{
                    var data=Json(Encoding.UTF8.GetString(Bytes(file)));
                    if(name=="progress"){
                        Summary(rows,"累计攀登层数",Field(data,"floors_climbed"));
                        Summary(rows,"累计解锁",Field(data,"total_unlocks"));
                    }else if(name.StartsWith("current_run")){
                        string mode=name=="current_run"?"单人":"联机";
                        Summary(rows,mode+"进阶",Field(data,"ascension"));
                    }
                    Flatten(rows,name,data);
                });
            }
        }else if(g.Preset=="cultist"){
            read("save.json",()=>{
                var data=Json(Encoding.UTF8.GetString(Bytes(root)));
                object commands;data.TryGetValue("CharacterCreationCommands",out commands);
                foreach(var hero in (commands as System.Collections.IList??new object[0]).OfType<Dictionary<string,object>>()){
                    Summary(rows,"人物",Field(hero,"Name"));
                    Summary(rows,"职业",Field(hero,"Profession"));
                    Summary(rows,"传承",Field(hero,"ActiveLegacyId"));
                }
                Flatten(rows,"",data);
            });
        }else if(g.Preset=="silksong"){
            read("槽位文件",()=>Flatten(rows,"",SilkData(g,root)));
        }else if(g.Preset=="spire"){
            foreach(string rel in Slots.Parts(g,root).Where(r=>File.Exists(Path.Combine(root,r)))){
                string path=Path.Combine(root,rel);
                if(rel.EndsWith(".autosave",StringComparison.OrdinalIgnoreCase))
                    read(rel,()=>Flatten(rows,rel,SpireData(path)));
                else if(rel.StartsWith("preferences"+Path.DirectorySeparatorChar,StringComparison.OrdinalIgnoreCase)&&!rel.EndsWith(".backUp",StringComparison.OrdinalIgnoreCase))
                    read(rel,()=>Flatten(rows,rel,Json(Encoding.UTF8.GetString(Bytes(path)))));
            }
        }else if(g.Preset=="noita"){
            var files=new List<string>{Path.Combine(root,"player.xml"),Path.Combine(root,"world_state.xml")};
            string sessions=Path.Combine(root,"stats","sessions");
            if(Directory.Exists(sessions)){
                var latest=Directory.GetFiles(sessions,"*_stats.xml").OrderByDescending(x=>x,StringComparer.OrdinalIgnoreCase).FirstOrDefault();
                if(latest!=null){files.Add(latest);files.Add(latest.Substring(0,latest.Length-10)+"_kills.xml");}
            }
            foreach(var file in files.Where(File.Exists))read(file,()=>XmlFields(rows,file));
        }
        var seen=new Dictionary<string,int>();
        foreach(var row in rows){
            string key=System.Text.RegularExpressions.Regex.Replace(row.Key,@"^\d{8}-\d{6}_(stats|kills)\.xml/","$1.xml/");
            if(g.Preset=="spire")key=System.Text.RegularExpressions.Regex.Replace(key,@"^(preferences|saves)\\[12]_","$1\\");
            int number;seen.TryGetValue(key,out number);seen[key]=number+1;
            row.FieldId=number==0?key:key+" #"+(number+1);
        }
        if(g.Preset==null)rows[1].DefaultVisible=true;
        return rows;
    }
    internal static string Timeline(Game g,string root){
        var fields=new List<string>();
        if(g.Preset=="silksong"||g.Preset=="spire"||g.Preset=="noita"){
            var values=Read(g,root).Split(new[]{"  ·  "},StringSplitOptions.RemoveEmptyEntries);
            foreach(var key in new[]{"游玩 ","完成度 ","用时 ","层数 ","进阶 ","击杀 ","金币 "}){
                var field=values.FirstOrDefault(x=>x.StartsWith(key,StringComparison.Ordinal));
                if(field!=null)fields.Add(field);
                if(fields.Count==2)break;
            }
        }else if(g.Preset==VanillaSlots.HollowKnight){
            var world=new Hallownest(root);
            Add(fields,"游玩",Hours(world.Get("playTime")));
            Add(fields,"完成度",SilkCompletion(world.Player));
        }else if(g.Preset==StardewFarms.Preset){
            var farm=new ValleyFarm(g,root);
            Add(fields,"游玩",farm.PlayTime);fields.Add(farm.Date);
        }else if(AdventureBook.Supports(g)){
            var rows=AdventureBook.Read(g,root,null).Fields;
            foreach(var key in new[]{"游玩","完成度","死亡","玩家","创造者"}){
                var row=rows.FirstOrDefault(r=>r.Key==key);
                if(row!=null)Add(fields,key,row.Value);
                if(fields.Count==2)break;
            }
        }else if(g.Preset=="spire2"||g.Preset=="spire2mod"||g.Preset=="cultist"){
            fields.AddRange(All(g,root).Where(r=>r.DefaultVisible&&r.Key!="主档"&&!r.Key.Contains("失败")).Take(2).Select(r=>r.Key+" "+r.Value));
        }
        return String.Join("  ·  ",fields.Where(x=>!x.EndsWith("未记录")));
    }
    public static string Read(Game g,string root){
        var fields=new List<string>();
        try{
            if(g.Preset=="noita")Noita(root,fields);
            if(g.Preset=="silksong"&&g.Number>0)Silksong(g,root,fields);
            if(g.Preset=="spire"&&g.Number>0)Spire(g,root,fields);
        }catch(Exception){/* An incomplete or newer save must still be available for backup. */}
        return String.Join("  ·  ",fields);
    }
}
