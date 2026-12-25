param([string]$Exe="$PSScriptRoot/../../SavingController.exe")
$ErrorActionPreference='Stop'
$a=[Reflection.Assembly]::LoadFile((Resolve-Path -LiteralPath $Exe).Path)
$lines=$a.GetType('WandAnalysis').GetMethod('Lines',[Reflection.BindingFlags]'Static,NonPublic')
function Read-WandCycle([string[]]$Ids,[int]$Draw=1,[int]$Single=-1){
    $wand=[Activator]::CreateInstance($a.GetType('WandConfig'))
    $wand.Draw="$Draw"
    $wand.Shuffle='否'
    $wand.MaxMana='1000'
    foreach($id in $Ids){
        $c=[Activator]::CreateInstance($a.GetType('WandConfig+Card'))
        $c.Slot=$wand.Cards.Count
        $c.Uses=if($c.Slot -eq $Single){1}else{-1}
        $c.Name=$c.Id=$id
        $wand.Cards.Add($c)
    }
    ($lines.Invoke($null,@($wand)) | ForEach-Object {$_}) -join "`n"
}
$x=Read-WandCycle @('HOMING_SHORT','LIGHT_BULLET_TRIGGER','AREA_DAMAGE','DAMAGE','MEGALASER','TINY_GHOST','BURST_2')
if(!$x.Contains('回绕 → （HOMING_SHORT）LIGHT_BULLET_TRIGGER 命中 → （AREA_DAMAGE、DAMAGE）MEGALASER') -or
    [regex]::Matches($x,'耗蓝 195').Count -ne 2 -or [regex]::Matches($x,'TINY_GHOST').Count -ne 1){throw $x}
$x=Read-WandCycle @('CHAINSAW','BURST_2','LIGHT_BULLET')
if(!$x.Contains('［LIGHT_BULLET + 回绕 → CHAINSAW］')){throw $x}
$x=Read-WandCycle @('BURST_2','LIGHT_BULLET')
if($x.Contains('回绕') -or [regex]::Matches($x,'LIGHT_BULLET').Count -ne 1){throw $x}
$x=Read-WandCycle @('CHAINSAW','LIGHT_BULLET','CHAINSAW') 2
if($x.Contains('回绕')){throw $x}
$x=Read-WandCycle @('BOMB','BURST_2') 1 0
if($x.Contains('回绕')){throw $x}
$x=Read-WandCycle @('TINY_GHOST')
if(!$x.Contains('被动') -or $x.Contains('第 1 次')){throw $x}
'Noita wand checks passed'
