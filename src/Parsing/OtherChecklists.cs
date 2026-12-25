using System;
using System.IO;
using System.Linq;
using System.Xml;
using System.Collections.Generic;
using System.Web.Script.Serialization;
using DataMap=System.Collections.Generic.Dictionary<string,object>;

internal static class OtherChecklists {
    const int Limit=32*1024*1024;
    public static IEnumerable<ExploreRow> Read(Game game,string path){
        switch(game.Preset){
            case "spire":return Spire(path,game.Number);
            case "spire2":case "spire2mod":return Spire2(path);
            case "noita":return Noita(path);
            case "cultist":return Table(Json(path)["RootPopulationCommand"] as DataMap,"桌面");
            default:return Enumerable.Empty<ExploreRow>();
        }
    }
    static XmlDocument Xml(string file){
        var doc=new XmlDocument{XmlResolver=null};
        using(var reader=XmlReader.Create(file,new XmlReaderSettings{DtdProcessing=DtdProcessing.Prohibit,XmlResolver=null,MaxCharactersInDocument=Limit}))doc.Load(reader);
        return doc;
    }
    static DataMap Json(string file){
        if(new FileInfo(file).Length>Limit)throw new InvalidDataException("存档过大");
        return new JavaScriptSerializer{MaxJsonLength=Limit,RecursionLimit=200}.Deserialize<DataMap>(File.ReadAllText(file));
    }
    static object Get(DataMap map,string key){
        object value;
        return map!=null&&map.TryGetValue(key,out value)?value:null;
    }
    static string Field(DataMap map,string key){return Convert.ToString(Get(map,key),System.Globalization.CultureInfo.InvariantCulture);}
    static IEnumerable<object> List(DataMap map,string key){
        var values=Get(map,key) as System.Collections.IList;
        return values==null?Enumerable.Empty<object>():values.Cast<object>();
    }
    // Optional display labels come from the installation, never from snapshot paths.
    // Godot 4 PCK v3 directory, read only unencrypted localisation tables.
    static readonly Lazy<Dictionary<string,string>> sequel=new Lazy<Dictionary<string,string>>(()=>LoadLabels("spire2"));
    static void ReadSequel(string dir,Dictionary<string,string> result){
        var types=new Dictionary<string,string>{{"cards","CARD"},{"relics","RELIC"},{"potions","POTION"},{"monsters","MONSTER"},{"events","EVENT"},{"characters","CHARACTER"}};
        using(var r=new BinaryReader(File.OpenRead(Path.Combine(dir,"SlayTheSpire2.pck")))){
            var stream=r.BaseStream;
            if(r.ReadUInt32()!=0x43504447||r.ReadInt32()!=3)return;
            stream.Position=20;
            if((r.ReadUInt32()&1)!=0)return;
            long start=r.ReadInt64(),offset=r.ReadInt64();
            if(start<0||offset<0||offset>=stream.Length)return;
            stream.Position=offset;
            int count=r.ReadInt32();
            if(count>200000)return;
            for(int i=0;i<count;i++){
                int n=r.ReadInt32();
                if(n<0||n>4096)return;
                string file=System.Text.Encoding.UTF8.GetString(r.ReadBytes(n)).TrimEnd('\0');
                long pos=r.ReadInt64(),size=r.ReadInt64();
                stream.Position+=16;
                if(r.ReadInt32()!=0||!file.StartsWith("localization/zhs/")||!file.EndsWith(".json"))continue;
                string type;
                if(!types.TryGetValue(Path.GetFileNameWithoutExtension(file),out type)||pos<0||size<0||size>Limit||pos>stream.Length-start-size)continue;
                long resume=stream.Position;
                stream.Position=start+pos;
                var entries=new JavaScriptSerializer{MaxJsonLength=Limit}.Deserialize<DataMap>(System.Text.Encoding.UTF8.GetString(r.ReadBytes((int)size)));
                foreach(var item in entries){
                    string suffix=type=="MONSTER"?".name":".title";
                    if(item.Key.IndexOf('.')==item.Key.Length-suffix.Length&&item.Key.EndsWith(suffix))
                        result[type+"."+item.Key.Substring(0,item.Key.Length-suffix.Length)]=item.Value as string;
                }
                stream.Position=resume;
            }
        }
    }
    static string Sequel(string id){
        string text;
        return sequel.Value.TryGetValue(id,out text)&&!String.IsNullOrEmpty(text)?text:Label(id);
    }
    static string Install(string folder){
        return Presets.SteamLibraries().Select(p=>Path.Combine(p,"steamapps","common",folder)).FirstOrDefault(Directory.Exists);
    }
    static readonly Lazy<Dictionary<string,string>> labels=new Lazy<Dictionary<string,string>>(()=>LoadLabels("spire"));
    static readonly Lazy<Dictionary<string,string>> tableLabels=new Lazy<Dictionary<string,string>>(()=>LoadLabels("cultist"));
    static readonly Lazy<Dictionary<string,string>> noitaLabels=new Lazy<Dictionary<string,string>>(()=>LoadLabels("noita"));
    static Dictionary<string,string> LoadLabels(string kind){
        var result=new Dictionary<string,string>(StringComparer.OrdinalIgnoreCase);
        try{
            var dir=Install(kind=="spire2"?"Slay the Spire 2":kind=="spire"?"SlayTheSpire":kind=="noita"?"Noita":"Cultist Simulator");
            if(dir==null)return result;
            if(kind=="spire2")ReadSequel(dir,result);
            else if(kind=="spire"){
                result["bossGUARDIAN"]="守护者";result["bossCHAMP"]="第一勇士";result["bossGHOST"]="六火亡魂";
                result["bossSLIME"]="史莱姆老大";result["bossAUTOMATON"]="铜制机械人偶";result["bossCROW"]="觉醒者";
                result["bossCOLLECTOR"]="收藏家";result["bossDONUT"]="甜圈和八体";result["bossWIZARD"]="时间吞噬者";
                using(var stream=File.OpenRead(Path.Combine(dir,"desktop-1.0.jar")))
                using(var jar=new System.IO.Compression.ZipArchive(stream,System.IO.Compression.ZipArchiveMode.Read)){
                    foreach(string type in new[]{"cards","relics"}){
                        var entry=jar.GetEntry("localization/zhs/"+type+".json");
                        if(entry==null||entry.Length>Limit)continue;
                        using(var reader=new StreamReader(entry.Open())){
                            var entries=new JavaScriptSerializer{MaxJsonLength=Limit}.Deserialize<DataMap>(reader.ReadToEnd());
                            foreach(var pair in entries)result[type+pair.Key]=Field(pair.Value as DataMap,"NAME");
                        }
                    }
                }
            }else if(kind=="noita"){
                var file=Path.Combine(dir,"data","translations","common.csv");
                using(var csv=new Microsoft.VisualBasic.FileIO.TextFieldParser(file,System.Text.Encoding.UTF8)){
                    csv.SetDelimiters(",");
                    int index=Array.IndexOf(csv.ReadFields(),"zh-cn");
                    if(index<0)return result;
                    while(!csv.EndOfData){
                        try{
                            var fields=csv.ReadFields();
                            if(fields!=null&&fields.Length>index)result[fields[0]]=String.IsNullOrWhiteSpace(fields[index])?fields[1]:fields[index];
                        }catch(Microsoft.VisualBasic.FileIO.MalformedLineException){}
                    }
                }
            }else{
                result["verbswork"]="作业";result["verbsdream"]="入梦";result["verbsstudy"]="研究";
                result["verbstalk"]="谈话";result["verbsexplore"]="探索";result["verbstime"]="时间";
                string content=Path.Combine(dir,"cultistsimulator_Data","StreamingAssets","content","loc_zh-hans");
                foreach(string type in new[]{"verbs","elements","recipes"})
                    foreach(var file in Directory.GetFiles(Path.Combine(content,type),"*.json")){
                        try{
                            foreach(var item in List(Json(file),type).OfType<DataMap>()){
                                string label=Field(item,"label");
                                if(label.Length>0)result[type+Field(item,"id")]=label;
                            }
                        }catch(ArgumentException){}catch(InvalidOperationException){}
                    }
            }
        }catch(IOException){}catch(InvalidDataException){}catch(UnauthorizedAccessException){}catch(ArgumentException){}catch(InvalidOperationException){}
        return result;
    }
    static string Local(Lazy<Dictionary<string,string>> source,string prefix,string id){
        string label;
        return source.Value.TryGetValue(prefix+id,out label)&&!String.IsNullOrWhiteSpace(label)?label:id;
    }
    static string Hero(string id){
        switch(id){
            case "CHARACTER.IRONCLAD":return "铁甲战士";
            case "CHARACTER.SILENT":return "静默猎手";
            case "CHARACTER.DEFECT":return "故障机器人";
            case "CHARACTER.REGENT":return "储君";
            case "CHARACTER.NECROBINDER":return "亡灵契约师";
            case "CHARACTER.RANDOM_CHARACTER":return "随机角色";
            case "CHARACTER.ROTATING_CHARACTER":return "轮换角色";
            default:return Sequel(id);
        }
    }
    static IEnumerable<ExploreRow> Spire(string path,int number){
        string prefix=Path.Combine(path,"preferences")+Path.DirectorySeparatorChar+(number>1?(number-1)+"_":"");
        foreach(string hero in new[]{"Vagabond","TheSilent","Defect","Watcher"}){
            var file=prefix+"STSData"+hero;
            if(!File.Exists(file))continue;
            var m=Json(file);
            string name=hero=="Vagabond"?"铁甲战士":hero=="TheSilent"?"静默猎手":hero=="Defect"?"故障机器人":"观者";
            yield return new ExploreRow("角色战绩",name,Field(m,"WIN_COUNT")+" 胜 · "+Field(m,"LOSE_COUNT")+" 负",null,
                "最高层 "+Field(m,"HIGHEST_FLOOR")+" · 最高分 "+Field(m,"HIGHEST_SCORE"));
        }
        foreach(var pair in new Dictionary<string,string>{{"SeenCards","已见卡牌"},{"SeenRelics","已见遗物"},{"SeenBosses","已见首领"},{"Achievements","成就"}}){
            var file=prefix+"STS"+pair.Key;
            if(!File.Exists(file))continue;
            foreach(var item in Json(file).OrderBy(p=>p.Key)){
                string value=Convert.ToString(item.Value);
                bool seen=value=="1"||String.Equals(value,"true",StringComparison.OrdinalIgnoreCase);
                yield return new ExploreRow(pair.Value,Local(labels,pair.Key=="SeenCards"?"cards":pair.Key=="SeenRelics"?"relics":pair.Key=="SeenBosses"?"boss":"",item.Key),seen?(pair.Key=="Achievements"?"已解锁":"已见"):"记录值 "+value,seen,item.Key);
            }
        }
    }
    static string Label(string id){return id.Substring(id.IndexOf('.')+1).Replace('_',' ');}
    static IEnumerable<ExploreRow> Spire2(string path){
        var file=Path.Combine(path,"saves","progress.save");
        if(!File.Exists(file))yield break;
        var m=Json(file);
        foreach(var hero in List(m,"character_stats").OfType<DataMap>()){
            var stats=Get(hero,"standard_stats") as DataMap;
            yield return new ExploreRow("角色战绩",Hero(Field(hero,"id")),"最高进阶 "+Field(hero,"max_ascension"),null,
                stats==null?"":"标准单人 "+Field(stats,"total_wins")+" 胜 · "+Field(stats,"total_losses")+" 负");
        }
        foreach(var pair in new Dictionary<string,string>{{"discovered_cards","已见卡牌"},{"discovered_relics","已见遗物"},{"discovered_potions","已见药水"},{"discovered_events","已见事件"},{"unlocked_achievements","成就"}})
            foreach(var id in List(m,pair.Key).OfType<string>().OrderBy(x=>x))
                yield return new ExploreRow(pair.Value,Sequel(id),id,true);
        foreach(var card in List(m,"card_stats").OfType<DataMap>())
            yield return new ExploreRow("选牌记录",Sequel(Field(card,"id")),"选取 "+Field(card,"times_picked")+" · 跳过 "+Field(card,"times_skipped"),null,
                Field(card,"id")+" · "+Field(card,"times_won")+" 胜 · "+Field(card,"times_lost")+" 负"){Progress=Field(card,"times_picked")};
        foreach(var enemy in List(m,"enemy_stats").OfType<DataMap>()){
            var fights=List(enemy,"fight_stats").OfType<DataMap>().ToList();
            int wins=fights.Sum(f=>Convert.ToInt32(Get(f,"wins")));
            int losses=fights.Sum(f=>Convert.ToInt32(Get(f,"losses")));
            yield return new ExploreRow("敌人战绩",Sequel(Field(enemy,"enemy_id")),wins+" 胜 · "+losses+" 负",wins>0,Field(enemy,"enemy_id")){Progress=wins.ToString()};
        }
    }
    static IEnumerable<ExploreRow> Table(DataMap root,string owner){
        foreach(var sphere in List(root,"Spheres").OfType<DataMap>())
        foreach(var token in List(sphere,"Tokens").OfType<DataMap>()){
            var p=Get(token,"Payload") as DataMap;
            if(p==null||true.Equals(Get(token,"Defunct"))||true.Equals(Get(p,"Defunct")))continue;
            string kind=Field(p,"$type"),next=owner;
            if(kind=="SituationCreationCommand"){
                next=Local(tableLabels,"verbs",Field(p,"VerbId"));
                string recipe=Field(p,"CurrentRecipeId");
                yield return new ExploreRow("行动",next,recipe=="nullrecipe"?"空闲":Local(tableLabels,"recipes",recipe),null,Field(p,"VerbId")+" · "+recipe+" · 剩余 "+Field(p,"TimeRemaining")+" 秒");
            }else if(kind=="ElementStackCreationCommand"){
                next=Local(tableLabels,"elements",Field(p,"EntityId"));
                double seconds=Convert.ToDouble(Get(p,"LifetimeRemaining"));
                yield return new ExploreRow(seconds>0?"限时卡牌":owner=="桌面"?"桌面卡牌":"行动中的卡牌",next,
                    "× "+Field(p,"Quantity")+" · "+owner,null,Field(p,"EntityId")+(seconds>0?" · 剩余 "+seconds.ToString("0.##")+" 秒":""));
            }
            foreach(var d in List(p,"Dominions").OfType<DataMap>())
                foreach(var row in Table(d,next))yield return row;
        }
    }
    internal static readonly Lazy<string> NoitaFolder=new Lazy<string>(()=>Install("Noita"));
    internal static readonly Lazy<NoitaIcons> noitaArt=new Lazy<NoitaIcons>(()=>new NoitaIcons(NoitaFolder.Value));
    internal static string SpellDescription(string key){
        string text;
        return noitaLabels.Value.TryGetValue(key,out text)?text:null;
    }
    static readonly Lazy<Dictionary<string,string[]>> enemyNames=new Lazy<Dictionary<string,string[]>>(()=>{
        var entries=new Dictionary<string,string[]>(StringComparer.OrdinalIgnoreCase);
        using(var stream=typeof(OtherChecklists).Assembly.GetManifestResourceStream("NoitaEnemies")){
            if(stream==null)return entries;
            using(var reader=new StreamReader(stream)){
                string line;
                while((line=reader.ReadLine())!=null){
                    var fields=line.Split('\t');
                    if(fields.Length>=2)entries[fields[0]]=fields;
                }
            }
        }
        return entries;
    });
    static readonly Lazy<Dictionary<string,string[]>> spellNames=new Lazy<Dictionary<string,string[]>>(()=>{
        var names=new Dictionary<string,string[]>(StringComparer.OrdinalIgnoreCase);
        using(var reader=new StreamReader(typeof(OtherChecklists).Assembly.GetManifestResourceStream("NoitaSpells"))){
            string line;
            while((line=reader.ReadLine())!=null){
                if(line.Length==0||line[0]=='#')continue;
                var fields=line.Split('\t');
                names.Add(fields[0],fields);
            }
        }
        return names;
    });
    static string SpellKey(string id){
        var info=WandAnalysis.Info(id);
        return info!=null&&info[8].StartsWith("action_",StringComparison.Ordinal)?info[8].Substring(7):id;
    }
    internal static string SpellName(string id,string savedName=null){
        string original=id;
        id=SpellKey(id);
        if(id=="FUNKY_SPELL")return "???";
        string[] fields;
        if(!String.IsNullOrEmpty(id)&&spellNames.Value.TryGetValue(id,out fields))return fields[1];
        return savedName!=null&&!String.Equals(savedName,original,StringComparison.OrdinalIgnoreCase)?savedName:Local(noitaLabels,"action_",id);
    }
    internal static string SpellAlias(string id){
        id=SpellKey(id);
        string[] fields;
        return !String.IsNullOrEmpty(id)&&spellNames.Value.TryGetValue(id,out fields)?fields[2]+" "+fields[3]:null;
    }
    static IEnumerable<ExploreRow> Noita(string path){
        var art=noitaArt.Value;
        var spells=new Dictionary<string,List<string>>(StringComparer.OrdinalIgnoreCase);
        var perks=new Dictionary<string,string>(StringComparer.OrdinalIgnoreCase);
        var flags=new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        string player=Path.Combine(path,"player.xml");
        if(File.Exists(player)){
            var doc=Xml(player);
            foreach(XmlElement wand in doc.SelectNodes("//AbilityComponent[@use_gun_script='1']")){
                var gun=wand.SelectSingleNode("gun_config") as XmlElement;
                if(gun==null)continue;
                string name=WandAnalysis.Name(wand.GetAttribute("sprite_file"));
                var config=WandConfig.Read(wand,gun,name,id=>SpellName(id));
                yield return new ExploreRow("法杖",name,"容量 "+gun.GetAttribute("deck_capacity")+" · 法力上限 "+wand.GetAttribute("mana_max"),null,
                    (gun.GetAttribute("shuffle_deck_when_empty")=="1"?"乱序":"顺序")+" · 每次施放 "+gun.GetAttribute("actions_per_round")){
                    Wand=config,Icon=art.Get(config.Sprite)};
                foreach(var spell in config.Cards){
                    string id=spell.Id;
                    if(!spells.ContainsKey(id))spells[id]=new List<string>();
                    spells[id].Add(name);
                }
            }
            foreach(XmlElement perk in doc.SelectNodes("//UIIconComponent[starts-with(@name,'$perk_')]"))
                perks[perk.GetAttribute("name").Substring(6)]=perk.GetAttribute("icon_sprite_file");
        }
        string folder=Path.Combine(path,"persistent","flags");
        if(Directory.Exists(folder))
            foreach(var file in Directory.GetFiles(folder).OrderBy(x=>x)){
                var key=Path.GetFileName(file);
                flags.Add(key);
                if(key.StartsWith("action_")&&!spells.ContainsKey(key.Substring(7)))spells[key.Substring(7)]=new List<string>();
                if(key.StartsWith("perk_")&&!perks.ContainsKey(key.Substring(5)))perks[key.Substring(5)]=null;
            }
        foreach(var pair in spells){
            var id=pair.Key;
            string detail=String.Join("、",pair.Value.GroupBy(x=>x).Select(g=>g.Key+" × "+g.Count()));
            if(flags.Contains("action_"+id))detail+=(detail==""?"":" · ")+"永久记录";
            yield return new ExploreRow("法术",SpellName(id),detail,true,id){
                SearchAlias=SpellAlias(id),
                Progress=pair.Value.Count==0?null:pair.Value.Count.ToString(),Icon=art.Get(WandAnalysis.Sprite(id))};
        }
        foreach(var pair in perks){
            var id=pair.Key;
            string detail=pair.Value==null?"永久记录":flags.Contains("perk_"+id)?"本局持有 · 永久记录":"本局持有";
            yield return new ExploreRow("天赋",Local(noitaLabels,"perk_",id),detail,true,id){
                Icon=art.Get(pair.Value)??art.Get("data/ui_gfx/perk_icons/"+id+".png")};
        }
        var sessions=Path.Combine(path,"stats","sessions");
        if(!Directory.Exists(sessions))yield break;
        var latest=Directory.GetFiles(sessions,"*_kills.xml").OrderByDescending(x=>x,StringComparer.OrdinalIgnoreCase).FirstOrDefault();
        if(latest==null)yield break;
        foreach(XmlElement kill in Xml(latest).SelectNodes("/Stats/kill_map/E").Cast<XmlElement>()
            .OrderBy(k=>k.GetAttribute("key")=="mine"||k.GetAttribute("key")=="potion_aggressive")){
            string id=kill.GetAttribute("key");
            string[] entry;
            enemyNames.Value.TryGetValue(id,out entry);
            bool trap=entry!=null&&entry.Length>2&&entry[2]=="prop";
            string icon=id=="mine"?"data/enemies_gfx/mine.png":id=="potion_aggressive"?"data/ui_gfx/items/potion_alchemist.png":"data/ui_gfx/animal_icons/"+id+".png";
            string original=Local(noitaLabels,"animal_",id);
            string label=entry==null?original:entry[1];
            string detail=original==label||original==id?id:original+" · "+id;
            yield return new ExploreRow(trap?"机关与道具":"怪物",label,trap?"最近一局摧毁":"最近一局击杀",true,detail){
                EnemyId=trap?null:id,Progress=kill.GetAttribute("value"),Icon=art.Get(icon)};
        }
    }
}
