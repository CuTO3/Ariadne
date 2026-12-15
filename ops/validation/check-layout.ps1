$ErrorActionPreference='Stop'
$root=Split-Path -Parent (Split-Path -Parent $PSScriptRoot)
$manifest=Get-Content -LiteralPath (Join-Path $root 'ops/deploy/resources.json') -Raw | ConvertFrom-Json
$resources=@($manifest.PSObject.Properties)
if(!$manifest.AppIcon){throw 'Missing AppIcon in the resource manifest'}

foreach($entry in $resources){
    if(!(Test-Path -LiteralPath (Join-Path $root $entry.Value) -PathType Leaf)){
        throw "Missing resource $($entry.Name): $($entry.Value)"
    }
}
$src=Join-Path $root 'src'
$files=@(Get-ChildItem -LiteralPath $src -Recurse -File)
if(!$files.Count){throw 'No C# source files found'}
foreach($file in $files){
    $code=Get-Content -LiteralPath $file.FullName -Raw
    foreach($match in [regex]::Matches($code,'GetManifestResourceStream\("([^"]+)"\)')){
        $name=$match.Groups[1].Value
        if($name -cnotin $resources.Name){throw "Undeclared resource ${name} in $($file.Name)"}
    }
}

foreach($file in $files){
    if($file.Extension -notin '.cs','.xaml'){throw "Move static resource to assets: $file"}
}
foreach($entry in $resources){
    if($entry.Value -notmatch '^assets/' -and $entry.Value -notmatch '^src/UI/.*\.xaml$'){
        throw "Unexpected resource path: $($entry.Value)"
    }
}
$paths=Get-Content -LiteralPath (Join-Path $src 'Core/AppPaths.cs') -Raw
foreach($mapping in [regex]::Matches($paths,'=Config\("([^"]+)","([^"]+)"\)')){
    $module=$mapping.Groups[1].Value
    $extension=[IO.Path]::GetExtension($mapping.Groups[2].Value)
    foreach($relative in "src/$module.cs","var/config/src/${module}_config.example$extension"){
        if(!(Test-Path -LiteralPath (Join-Path $root $relative) -PathType Leaf)){throw "Missing module or config template: $relative"}
    }
}
Write-Host "Layout OK: $($files.Count) source files, $($resources.Count) embedded resources."
