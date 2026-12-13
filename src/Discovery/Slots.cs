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
            Preset=game.Preset,Number=number,Live=live,RecoveryKeep=game.RecoveryKeep,Minutes=game.Minutes,
            Vault=Path.Combine(game.Vault,id??"slot01")};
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
        }
    }
}
