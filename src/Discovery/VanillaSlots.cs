using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Security.Cryptography;

// Original Windows saves only. No parsing, decryption, or directory restore.
internal static class VanillaSlots {
    internal const string HollowKnight="hollowknight", Celeste="celeste";
    internal static bool Supports(Game g){return g!=null&&(g.Preset==HollowKnight||g.Preset==Celeste);}
    static string Receipt(Game g){return g.Preset==Celeste?"celeste.sha256":"hollow-knight.sha256";}
    internal static bool HasReceipt(string snapshot){
        return File.Exists(Path.Combine(snapshot,"hollow-knight.sha256"))||File.Exists(Path.Combine(snapshot,"celeste.sha256"));
    }
    static IEnumerable<int> Indices(Game g){return g.Preset==Celeste?Enumerable.Range(0,3):Enumerable.Range(1,4);}
    static string MainFile(Game g,int i){return g.Preset==Celeste?i+".celeste":"user"+i+".dat";}
    static string Key(Game g,int i){return g.Preset==Celeste?"celeste-slot0"+(i+1):"hk-slot0"+i;}
    internal static bool LocalRoot(string path,string preset){
        if(String.IsNullOrEmpty(path)||!Path.IsPathRooted(path)||path.StartsWith(@"\\")||path.StartsWith("//"))return false;
        string root=Path.GetFullPath(path).TrimEnd(Path.DirectorySeparatorChar,Path.AltDirectorySeparatorChar);
        string suffix=preset==Celeste?Path.Combine("steamapps","common","Celeste","Saves"):Path.Combine("Team Cherry","Hollow Knight");
        if(!root.EndsWith(Path.DirectorySeparatorChar+suffix,StringComparison.OrdinalIgnoreCase))return false;
        if(Path.DirectorySeparatorChar=='\\'&&new DriveInfo(Path.GetPathRoot(root)).DriveType==DriveType.Network)return false;
        SavePaths.Guard(root);
        return true;
    }
    internal static List<Game> Read(Game game){
        var result=new List<Game>();
        if(!LocalRoot(game.Source,game.Preset)||!Directory.Exists(game.Source))return result;
        SavePaths.Guard(game.Vault);
        foreach(int i in Indices(game)){
            string name=MainFile(game,i);
            var slot=new Game{Preset=game.Preset,Name=game.Name+" · "+name,SlotName=name,Live=true,
                Source=Path.Combine(game.Source,name),Vault=Path.Combine(game.Vault,Key(game,i)),
                Compress=game.Compress,Minutes=game.Minutes,RecoveryKeep=game.RecoveryKeep};
            try{RequireSlot(slot);result.Add(slot);}
            catch(IOException){}catch(UnauthorizedAccessException){}catch(InvalidDataException){}
        }
        return result;
    }
    internal static void RequireSlot(Game slot){
        string name=Path.GetFileName(slot.Source),root=Path.GetDirectoryName(slot.Source);
        if(slot.Folder||slot.Number!=0||name!=slot.SlotName||
            !Indices(slot).Any(i=>name==MainFile(slot,i)&&Path.GetFileName(slot.Vault)==Key(slot,i))||
            !LocalRoot(root,slot.Preset))throw new InvalidDataException("请选择本机的原版槽位。");
        SavePaths.Guard(slot.Source);
        SavePaths.Guard(slot.Vault);
        string stem=Path.GetFileNameWithoutExtension(name);
        var files=Directory.GetFileSystemEntries(root).Select(Path.GetFileName).ToArray();
        bool modded=slot.Preset==Celeste
            ?files.Any(f=>f.StartsWith(stem+"-mod",StringComparison.OrdinalIgnoreCase)&&f.EndsWith(".celeste",StringComparison.OrdinalIgnoreCase))
            :files.Contains(stem+".modded.json",StringComparer.OrdinalIgnoreCase);
        if(!files.Contains(name,StringComparer.Ordinal)||modded||!File.Exists(slot.Source)||new FileInfo(slot.Source).Length==0)
            throw new InvalidDataException("找不到完整的原版主档，或检测到 Mod 侧车文件。");
    }
    static string Hash(string path){
        SavePaths.Guard(path);
        using(var stream=File.OpenRead(path))
        using(var sha=SHA256.Create()){
            if(stream.Length==0)throw new InvalidDataException("原版主档为空。");
            return BitConverter.ToString(sha.ComputeHash(stream)).Replace("-","");
        }
    }
    internal static void Seal(Game slot,string snapshot){
        string hash=Hash(Path.Combine(snapshot,"data"));
        if(hash!=Hash(slot.Source))throw new IOException("备份过程中主档发生变化，未保存。");
        File.WriteAllText(Path.Combine(snapshot,Receipt(slot)),slot.SlotName+" "+hash);
    }
    internal static void Verify(Game slot,string snapshot,string file){
        string receipt=Path.Combine(snapshot,Receipt(slot));
        SavePaths.Guard(receipt);
        if(!File.Exists(receipt)||new FileInfo(receipt).Length>100||
           File.ReadAllText(receipt)!=slot.SlotName+" "+Hash(file))
            throw new InvalidDataException("原版主档的槽位或备份校验不匹配。");
    }
}
