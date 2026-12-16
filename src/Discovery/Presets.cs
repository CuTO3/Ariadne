using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;

public static class Presets {
    public static void Load(List<Game> games,string home){
        string low=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile),@"AppData\LocalLow");
        Add(games,home,"noita","Noita",Path.Combine(low,@"Nolla_Games_Noita\save00"));
        Add(games,home,"silksong","Hollow Knight: Silksong",Path.Combine(low,@"Team Cherry\Hollow Knight Silksong"));
        string local=Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
        AddIsolated(games,home,Path.Combine(local,"UNDERTALE"),"undertale","UNDERTALE");
        AddIsolated(games,home,Path.Combine(local,"DELTARUNE"),"deltarune","DELTARUNE");
        AddIsolated(games,home,Path.Combine(low,@"TheGameKitchen\Blasphemous\Savegames"),"blasphemous","Blasphemous");
        var libraries=SteamLibraries().ToArray();
        var installs=libraries.Select(x=>Path.Combine(x,@"steamapps\common\SlayTheSpire"));
        Add(games,home,"spire","Slay the Spire",installs.FirstOrDefault(Directory.Exists)??installs.First());
        string spire2=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),"SlayTheSpire2","steam");
        Add(games,home,"spire2","Slay the Spire 2",spire2);
        Add(games,home,"spire2mod","Slay the Spire 2 with Mod",spire2);
        Add(games,home,"cultist","Cultist Simulator",Path.Combine(low,@"Weather Factory\Cultist Simulator\save.json"));
        AddIsolated(games,home,Path.Combine(low,"Team Cherry","Hollow Knight"),VanillaSlots.HollowKnight,"Hollow Knight");
        if(!games.Any(g=>g.Preset==VanillaSlots.Celeste))
            AddIsolated(games,home,CelestePath(libraries),VanillaSlots.Celeste,"Celeste");
        AddStardew(games,home,Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),"StardewValley","Saves"));
    }
    internal static string CelestePath(IEnumerable<string> libraries){
        string fallback=null,installed=null;
        foreach(string library in libraries){
            if(String.IsNullOrWhiteSpace(library))continue;
            try{
                string path=Path.Combine(library,"steamapps","common","Celeste","Saves");
                if(!VanillaSlots.LocalRoot(path,VanillaSlots.Celeste))continue;
                if(Directory.Exists(path))return path;
                if(installed==null&&Directory.Exists(Path.GetDirectoryName(path)))installed=path;
                if(fallback==null)fallback=path;
            }catch(IOException){}catch(UnauthorizedAccessException){}catch(ArgumentException){}catch(NotSupportedException){}
        }
        return installed??fallback??String.Empty;
    }
    internal static void AddStardew(List<Game> games,string home,string source){
        AddIsolated(games,home,source,StardewFarms.Preset,"Stardew Valley");
    }
    internal static void AddIsolated(List<Game> games,string home,string source,string preset,string name){
        if(games.Any(g=>g.Preset==preset))return;
        // A custom game may already own this vault. Never share its history.
        string folder=name;
        for(int i=2;games.Any(g=>String.Equals(g.GameFolder,folder,StringComparison.OrdinalIgnoreCase));i++)
            folder=name+" ("+i+")";
        games.Add(new Game{Name=name,Preset=preset,Folder=true,Source=source,Minutes=0,
            GameFolder=folder,Vault=Path.Combine(home,folder)});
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
        if(existing!=null){
            if((id=="silksong" && existing.Name=="空洞骑士：丝之歌") ||
               (id=="spire" && existing.Name=="杀戮尖塔")) existing.Name=name;
            return;
        }
        games.Add(new Game{Name=name,Preset=id,Source=source,Folder=id!="cultist",Vault=Path.Combine(home,name.Replace(":","")),GameFolder=name.Replace(":","")});
    }
}
