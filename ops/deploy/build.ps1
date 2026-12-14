$ErrorActionPreference='Stop'
$root=Split-Path -Parent (Split-Path -Parent $PSScriptRoot)
& (Join-Path $root 'ops/validation/check-layout.ps1')

Push-Location $root
try {
    $fx=Join-Path $env:WINDIR 'Microsoft.NET\Framework64\v4.0.30319'
    $refs='PresentationCore','PresentationFramework','WindowsBase' | ForEach-Object {"/reference:$fx\WPF\$_.dll"}
    $sources=@(Get-ChildItem -LiteralPath src -Recurse -Filter *.cs -File | Sort-Object FullName | ForEach-Object {$_.FullName})
    $manifest=Get-Content -LiteralPath (Join-Path $PSScriptRoot 'resources.json') -Raw | ConvertFrom-Json
    $resources=@($manifest.PSObject.Properties | ForEach-Object {"/resource:$($_.Value),$($_.Name)"})
    & "$fx\csc.exe" /nologo /target:winexe /optimize+ "/win32icon:$($manifest.AppIcon)" @resources /out:SavingController.exe @refs /reference:System.Xaml.dll /reference:System.Windows.Forms.dll @sources /reference:System.IO.Compression.dll /reference:System.IO.Compression.FileSystem.dll /reference:Microsoft.VisualBasic.dll /reference:System.Drawing.dll /reference:System.Web.Extensions.dll
    if($LASTEXITCODE){throw 'Compilation failed'}
} finally { Pop-Location }
