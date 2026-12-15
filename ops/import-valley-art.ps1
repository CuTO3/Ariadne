# Run with PowerShell 7 on Windows. Uses the game's own MonoGame decoder.
param([Parameter(Mandatory=$true)][string]$GamePath)
$ErrorActionPreference='Stop'
$d=(Resolve-Path -LiteralPath $GamePath).Path
$cache=Join-Path $PSScriptRoot '../var/cache/Stardew'
[void][IO.Directory]::CreateDirectory($cache)
$m=[Reflection.Assembly]::LoadFrom("$d/MonoGame.Framework.dll")
Add-Type -AssemblyName System.Drawing
Add-Type @"
public static class ValleyPixels {
    public static void ToBgra(byte[] bytes) {
        for (int i=0;i<bytes.Length;i+=4) {
            byte r=bytes[i];bytes[i]=bytes[i+2];bytes[i+2]=r;
        }
    }
}
"@
function Export-ValleySprite($asset,$name,$width,$height){
    $f=[IO.File]::OpenRead("$d/Content/$asset.xnb")
    $r=[IO.BinaryReader]::new($f)
    try {
        $f.Position=5
        $flag=$r.ReadByte()
        $size=$r.ReadInt32()
        if($flag -band 128){
            $length=$r.ReadInt32()
            $decoder=$m.GetType("MonoGame.Framework.Utilities.LzxDecoderStream").GetConstructors(52)[0]
            $r=[IO.BinaryReader]::new($decoder.Invoke(@($f,$length,($size-14))))
        }
        if($r.ReadByte() -ne 1 -or $r.ReadString() -notmatch 'Texture2DReader'){throw "Unsupported XNB $asset"}
        [void]$r.ReadInt32()
        [void]$r.ReadByte()
        [void]$r.ReadByte()
        $format=$r.ReadInt32()
        $w=$r.ReadInt32()
        $h=$r.ReadInt32()
        [void]$r.ReadInt32()
        if(!$width){$width=$w}
        if(!$height){$height=$h}
        if($format -ne 0 -or $w -lt $width -or $h -lt $height -or $r.ReadInt32() -ne $w*$h*4){throw "Unexpected texture $asset"}
        $bytes=$r.ReadBytes($w*$h*4)
        if($bytes.Length -ne $w*$h*4){throw "Incomplete texture $asset"}
        # Data/WorldMap has a Ginger Island inset in each seasonal atlas.
        if($name.StartsWith('map-') -and $h -ge 393){
            for($y=0;$y -lt 30;$y++){
                for($x=0;$x -lt 40;$x++){
                    $source=(($y+363)*$w+208+$x)*4
                    if($bytes[$source+3]){ [Array]::Copy($bytes,$source,$bytes,(($y+150)*$w+260+$x)*4,4) }
                }
            }
        }
        [ValleyPixels]::ToBgra($bytes)
        $fmt=[Drawing.Imaging.PixelFormat]::Format32bppPArgb
        $bitmap=[Drawing.Bitmap]::new($width,$height,$fmt)
        try {
            $data=$bitmap.LockBits([Drawing.Rectangle]::new(0,0,$width,$height),'WriteOnly',$fmt)
            try {
                for($y=0;$y -lt $height;$y++){
                    [Runtime.InteropServices.Marshal]::Copy($bytes,$y*$w*4,[IntPtr]::Add($data.Scan0,$y*$data.Stride),$width*4)
                }
            } finally {$bitmap.UnlockBits($data)}
            $bitmap.Save("$cache/$name.png",[Drawing.Imaging.ImageFormat]::Png)
        } finally {$bitmap.Dispose()}
    } finally {$r.Dispose();$f.Dispose()}
}
foreach($season in 'spring','summer','fall','winter'){
    $file=if($season -eq 'spring'){'map'}else{"map_$season"}
    Export-ValleySprite "LooseSprites/$file" "map-$season" 300 180
}
foreach($npc in Get-ChildItem "$d/Content/Portraits" -Filter '*.xnb'){
    if($npc.BaseName -match '^[a-zA-Z]+$'){
        Export-ValleySprite "Portraits/$($npc.BaseName)" $npc.BaseName 64 64
    }
}
$atlases=@(
    'Buildings/houses','Minigames/treestrip','Minigames/Intro','Minigames/TitleButtons','LooseSprites/Cursors','LooseSprites/Cursors_1_6','Minigames/Clouds',
    'Maps/springobjects','TileSheets/Objects_2','TileSheets/Craftables','TileSheets/weapons',
    'Characters/Farmer/hats','Characters/Farmer/shirts','Characters/Farmer/pants','TileSheets/tools',
    'TileSheets/FreeCactuses','TileSheets/furniture','TileSheets/furniture_2','TileSheets/furniture_3','TileSheets/joja_furniture',
    'TileSheets/junimo_furniture','TileSheets/retro_furniture','TileSheets/wizard_furniture','TileSheets/mannequin_furniture'
)
foreach($atlas in $atlases){
    if(Test-Path -LiteralPath "$d/Content/$atlas.xnb"){
        Export-ValleySprite $atlas ("atlas-"+[IO.Path]::GetFileName($atlas)) 0 0
    }
}
Write-Host "Cached valley maps, portraits and item sprites in $cache"
