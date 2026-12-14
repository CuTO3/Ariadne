$ErrorActionPreference='Stop'
$root=Split-Path -Parent $PSScriptRoot
Push-Location $root
try {
    $fx=Join-Path $env:WINDIR 'Microsoft.NET\Framework64\v4.0.30319'
    $refs='PresentationCore','PresentationFramework','WindowsBase' | ForEach-Object {"/reference:$fx\WPF\$_.dll"}
    $sources = @(Get-ChildItem -LiteralPath src -Recurse -Filter *.cs -File | Sort-Object FullName | ForEach-Object { $_.FullName })
    & "$fx\csc.exe" /nologo /target:winexe /optimize+ /win32icon:SavingController.ico /resource:SavingController.ico,AppIcon /resource:src\UI\HollowCity.png,HollowCity /resource:src\UI\HollowTop.png,HollowTop /resource:src\UI\HollowBottom.png,HollowBottom /resource:src\UI\HollowCrown.png,HollowCrown /resource:src\UI\HollowTail.png,HollowTail /resource:src\UI\MenuScenes.zip,Scenes /resource:src\UI\BayBack.png,BayBack /resource:src\UI\BayReef.png,BayReef /resource:src\UI\BayNeedle.png,BayNeedle /resource:src\UI\BayPin.png,BayPin /resource:src\UI\BayTop.png,BayTop /resource:src\UI\BayBottom.png,BayBottom /resource:src\UI\Library.xaml,LibraryLayout /resource:src\UI\SilkChecklist.xaml,SilkLayout /resource:src\UI\SilkMap.xaml,MapSidebar /resource:src\UI\JournalArt.zip,JournalArt /resource:src\UI\JournalRing.png,JournalRing /resource:src\UI\Journal.png,JournalIcons /resource:src\UI\Journal.tsv,JournalData /resource:src\UI\Pharloom.json,Points /resource:src\UI\Pharloom.LICENSE,MapLicense /resource:src\UI\Noita.json,NoitaData /resource:src\UI\Noita.LICENSE,NoitaLicense /out:SavingController.exe @refs /reference:System.Xaml.dll /reference:System.Windows.Forms.dll @sources /reference:System.IO.Compression.dll /reference:System.IO.Compression.FileSystem.dll /reference:Microsoft.VisualBasic.dll /reference:System.Drawing.dll /reference:System.Web.Extensions.dll
    if($LASTEXITCODE){throw 'Compilation failed'}
    (Get-Item -Force SavingController.ico).Attributes = (Get-Item -Force SavingController.ico).Attributes -bor [IO.FileAttributes]::Hidden
} finally { Pop-Location }
