using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;

internal sealed class ValleyEntry {
    internal string Id,Name,Group,Texture,Time,Season,Weather,Growth,Recipe,Materials,Description,Key,Location,Note,Npc;
    internal int Index,Price;
    internal int? Count;
    internal bool? Done;
    internal bool Craft {get{return !String.IsNullOrEmpty(Recipe)&&Group!="烹饪";}}
    internal static IEnumerable<ValleyEntry> Read(ValleyFarm farm){
        var descriptions=new Dictionary<string,string>();
        string file=Path.Combine(AppPaths.Root,"var","cache","Stardew","ValleyCatalog.tsv");
        try{
            if(File.Exists(file))foreach(var line in File.ReadLines(file)){
                var p=line.Split('\t');
                if(p.Length>=13)descriptions[p[12]]=p[11];
            }
        }catch(IOException){}catch(UnauthorizedAccessException){}
        using(var stream=typeof(ValleyEntry).Assembly.GetManifestResourceStream("ValleyCatalog"))
        using(var reader=new StreamReader(stream)){
            string line;
            while((line=reader.ReadLine())!=null){
                var p=line.Split('\t');
                var row=new ValleyEntry{Id=p[0],Name=p[1],Group=p[2],Texture=p[3],Index=int.Parse(p[4]),
                    Time=p[5],Season=p[6],Weather=p[7],Growth=p[8],Recipe=p[9],Materials=p[10].Replace("|","\n或  "),
                    Description=p[11],Key=p[12],Location=p.Length>13?p[13]:""};
                if(int.TryParse(row.Description,out row.Price))row.Description="";
                string text;
                if(descriptions.TryGetValue(row.Key,out text)&&!String.IsNullOrWhiteSpace(text)&&text!=row.Description)
                    row.Description=text+(row.Description==""?"":"\n"+row.Description);
                row.Progress(farm);
                yield return row;
            }
        }
        foreach(var id in farm.Visits(farm.Season,farm.Day,1200,farm.Rain).Select(v=>v.Name).Concat(farm.Hearts.Keys).Distinct().OrderByDescending(n=>farm.Hearts.ContainsKey(n)?farm.Hearts[n]:-1)){
            yield return new ValleyEntry{Group="村民",Npc=id,Key=id,Name=ValleyArt.Name(id)};
        }
    }
    void Progress(ValleyFarm farm){
        int n;
        if(Group=="鱼类"){
            Done=farm.Fish.TryGetValue(Id,out n)&&n>0;
            if(Done.Value){
                Count=n;
                if(farm.Sizes[Id]>0)Note="最大尺寸  "+farm.Sizes[Id];
            }
        }else if(Craft){
            var known=Recipe.Split('|').Where(farm.Crafted.ContainsKey).ToList();
            if(known.Count>0)Count=known.Sum(k=>farm.Crafted[k]);
            Done=Count>0;
        }else if(Group=="烹饪"&&Recipe!=""){
            if(farm.Cooked.TryGetValue(Id,out n)&&n>0)Count=n;
            else if(Recipe.Split('|').Any(farm.Recipes.Contains))Count=0;
            Done=Count>0;
        }else if(Key.StartsWith("(O)")){
            if((farm.Finds.TryGetValue(Id,out n)||farm.Shipped.TryGetValue(Id,out n))&&n>0){
                Count=n;Done=true;
            }else if(Group=="作物")Done=false;
        }
    }
}
