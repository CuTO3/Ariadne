using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;

public static class Saves {
    public static void Run(Game game,string snapshot,bool automatic,string note,Action<string> warn=null){
        if(automatic){
            foreach(var slot in Slots.Read(game).Where(x=>x.Live)){
                Backup(slot,"自动备份");
            }
        }else if(snapshot==null){
            Backup(game,"手动备份",note);
        }else Restore(game,snapshot,warn);
    }
    public static string Full(string p){return Path.GetFullPath(p).TrimEnd(Path.DirectorySeparatorChar)+Path.DirectorySeparatorChar;}
    public static void Copy(string src,string dst){
        SavePaths.Guard(src);
        if(File.Exists(src)){File.Copy(src,dst);return;}
        Directory.CreateDirectory(dst);
        foreach(var p in Directory.GetFileSystemEntries(src)) Copy(p,Path.Combine(dst,Path.GetFileName(p)));
    }
    static bool SafeFullSnapshot(string path){
        try{
            SavePaths.Guard(path);
            foreach(string child in Directory.EnumerateFileSystemEntries(path))
                if((File.GetAttributes(child)&FileAttributes.ReparsePoint)!=0)return false;
            return !File.Exists(Path.Combine(path,"partial"));
        }catch(IOException){return false;}
         catch(UnauthorizedAccessException){return false;}
    }
    public static string[] History(Game g){
        if(VanillaSlots.Supports(g))VanillaSlots.RequireSlot(g);
        if(g.Preset==StardewFarms.Preset)StardewFarms.RequireSlot(g);
        if(!Directory.Exists(g.Vault))return new string[0];
        return Directory.GetDirectories(g.Vault,"backup_*")
            .Where(x=>(g.Preset!=StardewFarms.Preset&&!VanillaSlots.Supports(g))||SafeFullSnapshot(x))
            .Where(x=>ChunkSnapshot.Present(x)||File.Exists(Path.Combine(x,"data.zip"))||File.Exists(Path.Combine(x,"data"))||Directory.Exists(Path.Combine(x,"data"))).OrderByDescending(x=>x,StringComparer.Ordinal).ToArray();
    }
    public static string Backup(Game g){return Backup(g,"手动备份");}
    public static string Backup(Game g,string kind,string note=""){
        SavePaths.Guard(g.Vault);SavePaths.Guard(g.Source);
        if(VanillaSlots.Supports(g))VanillaSlots.RequireSlot(g);
        if(g.Preset==StardewFarms.Preset){
            StardewFarms.RequireSlot(g);
            StardewFarms.RequirePair(g.Source,g.SlotName);
        }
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
            }else if(g.Preset=="spire"){
                var parts=SpireParts.Where(x=>Directory.Exists(Path.Combine(g.Source,x))).ToList();
                if(parts.Count==0)throw new IOException("请选择含 preferences 或 saves 等存档目录的杀戮尖塔安装目录。");
                Directory.CreateDirectory(data);
                foreach(string part in parts)Copy(Path.Combine(g.Source,part),Path.Combine(data,part));
            }else Copy(g.Source,data);


