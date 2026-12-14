#Requires -Version 7.0
# Isolated local Steam library stand-ins only. No registry, game or real saves.
$ErrorActionPreference='Stop'
$root=Split-Path -Parent (Split-Path -Parent $PSScriptRoot)
$work=Join-Path ([IO.Path]::GetTempPath()) ('ariadne-celeste-'+[guid]::NewGuid().ToString('N'))
$null=New-Item -ItemType Directory -Path $work
try{
    $src=Join-Path $root src
    $files=@(Get-ChildItem "$src/Discovery/*.cs" -Exclude GameIcons.cs)+@(Get-ChildItem "$src/Backups/*.cs")+@(Get-Item "$src/Core/VideoProfile.cs")
    Add-Type -Path $files.FullName
    function Assert($condition,$id){if(!$condition){throw "Failed: $id"};Write-Host "OK $id"}
    function Reject([scriptblock]$action,$id){
        $reject=$false
        try{& $action|Out-Null}catch [IO.IOException],[IO.InvalidDataException]{$reject=$true}
        Assert $reject $id
    }
    function HashFile($path){return (Get-FileHash -LiteralPath $path).Hash}
    $find=[Presets].GetMethod('CelestePath',[Reflection.BindingFlags]'Static,NonPublic')
    $libraryA=Join-Path $work 'steam'
    $libraryB=Join-Path $work 'another library'
    $libraries=[string[]]@($libraryA,$libraryB)
    $saves=Join-Path $libraryB 'steamapps/common/Celeste/Saves'
    $empty=$find.Invoke($null,(,[string[]]@()))
    Assert ([string]::IsNullOrEmpty($empty)) 'no library does not scan current directory'
    $absent=$find.Invoke($null,(,$libraries))
    Assert ($absent -eq (Join-Path $libraryA 'steamapps/common/Celeste/Saves') -and !(Test-Path $absent)) 'no game installed, prospective path only'
    $null=New-Item -ItemType Directory -Path (Split-Path -Parent $saves) -Force
    Assert ($find.Invoke($null,(,$libraries)) -eq $saves -and !(Test-Path $saves)) 'second library installed, saves not created by app'
    $null=New-Item -ItemType Directory -Path $saves
    $games=[Collections.Generic.List[Game]]::new()
    $add=[Presets].GetMethod('AddIsolated',[Reflection.BindingFlags]'Static,NonPublic')
    $vault=Join-Path $work 'backups'
    1..2|ForEach-Object {$add.Invoke($null,@($games,[string]$vault,$find.Invoke($null,(,$libraries)),'celeste','Celeste'))}
    $g=$games[0]
    Assert ($games.Count -eq 1 -and $g.Minutes -eq 0 -and $g.Source -eq $saves -and ![Slots]::Read($g).Count) 'preset once, timer off, no phantom slot'
    foreach($name in '0.celeste','1.celeste','2.celeste','3.celeste','00.celeste','debug.celeste','settings.celeste','modsettings-X.celeste','0.celeste.bak'){
        [IO.File]::WriteAllText((Join-Path $saves $name),"<SaveData><Name>QA-$name</Name></SaveData>")
    }
    $slots=[Slots]::Read($g)
    Assert (($slots.SlotName -join ',') -ceq '0.celeste,1.celeste,2.celeste') 'only slots 0 through 2, not debug, settings or extra files'
    $a=$slots[0];$b=$slots[1];$c=$slots[2]
    Assert (($slots.Vault|Sort-Object -Unique).Count -eq 3) 'separate vaults'
    $hash=HashFile $a.Source
    $guard=@{}
    foreach($f in (Get-ChildItem -File -LiteralPath $saves|Where-Object FullName -ne $a.Source)){$guard[$f.FullName]=HashFile $f.FullName}
    Reject {[Saves]::Backup($g)} 'root backup refused'
    Reject {[SaveImport]::Import($slots.ToArray(),$a,$b.Source)} 'no arbitrary drop'
    $snapshot=[Saves]::Backup($a)
    Assert ((HashFile (Join-Path $snapshot 'data')) -eq $hash -and [IO.File]::ReadAllText((Join-Path $snapshot 'celeste.sha256')) -eq ('0.celeste '+$hash)) 'plain backup SHA and slot name'
    Reject {[Saves]::Restore($b,$snapshot)} 'other slot refused'
    [IO.File]::WriteAllBytes($a.Source,[byte[]](1..128))
    $changed=HashFile $a.Source
    Start-Sleep -Milliseconds 25
    [Saves]::Restore($a,$snapshot)
    $prior=[Saves]::History($a)|Where-Object {[Saves]::IsRecovery($_)}
    Assert ((HashFile $a.Source) -eq $hash -and (HashFile (Join-Path $prior 'data')) -eq $changed) 'plain restore and previous bytes'
    $a.Compress=$true
    Start-Sleep -Milliseconds 25
    $z=[Saves]::Backup($a)
    [IO.File]::WriteAllBytes($a.Source,[byte[]](255..0))
    Start-Sleep -Milliseconds 25
    [Saves]::Restore($a,$z)
    Assert ((HashFile $a.Source) -eq $hash) 'ZIP restore exact'
    foreach($name in '0-modsavedata.celeste','0-modsave-Test.celeste','0-modsession-Test.celeste'){
        $side=Join-Path $saves $name
        [IO.File]::WriteAllText($side,'keep')
        Assert ((([Slots]::Read($g)).SlotName -join ',') -ceq '1.celeste,2.celeste') "exclude $name only"
        Reject {[Saves]::Restore($a,$z)} 'mod detected after scan'
        if([IO.File]::ReadAllText($side) -ne 'keep'){throw 'sidecar modified'}
        [IO.File]::Delete($side)
    }
    [IO.File]::AppendAllText((Join-Path $z 'data.zip'),'damage')
    Reject {[Saves]::Restore($a,$z)} 'bad ZIP refused'
    Assert ((HashFile $a.Source) -eq $hash) 'failed restore leaves live save intact'
    foreach($key in $guard.Keys){if((HashFile $key) -ne $guard[$key]){throw "changed $key"}}
    Assert ($guard.Count -eq 8) 'neighbors and shared data unchanged'
    [IO.File]::WriteAllBytes($a.Source,[byte[]]@())
    Assert (([Slots]::Read($g)).Count -eq 2) 'empty main skipped'
    if(!$IsWindows){
        [IO.File]::Delete($a.Source)
        $null=New-Item -ItemType SymbolicLink -Path $a.Source -Target $b.Source
        Reject {[Saves]::Backup($a)} 'link after scan refused'
    }
    $g.Source=Join-Path $work 'SystemAppData/wgs'
    $null=New-Item -ItemType Directory -Path $g.Source -Force
    [IO.File]::WriteAllText((Join-Path $g.Source '0.celeste'),'dummy')
    Assert (![Slots]::Read($g).Count) 'wrong directory refused'
}finally{Remove-Item -LiteralPath $work -Recurse -Force}
