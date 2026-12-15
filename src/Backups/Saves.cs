using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;

public static class Saves {
    public static void Run(Game game,string snapshot,bool automatic,string note){
        if(automatic){
            foreach(var slot in Slots.Read(game).Where(x=>x.Live)){
                Backup(slot,"自动备份");
            }
        }else if(snapshot==null){
            Backup(game,"手动备份",note);
        }else Restore(game,snapshot);
    }
    public static string Full(string p){return Path.GetFullPath(p).TrimEnd('\\')+"\\";}
    public static void Copy(string src,string dst){
        SavePaths.Guard(src);
        if(File.Exists(src)){File.Copy(src,dst);return;}
        Directory.CreateDirectory(dst);
        foreach(var p in Directory.GetFileSystemEntries(src)) Copy(p,Path.Combine(dst,Path.GetFileName(p)));
    }
    public static string[] History(Game g){
        if(!Directory.Exists(g.Vault))return new string[0];
        return Directory.GetDirectories(g.Vault,"backup_*").Where(x=>ChunkSnapshot.Present(x)||File.Exists(Path.Combine(x,"data.zip"))||File.Exists(Path.Combine(x,"data"))||Directory.Exists(Path.Combine(x,"data"))).OrderByDescending(x=>x,StringComparer.Ordinal).ToArray();
    }
    public static string Backup(Game g){return Backup(g,"手动备份");}
    public static string Backup(Game g,string kind,string note=""){
        if(g.Number<1||g.Number>4||!File.Exists(Path.Combine(g.Source,"user"+g.Number+".dat")))throw new IOException("未找到此槽位的主存档，请刷新后重试。");
        SavePaths.Guard(g.Vault);SavePaths.Guard(g.Source);
        if(Full(g.Vault).StartsWith(Full(g.Source),StringComparison.OrdinalIgnoreCase)||Full(g.Source).StartsWith(Full(g.Vault),StringComparison.OrdinalIgnoreCase))throw new IOException("存档和备份目录必须分开。");
        if(!(g.Folder?Directory.Exists(g.Source):File.Exists(g.Source)))throw new IOException("找不到存档，请检查路径。");
        Directory.CreateDirectory(g.Vault);
        string id=Guid.NewGuid().ToString("N"),tmp=Path.Combine(g.Vault,"pending-"+id),dst=Path.Combine(g.Vault,"backup_"+DateTime.Now.ToString("yyyyMMdd_HHmmss_fff"));
        Directory.CreateDirectory(tmp);
        try{
            string data=Path.Combine(tmp,"data");
            if(g.Number>0){
                var parts=Slots.Parts(g,g.Source).ToArray();
                if(parts.Length==0)throw new IOException("槽位中没有可备份的存档。");
                foreach(string rel in parts){
                    string target=Path.Combine(data,rel);
                    Directory.CreateDirectory(Path.GetDirectoryName(target));
                    Copy(Path.Combine(g.Source,rel),target);
                    if(g.Preset=="silksong"&&new FileInfo(target).Length==0)
                        throw new InvalidDataException("主存档为空，已取消备份。");
                }
            }else Copy(g.Source,data);


            if(g.Deduplicate)ChunkSnapshot.Pack(tmp);
            else if(g.Compress)SnapshotData.Pack(tmp,g.FastZip);
            if(kind=="导入备份")File.WriteAllText(Path.Combine(tmp,"partial"),"");
            if(note.Length>0)File.WriteAllText(Path.Combine(tmp,"note.txt"),note);
            File.WriteAllText(Path.Combine(tmp,"kind.txt"),kind);
            Directory.Move(tmp,dst);
        }finally{if(Directory.Exists(tmp))Directory.Delete(tmp,true);}
        return dst;
    }
    public static string ExportZip(Game slot,string snapshot){
        if(!History(slot).Contains(snapshot,StringComparer.OrdinalIgnoreCase)||!ChunkSnapshot.Present(snapshot))
            throw new IOException("请选择当前槽位的去重备份。");
        SavePaths.Guard(snapshot);
        string tmp=Path.Combine(slot.Vault,"pending-"+Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(tmp);
        try{
            ChunkSnapshot.Extract(snapshot,tmp);
            SnapshotData.Pack(tmp,false);
            foreach(string name in new[]{"note.txt","partial","hollow-knight.sha256","celeste.sha256"}){
                string from=Path.Combine(snapshot,name);
                if(File.Exists(from))Copy(from,Path.Combine(tmp,name));
            }
            File.WriteAllText(Path.Combine(tmp,"kind.txt"),"独立 ZIP");
            string dst=Path.Combine(slot.Vault,"backup_"+DateTime.Now.ToString("yyyyMMdd_HHmmss_fff"));
            Directory.Move(tmp,dst);
            return dst;
        }finally{if(Directory.Exists(tmp))Directory.Delete(tmp,true);}
    }
    public static void DeleteSnapshot(Game slot,string snapshot){
        string path=Path.GetFullPath(snapshot);
        if(!History(slot).Contains(path,StringComparer.OrdinalIgnoreCase))
            throw new IOException("所选备份已不存在或不属于当前槽位。");
        SavePaths.Guard(path);
        Microsoft.VisualBasic.FileIO.FileSystem.DeleteDirectory(path,
            Microsoft.VisualBasic.FileIO.UIOption.OnlyErrorDialogs,
            Microsoft.VisualBasic.FileIO.RecycleOption.SendToRecycleBin,
            Microsoft.VisualBasic.FileIO.UICancelOption.ThrowException);
    }
    public static void SetNote(string snapshot,string note){
        SavePaths.Guard(snapshot);
        string file=Path.Combine(snapshot,"note.txt");
        SavePaths.Guard(file);
        string temp=Path.Combine(snapshot,Guid.NewGuid().ToString("N")+".tmp");
        try{
            if(note.Length==0){File.Delete(file);return;}
            File.WriteAllText(temp,note);
            if(File.Exists(file))File.Replace(temp,file,null);else File.Move(temp,file);
        }finally{if(File.Exists(temp))File.Delete(temp);}
    }
    public static bool IsRecovery(string path){
        string file=Path.Combine(path,"kind.txt");
        return File.Exists(file)&&File.ReadAllText(file).Trim()=="恢复前备份";
    }
    public static void TrimRecovery(Game g){
        foreach(var path in History(g).Where(IsRecovery).Skip(Math.Max(1,g.RecoveryKeep))){
            SavePaths.Guard(path);
            Directory.Delete(path,true);
        }
    }
    public static void Restore(Game g,string snapshot){
        SnapshotData.Read(snapshot,path=>{RestoreData(g,path);return true;});
    }
    static void RestoreData(Game g,string snapshot){
        SavePaths.Guard(g.Source);SavePaths.Guard(g.Vault);
        if(g.Number>0){SlotRestore.Restore(g,snapshot);return;}
        throw new InvalidOperationException("请先选择丝之歌槽位。");
    }
}
