#Requires -Version 7.0
# Exercise only the production archive reader, in a synthetic temporary tree.
$ErrorActionPreference='Stop'
$root=Split-Path -Parent (Split-Path -Parent $PSScriptRoot)
$work=Join-Path ([IO.Path]::GetTempPath()) ('ariadne-zip-'+[guid]::NewGuid().ToString('N'))
$null=New-Item -ItemType Directory -Path $work
try{
    $src=Join-Path $root src
    $files=@(Get-ChildItem "$src/Discovery/*.cs" -Exclude GameIcons.cs)+@(Get-ChildItem "$src/Backups/*.cs")+@(Get-Item "$src/Core/VideoProfile.cs")
    Add-Type -Path $files.FullName
    $extract=[SaveImport].GetMethod('Extract',[Reflection.BindingFlags]'Static,NonPublic')
    function Check([string]$id,[string[]]$names,[bool]$valid){
        $dest=Join-Path $work $id
        $null=New-Item -ItemType Directory -Path $dest
        if($id -eq 'linked'){
            $null=New-Item -ItemType SymbolicLink -Path (Join-Path $dest 'link') -Target (Join-Path $work 'outside')
        }
        $path=$dest+'.zip'
        $zip=[IO.Compression.ZipFile]::Open($path,'Create')
        try{foreach($name in $names){
            $file=$zip.CreateEntry($name)
            if(!$name.EndsWith('/')){
                $stream=$file.Open()
                try{$stream.WriteByte(90)}finally{$stream.Dispose()}
            }
        }}finally{$zip.Dispose()}
        $ok=$true
        try{$extract.Invoke($null,@([string]$path,[string]$dest,$false))}
        catch [IO.IOException],[IO.InvalidDataException]{$ok=$false}
        if($ok -ne $valid){throw "Wrong result: $id"}
        if($valid){
            foreach($name in $names){
                if($name.EndsWith('/')){continue}
                $actual=[IO.File]::ReadAllBytes((Join-Path $dest $name.Replace('\','/')))
                if($actual.Length -ne 1 -or $actual[0] -ne 90){throw "Wrong content: $name"}
            }
        }
        Write-Host "OK $id"
    }
    $null=New-Item -ItemType Directory -Path (Join-Path $work 'outside')
    Check 'valid' @('data/','data/one.sav','data\two.sav') $true
    Check 'absolute' @('/data.sav') $false
    Check 'drive' @('C:\data.sav') $false
    Check 'unc' @('\\server\share\data.sav') $false
    Check 'parent' @('a/../b') $false
    Check 'mixed' @('a\../b') $false
    Check 'prefix' @('../prefix-extra/x') $false
    Check 'duplicate' @('a/b','a\b') $false
    Check 'normalized' @('a/b','a/./b') $false
    Check 'case' @('a/b','A/b') (!$IsWindows)
    if(!$IsWindows){Check 'linked' @('link/file') $false}
    if(Get-ChildItem (Join-Path $work 'outside')){throw 'Unexpected outside file'}
}finally{Remove-Item -LiteralPath $work -Recurse -Force}
