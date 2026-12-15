using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;

// Reference for IDs, categories and tag exceptions:
// https://stardewvalleywiki.com/Modding:Gift_taste_data
internal static class ValleyGifts {
    static readonly Dictionary<string,string[]> objects=Table("ValleyObjects").ToDictionary(x=>x[0]);
    static readonly Dictionary<string,HashSet<string>[]> rules=Table("ValleyGifts").ToDictionary(x=>x[0],
        x=>x[1].Split('/').Select(s=>new HashSet<string>(s.Split(new[]{' '},StringSplitOptions.RemoveEmptyEntries))).ToArray(),
        StringComparer.OrdinalIgnoreCase);
    static readonly int[] priority={0,3,1,2,4};

    static IEnumerable<string[]> Table(string name){
        using(var reader=new StreamReader(typeof(ValleyGifts).Assembly.GetManifestResourceStream(name))){
            string line;
            while((line=reader.ReadLine())!=null)yield return line.Split('\t');
        }
    }
    internal static IEnumerable<string> Favorites(string npc){
        HashSet<string>[] tastes;
        if(rules.TryGetValue(npc,out tastes))
            foreach(var id in tastes[0])if(objects.ContainsKey(id))yield return id;
    }
    public static string Item(string id){
        if(String.IsNullOrEmpty(id))return id;
        string[] data;
        string key=id.StartsWith("(O)")?id.Substring(3):id.StartsWith("(TR)")?id.Substring(4):id;
        return objects.TryGetValue(key,out data)?data[1]:id;
    }
    static int Taste(string[] item,HashSet<string>[] personal,out bool direct){
        var universal=rules["Universal"];
        string id=item[0],category=item[2];
        var tags=item.Length>6?item[6].Split(' '):new string[0];
        direct=false;
        int taste=4;
        bool specific=false;
        foreach(int i in priority){
            if(category!="0"&&universal[i].Contains(category)){taste=i;break;}
        }
        foreach(int i in priority){
            if(universal[i].Contains(id)||tags.Any(universal[i].Contains)){taste=i;specific=true;break;}
        }
        foreach(int i in priority){
            if(personal[i].Contains(id)){direct=true;return i;}
        }
        foreach(int i in priority){
            if(tags.Any(personal[i].Contains)||(!specific&&category!="0"&&personal[i].Contains(category)))return i;
        }
        if(taste==4&&!specific){
            int edible=int.Parse(item[3]);
            if(edible<0&&edible>-300)return 3;
            if(int.Parse(item[4])<20)return 2;
        }
        return taste;
    }
    public static string Describe(string npc,int taste){
        HashSet<string>[] personal;
        if(npc==null||!rules.TryGetValue(npc,out personal))return "";
        var favorite=new List<string>();
        var rest=new List<string>();
        foreach(var data in objects.Values){
            bool direct;
            if(data[5]=="1"&&Taste(data,personal,out direct)==taste)(direct?favorite:rest).Add(data[1]);
        }
        return String.Join("、",favorite.Concat(rest).Distinct());
    }
}
