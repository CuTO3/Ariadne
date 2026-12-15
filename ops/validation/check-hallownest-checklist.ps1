$ErrorActionPreference='Stop'
$root=Resolve-Path "$PSScriptRoot/../.."
foreach($entry in @{Journal=170;Charms=40;Pickups=103}.GetEnumerator()){
    $rows=Get-Content "$root/assets/maps/Hallownest$($entry.Key).tsv" -Encoding UTF8
    if($rows.Count -ne $entry.Value){throw "Invalid $($entry.Key) count $($rows.Count)"}
}
if($env:OS -ne 'Windows_NT'){return}
if($PSVersionTable.PSEdition -eq 'Core'){
    & powershell.exe -NoProfile -STA -File $PSCommandPath
    if($LASTEXITCODE){throw 'Checklist verification failed'}
    return
}
Add-Type -AssemblyName PresentationFramework
$a=[reflection.assembly]::LoadFile("$root\SavingController.exe")
$read=$a.GetType('HallownestChecklist').GetMethod('Read',[reflection.bindingflags]'Static,NonPublic')
$file=[IO.Path]::GetTempFileName()
try {
    [IO.File]::WriteAllText($file,'{"playerData":{"killedCrawler":true,"killsCrawler":0,"killedBuzzer":true,"killsBuzzer":3,"killsClimber":0,"hasDash":true,"completionPercentage":2},"sceneData":{"persistentBoolItems":[{"sceneName":"Crossroads_13","id":"Heart Piece","activated":true}]}}')
    $items=$read.Invoke($null,@($file)).Items
    $journal=@($items|Where-Object Hunter)
    if(($journal.Key|Sort-Object -Unique).Count -ne 170){throw 'Journal keys'}
    if(!($journal|Where-Object Key -eq Crawler).Done -or ($journal|Where-Object Key -eq Buzzer).Done -or
        !($journal|Where-Object Key -eq Climber).Unseen){throw 'Journal research state'}
    if(!($items|Where-Object Key -eq 'Crossroads_13|Heart Piece').Done -or
        ($items|Where-Object Key -eq 'Crossroads_09|Heart Piece').Done){throw 'Scene flags'}
    $points=$items[0].GetType().GetField('Points',[reflection.bindingflags]'Instance,NonPublic')
    $max=$earned=0
    foreach($row in $items){
        $max+=$points.GetValue($row)
        if($row.Done){$earned+=$points.GetValue($row)}
    }
    if($max -ne 112 -or $earned -ne 2){throw "Scoring $earned / $max"}
} finally {Remove-Item -LiteralPath $file}
