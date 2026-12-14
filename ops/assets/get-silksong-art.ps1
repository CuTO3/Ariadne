param([string]$Archive)
$ErrorActionPreference='Stop'
# Local use only. Artwork (c) Team Cherry, excluded from the upstream MIT license.
$rev='1bc0157ba007f84daa1178f9ec0a2d8475e57cc1'
if(!$Archive){
    $Archive=Join-Path $env:TEMP "SilksongCompletionMap-$rev.zip"
    Invoke-WebRequest "https://codeload.github.com/mrtinotano/SilksongCompletionMap/zip/$rev" -OutFile $Archive
}
Add-Type -AssemblyName System.IO.Compression.FileSystem
$root=Split-Path -Parent (Split-Path -Parent $PSScriptRoot)
$dir=Join-Path $root 'var/SilksongArt'
if(!(Test-Path -LiteralPath $dir)){$dir=Join-Path $root 'var/cache/SilksongArt'}
[void][IO.Directory]::CreateDirectory($dir)
$z=[IO.Compression.ZipFile]::OpenRead($Archive)
try{
    foreach($entry in $z.Entries){
        if($entry.FullName -match "^SilksongCompletionMap-$rev/(web/img/(icons/[^/]+\.png|map\.webp)|NOTICE\.md)$"){
            [IO.Compression.ZipFileExtensions]::ExtractToFile($entry,(Join-Path $dir $entry.Name),$true)
        }
    }
}finally{$z.Dispose()}
Get-ChildItem $dir|Measure-Object -Property Length -Sum
$wiki=@{
    'Flea Charm'='a/a4/Egg_of_Flealia.png'
    'Mosscreep Tool 1'='1/13/Druid%27s_Eye.png'
    'Linecaster'='e/e4/Linecaster.png'
}
foreach($name in $wiki.Keys){
    $tmp=[IO.Path]::GetTempFileName()
    try{
        curl.exe -fsSL --max-time 20 "https://cdn.wikimg.net/en/hkwiki/images/$($wiki[$name])" -o $tmp
        if([BitConverter]::ToString([IO.File]::ReadAllBytes($tmp),0,8) -eq '89-50-4E-47-0D-0A-1A-0A'){
            Copy-Item -LiteralPath $tmp -Destination (Join-Path $dir "$name.png") -Force
        }
    }catch{Write-Warning "Unable to fetch $name"}
    finally{Remove-Item -LiteralPath $tmp}
}
$atlas=Join-Path $dir 'pieces-hd.webp'
curl.exe -fsSL 'https://raw.githubusercontent.com/betorzdev/pharloom-calculator/aad18023b2032249d4b61d228c71371fcb1f3eb3/assets/map/pieces-hd.webp' -o "$atlas.tmp"
if($LASTEXITCODE -eq 0 -and (Get-FileHash "$atlas.tmp").Hash -eq '73AF6F21A6A658B7E6898B942571F905403C61201503ECD7903DE37E4C46C7E4'){
    Move-Item -LiteralPath "$atlas.tmp" -Destination $atlas -Force
}
