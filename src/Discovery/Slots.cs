using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using System.Text.RegularExpressions;

public static class Slots {
    static readonly string[] SpireDirs={"preferences","saves","runs","betaPreferences","betaSaves","betaRuns"};
    static IEnumerable<string> Entries(string path){
        return Directory.Exists(path)?Directory.GetFileSystemEntries(path):new string[0];
    }
    static Game Slot(Game game,string title,string id,string source,int number,bool live){
        return new Game{Name=game.Name+" · "+title,SlotName=title,Source=source,Folder=game.Folder,
            Preset=game.Preset,Number=number,Live=live,RecoveryKeep=game.RecoveryKeep,Keep=game.Keep,Minutes=game.Minutes,
            Vault=Path.Combine(game.Vault,id??"slot01")};
    }
    static bool IsNoitaSlot(string path){return Regex.IsMatch(Path.GetFileName(path),@"^save\d\d$",RegexOptions.IgnoreCase);}
    public static List<Game> Read(Game g){
        if(g.Preset==null&&g.MultipleSlots)return CustomSlots.Read(g);
        var result=new List<Game>();
        if(g.Preset=="spire2"||g.Preset=="spire2mod"){
            var accounts=Entries(g.Source).Where(p=>Directory.Exists(p)&&Regex.IsMatch(Path.GetFileName(p),@"^\d+$"))
                .Select(Path.GetFileName).ToList();
            string vaultParent=Path.GetDirectoryName(g.Vault);
            string prefix=Path.GetFileName(g.Vault)+" @";
            accounts.AddRange(Entries(vaultParent).Select(Path.GetFileName).Where(n=>n.StartsWith(prefix,StringComparison.OrdinalIgnoreCase))
                .Select(n=>n.Substring(prefix.Length)).Where(n=>Regex.IsMatch(n,@"^\d+$")));
            var ids=accounts.Distinct().OrderBy(n=>n).ToList();
            foreach(string account in ids){
                string profileRoot=Path.Combine(g.Source,account);
                if(g.Preset=="spire2mod")profileRoot=Path.Combine(profileRoot,"modded");
                for(int i=1;i<=3;i++){
                    string profile=Path.Combine(profileRoot,"profile"+i);
                    bool live=Entries(Path.Combine(profile,"saves")).Any(p=>File.Exists(p)&&
                        (Path.GetFileName(p)=="progress.save"||Path.GetFileName(p).StartsWith("current_run")&&p.EndsWith(".save")));
                    var slot=Slot(g,"档案 "+i+(ids.Count>1?" · "+account:""),"slot"+i.ToString("00"),profile,0,live);
                    slot.Vault=Path.Combine(g.Vault+" @"+account,"slot"+i.ToString("00"));
                    result.Add(slot);
                }
            }
            return result;
        }
        if(g.Preset=="silksong"){
            var accounts=Entries(g.Source).Where(p=>Directory.Exists(p)&&Regex.IsMatch(Path.GetFileName(p),@"^(\d+|default)$",RegexOptions.IgnoreCase)).ToList();
            if( Entries(g.Source).Any(p=>Regex.IsMatch(Path.GetFileName(p),@"^user[1-4]\.dat$")))accounts.Add(g.Source);
            string parent=Path.GetDirectoryName(g.Vault);
            foreach(string dir in Entries(parent).Where(Directory.Exists)){
                var m=Regex.Match(Path.GetFileName(dir),"^"+Regex.Escape(g.GameFolder??Path.GetFileName(g.Vault))+@" @([0-9]+|default)$");
                if(m.Success)accounts.Add(Path.Combine(g.Source,m.Groups[1].Value));
            }
            if(accounts.Count==0)accounts.Add(g.Source);
            foreach(string account in accounts.Distinct(StringComparer.OrdinalIgnoreCase).OrderBy(p=>p)){
                string key=account==g.Source?"root":Path.GetFileName(account);
                for(int i=1;i<=4;i++){
                    var title="槽位 "+i+(accounts.Distinct(StringComparer.OrdinalIgnoreCase).Count()>1?" · "+key:"");
                    var slot=Slot(g,title,"slot"+i.ToString("00"),account,i,File.Exists(Path.Combine(account,"user"+i+".dat")));
                    if(key!="root")slot.Vault=Path.Combine(g.Vault+" @"+key,"slot"+i.ToString("00"));
                    result.Add(slot);
                }
            }
        }else if(g.Preset=="spire"){
            for(int i=1;i<=3;i++){
                var slot=Slot(g,"档案 "+i,"slot"+i.ToString("00"),g.Source,i,false);
                slot.Live=Parts(slot,g.Source).Any();result.Add(slot);
            }
        }else if(g.Preset=="noita" && (IsNoitaSlot(g.Source)||Entries(g.Source).Any(p=>Directory.Exists(p)&&IsNoitaSlot(p)))){
            string parent=IsNoitaSlot(g.Source)?Path.GetDirectoryName(g.Source):g.Source;
            var names=Entries(parent).Where(Directory.Exists).Select(Path.GetFileName)
                .Concat(Entries(g.Vault).Select(Path.GetFileName).Where(n=>Regex.IsMatch(n,@"^slot\d{2,3}$") && int.Parse(n.Substring(4))>0).Select(n=>"save"+(int.Parse(n.Substring(4))-1).ToString("00"))).Concat(new[]{Path.GetFileName(g.Source)})
                .Where(n=>Regex.IsMatch(n,@"^save\d\d$",RegexOptions.IgnoreCase)).Select(n=>n.ToLowerInvariant()).Distinct().OrderBy(n=>n);
            foreach(string name in names){
                string path=Path.Combine(parent,name);
                result.Add(Slot(g,name, "slot"+(int.Parse(name.Substring(4))+1).ToString("00"),path,0,
                    Entries(path).Any(p=>!String.Equals(Path.GetFileName(p),"steam_autocloud.vdf",StringComparison.OrdinalIgnoreCase))));
            }
        }else{
            result.Add(Slot(g,"当前存档","slot"+Math.Max(1,g.SingleSlotId).ToString("00"),g.Source,0,g.Folder?Directory.Exists(g.Source):File.Exists(g.Source)));
        }
        return result;
    }
    // Relative files or directories owned by this slot. Shared settings stay outside slot snapshots.
    public static IEnumerable<string> Parts(Game g,string root){
        if(g.Preset=="silksong"){
            string user="user"+g.Number;
            foreach(string p in Entries(root)){
                string n=Path.GetFileName(p);
                if((File.Exists(p)&&Regex.IsMatch(n,"^"+user+@"(?:_\d+(?:\.\d+)*)?\.dat(?:\.bak\d*)?$",RegexOptions.IgnoreCase))
                    ||(Directory.Exists(p)&&String.Equals(n,"Restore_Points"+g.Number,StringComparison.OrdinalIgnoreCase)))yield return n;
            }
        }else{
            foreach(string dir in SpireDirs){
                string baseDir=Path.Combine(root,dir);SavePaths.Guard(baseDir);
                foreach(string p in Entries(baseDir)){
                    string n=Path.GetFileName(p);
                    bool owned=g.Number==1?!Regex.IsMatch(n,@"^\d+_"):n.StartsWith((g.Number-1)+"_",StringComparison.Ordinal);
                    if(owned && !Regex.IsMatch(n,@"^(steam_autocloud\.vdf|STSSaveSlots.*|STS(GameplaySettings|Sound|InputSettings).*|STSGraphics.*)$",RegexOptions.IgnoreCase))
                        yield return Path.Combine(dir,n);
                }
            }
        }
    }
}
