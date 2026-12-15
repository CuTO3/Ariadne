#Requires -Version 7.0
# Synthetic opaque bytes only. Do not call Presets.Load or inspect real saves.
$ErrorActionPreference='Stop'
$root=Split-Path -Parent (Split-Path -Parent $PSScriptRoot)
$work=Join-Path ([IO.Path]::GetTempPath()) ('ariadne-hk-'+[guid]::NewGuid().ToString('N'))
$null=New-Item -ItemType Directory -Path $work
try{
    $src=Join-Path $root src
    $files=@(Get-ChildItem "$src/Discovery/*.cs" -Exclude GameIcons.cs)+@(Get-ChildItem "$src/Backups/*.cs")+@(Get-Item "$src/Core/VideoProfile.cs")
    Add-Type -Path $files.FullName
    function Assert($condition,$id){if(!$condition){throw "Failed: $id"};Write-Host "OK $id"}
    function Reject([scriptblock]$action,$id){
        $reject=$false
        try{& $action | Out-Null}catch [IO.IOException],[IO.InvalidDataException]{$reject=$true}
        Assert $reject $id
    }
    function HashFile($p){return (Get-FileHash -LiteralPath $p).Hash}
    $source=Join-Path $work 'Team Cherry/Hollow Knight'
    $vault=Join-Path $work 'vault'
    $null=New-Item -ItemType Directory -Path $source -Force
    $games=[Collections.Generic.List[Game]]::new()
    $games.Add([Game]@{GameFolder='Hollow Knight'})
    $add=[Presets].GetMethod('AddIsolated',[Reflection.BindingFlags]'Static,NonPublic')
    1..2|ForEach-Object {$add.Invoke($null,@($games,[string]$vault,[string]$source,'hollowknight','Hollow Knight'))}
    $g=$games[1]
    Assert ($games.Count -eq 2 -and $g.Minutes -eq 0 -and $g.GameFolder -ne 'Hollow Knight') 'separate preset, timer off'
    $bytes=[byte[]](0..255)
    foreach($name in 'user1.dat','user2.dat','user3.dat','user4.dat','user0.dat','user5.dat','user01.dat','user1.dat.bak1','user1.dat.bak','user3.modded.json','prefs'){
        [IO.File]::WriteAllBytes((Join-Path $source $name),$bytes)
    }
    $one=Join-Path $source 'user1.dat'
    $two=Join-Path $source 'user2.dat'
    $side=Join-Path $source 'user1.modded.json'
    $old=Join-Path $source 'user1.dat.bak1'
    [IO.File]::WriteAllBytes($two,[byte[]]@())
    $before=HashFile $one
    $slots=[Slots]::Read($g)
    Assert ($slots.Count -eq 2 -and $slots[0].SlotName -eq 'user1.dat' -and $slots[1].SlotName -eq 'user4.dat') 'only existing, correctly named, nonempty vanilla main files'
    $first=$slots[0];$last=$slots[1]
    $other=[Game]@{Source=(Join-Path $work 'Team Cherry/Hollow Knight Silksong');Preset='hollowknight';Vault=$vault;Folder=$true}
    $null=New-Item -ItemType Directory -Path $other.Source
    [IO.File]::WriteAllBytes((Join-Path $other.Source 'user1.dat'),$bytes)
    Assert (([Slots]::Read($other)).Count -eq 0) 'Silksong root not accepted'
    $other.Source='\\invalid\share\Team Cherry\Hollow Knight'
    Assert (([Slots]::Read($other)).Count -eq 0) 'network path refused before scan'
    Reject {[Saves]::Backup($g)} 'no whole directory backup'
    Reject {[SaveImport]::Import($slots.ToArray(),$first,$old)} 'no drag import'
    $snap=[Saves]::Backup($first)
    Assert ((HashFile (Join-Path $snap 'data')) -eq $before -and [IO.File]::ReadAllText((Join-Path $snap 'hollow-knight.sha256')) -eq ('user1.dat '+$before)) 'opaque single-file SHA256'
    [IO.File]::WriteAllBytes($one,[byte[]](255..0))
    [IO.File]::WriteAllBytes($old,[byte[]](7,8))
    $changed=HashFile $one;$bakHash=HashFile $old
    Start-Sleep -Milliseconds 25
    [Saves]::Restore($first,$snap)
    $prior=[Saves]::History($first)|Where-Object {[Saves]::IsRecovery($_)}
    Assert ((HashFile $one) -eq $before -and (HashFile (Join-Path $prior 'data')) -eq $changed) 'restore exact bytes, preserve previous'
    Assert ((HashFile $old) -eq $bakHash -and (HashFile $last.Source) -eq $before -and (HashFile (Join-Path $source 'user3.modded.json')) -eq $before) 'neighbor, mod and .bak unchanged'
    Reject {[Saves]::Restore($last,$snap)} 'cross-slot restore'
    $foreign=[Game]@{Source=$last.Source;Vault=$last.Vault;Preset='silksong';Number=1}
    Reject {[Saves]::Restore($foreign,$snap)} 'cross-game restore'
    $wrong=Join-Path $last.Vault 'backup_20250101_000000_000'
    $null=New-Item -ItemType Directory -Path $wrong -Force
    Copy-Item "$snap/*" $wrong
    Reject {[Saves]::Restore($last,$wrong)} 'moved snapshot receipt mismatch'
    [IO.File]::AppendAllText((Join-Path $snap 'data'),'different')
    Reject {[Saves]::Restore($first,$snap)} 'modified plain snapshot'
    [IO.File]::Delete((Join-Path $snap 'hollow-knight.sha256'))
    Reject {[Saves]::Restore($first,$snap)} 'missing receipt'
    $first.Format=[BackupFormat]::Zip
    Start-Sleep -Milliseconds 25
    $fast=[Saves]::Backup($first)
    Assert ($first.FastZip -and (Test-Path "$fast/data.zip.sha256")) 'fast ZIP includes checksum'
    $first.Format=[BackupFormat]::Original
    [IO.File]::WriteAllBytes($one,[byte[]](255..0))
    Start-Sleep -Milliseconds 25
    [Saves]::Restore($first,$fast)
    Assert ((HashFile $one) -eq $before) 'fast ZIP restores after changing format'
    $first.Compress=$true
    Assert ($first.Format -eq [BackupFormat]::OptimalZip) 'legacy compression keeps optimal level'
    Start-Sleep -Milliseconds 25
    $packed=[Saves]::Backup($first)
    $zip=Join-Path $packed 'data.zip'
    $archive=[IO.Compression.ZipFile]::OpenRead($zip)
    try{Assert ($archive.Entries.Count -eq 1 -and $archive.Entries[0].FullName -eq 'data') 'ZIP contains just one data entry'}finally{$archive.Dispose()}
    [IO.File]::WriteAllBytes($one,[byte[]](255..0))
    Start-Sleep -Milliseconds 25
    [Saves]::Restore($first,$packed)
    Assert ((HashFile $one) -eq $before -and (HashFile $old) -eq $bakHash) 'ZIP restore exact bytes, .bak untouched'
    [IO.File]::WriteAllBytes($side,$bytes)
    Reject {[Saves]::Restore($first,$packed)} 'sidecar added after scan'
    [IO.File]::Delete($side)
    [IO.File]::AppendAllText($zip,'different')
    Reject {[Saves]::Restore($first,$packed)} 'damaged ZIP'
    Assert ((HashFile $one) -eq $before -and (HashFile $old) -eq $bakHash) 'failure leaves progress untouched'
    [IO.File]::Delete($one)
    Reject {[Saves]::Restore($first,$packed)} 'disappeared slot not recreated'
    if(!$IsWindows){
        $null=New-Item -ItemType SymbolicLink -Path $one -Target $old
        Assert (([Slots]::Read($g)).Count -eq 1) 'linked slot skipped'
        Reject {[Saves]::Backup($first)} 'stale linked slot blocked'
    }
}finally{Remove-Item -LiteralPath $work -Recurse -Force}

# Map coordinates are scene-relative. Reject pins copied from unrelated rooms.
$sites=Import-Csv (Join-Path $PSScriptRoot '../../assets/maps/Hallownest.tsv') -Delimiter "`t" -Header kind,area,id,x,y,w,h
$rooms=@{}
foreach($site in $sites){
    if([int]$site.area -notin 0..13){throw "Bad area $($site.id)"}
    if($site.kind -eq 'room'){$rooms.Add($site.id,$site)}
}
if($rooms.Count -lt 345){throw 'Incomplete Hallownest atlas'}
foreach($pin in $sites.Where({$_.kind -ne 'room'})){
    $room=$rooms[$pin.id]
    if(!$room){
        if($pin.id -notin 'Deepnest_Spider_Town','Mines_35','Ruins_House_01'){throw "Missing room $($pin.id)"}
        continue
    }
    if([math]::Abs([int]$pin.x-[int]$room.x) -gt ([int]$room.w/2+20) -or
       [math]::Abs([int]$pin.y-[int]$room.y) -gt ([int]$room.h/2+20)){throw "Misplaced pin $($pin.id)"}
}
