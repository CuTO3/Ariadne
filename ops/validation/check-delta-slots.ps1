param([string]$Exe=(Join-Path $PSScriptRoot '../../SavingController.exe'))
$ErrorActionPreference='Stop'
[void][Reflection.Assembly]::LoadFrom((Resolve-Path $Exe).Path)
$root=[IO.Directory]::CreateDirectory((Join-Path ([IO.Path]::GetTempPath()) ([guid]::NewGuid().ToString()))).FullName
try {
    $game=[Game]@{Preset='deltarune';Name='DELTARUNE';Folder=$true;Source="$root/live";Vault="$root/backups"}
    [void][IO.Directory]::CreateDirectory($game.Source)
    foreach($file in 'filech2_0','filech2_1','filech2_4','filech2_9','filech1_1','dr.ini'){
        [IO.File]::WriteAllText("$root/live/$file",$file)
    }
    $slots=[Slots]::Read($game)
    if($slots.Count -ne 15 -or ($slots|Where-Object Live).Count -ne 3){throw 'Incorrect player slots'}
    $slot=$slots[4]
    if(([Slots]::Parts($slot,$slot.Source) -join ',') -ne 'filech2_1,filech2_4'){throw 'Slot grouping'}
    foreach($format in 'Original','Zip','Deduplicated'){
        $slot.Format=$format
        $backup=[Saves]::Backup($slot)
        foreach($file in Get-ChildItem -LiteralPath $game.Source){[IO.File]::WriteAllText($file.FullName,'changed')}
        [Saves]::Run($slot,$backup,$false,'')
        foreach($file in Get-ChildItem -LiteralPath $game.Source){
            $expected=if($file.Name -in 'filech2_1','filech2_4'){$file.Name}else{'changed'}
            if([IO.File]::ReadAllText($file.FullName) -ne $expected){throw "Wrong restore $format $file"}
        }
        if((Get-ChildItem -LiteralPath $game.Source).Count -ne 6){throw 'Missing or extra files'}
    }
    'Delta slot backup isolation passed'
} finally {
    Remove-Item -LiteralPath $root -Recurse -Force
}
