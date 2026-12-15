using System;
using System.IO;
using System.IO.Compression;
using System.Linq;

// Portable game files only. Internal receipts, notes and block indexes stay in the vault.
public static class BackupExport {
    public static string Write(Game slot,string snapshot,string directory,bool asFiles){
        snapshot=Path.GetFullPath(snapshot);
        if(!Saves.History(slot).Select(Path.GetFullPath).Contains(snapshot,StringComparer.OrdinalIgnoreCase))
            throw new IOException("备份已不存在或不属于当前槽位。");
        SavePaths.Guard(snapshot);
        string parent=Saves.Full(directory);
        SavePaths.Guard(parent);
        if(!Directory.Exists(parent)||parent.StartsWith(Saves.Full(slot.Vault),StringComparison.OrdinalIgnoreCase)
            ||parent.StartsWith(Saves.Full(slot.Source),StringComparison.OrdinalIgnoreCase))
            throw new IOException("请选择存档和备份目录以外的文件夹。");
        string title=String.Join("_",(slot.Name??"存档").Split(Path.GetInvalidFileNameChars()));
        string name=title+"_"+Path.GetFileName(snapshot).Substring(7);
        string target=Path.Combine(parent,name+(asFiles?"":".zip"));
        if(File.Exists(target)||Directory.Exists(target))throw new IOException("已存在同名导出，请选择其他目录或先重命名。");
        string stage=Path.Combine(parent,".export-"+Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(stage);
        try{
            string payload=Path.Combine(stage,"files");
            SnapshotData.Read(snapshot,root=>{
                string data=Path.Combine(root,"data");
                if(Directory.Exists(data))Saves.Copy(data,payload);
                else{
                    Directory.CreateDirectory(payload);
                    Saves.Copy(data,Path.Combine(payload,Path.GetFileName(slot.Source)));
                }
                return true;
            });
            if(asFiles)Directory.Move(payload,target);
            else{
                string zip=Path.Combine(stage,"export.zip");
                ZipFile.CreateFromDirectory(payload,zip,CompressionLevel.Optimal,false);
                File.Move(zip,target);
            }
            return target;
        }finally{Directory.Delete(stage,true);}
    }
}