# PowerShell 7. Compile production non-UI code only. Never inspect real save folders.
#Requires -Version 7.0
$ErrorActionPreference='Stop'
$root=Split-Path -Parent (Split-Path -Parent $PSScriptRoot)
$work=Join-Path ([IO.Path]::GetTempPath()) ('ariadne-farm-'+[guid]::NewGuid().ToString('N'))
$null=New-Item -Type Directory -Path $work
try {
    $sources='Core/VideoProfile','Discovery/Game','Discovery/SavePaths','Discovery/CustomSlots',
        'Discovery/Slots','Discovery/VanillaSlots','Discovery/StardewFarms','Discovery/Presets','Backups/SaveImport','Backups/Saves',
        'Backups/SlotRestore','Backups/SnapshotData','Backups/ChunkSnapshot' | ForEach-Object {Join-Path $root "src/$_.cs"}
    Add-Type -Path $sources
    function Assert($condition,$name){if(!$condition){throw "Failed: $name"};Write-Host "OK $name"}
    function Reject([scriptblock]$action,$name){
        $rejected=$false
        try{& $action | Out-Null}catch [IO.IOException], [IO.InvalidDataException]{$rejected=$true}
        Assert $rejected $name
    }
    function Farm($dir,$id){
        $path=Join-Path $dir $id
        $null=New-Item -ItemType Directory -Path $path -Force
        foreach($file in $id,'SaveGameInfo',($id+'_old'),'SaveGameInfo_old'){
            [IO.File]::WriteAllText((Join-Path $path $file),"<SaveGame id='$id' file='$file'/>")
        }
        return $path
    }
    function Fingerprint($dir){
        return ((Get-ChildItem -File -Recurse -LiteralPath $dir | Sort-Object FullName | ForEach-Object {
            $_.FullName.Substring($dir.Length)+':'+(Get-FileHash -LiteralPath $_.FullName).Hash
        }) -join ';')
    }
    $saves=Join-Path $work 'Saves'
    $vault=Join-Path $work 'vault'
    $games=[Collections.Generic.List[Game]]::new()
    $games.Add([Game]@{GameFolder='Stardew Valley'})
    $add=[Presets].GetMethod('AddStardew',[Reflection.BindingFlags]'Static,NonPublic')
    1..2|ForEach-Object {$add.Invoke($null,@($games,[string]$vault,[string]$saves))}
    $g=$games[1]
    Assert ($games.Count -eq 2 -and $g.Minutes -eq 0 -and $g.GameFolder -ne 'Stardew Valley') 'preset idempotent, timer off, no custom vault collision'
    $a=Farm $saves 'Robin_123'
    $b=Farm $saves '小雨_456'
    $null=Farm $saves 'backup_123'
    $null=Farm $saves 'temp_123'
    $null=Farm $saves 'Robin_123_old'
    $bad=Farm $saves 'Broken_567'
    [IO.File]::Move((Join-Path $bad 'Broken_567'),(Join-Path $bad 'Other_567'))
    $bad=Farm $saves 'Empty_987'
    [IO.File]::WriteAllText((Join-Path $bad 'SaveGameInfo'),'')
    $bad=Farm $saves 'Missing_888'
    [IO.File]::Delete((Join-Path $bad 'SaveGameInfo'))
    $slots=[Slots]::Read($g)
    Assert ($slots.Count -eq 2 -and $slots[0].SlotName -eq 'Robin_123' -and $slots[1].Source -eq $b) 'paired only, ignore incomplete, wrong, empty, backup and temp'
    $first=$slots[0]
    $second=$slots[1]
    Reject {[Saves]::Backup($g)} 'cannot back up root'
    Reject {[SaveImport]::Import($slots.ToArray(),$first,$b)} 'reject partial drop'
    $null=New-Item -Type Directory -Path (Join-Path $a 'mod')
    [IO.File]::WriteAllBytes((Join-Path $a 'mod/data.bin'),[byte[]](0..255))
    $original=Fingerprint $a
    $neighbor=Fingerprint $b
    $copy=[Saves]::Backup($first)
    Assert ((Fingerprint (Join-Path $copy 'data')) -eq $original) 'snapshot preserves pair, both _old files and binary extras'
    Reject {[Saves]::Restore($second,$copy)} 'cross-farm restore rejected'
    $main=Join-Path $a 'Robin_123'
    [IO.File]::WriteAllText($main,'<SaveGame day="2"/>')
    [IO.File]::WriteAllText((Join-Path $a 'extra.txt'),'extra')
    $changed=Fingerprint $a
    Start-Sleep -Milliseconds 25
    [Saves]::Restore($first,$copy)
    Assert ((Fingerprint $a) -eq $original -and (Fingerprint $b) -eq $neighbor) 'full byte restore, neighboring farm unchanged'
    $prior=[Saves]::History($first)|Where-Object {[Saves]::IsRecovery($_)}
    Assert ((Fingerprint (Join-Path $prior 'data')) -eq $changed) 'pre-restore snapshot exact'
    [IO.File]::Delete((Join-Path $a 'SaveGameInfo'))
    Reject {[Saves]::Backup($first)} 'incomplete after scan rejected'
    Reject {[Saves]::Restore($first,$copy)} 'failed safety backup stops restore'
    Assert ([Saves]::History($first).Count -eq 2 -and !(Test-Path (Join-Path $a 'SaveGameInfo'))) 'failure leaves old snapshots and incomplete farm untouched'
    [IO.Directory]::Move($a,(Join-Path $work 'removed'))
    $missing=([Slots]::Read($g))[0]
    Assert (!$missing.Live -and $missing.Vault -eq $first.Vault) 'missing farm keeps its own history'
    [Saves]::Restore($missing,$copy)
    Assert ((Fingerprint $a) -eq $original) 'restore missing farm'
    [IO.File]::Delete((Join-Path $copy 'data/SaveGameInfo'))
    Reject {[Saves]::Restore($first,$copy)} 'damaged snapshot refused'
    Assert ((Fingerprint $a) -eq $original -and (Fingerprint $b) -eq $neighbor) 'both live farms survive damaged snapshot'
    $g.Compress=$true
    [Saves]::Run($g,$null,$true,'')
    $zipA=Join-Path ([Saves]::History($first)[0]) 'data.zip'
    $zipB=Join-Path ([Saves]::History($second)[0]) 'data.zip'
    Assert ((Test-Path $zipA) -and (Test-Path $zipB) -and $zipA -ne $zipB) 'explicit automatic run emits two separate archives'
    [IO.File]::AppendAllText($zipA,'damage')
    Reject {[Saves]::Restore($first,[IO.Path]::GetDirectoryName($zipA))} 'corrupt ZIP rejected before writing'
    Assert ((Fingerprint $a) -eq $original -and (Fingerprint $b) -eq $neighbor) 'bad ZIP leaves both farms intact'
    if(!$IsWindows){
        $outside=Farm $work 'Twin_999'
        $null=New-Item -ItemType SymbolicLink -Path (Join-Path $saves 'Twin_999') -Target $outside
        $null=New-Item -ItemType SymbolicLink -Path (Join-Path $a 'mod/link') -Target $outside
        Assert (([Slots]::Read($g)).Count -eq 1) 'linked farm and nested links skipped'
        Reject {[Saves]::Backup($first)} 'link added after scan rejected'
    }
}finally{Remove-Item -LiteralPath $work -Recurse -Force}
