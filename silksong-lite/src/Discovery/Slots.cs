using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using System.Text.RegularExpressions;

public static class Slots {
    static IEnumerable<string> Entries(string path){
        return Directory.Exists(path)?Directory.GetFileSystemEntries(path):new string[0];
    }
    static Game Slot(Game game,string title,string id,string source,int number,bool live){
        return new Game{Name=game.Name+" · "+title,SlotName=title,Source=source,Folder=game.Folder,
            Preset=game.Preset,Number=number,Live=live,Format=game.Format,RecoveryKeep=game.RecoveryKeep,Minutes=game.Minutes,
            Vault=Path.Combine(game.Vault,id??"slot01")};
    }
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
        var result=new List<Game>();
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
        }
        return result;
    }
    // Relative files or directories owned by this slot. Shared settings stay outside slot snapshots.
    public static IEnumerable<string> Parts(Game g,string root){
        if(g.Preset=="silksong"){
            string main="user"+g.Number+".dat";
            if(File.Exists(Path.Combine(root,main)))yield return main;
        }
    }
}
