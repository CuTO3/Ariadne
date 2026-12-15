# Static checks only; live WPF templates and fonts require Windows.
$ErrorActionPreference='Stop'
$root=Split-Path -Parent (Split-Path -Parent $PSScriptRoot)
function ReadUI($name){ Get-Content -Encoding UTF8 -Raw -LiteralPath (Join-Path $root "src/UI/$name") }
$source=ReadUI JournalSkin.cs
$layout=ReadUI SilkChecklist.xaml
[xml]$tree=$layout
$window=ReadUI SilkChecklistWindow.cs
$detail=ReadUI JournalDetail.cs
foreach($m in [regex]::Matches($window+$detail,'Part<\w+>\("([^"]+)"\)')){
    $id=$m.Groups[1].Value
    if($tree.SelectNodes("//*[@*[local-name()='Name']='$id']").Count -ne 1){throw "Missing or duplicate element $id"}
}
$tokens=[regex]::Match($source,'string\[\] keys="([^"]+)"').Groups[1].Value.Split(' ')
foreach($m in [regex]::Matches($layout,'DynamicResource Journal(\w+)')){
    $key=$m.Groups[1].Value
    if($key -cnotin $tokens -and !$source.Contains('r["Journal'+$key+'"]')){throw "Missing Journal$key"}
}
function Luminance([string]$hex) {
    $sum=0.05
    $weights=@(.2126,.7152,.0722)
    for($i=0;$i -lt 3;$i++){
        $v=[Convert]::ToInt32($hex.Substring(2*$i,2),16)/255.0
        if($v -le .04045){$v=$v/12.92}else{$v=[Math]::Pow(($v+.055)/1.055,2.4)}
        $sum+=$weights[$i]*$v
    }
    return $sum
}
$rows=[regex]::Matches($source,'(?:case "(\w+)"|default):palette="([0-9A-F ]+)"')
if($rows.Count -ne 5){throw "Expected five journal palettes"}
$seen=@()
foreach($row in $rows){
    $name=$row.Groups[1].Value
    if(!$name){$name='hollow'}
    if($name -cin $seen -or $name -cnotin @('light','hollow','spire','noita','stardew')){throw "Invalid theme $name"}
    $seen+=$name
    $colors=$row.Groups[2].Value.Split(' ')
    if($colors.Count -ne $tokens.Count){throw "Missing palette value in $name"}
    $l=@{}
    for($i=0;$i -lt $tokens.Count;$i++){$l[$tokens[$i]]=Luminance $colors[$i]}
    $min=21.0
    foreach($bg in 'Sheet','Rail','Hover','Selected'){
        foreach($fg in 'Ink','Accent','Quiet','Done'){
            $ratio=[Math]::Max($l[$fg],$l[$bg])/[Math]::Min($l[$fg],$l[$bg])
            if($ratio -lt 4.5){throw "Low contrast $name $fg on $bg"}
            $min=[Math]::Min($min,$ratio)
        }
    }
    Write-Host "$name : 16 solid pairs, minimum $([Math]::Round($min,2)):1"
}
