using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;

public class SlotMapping {
    public int Id;
    public string Item;
    public bool Folder, Enabled;
    public override string ToString(){return Item+(Folder?"  [文件夹]":"");}
}

internal static class CustomSlots {
    public static bool Matches(string name,string pattern){
        string regex="^"+Regex.Escape(pattern).Replace(@"\*",".*").Replace(@"\?",".")+"$";
        return Regex.IsMatch(name,regex,RegexOptions.IgnoreCase|RegexOptions.CultureInvariant);
    }
    public static List<SlotMapping> Preview(string root,string pattern,bool folders){
        if(!Directory.Exists(root))throw new IOException("请先选择存档所在的文件夹。");
        if(String.IsNullOrWhiteSpace(pattern)||pattern.IndexOfAny(new[]{'\\','/'})>=0)
            throw new ArgumentException("请输入文件名规则，例如 *.sav 或 slot*。");
        var entries=folders?Directory.EnumerateDirectories(root):Directory.EnumerateFiles(root);
        return entries.Select(Path.GetFileName).Where(n=>Matches(n,pattern)).OrderBy(n=>n,StringComparer.OrdinalIgnoreCase)
            .Select(n=>new SlotMapping{Item=n,Folder=folders,Enabled=true}).ToList();
    }
    public static List<Game> Read(Game game){
        var slots=new List<Game>();
        foreach(var mapping in game.Mappings??new SlotMapping[0]){
            if(!mapping.Enabled)continue;
            if(mapping.Id<1 || String.IsNullOrEmpty(mapping.Item) || mapping.Item=="." || mapping.Item==".." ||
                mapping.Item.IndexOfAny(Path.GetInvalidFileNameChars())>=0)throw new InvalidDataException("槽位配置无效。");
            string path=Path.Combine(game.Source,mapping.Item);
            slots.Add(new Game{Name=game.Name+" · "+mapping.Item,SlotName=mapping.Item,Source=path,Folder=mapping.Folder,
                Vault=Path.Combine(game.Vault,"slot"+mapping.Id.ToString("00")),Compress=game.Compress,RecoveryKeep=game.RecoveryKeep,Minutes=game.Minutes,
                Live=mapping.Folder?Directory.Exists(path):File.Exists(path)});
        }
        return slots;
    }
}
