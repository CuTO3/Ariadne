param([string]$SaveRoot)
$ErrorActionPreference='Stop'
$root=Split-Path -Parent (Split-Path -Parent $PSScriptRoot)
$tmp=Join-Path ([IO.Path]::GetTempPath()) ([guid]::NewGuid().ToString())
$null=New-Item -ItemType Directory -Path $tmp
try {
    $code=@"
using System;
using System.Collections.Generic;
using System.Linq;
internal class Game {}
internal class AdventureBook {
    public List<string> Rooms=new List<string>();
    public List<string> Found=new List<string>();
    public int Located;
    public string Choose(string[] keys){return keys.LastOrDefault();}
    public void Field(string label,string value,bool visible=true){}
    public void Room(string area,string name,double x,double y,double w,double h){
        if(x<0||x+w>1.00001||y<0||y+h>1.00001)throw new Exception("room outside bounds");
        Rooms.Add(name);
    }
    public void Add(string group,string name,string detail,bool? done,string icon,string area=null,double x=-1,double y=-1,string progress=null){
        if(area!=null){
            if(x<0||x>1||y<0||y>1)throw new Exception("marker outside bounds");
            Located++;
        }
        if(done==true)Found.Add(name);
    }
    static void Main(string[] args){
        var book=new AdventureBook();
        PenitentBook.Read(new Game(),args[0],book);
        Console.WriteLine("Rooms: "+book.Rooms.Count+", found: "+book.Found.Count+", located: "+book.Located);
        if(args.Length==1 && (book.Rooms.Count!=1||book.Found.Count!=3||!book.Found.Contains("Dove Skull")||book.Located!=191))
            throw new Exception("unexpected synthetic save data");
    }
}
"@
    Set-Content "$tmp\Test.cs" $code -Encoding UTF8
    & "$env:WINDIR/Microsoft.NET/Framework64/v4.0.30319/csc.exe" /nologo /codepage:65001 "/resource:$root\assets\maps\Penitent.tsv,Penitent" /reference:System.Web.Extensions.dll "/out:$tmp\Test.exe" "$tmp\Test.cs" "$root\src\Parsing\PenitentBook.cs"
    if($LASTEXITCODE){throw 'Compilation failed'}
    $null=New-Item -ItemType Directory -Path "$tmp/profile"
    $save='{"commonElements":{"ID_PERSISTENT_MANAGER":{"Percent":12.5,"Time":4000},"ID_INVENTORY":{"ownBeads":["RB01"]},"ID_EVENT_MANAGER":{"flags":{"RESCUED_CHERUB_01":true,"CO01_OWNED":true}},"ID_NEW_MAPS":{"currentMapId":"A","Maps":{"A":{"RevealedCells":[{"X":5,"Y":41}],"Marks":[{"Key":{"X":5,"Y":41},"Value":"Cherub"}]}}}}}'
    [IO.File]::WriteAllText("$tmp/profile/savegame_0.save",'{}')
    [IO.File]::WriteAllText("$tmp/profile/savegame_1.save",[Convert]::ToBase64String([Text.Encoding]::UTF8.GetBytes($save)))
    & "$tmp\Test.exe" $tmp
    if($LASTEXITCODE){throw 'Synthetic save validation failed'}
    if($SaveRoot){
        & "$tmp\Test.exe" $SaveRoot real
        if($LASTEXITCODE){throw 'Local save validation failed'}
    }
} finally {
    if([IO.Path]::GetDirectoryName($tmp).TrimEnd('\') -eq [IO.Path]::GetTempPath().TrimEnd('\')){
        Remove-Item -LiteralPath $tmp -Recurse -Force
    }
}
