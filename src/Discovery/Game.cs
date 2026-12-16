using System.Linq;
using System.Collections.Generic;
using System.Xml.Serialization;

public class FieldAlias {
    public string Id, Name;
}
public enum BackupFormat { Original, Zip, Deduplicated, OptimalZip }
public class Game {
    public VideoProfile Video;
    public bool Hidden;
    public string Name, Source, Preset, GameFolder;
    public bool MultipleSlots, MatchFolders;
    public int SingleSlotId;
    public string MatchPattern;
    public SlotMapping[] Mappings;
    public bool Removed;
    public bool FieldsConfigured;
    public string[] VisibleFields;
    public FieldAlias[] FieldNames;
    public Dictionary<string,string> Aliases(){
        return (FieldNames??new FieldAlias[0]).ToDictionary(x=>x.Id,x=>x.Name);
    }
    [XmlIgnore] public string Vault;
    [XmlIgnore] public int Number {get;set;}
    [XmlIgnore] public bool Live;
    [XmlIgnore] public string SlotName {get;set;}

    public string ChecklistSlot {get{return Preset=="hollowknight"&&SlotName!=null?System.Text.RegularExpressions.Regex.Replace(SlotName,@"^user([1-4])\.dat$","$1"):Number.ToString();}}
    public string SlotCaption {get{return Preset=="deltarune"&&Number>0?"槽位 "+((Number-1)%3+1):SlotName;}}
    public string SlotState {get{return Live?"已有存档":"空槽位";}}
    public bool Folder, Compress, ExportAsFiles;
    // Older profiles only store Compress=true and used Optimal.
    public bool FastZip, Deduplicate;
    [XmlIgnore] public BackupFormat Format {
        get{return Deduplicate?BackupFormat.Deduplicated:!Compress?BackupFormat.Original:FastZip?BackupFormat.Zip:BackupFormat.OptimalZip;}
        set{Deduplicate=value==BackupFormat.Deduplicated;Compress=value!=BackupFormat.Original;FastZip=value==BackupFormat.Zip;}
    }
    public int RecoveryKeep=5, Minutes;
    public override string ToString(){ return Name; }
}
