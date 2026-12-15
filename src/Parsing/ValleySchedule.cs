using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;

internal sealed class ValleyVisit {
    public string Name,Place,Note;
    public int X=-1,Y=-1,Time;
}

// A schedule describes the target of a walk, not the NPC's live position.
// Key order: https://stardewvalleywiki.com/Modding:Schedule_data
internal sealed class ValleySchedule {
    static readonly Dictionary<string,Dictionary<string,string>> routes=Load();
    static Dictionary<string,Dictionary<string,string>> Load(){
        var result=new Dictionary<string,Dictionary<string,string>>();
        using(var reader=new StreamReader(typeof(ValleySchedule).Assembly.GetManifestResourceStream("ValleySchedules"))){
            string line;
            while((line=reader.ReadLine())!=null){
                var f=line.Split('\t');
                if(!result.ContainsKey(f[0]))result[f[0]]=new Dictionary<string,string>(StringComparer.OrdinalIgnoreCase);
                result[f[0]].Add(f[1],f[2]);
            }
        }
        return result;
    }

    static readonly Dictionary<string,string> homes=new Dictionary<string,string>{
        {"Abigail","SeedShop"},{"Alex","JoshHouse"},{"Caroline","SeedShop"},{"Clint","Blacksmith"},
        {"Demetrius","ScienceHouse"},{"Elliott","ElliottHouse"},{"Emily","HaleyHouse"},{"Evelyn","JoshHouse"},
        {"George","JoshHouse"},{"Gus","Saloon"},{"Haley","HaleyHouse"},{"Harvey","HarveyRoom"},
        {"Jas","AnimalShop"},{"Jodi","SamHouse"},{"Kent","SamHouse"},{"Leah","LeahHouse"},
        {"Leo","IslandHut"},{"LeoMainland","LeoTreeHouse"},{"Lewis","ManorHouse"},{"Linus","Tent"},
        {"Marnie","AnimalShop"},{"Maru","ScienceHouse"},{"Pam","Trailer"},{"Penny","Trailer"},
        {"Pierre","SeedShop"},{"Robin","ScienceHouse"},{"Sam","SamHouse"},{"Sandy","SandyHouse"},
        {"Sebastian","SebastianRoom"},{"Shane","AnimalShop"},{"Vincent","SamHouse"},{"Willy","FishShop"},
        {"Wizard","WizardHouse"},{"Krobus","Sewer"},{"Dwarf","Mine"}
    };
    string season,week,festival;
    int day,time,festivalDay,year;
    bool rain,married;
    Dictionary<string,int> friendship;
    ISet<string> mail;
    Dictionary<string,string> table;
    bool Flag(string key){return mail!=null&&mail.Contains(key);}
    int Hearts(string npc){
        int value;
        return friendship!=null&&friendship.TryGetValue(npc,out value)?value/250:0;
    }
    internal static IEnumerable<ValleyVisit> At(string season,int day,int time,bool rain,int year,Dictionary<string,int> friendship,string spouse,ISet<string> mail=null){
        return Visits(null,season,day,time,rain,year,friendship,spouse,mail,null);
    }
    internal static IEnumerable<ValleyVisit> Day(string npc,string season,int day,bool rain,int year,Dictionary<string,int> friendship,string spouse,ISet<string> mail=null){
        return Visits(npc,season,day,2600,rain,year,friendship,spouse,mail,null);
    }
    internal static IEnumerable<ValleyVisit> Visits(string filter,string season,int day,int time,bool rain,int year,Dictionary<string,int> friendship,string spouse,ISet<string> mail,Dictionary<string,string> recorded){
        if(day<1||day>28)yield break;
        var plan=new ValleySchedule{season=season.ToLowerInvariant(),day=day,time=time,rain=rain,year=year,
            week=new[]{"Sun","Mon","Tue","Wed","Thu","Fri","Sat"}[day%7],friendship=friendship,mail=mail};
        if(plan.season=="spring"&&day>=15&&day<=17&&plan.Flag("ccVault")){plan.festival="DesertFestival";plan.festivalDay=day-14;}
        if(plan.season=="summer"&&(day==20||day==21)){plan.festival="TroutDerby";plan.festivalDay=day-19;}
        if(plan.season=="winter"&&(day==12||day==13)){plan.festival="SquidFest";plan.festivalDay=day-11;}
        bool moved=plan.Flag("leoMoved")||plan.Flag("LeoMoved")||plan.Flag("6497428");
        foreach(var pair in homes){
            if(pair.Key=="Kent"&&year<2||pair.Key=="Leo"&&moved||pair.Key=="LeoMainland"&&!moved)continue;
            string npc=pair.Key=="LeoMainland"?"Leo":pair.Key;
            if(filter!=null&&filter!=npc)continue;
            plan.married=String.Equals(npc,spouse,StringComparison.OrdinalIgnoreCase);
            string home=plan.married?"FarmHouse":pair.Value;
            var visit=new ValleyVisit{Name=npc,Place=home,Time=600,Note=plan.married?"农场":"住处"};
            var stops=filter!=null?new List<ValleyVisit>():null;
            if(routes.TryGetValue(pair.Key,out plan.table)){
                string saved=null;
                if(recorded!=null)recorded.TryGetValue(npc,out saved);
                plan.Apply(visit,home,stops,saved);
            }
            else visit.Note="常驻地点";
            if(stops!=null)foreach(var stop in stops)yield return stop;
            yield return visit;
        }
    }
    IEnumerable<string> Keys(string name){
        string prefix=married?"marriage_":"";
        if(festival!=null){yield return prefix+festival+"_"+festivalDay;yield return prefix+festival;}
        yield return prefix+season+"_"+day;
        if(married){
            if((name=="Harvey"||name=="Maru")&&(week=="Tue"||week=="Thu")||
                name=="Penny"&&(week=="Tue"||week=="Wed"||week=="Fri"))yield return "marriageJob";
            if(!rain)yield return "marriage_"+week;
            yield break;
        }
        // The vanilla schedule data has only six-heart variants.
        bool close=Hearts(name)>=6;
        if(close)yield return day+"_6";
        yield return day.ToString();
        if(name=="Pam"&&Flag("ccVault"))yield return "bus";
        if(rain)yield return "rain";
        if(close)yield return season+"_"+week+"_6";
        yield return season+"_"+week;
        if(close)yield return week+"_6";
        yield return week;
        yield return season;
        yield return "spring_"+week;
        yield return "spring";
    }
    string[] Resolve(string key,HashSet<string> visited){
        string route;
        if(key=="season"&&!table.ContainsKey(season))key="spring";
        else if(key=="season")key=season;
        if(key==null||!visited.Add(key)||!table.TryGetValue(key,out route))return new string[0];
        var parts=route.Split('/');
        int start=0;
        var first=parts[0].Split(' ');
        if(first[0]=="NOT"){
            for(int i=2;i+1<first.Length;i+=2)
                if(Hearts(first[i])>=int.Parse(first[i+1]))return Resolve("spring",visited);
            start=1;
        }
        if(first[0]=="MAIL")start=Flag(first[1])?2:1;
        if(parts[start].StartsWith("GOTO "))return Resolve(parts[start].Substring(5),visited);
        return parts.Skip(start).ToArray();
    }
    bool Closed(string place){
        bool community=Flag("ccIsComplete")&&!Flag("JojaMember");
        return place=="JojaMart"&&community||place=="CommunityCenter"&&!community||
            place=="Railroad"&&year==1&&(season=="spring"||season=="summer"&&day<3);
    }
    void Apply(ValleyVisit visit,string home,List<ValleyVisit> stops,string saved){
        var key=Keys(visit.Name).FirstOrDefault(table.ContainsKey);
        // A save can retain yesterday's schedule. Only resolve variants of today's chosen route.
        bool actualRain=key=="rain"&&(saved=="rain"||saved=="rain2")&&table.ContainsKey(saved);
        if(actualRain)key=saved;
        var route=Resolve(key,new HashSet<string>());
        if(route.Any(step=>{
            string place=step.Split(' ')[1];
            return Closed(place)&&!table.ContainsKey(place+"_Replacement");
        }))route=Resolve(table.ContainsKey("default")?"default":"spring",new HashSet<string>());
        foreach(string step in route){
            var part=step.Split(' ');
            int stamp=int.Parse(part[0].TrimStart('a'));
            if(stamp>time)break;
            if(stops!=null&&stamp>visit.Time)stops.Add(new ValleyVisit{Name=visit.Name,Time=visit.Time,Place=visit.Place,
                X=visit.X,Y=visit.Y,Note=visit.Note});
            visit.Time=stamp;
            if(part[1]=="bed"){visit.Place=home;visit.X=visit.Y=-1;visit.Note="回家休息";continue;}
            if(Closed(part[1])&&table.ContainsKey(part[1]+"_Replacement"))
                part=(part[0]+" "+table[part[1]+"_Replacement"]).Split(' ');
            int offset=part.Length==3?1:2;
            if(offset==2)visit.Place=part[1];
            visit.X=int.Parse(part[offset]);visit.Y=int.Parse(part[offset+1]);
            visit.Note=part[0][0]=='a'?"预计抵达":actualRain?"存档雨天路线":key=="rain"?"雨天日程":married?"婚后日程":"日程目标";
        }
        if(!actualRain&&key=="rain"&&table.ContainsKey("rain2"))visit.Note+=" · 另有随机路线";
    }
}
