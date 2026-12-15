using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;

internal static class SlotRestore {
    static void Transfer(string from,string to){
        Directory.CreateDirectory(Path.GetDirectoryName(to));
        if(Directory.Exists(from))Directory.Move(from,to);else File.Move(from,to);
    }
    public static void Restore(Game g,string snapshot){
        var data=Path.Combine(snapshot,"data");
        var wanted=Slots.Parts(g,data).ToList();
        if(!wanted.Contains("user"+g.Number+".dat",StringComparer.OrdinalIgnoreCase))throw new IOException("备份中没有此槽位的数据。");
        if(g.Preset=="silksong"&&new FileInfo(Path.Combine(data,wanted[0])).Length==0)
            throw new InvalidDataException("备份的主存档为空，已取消恢复。");
        var current=Slots.Parts(g,g.Source).ToList();
        if(current.Count>0)Saves.Backup(g,"恢复前备份");
        if(File.Exists(Path.Combine(snapshot,"partial")))
            current=current.Intersect(wanted,StringComparer.OrdinalIgnoreCase).ToList();
        Directory.CreateDirectory(g.Source);
        var stage=Path.Combine(g.Source,".restore-"+Guid.NewGuid().ToString("N"));
        var fresh=Path.Combine(stage,"new");var old=Path.Combine(stage,"old");
        var moved=new List<string>();var installed=new List<string>();bool cleanup=true;
        try{
            foreach(string rel in wanted){
                string dest=Path.Combine(fresh,rel);Directory.CreateDirectory(Path.GetDirectoryName(dest));
                Saves.Copy(Path.Combine(data,rel),dest);
            }
            try{
                foreach(string rel in current){Transfer(Path.Combine(g.Source,rel),Path.Combine(old,rel));moved.Add(rel);}
                foreach(string rel in wanted){Transfer(Path.Combine(fresh,rel),Path.Combine(g.Source,rel));installed.Add(rel);}
            }catch{
                cleanup=false;
                foreach(string rel in installed)Transfer(Path.Combine(g.Source,rel),Path.Combine(fresh,rel));
                foreach(string rel in moved)Transfer(Path.Combine(old,rel),Path.Combine(g.Source,rel));
                cleanup=true;throw;
            }
        }finally{if(cleanup&&Directory.Exists(stage))Directory.Delete(stage,true);}
        Saves.TrimRecovery(g);
    }
}
