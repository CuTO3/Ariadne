#Requires -Version 7.0
# Synthetic files only. Never read user profiles or the real backup vault.
$ErrorActionPreference='Stop'
$root=Split-Path -Parent (Split-Path -Parent $PSScriptRoot)
$src=Join-Path $root src
$files=@(Get-ChildItem "$src/Discovery/*.cs" -Exclude GameIcons.cs)+@(Get-ChildItem "$src/Backups/*.cs")+@(Get-Item "$src/Core/VideoProfile.cs")
Add-Type -Path $files.FullName
function Assert($ok,$what){if(!$ok){throw "Failed: $what"};Write-Host "OK $what"}
function Reject($slot,$snap){
    try{[Saves]::Restore($slot,$snap)}catch [IO.InvalidDataException],[IO.IOException]{return}
    throw 'corrupt snapshot accepted'
}
$work=Join-Path ([IO.Path]::GetTempPath()) ('ari-chunks-'+[guid]::NewGuid().ToString('N'))
$live=Join-Path $work live
$vault=Join-Path $work vault
try{
    $null=New-Item -ItemType Directory -Path "$live/empty"
    $g=[Game]@{Source=$live;Vault=$vault;Folder=$true;Format='Deduplicated'}
    $file="$live/world.dat"
    $bytes=[byte[]]::new(2097152)
    [Random]::new(47).NextBytes($bytes)
    [IO.File]::WriteAllBytes($file,$bytes)
    [IO.File]::WriteAllText("$live/空白.dat",'')
    $a=[Saves]::Backup($g)
    [IO.File]::WriteAllBytes($file,([byte[]](1,2,3)+$bytes))
    $expected=(Get-FileHash $file).Hash
    $b=[Saves]::Backup($g)
    $blocks=Get-ChildItem "$b/blocks/*.blk"
    $common=@($blocks|Where-Object {Test-Path "$a/blocks/$($_.Name)"})
    Assert ($common.Count -gt $blocks.Count*0.7) "insertion reuses $($common.Count)/$($blocks.Count) blocks"
    if($IsWindows){
        $links=& fsutil hardlink list $common[0].FullName
        Assert ($LASTEXITCODE -eq 0 -and $links.Count -eq 2) 'same physical file'
    }
    $zip=[Saves]::ExportZip($g,$b)
    Assert ((Test-Path "$zip/data.zip.sha256") -and [Saves]::History($g).Length -eq 3) 'standalone ZIP and mixed history'
    foreach($snap in $a,$zip){
        $files=[BackupExport]::Write($g,$snap,$work,$true)
        $out=[BackupExport]::Write($g,$snap,$work,$false)
        $unpacked=Join-Path $work ([guid]::NewGuid().ToString())
        [IO.Compression.ZipFile]::ExtractToDirectory($out,$unpacked)
        Assert ((Get-FileHash "$files/world.dat").Hash -eq (Get-FileHash "$unpacked/world.dat").Hash) 'ZIP and file exports match'
        $failed=$false
        try{[BackupExport]::Write($g,$snap,$work,$false)}catch [IO.IOException]{$failed=$true}
        Assert $failed 'existing export preserved'
    }
    [IO.Directory]::Delete($a,$true)
    $g.Format='Original'
    [IO.File]::WriteAllText($file,'changed')
    [Saves]::Restore($g,$b)
    Assert ((Get-FileHash $file).Hash -eq $expected -and (Test-Path "$live/empty") -and (Get-Item "$live/空白.dat").Length -eq 0) 'restore after deleting first snapshot'
    [IO.File]::WriteAllText($file,'keep this')
    [IO.File]::WriteAllText($common[0].FullName,'broken')
    Reject $g $b
    Assert ([IO.File]::ReadAllText($file) -eq 'keep this') 'corrupt chunk leaves live save intact'
    $g.Format='Deduplicated'
    [IO.File]::WriteAllBytes($file,([byte[]](1,2,3)+$bytes))
    $fresh=[Saves]::Backup($g)
    Assert ([IO.File]::ReadAllText($common[0].FullName) -eq 'broken') 'new backup does not rewrite a damaged shared block'
    [IO.Directory]::Delete($fresh,$true)
    $g.Format='Original'
    [IO.File]::AppendAllText("$b/blocks.v1",'bad')
    Reject $g $b
    [IO.Directory]::Delete($b,$true)
    [Saves]::Restore($g,$zip)
    Assert ((Get-FileHash $file).Hash -eq $expected) 'export restores without shared data'
}finally{if(Test-Path $work){Remove-Item -LiteralPath $work -Recurse -Force}}
