$ErrorActionPreference='Stop'
if($env:OS -ne 'Windows_NT'){return}
if($PSVersionTable.PSEdition -eq 'Core'){
    & powershell.exe -NoProfile -STA -File $PSCommandPath
    if($LASTEXITCODE){throw 'Valley verification failed'}
    return
}
Add-Type -AssemblyName PresentationFramework
$assembly=[reflection.assembly]::LoadFile((Resolve-Path "$PSScriptRoot/../../SavingController.exe").Path)
$privateStatic=[reflection.bindingflags]'Static,NonPublic'
$routes=$assembly.GetType('ValleySchedule')
$at=$routes.GetMethod('At',$privateStatic)
$plan=$routes.GetMethod('Day',$privateStatic)
$art=$assembly.GetType('ValleyArt')
$points=[Collections.Generic.Dictionary[string,int]]::new()
foreach($season in 'spring','summer','fall','winter'){
    foreach($day in 1..28){
        foreach($rain in $false,$true){
            $people=@($at.Invoke($null,@($season,$day,1200,$rain,2,$points,$null,$null))|ForEach-Object {$_})
            if(($people.Name|Sort-Object -Unique).Count -ne 34){throw "Unexpected roster $season $day"}
            foreach($v in $people){
                $pos=$art.GetMethod('Position').Invoke($null,@($v.Place,$v.X,$v.Y))
                if(!$pos -or $pos.X -lt 0 -or $pos.Y -lt 0 -or $pos.X -gt 1 -or $pos.Y -gt 1){throw "Invalid map location $($v.Place)"}
            }
        }
    }
}
$stops=@($plan.Invoke($null,@('Penny','spring',3,$false,2,$points,$null,$null))|ForEach-Object {$_})
if($stops.Count -lt 2 -or $stops.Place -notcontains 'ArchaeologyHouse'){throw 'Penny schedule'}
$saved=[Collections.Generic.Dictionary[string,string]]::new()
$saved['Abigail']='rain2'
$visits=$routes.GetMethod('Visits',$privateStatic)
$rainDay=@($visits.Invoke($null,@('Abigail','spring',3,2600,$true,1,$points,$null,$null,$saved))|ForEach-Object {$_})
if(($rainDay.Place -join ',') -notlike '*SeedShop*Saloon*SeedShop*'){throw 'Abigail saved rain route'}
$reader=[IO.StreamReader]::new($assembly.GetManifestResourceStream('ValleyCatalog'))
try{$items=$reader.ReadToEnd().TrimEnd() -split '\r?\n'}finally{$reader.Dispose()}
$fish=@($items|Where-Object {($_ -split "`t")[2] -eq '鱼类'})
$puffer=$fish|Where-Object {($_ -split "`t")[12] -eq '(O)128'}
if($fish.Count -ne 71 -or ($puffer -split "`t")[11] -ne '200'){throw 'Fish catalog or pufferfish price'}
$gifts=$assembly.GetType('ValleyGifts')
foreach($pair in @(@('Abigail','66'),@('Penny','72'),@('Haley','421'))){
    $name=$gifts.GetMethod('Item').Invoke($null,@($pair[1]))
    if(!$gifts.GetMethod('Describe').Invoke($null,@($pair[0],0)).Contains($name)){throw "Missing favorite $name"}
}