            if(g.Preset==StardewFarms.Preset)StardewFarms.RequirePair(data,g.SlotName);
            if(VanillaSlots.Supports(g))VanillaSlots.Seal(g,tmp);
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
        WriteMetadata(snapshot,"note.txt",note);
    }
    static void WriteMetadata(string snapshot,string name,string note){
        SavePaths.Guard(snapshot);
        string file=Path.Combine(snapshot,name);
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
    static readonly string[] SpireParts={"preferences","saves","runs","betaPreferences","betaSaves","betaRuns"};
    static void RestoreSpire(Game g,string snapshot){
        string data=Path.Combine(snapshot,"data");
        if(!SpireParts.Any(x=>Directory.Exists(Path.Combine(data,x))))throw new IOException("备份缺少游戏数据。");
        if(SpireParts.Any(x=>Directory.Exists(Path.Combine(g.Source,x))))Backup(g,"恢复前备份");
        string stage=Path.Combine(g.Source,".restore-"+Guid.NewGuid().ToString("N"));
        string previous=Path.Combine(stage,"previous");
        Directory.CreateDirectory(previous);
        var moved=new List<string>();var installed=new List<string>();
        foreach(string part in SpireParts)
            if(Directory.Exists(Path.Combine(data,part)))Copy(Path.Combine(data,part),Path.Combine(stage,part));
        try{
            foreach(string part in SpireParts){
                string live=Path.Combine(g.Source,part);
                if(Directory.Exists(live)){Directory.Move(live,Path.Combine(previous,part));moved.Add(part);}
                if(Directory.Exists(Path.Combine(stage,part))){Directory.Move(Path.Combine(stage,part),live);installed.Add(part);}
            }
        }catch{
            foreach(string part in installed)Directory.Move(Path.Combine(g.Source,part),Path.Combine(stage,part));
            foreach(string part in moved)Directory.Move(Path.Combine(previous,part),Path.Combine(g.Source,part));
            throw;
        }
        Directory.Delete(stage,true);TrimRecovery(g);
    }
    static void Move(string a,string b,bool folder){if(folder)Directory.Move(a,b);else File.Move(a,b);}
    const string CountFile="restore-count.txt";
    internal static long RestoreCount(string snapshot){
        string file=Path.Combine(snapshot,CountFile);
        if(!File.Exists(file))return 0;
        SavePaths.Guard(file);
        long count;
        return long.TryParse(File.ReadAllText(file),out count)&&count>=0?count:0;
    }
    public static void Restore(Game g,string snapshot){
        Restore(g,snapshot,null);
    }
    static void Restore(Game g,string snapshot,Action<string> warn){
        string description=RestoreJournal.Describe(g,snapshot);
        Exception failure=null;
        try{RestoreSnapshot(g,snapshot);}
        catch(Exception ex){failure=ex;throw;}
        finally{
            try{RestoreJournal.Append(description,failure);}
            catch(Exception ex){
                string message="回档日志写入失败 · "+ex.Message;
                if(warn!=null)warn(message);else System.Diagnostics.Trace.WriteLine(message);
            }
        }
    }
    static void RestoreSnapshot(Game g,string snapshot){
        if(g.Preset==StardewFarms.Preset&&!History(g).Contains(snapshot,StringComparer.Ordinal))
            throw new IOException("所选备份不属于此农场或不完整。");
        if(VanillaSlots.Supports(g)){
            if(!History(g).Contains(snapshot,StringComparer.Ordinal))
                throw new IOException("所选备份不属于此原版槽位。");
        }else if(VanillaSlots.HasReceipt(snapshot))
            throw new IOException("原版主档备份不能用于其他游戏。");
        SnapshotData.Read(snapshot,path=>{RestoreData(g,path,snapshot);return true;});
        // Retention may have removed the selected recovery copy. Never recreate it.
        try{
            if(Directory.Exists(snapshot))WriteMetadata(snapshot,CountFile,(RestoreCount(snapshot)+1).ToString());
        }catch(Exception ex){System.Diagnostics.Trace.WriteLine("回档次数未写入 "+ex.Message);}
    }
    static void RestoreData(Game g,string snapshot,string original){
        SavePaths.Guard(g.Source);SavePaths.Guard(g.Vault);
        if(g.Preset==StardewFarms.Preset)StardewFarms.RequirePair(Path.Combine(snapshot,"data"),g.SlotName);
        if(VanillaSlots.Supports(g))VanillaSlots.Verify(g,original,Path.Combine(snapshot,"data"));
        if(g.Number>0){SlotRestore.Restore(g,snapshot);return;}
        if(g.Preset=="spire"){RestoreSpire(g,snapshot);return;}
        string tmp=g.Source+".restore-"+Guid.NewGuid().ToString("N"),old=tmp+".previous";
        bool exists=File.Exists(g.Source)||Directory.Exists(g.Source);
        if(exists)Backup(g,"恢复前备份");
        Directory.CreateDirectory(Path.GetDirectoryName(g.Source));
        try{
            if(exists && g.Folder && File.Exists(Path.Combine(snapshot,"partial"))){
                Copy(g.Source,tmp);
                SaveImport.Merge(Path.Combine(snapshot,"data"),tmp);
            }else Copy(Path.Combine(snapshot,"data"),tmp);
            if(VanillaSlots.Supports(g)){
                VanillaSlots.RequireSlot(g);
                VanillaSlots.Verify(g,original,tmp);
            }
            if(exists)Move(g.Source,old,g.Folder);
            try{Move(tmp,g.Source,g.Folder);}catch{if(exists)Move(old,g.Source,g.Folder);throw;}
            if(exists){if(g.Folder)Directory.Delete(old,true);else File.Delete(old);}
        }finally{if(Directory.Exists(tmp))Directory.Delete(tmp,true);else if(File.Exists(tmp))File.Delete(tmp);}
        TrimRecovery(g);
    }
}
