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
    internal readonly List<ExploreRow> Rows=new List<ExploreRow>();
    readonly Dictionary<string,string> recorded=new Dictionary<string,string>();
    internal int Season,Day,Year;
    internal string Spouse,Farm;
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
            string date=Get(bond,"LastGiftDate/Season");
            int s=Array.IndexOf(Seasons,date.ToLowerInvariant());
            Social[name]=relation+"  ·  "+(Get(bond,"TalkedToToday")=="true"?"今天已交谈":"今天未交谈")+
                "  ·  今日送礼 "+Number(bond,"GiftsToday")+" 次"+
                (s<0?"":"\n上次送礼  第 "+Get(bond,"LastGiftDate/Year")+" 年"+"春夏秋冬"[s]+" "+Get(bond,"LastGiftDate/DayOfMonth")+" 日");
        }
        string[] skills={"farming","mining","foraging","fishing","combat"};
        string[] titles={"耕种","采矿","采集","钓鱼","战斗"};
        for(int i=0;i<skills.Length;i++){
            int level=Number(player,skills[i]+"Level");
            Rows.Add(new ExploreRow("技能",titles[i],"等级 "+level+" / 10",level>=10));
        }
        foreach(XmlNode pair in player.SelectNodes("fishCaught/item")){
            string id=Get(pair,"key").Replace("(O)","");
            string size=Get(pair,"value/*/int[2]");
            Rows.Add(new ExploreRow("垂钓记录",ValleyGifts.Item(id),"捕获 "+Get(pair,"value/*/int[1]")+" 次"+(size==""?"":" · 最大尺寸 "+size),null,id));
        }
        foreach(XmlNode pair in player.SelectNodes("basicShipped/item")){
            string id=Get(pair,"key").Replace("(O)","");
            Rows.Add(new ExploreRow("出货记录",ValleyGifts.Item(id),"累计出货 "+Get(pair,"value"),null,id));
        }
        foreach(XmlNode pair in player.SelectNodes("craftingRecipes/item")){
            int made=Number(pair,"value");
            Rows.Add(new ExploreRow("制作配方",Get(pair,"key"),"制作 "+made+" 次",made>0));
        }
        foreach(XmlNode pair in player.SelectNodes("cookingRecipes/item"))
            Rows.Add(new ExploreRow("烹饪配方",Get(pair,"key"),"已学会"));
    }
    internal IEnumerable<ValleyVisit> Visits(int season,int day,int time,bool rain,string npc=null){
        return ValleySchedule.Visits(npc,Seasons[season],day,time,rain,Year,Hearts,Spouse,Events,
            season==Season&&day==Day&&rain==Rain?recorded:null);
    }
    internal string Friendship(string npc){
        if(!Hearts.ContainsKey(npc))return "暂无交往记录";
        return "♥ "+(Hearts[npc]/250)+"  ·  "+Hearts[npc]+" 点  ·  本周送礼 "+Gifts[npc]+" 次";
    }
    internal IEnumerable<ExploreRow> People(){
        var names=Visits(Season,Day,1200,Rain).Select(v=>v.Name).Concat(Hearts.Keys).Distinct();
        foreach(var id in names.OrderByDescending(n=>Hearts.ContainsKey(n)?Hearts[n]:-1)){
            yield return new ExploreRow("村民",ValleyArt.Name(id),Friendship(id),null,id){Npc=id};
        }
    }
}
