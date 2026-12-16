param([string]$Saves)
$ErrorActionPreference = 'Stop'
$parser = Get-Content -Raw -Encoding UTF8 (Join-Path $PSScriptRoot '../../src/Parsing/CelesteBook.cs')
$refs = @{}
if ($PSVersionTable.PSEdition -eq "Desktop") { $refs.ReferencedAssemblies = @("System.dll","System.Core.dll","System.Xml.dll") }
Add-Type @refs -TypeDefinition ($parser + @'
internal class Game { public string Source,SlotName; }
internal class AdventureBook {
    public Dictionary<string,string> Fields = new Dictionary<string,string>();
    public List<string> Groups = new List<string>();
    public HashSet<string> Zones = new HashSet<string>();
    public int Rooms,Points,Layers;
    public bool VerifiedRoom;
    public void Terrain(string area,string name,string tiles){
        var rows=tiles.Split('\n');
        if(rows.Any(row=>row.Length!=rows[0].Length))throw new Exception("Nonrectangular terrain");
        if(area=="被遗弃的城市 · A 面"&&name=="1")
            VerifiedRoom=rows.Length==23&&rows[0]=="3333433333333333111114111777777000007777";
        Layers++;
    }
    public void Field(string label,string value,bool visible=true){Fields[label]=value;}
    public void Add(string group,string name,string detail,bool? done,string icon,string area=null,double x=-1,double y=-1,string progress=null){
        Groups.Add(group);
        if(area!=null && (x!=-1 || y!=-1)){
            if(!Zones.Contains(area)||x<0||x>1||y<0||y>1)throw new Exception(name);
            Points++;
        }
    }
    public void Room(string area,string name,double x,double y,double width,double height){
        if(width<=0||height<=0||x<0||y<0||x+width>1.000001||y+height>1.000001)throw new Exception(name);
        Zones.Add(area);
        Rooms++;
    }
}
public static class CelesteCheck {
    public static string Read(string file,bool sample){
        var b=new AdventureBook();
        var game=new Game{Source=file,SlotName=Path.GetFileName(file)};
        CelesteBook.Read(game,sample?Path.GetDirectoryName(file):file,b);
        if(!sample){
            if(b.Fields["游玩"]!="25:00:01"||b.Fields["死亡"]!="42"||b.Groups.Count(g=>g=="已摘草莓")!=1)throw new Exception("Unexpected save fallback");
            if(b.Fields.ContainsKey("磁带")||b.Fields.ContainsKey("水晶之心"))throw new Exception("Missing data treated as complete stats");
            return "XML fallback OK";
        }
        var summary=String.Join(", ",b.Groups.GroupBy(x=>x).Select(g=>g.Key+"="+g.Count()))+" zones="+b.Zones.Count+" rooms="+b.Rooms+" points="+b.Points;
        if(b.Zones.Count!=27||b.Groups.Count(g=>g=="草莓")!=175||b.Groups.Count(g=>g=="金草莓")!=26||b.Groups.Count(g=>g=="月亮莓")!=1||b.Points!=240)throw new Exception(summary);
        if(!b.VerifiedRoom||b.Layers<820)throw new Exception("Terrain check failed: "+b.Layers);
        return summary+" terrain="+b.Layers;
    }
}
'@)
$tempFile = [IO.Path]::GetTempFileName()
try {
    Set-Content -LiteralPath $tempFile -Encoding UTF8 -Value '<SaveData><Time>900010000000</Time><TotalDeaths>42</TotalDeaths><Areas><AreaStats ID="1"><Modes><AreaModeStats Completed="true"><Strawberries><EntityID Key="room:2"/></Strawberries></AreaModeStats></Modes></AreaStats></Areas></SaveData>'
    [CelesteCheck]::Read($tempFile,$false)
} finally {
    Remove-Item -LiteralPath $tempFile
}
if ($Saves) {
    Get-ChildItem -LiteralPath $Saves -Filter '*.celeste' | Where-Object Name -Match '^\d+\.celeste$' | ForEach-Object {
        [CelesteCheck]::Read($_.FullName,$true)
    }
}
