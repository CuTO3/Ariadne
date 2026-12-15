using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;

public static class Presets {
    public static void Load(List<Game> games,string home){
        string low=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile),@"AppData\LocalLow");
        Add(games,home,"silksong","Hollow Knight: Silksong",Path.Combine(low,@"Team Cherry\Hollow Knight Silksong"));
    }
    public static IEnumerable<string> SteamLibraries(){
        string steam=(string)Microsoft.Win32.Registry.GetValue(@"HKEY_CURRENT_USER\Software\Valve\Steam","SteamPath",null)
            ?? Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFilesX86),"Steam");
        var roots=new List<string>{steam};
        string libraries=Path.Combine(steam,@"steamapps\libraryfolders.vdf");
        try{
            if(File.Exists(libraries))foreach(string line in File.ReadLines(libraries)){
                var values=line.Split('"');
                if(values.Length>=4 && values[1]=="path")roots.Add(values[3].Replace(@"\\",@"\"));
            }
        }catch(IOException){}catch(UnauthorizedAccessException){}
        return roots.Distinct(StringComparer.OrdinalIgnoreCase);
    }
    static void Add(List<Game> games,string home,string id,string name,string source){
        var existing=games.FirstOrDefault(x=>x.Preset==id);
        if(existing!=null)return;
        games.Add(new Game{Name=name,Preset=id,Source=source,Folder=true,Vault=Path.Combine(home,id),GameFolder=id});
    }
}
