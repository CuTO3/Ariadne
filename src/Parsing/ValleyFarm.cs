using System;
using System.IO;
using System.Linq;
using System.Xml;
using System.Collections.Generic;

internal sealed class ValleyFarm {
    internal static readonly string[] Seasons={"spring","summer","fall","winter"};
    internal readonly Dictionary<string,int> Hearts=new Dictionary<string,int>();
    internal readonly Dictionary<string,int> Gifts=new Dictionary<string,int>();
    internal readonly Dictionary<string,string> Social=new Dictionary<string,string>();
    internal readonly HashSet<string> Events=new HashSet<string>();
    internal readonly Dictionary<string,int> Fish=new Dictionary<string,int>(), Sizes=new Dictionary<string,int>(),
        Shipped=new Dictionary<string,int>(),Crafted=new Dictionary<string,int>(),Cooked=new Dictionary<string,int>();
    internal readonly HashSet<string> Recipes=new HashSet<string>();
    internal readonly Dictionary<string,int> Skills=new Dictionary<string,int>();
    readonly Dictionary<string,string> recorded=new Dictionary<string,string>();
    internal int Season,Day,Year,MasterySpent;
    internal long MasteryXp;
    internal readonly int[] Experience=new int[5];
    internal readonly HashSet<int> Professions=new HashSet<int>(),Mastered=new HashSet<int>();
    internal static readonly int[] Thresholds={0,10000,25000,45000,70000,100000};
    internal int MasteryLevel {get{return Thresholds.Count(t=>MasteryXp>=t)-1;}}
    internal string Spouse,Farm,Player,Money,Earnings,PlayTime,Mine,House;
    internal readonly Dictionary<string,int> Finds=new Dictionary<string,int>();
    internal readonly Dictionary<string,string> Relations=new Dictionary<string,string>();
    static readonly HashSet<string> Candidates=new HashSet<string>{
        "Abigail","Alex","Elliott","Emily","Haley","Harvey","Leah","Maru","Penny","Sam","Sebastian","Shane"
    };
    internal bool Rain;
    static string Get(XmlNode n,string path){
        var child=n.SelectSingleNode(path);
        return child==null?"":child.InnerText;
    }
    static int Number(XmlNode n,string path){
        int i;return int.TryParse(Get(n,path),out i)?i:0;
    }
    internal string Date {get{return "第 "+Year+" 年 · "+"春夏秋冬"[Season]+" "+Day+" 日";}}
    internal ValleyFarm(Game game,string folder){
        StardewFarms.RequirePair(folder,game.SlotName);
        var doc=new XmlDocument{XmlResolver=null};
        using(var xml=XmlReader.Create(Path.Combine(folder,game.SlotName),new XmlReaderSettings{
            DtdProcessing=DtdProcessing.Prohibit,XmlResolver=null,MaxCharactersInDocument=128*1024*1024}))doc.Load(xml);
        var save=doc.SelectSingleNode("/SaveGame");
        if(save==null||save["player"]==null)throw new InvalidDataException("找不到农场主数据。");
        var player=save["player"];
        Farm=Get(player,"farmName");Spouse=Get(player,"spouse");
        Player=Get(player,"name");Money=Get(player,"money");Earnings=Get(player,"totalMoneyEarned");
        Mine=Get(player,"deepestMineLevel");House=Get(player,"houseUpgradeLevel");
        long milliseconds;
        if(long.TryParse(Get(player,"millisecondsPlayed"),out milliseconds))
            PlayTime=milliseconds/3600000+" 小时 "+milliseconds/60000%60+" 分";
        Season=Array.IndexOf(Seasons,Get(save,"currentSeason").ToLowerInvariant());
        Day=Number(save,"dayOfMonth");Year=Number(save,"year");
        if(Season<0||Day<1||Day>28||Year<1)throw new InvalidDataException("无法识别农场日期。");
        Rain=Get(save,"isRaining")=="true";
        foreach(XmlNode npc in save.SelectNodes("locations/GameLocation/characters/NPC[dayScheduleName]"))
            recorded[Get(npc,"name")]=Get(npc,"dayScheduleName");
        foreach(XmlNode value in player.SelectNodes("mailReceived/*|eventsSeen/*"))Events.Add(value.InnerText);
        foreach(XmlNode pair in player.SelectNodes("friendshipData/item")){
            string name=Get(pair,"key");
            Hearts[name]=Number(pair,"value/Friendship/Points");
            Gifts[name]=Number(pair,"value/Friendship/GiftsThisWeek");
            var bond=pair.SelectSingleNode("value/Friendship");
            if(bond==null)continue;
            string status=Get(bond,"Status");
            string relation=status=="Dating"?"交往中":status=="Engaged"?"已订婚":status=="Divorced"?"已离婚":
                status=="Married"?(Get(bond,"RoommateMarriage")=="true"?"室友":"已婚"):"朋友";
            Relations[name]=relation;
            string date=Get(bond,"LastGiftDate/Season");
            int s=Array.IndexOf(Seasons,date.ToLowerInvariant());
            Social[name]=relation+"  ·  "+(Get(bond,"TalkedToToday")=="true"?"今天已交谈":"今天未交谈")+
                "  ·  今日送礼 "+Number(bond,"GiftsToday")+" 次"+
                (s<0?"":"\n上次送礼  第 "+Get(bond,"LastGiftDate/Year")+" 年"+"春夏秋冬"[s]+" "+Get(bond,"LastGiftDate/DayOfMonth")+" 日");
        }
        int index=0;
        foreach(XmlNode xp in player.SelectNodes("experiencePoints/int")){
            if(index==Experience.Length)break;
            Experience[index++]=Number(xp,".");
        }
        foreach(XmlNode job in player.SelectNodes("professions/int")){
            int id;if(int.TryParse(job.InnerText,out id))Professions.Add(id);
        }
        foreach(XmlNode stat in player.SelectNodes("stats/Values/item")){
            string key=Get(stat,"key");
            if(key=="MasteryExp")long.TryParse(Get(stat,"value"),out MasteryXp);
            if(key=="masteryLevelsSpent")MasterySpent=Number(stat,"value");
            int id;
            if(key.StartsWith("mastery_")&&int.TryParse(key.Substring(8),out id)&&Number(stat,"value")>0)Mastered.Add(id);
        }
        string[] skills={"farming","mining","foraging","fishing","combat"};
        string[] titles={"耕种","采矿","采集","钓鱼","战斗"};
        for(int i=0;i<skills.Length;i++){
            int level=Number(player,skills[i]+"Level");
            Skills[titles[i]]=level;
        }
        foreach(XmlNode pair in player.SelectNodes("fishCaught/item")){
            string id=Get(pair,"key").Replace("(O)","");
            Fish[id]=Number(pair,"value/*/int[1]");
            Sizes[id]=Number(pair,"value/*/int[2]");
        }
        foreach(XmlNode pair in player.SelectNodes("mineralsFound/item|archaeologyFound/item"))
            Finds[Get(pair,"key").Replace("(O)","")]=Number(pair,pair.ParentNode.Name=="mineralsFound"?"value":"value/*/int[1]");
        foreach(XmlNode pair in player.SelectNodes("basicShipped/item"))
            Shipped[Get(pair,"key").Replace("(O)","")]=Number(pair,"value");
        foreach(XmlNode pair in player.SelectNodes("craftingRecipes/item"))
            Crafted[Get(pair,"key")]=Number(pair,"value");
        foreach(XmlNode pair in player.SelectNodes("recipesCooked/item"))
            Cooked[Get(pair,"key").Replace("(O)","")]=Number(pair,"value");
        foreach(XmlNode pair in player.SelectNodes("cookingRecipes/item"))Recipes.Add(Get(pair,"key"));
    }
    internal IEnumerable<ValleyVisit> Visits(int season,int day,int time,bool rain,string npc=null){
        return ValleySchedule.Visits(npc,Seasons[season],day,time,rain,Year,Hearts,Spouse,Events,
            season==Season&&day==Day&&rain==Rain?recorded:null);
    }
    internal bool LivesHere(string npc){
        string relation;
        return Relations.TryGetValue(npc,out relation)?relation=="已婚"||relation=="室友":Spouse==npc;
    }
    internal int HeartLimit(string npc){
        if(LivesHere(npc))return 14;
        string relation;
        if(Candidates.Contains(npc)&&(!Relations.TryGetValue(npc,out relation)||(relation!="交往中"&&relation!="已订婚")))return 8;
        return 10;
    }
}
