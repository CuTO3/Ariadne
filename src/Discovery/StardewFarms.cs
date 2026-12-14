using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using System.Text.RegularExpressions;

// The folder identifies a save, not its display name or its position in a list.
internal static class StardewFarms {
    internal const string Preset="stardew";
    internal const string Prefix="farm-";
    static bool ValidName(string name){
        return !String.IsNullOrEmpty(name)&&Regex.IsMatch(name,@"^[\p{L}\p{N}][\p{L}\p{N}\p{M} _'-]*_[0-9]+\z")
            &&!Regex.IsMatch(name,@"^(?:temp|tmp|backup|backups|pending|old)_",RegexOptions.IgnoreCase|RegexOptions.CultureInvariant);
    }
    static void CheckTree(string folder){
        var pending=new Stack<string>();
        pending.Push(folder);
        while(pending.Count>0){
            foreach(var child in Directory.EnumerateFileSystemEntries(pending.Pop())){
                var attributes=File.GetAttributes(child);
                if((attributes&FileAttributes.ReparsePoint)!=0)throw new IOException("存档不能包含链接。");
                if((attributes&FileAttributes.Directory)!=0)pending.Push(child);
            }
        }
    }
    internal static void RequirePair(string folder,string name){
        SavePaths.Guard(folder);
        CheckTree(folder);
        var files=Directory.GetFiles(folder).Select(Path.GetFileName).ToArray();
        foreach(string file in new[]{name,"SaveGameInfo"}){
            if(!files.Contains(file,StringComparer.Ordinal)||new FileInfo(Path.Combine(folder,file)).Length==0)
                throw new InvalidDataException("星露谷存档缺少完整的主档或 SaveGameInfo。");
        }
    }
    internal static void RequireSlot(Game slot){
        if(!slot.Folder||slot.Number!=0||!ValidName(slot.SlotName)||
            Path.GetFileName(slot.Source)!=slot.SlotName||Path.GetFileName(slot.Vault)!=Prefix+slot.SlotName)
            throw new InvalidDataException("请先选择单个星露谷农场存档。");
        SavePaths.Guard(slot.Source);
        SavePaths.Guard(slot.Vault);
    }
    internal static IEnumerable<string> Names(Game game){
        SavePaths.Guard(game.Source);
        SavePaths.Guard(game.Vault);
        var names=new SortedSet<string>(StringComparer.OrdinalIgnoreCase);
        if(Directory.Exists(game.Source))
            foreach(string dir in Directory.GetDirectories(game.Source))names.Add(Path.GetFileName(dir));
        if(Directory.Exists(game.Vault))
            foreach(string dir in Directory.GetDirectories(game.Vault,Prefix+"*"))names.Add(Path.GetFileName(dir).Substring(Prefix.Length));
        return names.Where(ValidName);
    }
    internal static bool Available(Game slot){
        try{
            RequireSlot(slot);
            if(slot.Live)RequirePair(slot.Source,slot.SlotName);
            else if(File.Exists(slot.Source)||Saves.History(slot).Length==0)return false;
            return true;
        }catch(IOException){return false;}
         catch(UnauthorizedAccessException){return false;}
         catch(InvalidDataException){return false;}
    }
    internal static bool SafeSnapshot(string path){
        try{
            SavePaths.Guard(path);
            foreach(string child in Directory.EnumerateFileSystemEntries(path))
                if((File.GetAttributes(child)&FileAttributes.ReparsePoint)!=0)return false;
            return !File.Exists(Path.Combine(path,"partial"));
        }catch(IOException){return false;}
         catch(UnauthorizedAccessException){return false;}
    }
}
