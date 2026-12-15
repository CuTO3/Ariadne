# Portable: exercise the actual profiles and resolve app palette entries, without running a save manager.
$ErrorActionPreference='Stop'
$root=Split-Path -Parent (Split-Path -Parent $PSScriptRoot)
function Read-UI($name){Get-Content -Raw -Encoding UTF8 -LiteralPath (Join-Path $root "src/UI/$name")}
$skin=Read-UI 'MapChrome.cs'
$appearance=Read-UI 'Themes/Appearance.cs'
$metrics=Read-UI 'Themes/NoitaTheme.cs'
$controls=Read-UI 'MapChrome.xaml'
$sidebar=Read-UI 'SilkMap.xaml'
[xml]$dict=$controls
[xml]$layout=$sidebar
foreach($component in 'SilkMap.cs','NoitaMap.cs','HallownestMap.cs'){
    if((Read-UI $component) -notmatch 'MapChrome.Install\(this\)'){throw "$component lacks map resources"}
}
foreach($component in 'SilkMap.cs','HallownestMap.cs'){
    $code=Read-UI $component
    if(!$code.Contains('MapChrome.Sidebar(')){throw "$component lacks shared sidebar"}
    foreach($match in [regex]::Matches($code,'bar.FindName\("([^"]+)"\)')){
        $key=$match.Groups[1].Value
        if($layout.SelectNodes("//*[@*[local-name()='Name']='$key']").Count -ne 1){throw "Missing $component control $key"}
    }
}
foreach($part in 'PART_ContentHost','PART_Popup'){
    if($dict.SelectNodes("//*[@*[local-name()='Name']='$part']").Count -ne 1){throw "Missing $part"}
}
$tokens=$skin+$appearance+$metrics+$controls
foreach($match in [regex]::Matches(($controls+$sidebar),'\{DynamicResource (\w+)\}')){
    $key=$match.Groups[1].Value
    if($key -match '^Theme([0-9A-F]{6})$'){
        if($appearance -notmatch ('\b'+$Matches[1]+'\b')){throw "Missing color $key"}
    }elseif(!$tokens.Contains('"'+$key+'"')){throw "Missing resource $key"}
}
$profile=$skin.Substring($skin.IndexOf('internal sealed class MapProfile')).Split([string[]]@('internal static class MapChrome'),[System.StringSplitOptions]::None)[0]
Add-Type -TypeDefinition ($profile+@'
public static class MapProfileChecks {
    public static string[] Test(string theme,int radius,int frame){
        var p=MapProfile.For(theme);
        if(p.Radius!=radius||p.Frame!=frame||p.Pixel!=(theme=="noita"))throw new System.Exception(theme+" frame");
        return new[]{p.Mat,p.Area,p.Room,p.Focus};
    }
}
'@)
function Lum($hex){
    $n=0.05
    $coeff=@(0.2126,0.7152,0.0722)
    foreach($i in 0..2){
        $v=[Convert]::ToInt32($hex.Substring(1+$i*2,2),16)/255.0
        if($v -le .04045){$v/=12.92}else{$v=[Math]::Pow(($v+.055)/1.055,2.4)}
        $n+=$v*$coeff[$i]
    }
    $n
}
function Ratio($a,$b){
    $ratio=(Lum $a)/(Lum $b)
    if($ratio -lt 1){$ratio=1/$ratio}
    if($ratio -lt 4.5){throw "$theme $a/$b contrast $ratio"}
    $ratio
}
function Ink($key){
    if($theme -eq 'light'){return '#'+$key}
    $match=[regex]::Match($appearance,'Group\("(#\w+)","[^"]*\b'+$key+'\b')
    if(!$match.Success){throw "Palette entry $key missing"}
    $night=$match.Groups[1].Value
    if($theme -eq 'hollow'){return $night}
    $pair=[regex]::Match($appearance,'case "'+$night+'":color=blue\?"(#\w+)":"(#\w+)"')
    if(!$pair.Success){throw "Special palette entry $key missing"}
    if($theme -eq 'spire'){return $pair.Groups[1].Value}
    $pair.Groups[2].Value
}
foreach($case in @(@('light',8,1),@('hollow',2,1),@('noita',0,2),@('spire',5,2),@('light',8,1))){
    $theme=$case[0]
    $mat,$area,$room,$focus=[MapProfileChecks]::Test($theme,$case[1],$case[2])
    $values=@(
        Ratio (Ink '58677A') (Ink 'FFFFFF')
        Ratio (Ink '58677A') (Ink 'E8EBF0')
        Ratio (Ink '104C97') (Ink 'E5F0FF')
        Ratio (Ink '104C97') (Ink 'E8EBF0')
        Ratio $focus (Ink 'FFFFFF')
        # Base ink only: the map deliberately draws translucent text over variable terrain.
        Ratio $area $mat
        Ratio $room $mat
    )
    Write-Host "$theme profile: $mat, minimum solid contrast $([Math]::Round(($values|Measure-Object -Minimum).Minimum,2)):1"
}
# On Windows additionally let WPF resolve the loose-XAML types and control templates.
if($env:OS -eq 'Windows_NT'){
    Add-Type -AssemblyName PresentationFramework
    $resources=[Windows.Markup.XamlReader]::Parse($controls)
    $bar=[Windows.Markup.XamlReader]::Parse($sidebar)
    $bar.Resources.MergedDictionaries.Add($resources)
    if($bar.FindName('Status') -isnot [Windows.Controls.ComboBox] -or $bar.FindName('HideDone') -or $bar.FindName('NotesOnly')){throw "Unexpected status filter layout"}
    foreach($name in 'Search','RoomPicker','Status','RoomLayer','Region','Fit'){
        $control=$bar.FindName($name)
        $null=$control.ApplyTemplate()
        if(!$control.Template){throw "Missing WPF template $name"}
    }
    Write-Host 'WPF sidebar template load passed.'
}else{Write-Host 'XML and profile checks only; Windows WPF templates not run.'}
