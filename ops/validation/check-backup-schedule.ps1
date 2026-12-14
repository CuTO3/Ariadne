$ErrorActionPreference='Stop'
$root=Split-Path -Parent (Split-Path -Parent $PSScriptRoot)
# Compile only the production data types and scheduling rule. No app or disk backups.
$sources='Core/VideoProfile','Discovery/Game','Discovery/CustomSlots','Core/BackupSchedule' | ForEach-Object {
    (Get-Content -LiteralPath (Join-Path $root "src/$_.cs") -Encoding UTF8 -Raw) -replace '(?m)^using .*?;',''
}
$imports='using System;using System.Collections.Generic;using System.IO;using System.Linq;using System.Text.RegularExpressions;using System.Xml.Serialization;'
Add-Type -TypeDefinition ($imports + ($sources -join [Environment]::NewLine) + @'
public static class ScheduleTests {
    static Game Example(){
        return new Game{Source=@"C:\Source",Vault=@"C:\Backup",Minutes=60,MultipleSlots=true,
            Mappings=new[]{new SlotMapping{Id=1,Enabled=true,Item="one"},new SlotMapping{Id=2,Item="two"}}};
    }
    static void Test(string label,Action<Game,Game> edit,bool carry){
        var due=new Dictionary<Game,DateTime>();
        var old=Example();var next=Example();
        var start=new DateTime(2025,1,1);var now=start.AddMinutes(59);
        edit(old,next);
        BackupSchedule.Replace(due,null,old,start);
        BackupSchedule.Replace(due,old,next,now);
        if(due.ContainsKey(old))throw new Exception("Stale schedule: "+label);
        if(next.Minutes==0||next.Removed){
            if(due.Count!=0)throw new Exception("Still scheduled: "+label);
        }else if(due[next]!=(carry?start:now).AddMinutes(next.Minutes))throw new Exception(label);
    }
    public static void Run(){
        Test("unchanged",(a,b)=>{},true);
        Test("rename",(a,b)=>{b.Name="updated";b.Source="c:/source/";},true);
        Test("disabled mapping",(a,b)=>{b.Mappings[1].Item="changed";b.MatchPattern="*";},true);
        Test("legacy id",(a,b)=>{a.MultipleSlots=b.MultipleSlots=false;b.SingleSlotId=1;},true);
        Test("interval",(a,b)=>b.Minutes=30,false);
        Test("source",(a,b)=>b.Source="other",false);
        Test("vault",(a,b)=>b.Vault="other",false);
        Test("enabled",(a,b)=>b.Mappings[1].Enabled=true,false);
        Test("file",(a,b)=>b.Mappings[0].Item="other",false);
        Test("folder",(a,b)=>b.Mappings[0].Folder=true,false);
        Test("slot",(a,b)=>b.Mappings[0].Id=3,false);
        Test("mode",(a,b)=>b.MultipleSlots=false,false);
        Test("off",(a,b)=>b.Minutes=0,false);
        Test("removed",(a,b)=>b.Removed=true,false);
    }
}
'@)
[ScheduleTests]::Run()
Write-Host 'Backup schedule: replacement, scope changes and disabled timers OK.'
