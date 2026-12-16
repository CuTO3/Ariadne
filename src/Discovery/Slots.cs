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
            Preset=game.Preset,Number=number,Live=live,Format=game.Format,RecoveryKeep=game.RecoveryKeep,Minutes=game.Minutes,
            Vault=Path.Combine(game.Vault,id??"slot01")};
    }
    static bool IsNoitaSlot(string path){return Regex.IsMatch(Path.GetFileName(path),@"^save\d\d$",RegexOptions.IgnoreCase);}
    internal static uint ActiveSteam(){
        try{
            object value=Microsoft.Win32.Registry.GetValue(@"HKEY_CURRENT_USER\Software\Valve\Steam\ActiveProcess","ActiveUser",null);
            return value is int?unchecked((uint)(int)value):0;
        }catch(System.Security.SecurityException){return 0;}
        catch(UnauthorizedAccessException){return 0;}
        catch(IOException){return 0;}
    }
    internal static string SelectAccount(string root,List<string> paths,uint active){
        var all=paths.Distinct(StringComparer.OrdinalIgnoreCase).ToList();
        if(all.Count<=1)return all.FirstOrDefault()??root;
        var numeric=all.Where(p=>p!=root&&Regex.IsMatch(Path.GetFileName(p),@"^\d+$")).ToList();
        if(active!=0&&numeric.Count>0){
            string shortPath=Path.Combine(root,active.ToString());
            string longPath=Path.Combine(root,(76561197960265728UL+active).ToString());
            if(Directory.Exists(shortPath))return shortPath;
            if(Directory.Exists(longPath))return longPath;
            return numeric.Contains(longPath)&&!numeric.Contains(shortPath)?longPath:shortPath;
        }
        var local=all.Where(Directory.Exists).ToList();
        var used=local.Where(p=>Enumerable.Range(1,4).Any(i=>File.Exists(Path.Combine(p,"user"+i+".dat")))).ToList();
        var choices=used.Count>0?used:local.Count>0?local:all;
        return choices.Count>1?null:choices.FirstOrDefault()??root;
    }
    public static List<Game> Read(Game g){
        if(g.Preset==null&&g.MultipleSlots)return CustomSlots.Read(g);
        if(VanillaSlots.Supports(g))return VanillaSlots.Read(g);
        var result=new List<Game>();
        if(g.Preset=="deltarune"){
            for(int chapter=1;chapter<=5;chapter++)for(int i=0;i<3;i++){
                int number=(chapter-1)*3+i+1;
                var slot=Slot(g,"第 "+chapter+" 章 · 槽 "+(i+1),"filech"+chapter+"_"+i,g.Source,number,false);
                slot.Live=Parts(slot,g.Source).Any();
                result.Add(slot);
            }
            // Keep access to directory backups made before per-slot support.
            var old=Slot(g,"旧版整目录","slot01",g.Source,0,false);
            if(Directory.Exists(old.Vault)&&Entries(old.Vault).Any())result.Add(old);
            return result;
        }
        if(g.Preset==StardewFarms.Preset){
            foreach(string name in StardewFarms.Names(g)){
                string path=Path.Combine(g.Source,name);
                var farm=Slot(g,name,StardewFarms.Prefix+name,path,0,Directory.Exists(path));
                if(StardewFarms.Available(farm))result.Add(farm);
            }
            return result;
        }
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
            string account=SelectAccount(g.Source,accounts,ActiveSteam());
            if(account==null)return result;
            {
                string key=account==g.Source?"root":Path.GetFileName(account);
                for(int i=1;i<=4;i++){
                    var title="槽位 "+i;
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
    internal static IEnumerable<string> DeltaFiles(int number){
        if(number<1||number>15)yield break;
        int i=number-1;
        string prefix="filech"+(i/3+1)+"_";
        yield return prefix+i%3;
        yield return prefix+(i%3+3);
    }
    public static IEnumerable<string> Parts(Game g,string root){
        if(g.Preset=="deltarune"){
            foreach(string name in DeltaFiles(g.Number))if(File.Exists(Path.Combine(root,name)))yield return name;
            yield break;
        }
        if(g.Preset=="silksong"){
            string main="user"+g.Number+".dat";
            if(File.Exists(Path.Combine(root,main)))yield return main;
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
