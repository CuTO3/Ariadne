using System.Linq;
using System.Collections.Generic;
using System.Xml.Serialization;

public class FieldAlias {
    public string Id, Name;
}
public class VideoProfile {
    public string Theme="hollow", Scene="素夜";
    public int Frost, Blur, Brightness=100, Duration=250;
    public bool SkipHome;
}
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

    public string SlotState {get{return Live?"已有存档":"空槽位";}}
    public bool Folder, Compress;
    public int RecoveryKeep=5, Minutes;
    public override string ToString(){ return Name; }
}
