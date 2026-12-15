using System;
using System.IO;
using System.Collections.Generic;
using System.Linq;
using System.Globalization;

internal sealed class Hallownest {
    internal static readonly string[] Areas={"遗忘十字路","皇家水道","呼啸悬崖","王国边缘","苍绿之径","雾之峡谷","真菌荒地","王后花园","深邃巢穴","德特茅斯","安息之地","水晶山峰","古老盆地","泪水之城"};
    internal static readonly string[] AreaNames={"Forgotten Crossroads","Royal Waterways","Howling Cliffs","Kingdom's Edge","Greenpath","Fog Canyon","Fungal Wastes","Queen's Gardens","Deepnest","Dirtmouth","Resting Grounds","Crystal Peak","Ancient Basin","City of Tears"};
    internal sealed class Site {
        public string Type,Id;
        public int Area,X,Y,W,H;
        public string Region {get{return Areas[Area];}}
    }
    internal static readonly List<Site> Sites=Atlas();
    static List<Site> Atlas(){
        var sites=new List<Site>();
        using(var reader=new StreamReader(typeof(Hallownest).Assembly.GetManifestResourceStream("Hallownest"))){
            string line;
            while((line=reader.ReadLine())!=null){
                var a=line.Split('\t');
                sites.Add(new Site{Type=a[0],Area=int.Parse(a[1]),Id=a[2],X=int.Parse(a[3]),Y=int.Parse(a[4]),
                    W=a.Length>5?int.Parse(a[5]):0,H=a.Length>6?int.Parse(a[6]):0});
            }
        }
        return sites;
    }
    internal readonly Dictionary<string,object> Data,Player;
    internal readonly HashSet<string> Visited,Mapped,Rescued;
    internal Hallownest(string file){
        Data=ProgressInfo.TeamCherryData(file);
        object p;
        if(Data==null||!Data.TryGetValue("playerData",out p)||(Player=p as Dictionary<string,object>)==null)
            throw new InvalidDataException("未找到原版角色数据。");
        Visited=Scenes("scenesVisited");Mapped=Scenes("scenesMapped");Rescued=Scenes("scenesGrubRescued");
    }
    HashSet<string> Scenes(string key){
        object value;
        var list=Player.TryGetValue(key,out value)?value as System.Collections.IList:null;
        return new HashSet<string>((list??new object[0]).OfType<string>(),StringComparer.Ordinal);
    }
    internal string Get(string key){
        object value;
        return Player.TryGetValue(key,out value)?Convert.ToString(value,CultureInfo.InvariantCulture):"";
    }
    internal string Respawn {get{return Get("respawnScene");}}
    internal Site Find(string scene){
        if(String.IsNullOrEmpty(scene))return null;
        if(scene=="Room_Final_Boss_Atrium")return Sites.FirstOrDefault(s=>s.Type=="egg");
        if(scene=="GG_Atrium")scene="GG_Waterways";
        return Sites.FirstOrDefault(s=>s.Id==scene&&s.Type=="room")??Sites.FirstOrDefault(s=>s.Id==scene);
    }
    internal string Location(){
        var site=Find(Respawn);
        if(Respawn=="Room_Final_Boss_Atrium")return "黑卵圣殿";
        if(Respawn=="GG_Atrium")return "神居";
        return site==null?Respawn:site.Region+" · "+Respawn;
    }
}