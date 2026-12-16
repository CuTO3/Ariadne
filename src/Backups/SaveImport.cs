using System;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Collections.Generic;
using System.Text.RegularExpressions;

public static class SaveImport {
    internal static void Extract(string archive,string root,bool own=false){
        char separator=Path.DirectorySeparatorChar;
        var comparison=separator=='\\'?StringComparison.OrdinalIgnoreCase:StringComparison.Ordinal;
        SavePaths.Guard(root);
        string prefix=Saves.Full(root);
        var entries=new HashSet<string>(comparison==StringComparison.Ordinal?StringComparer.Ordinal:StringComparer.OrdinalIgnoreCase);
        using(var zip=ZipFile.OpenRead(archive)){
            long remaining=own?long.MaxValue:2L*1024*1024*1024;
            if(!own&&zip.Entries.Count>30000)throw new IOException("ZIP 文件数量超出上限。");
            foreach(var item in zip.Entries){
                string name=item.FullName.Replace('/',separator).Replace('\\',separator);
                if(name.Contains(":")||Path.IsPathRooted(name)||name.Split(separator).Contains(".."))
                    throw new InvalidDataException("ZIP 路径无效。");
                string path=Path.GetFullPath(Path.Combine(root,name));
                if(!path.StartsWith(prefix,comparison))
                    throw new InvalidDataException("ZIP 路径越界。");
                if(!entries.Add(path.TrimEnd(separator)))throw new InvalidDataException("ZIP 路径重复。");
                SavePaths.Guard(path);
                if(name.EndsWith(separator.ToString(),StringComparison.Ordinal)){Directory.CreateDirectory(path);continue;}
                Directory.CreateDirectory(Path.GetDirectoryName(path));
                using(var input=item.Open())
                using(var output=new FileStream(path,FileMode.CreateNew)){
                    var buffer=new byte[81920];
                    int count;
                    while((count=input.Read(buffer,0,buffer.Length))>0){
                        remaining-=count;
                        if(remaining<0)throw new IOException("ZIP 解压后超过 2 GB。");
                        output.Write(buffer,0,count);
                    }
                }
                if(own)File.SetLastWriteTime(path,item.LastWriteTime.LocalDateTime);
            }
        }
    }
    public static void Merge(string src,string dest){
        SavePaths.Guard(src);
        if(File.Exists(src)){File.Copy(src,dest,true);return;}
        Directory.CreateDirectory(dest);
        foreach(var child in Directory.GetFileSystemEntries(src))Merge(child,Path.Combine(dest,Path.GetFileName(child)));
    }
    static IEnumerable<string> Files(string path,int depth){
        SavePaths.Guard(path);
        if(File.Exists(path)){yield return path;yield break;}
        if(depth<0)throw new IOException("目录层级过深。");
        foreach(string child in Directory.GetFileSystemEntries(path))
            foreach(string file in Files(child,depth-1))yield return file;
    }
    static string Relative(Game slot,string path,string root){
        string n=Path.GetFileName(path);
        string parent=Path.GetFileName(Path.GetDirectoryName(path));
        switch(slot.Preset){
            case "deltarune":
                return Slots.DeltaFiles(slot.Number).FirstOrDefault(key=>key.Equals(n,StringComparison.OrdinalIgnoreCase));
            case "silksong":
                if(Regex.IsMatch(n,@"^user"+slot.Number+@"(?:_[0-9.]+)?\.dat(?:\.bak\d*)?$",RegexOptions.IgnoreCase))return n;
                if(parent=="Restore_Points"+slot.Number && n.EndsWith(".dat"))return Path.Combine(parent,n);
                break;
            case "cultist":
                if(n.Equals("save.json",StringComparison.OrdinalIgnoreCase))return "data";
                break;
            case "spire":
                var match=Regex.Match(n,@"^([12])_");
                int index=match.Success?int.Parse(match.Groups[1].Value)+1:1;
                if(n.EndsWith(".run"))index=parent.StartsWith("1_")?2:parent.StartsWith("2_")?3:1;
                if(index!=slot.Number)return null;
                if(Regex.IsMatch(n,@"\.autosave(\.backUp)?$"))return Path.Combine("saves",n);
                if(Regex.IsMatch(n,@"^([12]_)?STS(?!SaveSlots|GameplaySettings|Sound|InputSettings|Graphics)[\w.]+$"))return Path.Combine("preferences",n);
                if(n.EndsWith(".run")&&Regex.IsMatch(parent,@"^([12]_)?\w+$")&&Path.GetFileName(Path.GetDirectoryName(Path.GetDirectoryName(path)))=="runs")
                    return Path.Combine("runs",parent,n);
                break;
            case "spire2":case "spire2mod":
                if(Regex.IsMatch(n,@"^(current_run(_mp)?|progress|prefs)\.save(\.backup)?$"))return Path.Combine("saves",n);
                if(parent=="history"&&n.EndsWith(".run"))return Path.Combine("saves","history",n);
                break;
            case "noita":
                if(n=="player.xml"||n=="world_state.xml"||n=="mod_config.xml"||n=="mod_settings.bin"||n=="session_numbers.salakieli")return n;
                var sub=Regex.Match(path,@"\\(world|stats|persistent)\\(.+)$",RegexOptions.IgnoreCase);
                if(sub.Success)return sub.Value.TrimStart('\\');
                break;
            default:
                if(!slot.Folder)return String.Equals(Path.GetExtension(slot.Source),Path.GetExtension(path),StringComparison.OrdinalIgnoreCase)?"data":null;
                return Directory.Exists(root)?path.Substring(Saves.Full(root).Length):n;
        }
        return null;
    }
    public static Game Import(Game[] slots,Game selected,string input){
        if(slots.Any(VanillaSlots.Supports)||VanillaSlots.Supports(selected))
            throw new IOException("此游戏只支持原版主档，不支持拖入导入。");
        if(slots.Any(s=>s.Preset==StardewFarms.Preset))
            throw new IOException("星露谷物语仅支持按农场完整备份和恢复，不支持拖入导入。");
        string temp=Path.Combine(Path.GetTempPath(),"sc-"+Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(temp);
        try{
            string root=input;
            if(File.Exists(input)&&input.EndsWith(".zip",StringComparison.OrdinalIgnoreCase)){
                root=Path.Combine(temp,"unpacked");Directory.CreateDirectory(root);Extract(input,root);
            }
            var files=Files(root,40).Take(30001).ToList();
            if(files.Count>30000)throw new IOException("文件数量过多。");
            if(selected==null){
                string hint=Path.GetFileNameWithoutExtension(input);
                var named=slots.Where(slot=>String.Equals(Path.GetFileName(slot.Source),Path.GetFileName(input),StringComparison.OrdinalIgnoreCase)
                    || String.Equals(Path.GetFileName(slot.Source),hint,StringComparison.OrdinalIgnoreCase)).ToList();
                if(named.Count==1)selected=named[0];
            }
            var candidates=new List<Game>();
            foreach(var slot in slots){
                if(selected!=null && slot.Vault!=selected.Vault)continue;
                if(files.Any(f=>Relative(slot,f,root)!=null))candidates.Add(slot);
            }
            if(candidates.Count==0&&selected!=null&&selected.Preset=="silksong")
                candidates.AddRange(slots.Where(slot=>slot.Source==selected.Source && files.Any(f=>Path.GetFileName(f)=="user"+slot.Number+".dat")));
            if(candidates.Count!=1)throw new IOException(candidates.Count==0?"未识别到符合当前游戏和槽位的存档。":"多个槽位可用，请先选择一个目标槽位再拖入。");
            var target=candidates[0];
            string stage=Path.Combine(temp,"payload");
            Directory.CreateDirectory(stage);
            foreach(var file in files){
                if(new FileInfo(file).Length==0 && files.Count==1)throw new InvalidDataException("存档文件为空。");
                string rel=Relative(target,file,root);
                if(rel==null)continue;
                string dest=Path.Combine(stage,rel);
                if(File.Exists(dest))throw new IOException("包含多份同名存档，请只拖入一份。");
                Directory.CreateDirectory(Path.GetDirectoryName(dest));
                File.Copy(file,dest);
            }
            if(target.Preset=="silksong"&&!File.Exists(Path.Combine(stage,"user"+target.Number+".dat")))
                throw new IOException("缺少所选槽位的 user*.dat 主存档。");
            var source=new Game{Source=target.Folder?stage:Path.Combine(stage,"data"),Folder=target.Folder,
                Format=target.Format,Vault=target.Vault,Number=target.Number,Preset=target.Preset};
            Saves.Backup(source,"导入备份",Path.GetFileName(input));
            return target;
        }finally{if(Directory.Exists(temp))Directory.Delete(temp,true);}
    }
}
