using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Security.Cryptography;

// Original Windows game only. Files are opaque: no save parser or decryption.
internal static class HollowKnightSlots {
    internal const string Preset="hollowknight";
    internal const string Receipt="hollow-knight.sha256";

    internal static bool LocalRoot(string path){
        if(String.IsNullOrEmpty(path)||!Path.IsPathRooted(path)||path.StartsWith(@"\\")||path.StartsWith("//"))return false;
        string root=Path.GetFullPath(path).TrimEnd(Path.DirectorySeparatorChar,Path.AltDirectorySeparatorChar);
        if(!String.Equals(Path.GetFileName(root),"Hollow Knight",StringComparison.OrdinalIgnoreCase)||
           !String.Equals(Path.GetFileName(Path.GetDirectoryName(root)),"Team Cherry",StringComparison.OrdinalIgnoreCase))return false;
        if(Path.DirectorySeparatorChar=='\\'&&new DriveInfo(Path.GetPathRoot(root)).DriveType==DriveType.Network)return false;
        SavePaths.Guard(root);
        return true;
    }
    internal static List<Game> Read(Game game){
        var result=new List<Game>();
        if(!LocalRoot(game.Source)||!Directory.Exists(game.Source))return result;
        SavePaths.Guard(game.Vault);
        for(int i=1;i<=4;i++){
            string name="user"+i+".dat";
            var slot=new Game{Preset=Preset,Name=game.Name+" · "+name,SlotName=name,Live=true,
                Source=Path.Combine(game.Source,name),Vault=Path.Combine(game.Vault,"hk-slot0"+i),
                Compress=game.Compress,Minutes=game.Minutes,RecoveryKeep=game.RecoveryKeep};
            try{RequireSlot(slot);result.Add(slot);}
            catch(IOException){}catch(UnauthorizedAccessException){}catch(InvalidDataException){}
        }
        return result;
    }
    internal static void RequireSlot(Game slot){
        string name=Path.GetFileName(slot.Source),root=Path.GetDirectoryName(slot.Source);
        if(slot.Folder||slot.Number!=0||name!=slot.SlotName||
            !Enumerable.Range(1,4).Any(i=>name=="user"+i+".dat"&&Path.GetFileName(slot.Vault)=="hk-slot0"+i)||
            !LocalRoot(root))throw new InvalidDataException("请选择初代空洞骑士原版槽位。");
        SavePaths.Guard(slot.Source);
        SavePaths.Guard(slot.Vault);
        string mod=Path.GetFileNameWithoutExtension(name)+".modded.json";
        var files=Directory.GetFileSystemEntries(root).Select(Path.GetFileName).ToArray();
        if(!files.Contains(name,StringComparer.Ordinal)||files.Contains(mod,StringComparer.OrdinalIgnoreCase)||
           !File.Exists(slot.Source)||new FileInfo(slot.Source).Length==0)
            throw new InvalidDataException("找不到完整的原版主档，或检测到 Mod 侧车文件。");
    }
    static string Hash(string path){
        SavePaths.Guard(path);
        using(var stream=File.OpenRead(path))
        using(var sha=SHA256.Create()){
            if(stream.Length==0)throw new InvalidDataException("空洞骑士存档为空。");
            return BitConverter.ToString(sha.ComputeHash(stream)).Replace("-","");
        }
    }
    internal static void Seal(Game slot,string snapshot){
        string hash=Hash(Path.Combine(snapshot,"data"));
        if(hash!=Hash(slot.Source))throw new IOException("备份过程中主档发生变化，未保存。");
        File.WriteAllText(Path.Combine(snapshot,Receipt),slot.SlotName+" "+hash);
    }
    internal static void Verify(Game slot,string snapshot,string file){
        string receipt=Path.Combine(snapshot,Receipt);
        SavePaths.Guard(receipt);
        if(!File.Exists(receipt)||new FileInfo(receipt).Length>100||
           File.ReadAllText(receipt)!=slot.SlotName+" "+Hash(file))
            throw new InvalidDataException("初代空洞骑士的槽位或备份校验不匹配。");
    }
}
