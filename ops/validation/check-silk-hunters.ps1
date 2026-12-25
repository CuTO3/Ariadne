param([string]$Exe = "$PSScriptRoot/../../SavingController.exe")
$ErrorActionPreference = "Stop"
Add-Type -AssemblyName PresentationFramework
Add-Type -AssemblyName System.Web.Extensions
$assembly = [Reflection.Assembly]::LoadFile((Resolve-Path $Exe).Path)
$flags = [Reflection.BindingFlags]'Static,NonPublic'
$add = $assembly.GetType("JournalData").GetMethod("Add",$flags)
$serializer = New-Object System.Web.Script.Serialization.JavaScriptSerializer
function Read-Hunters([string]$json) {
    $rows = New-Object 'System.Collections.Generic.List[SilkChecklist+Item]'
    $data = $serializer.DeserializeObject($json)
    [void]$add.Invoke($null,@($rows.PSObject.BaseObject,$data.PSObject.BaseObject))
    $byId = @{}
    foreach ($row in $rows) {
        if ($row.Hunter) { $byId[$row.Key.Substring($row.Key.IndexOf([char]183)+2)] = $row }
    }
    return $byId
}
$before = Read-Hunters '{"permadeathMode":1,"blackThreadWorld":false}'
if ($before.Values.Where({$_.Unavailable}).Count -ne 0) { throw "Premature lockout" }
$after = Read-Hunters '{"permadeathMode":0,"blackThreadWorld":true,"defeatedCloverDancers":true,"defeatedWhiteCloverstag":false}'
foreach ($id in "Abyss Mass","Garmond_Zaza","Shakra","Cloverstag White") {
    $row = $after[$id]
    if (!$row.Unavailable -or $row.Badge -ne "0/0" -or $row.Done -or $row.Unseen) { throw "Lockout: $id" }
}
$won = Read-Hunters '{"blackThreadWorld":true,"EnemyJournalKillData":{"list":[{"Name":"Shakra","Record":{"Kills":1}}]}}'
if (!$won.Shakra.Done -or $won.Shakra.Unavailable -or $won["Abyss Mass"].Unavailable) { throw "Completion or unknown mode" }
$pins = Read-Hunters '{"HasMelodyArchitect":true,"HasMelodyLibrarian":true,"HasMelodyConductor":true,"QuestCompletionData":{"savedData":[{"Name":"Fine Pins","Data":{"IsCompleted":true}}]}}'
if (!$pins.Garmond_Zaza.Unavailable -or $pins.Shakra.Unavailable) { throw "Act II duel" }
$positions = $assembly.GetType("EnemyPositions").GetMethod("In",$flags)
foreach ($third in $false,$true) {
    $spots = @($positions.Invoke($null,@("Crowman","Greymoor_02",$third)) | ForEach-Object { $_ })
    $expected = if ($third) {125.6} else {81.75}
    if ($spots.Count -ne 1 -or $spots[0].GetType().GetField("Y",[Reflection.BindingFlags]'NonPublic,Instance').GetValue($spots[0]) -ne $expected) { throw "Crowman spawn" }
}
$marker = $assembly.GetType("SilkMap").GetMethod("SpawnMarker",$flags)
function Test-SpawnMarker($enemy,$room,$expected,$count) {
    $spots = @($positions.Invoke($null,@($enemy,$room,$false)) | ForEach-Object { $_ })
    if ($spots.Count -ne $count) { throw "Unexpected position count for $room" }
    foreach ($spot in $spots) {
        $shape = $marker.Invoke($null,@($spot.PSObject.BaseObject,[double]16))
        $actual = if ($shape -is [Windows.Shapes.Polygon]) { "Conditional" }
                  elseif ($shape.Fill.Color.A -eq 0) { "Random" } else { "Fixed" }
        if ($actual -ne $expected) { throw "Unexpected marker for $room" }
    }
}
Test-SpawnMarker "Mite" "dust_02" Fixed 1
Test-SpawnMarker "Coral Conch Driller" "coral_38" Random 4
Test-SpawnMarker "Pilgrim 04" "chapel_wanderer" Conditional 2
"PASS: journal availability, act-specific placements and marker types"
