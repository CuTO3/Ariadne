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
$files=@(Get-ChildItem -LiteralPath $src -Recurse -Filter '*.cs' -File)
if(!$files.Count){throw 'No C# source files found'}
foreach($file in $files){
    $code=Get-Content -LiteralPath $file.FullName -Raw
    foreach($match in [regex]::Matches($code,'GetManifestResourceStream\("([^"]+)"\)')){
        $name=$match.Groups[1].Value
        if($name -cnotin $resources.Name){throw "Undeclared resource ${name} in $($file.Name)"}
    }
}
Write-Host "Layout OK: $($files.Count) C# files, $($resources.Count) embedded resources."
