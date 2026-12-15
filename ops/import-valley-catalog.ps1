# PowerShell 7.3+, trusted vanilla installation. Use -IncludeDescriptions only for the local cache.
param([Parameter(Mandatory)][string]$GamePath,[switch]$IncludeDescriptions)
$ErrorActionPreference='Stop'
$s=(Resolve-Path $GamePath).Path
[void][Reflection.Assembly]::LoadFrom("$s/MonoGame.Framework.dll")
[void][Reflection.Assembly]::LoadFrom("$s/StardewValley.GameData.dll")
$mgr=[Microsoft.Xna.Framework.Content.ContentManager]::new([Microsoft.Xna.Framework.GameServiceContainer]::new(),"$s/Content")
try {
$ob=$mgr.Load[Collections.Generic.Dictionary[string,StardewValley.GameData.Objects.ObjectData]]('Data/Objects')
$crops=$mgr.Load[Collections.Generic.Dictionary[string,StardewValley.GameData.Crops.CropData]]('Data/Crops')
$big=$mgr.Load[Collections.Generic.Dictionary[string,StardewValley.GameData.BigCraftables.BigCraftableData]]('Data/BigCraftables')
$weap=$mgr.Load[Collections.Generic.Dictionary[string,StardewValley.GameData.Weapons.WeaponData]]('Data/Weapons')
function Get-Dict($name){return $mgr.Load[Collections.Generic.Dictionary[string,string]]("Data/$name")}
$fish=Get-Dict Fish;$craft=Get-Dict CraftingRecipes;$cook=Get-Dict CookingRecipes
$loc=$mgr.Load[Collections.Generic.Dictionary[string,StardewValley.GameData.Locations.LocationData]]("Data/Locations")
$tr=$mgr.Load[Collections.Generic.Dictionary[string,StardewValley.GameData.TrinketData]]('Data/Trinkets')
$shirt=$mgr.Load[Collections.Generic.Dictionary[string,StardewValley.GameData.Shirts.ShirtData]]('Data/Shirts')
$pants=$mgr.Load[Collections.Generic.Dictionary[string,StardewValley.GameData.Pants.PantsData]]('Data/Pants')
$tool=$mgr.Load[Collections.Generic.Dictionary[string,StardewValley.GameData.Tools.ToolData]]('Data/Tools')
$fur=Get-Dict Furniture

$trees=$mgr.Load[Collections.Generic.Dictionary[string,StardewValley.GameData.FruitTrees.FruitTreeData]]('Data/FruitTrees')
$text=@{}
function Resolve-Label($token){
    if(!$token){return ''}
    if($token -notmatch '^\[LocalizedText Strings[\\/]([^:]+):([^\]]+)\]'){return $token}
    $group=$Matches[1];$key=$Matches[2]
    if(!$text.ContainsKey($group)){
        $text[$group]=$mgr.Load[Collections.Generic.Dictionary[string,string]]("Strings/$group.zh-CN")
    }
    return $text[$group][$key]
}
$all=[ordered]@{}
function Add-Entry($prefix,$id,$label,$group,$texture,$index,$note,$details){
    $qid="($prefix)$id"
    if($IncludeDescriptions -and $details){$note=$details}
    $all[$qid]=@($id,$label,$group,($texture -replace '\\+','/'),$index,'','','','','','',$note,$qid,'')
}
$category=@{
    Arch='古物';Cooking='烹饪';Minerals='矿物';Ring='戒指';Seeds='种子';Quest='任务物品';Crafting='加工与制作'
}
$types=@{
    '-103'='书籍';'-102'='书籍';'-81'='采集';'-80'='花卉';'-79'='水果';'-75'='蔬菜';'-74'='种子'
    '-28'='怪物战利品';'-27'='树液';'-26'='工匠物品';'-24'='铺地';'-23'='采集';'-22'='钓具'
    '-21'='鱼饵';'-20'='垃圾';'-19'='肥料';'-18'='动物产品';'-16'='资源';'-15'='金属';'-12'='矿物'
    '-8'='制作物';'-6'='奶类';'-5'='蛋类';'-2'='宝石'
}
foreach($id in $ob.Keys){
    # Unused placeholder objects have empty sprites in 1.6.
    if($id -in '925','927','929'){continue}
    $data=$ob[$id]
    $group=$category[$data.Type]
    if(!$group){$group=$types[[string]$data.Category]}
    if(!$group){$group='其他'}
    $desc=if($IncludeDescriptions){Resolve-Label $data.Description}
    Add-Entry O $id (Resolve-Label $data.DisplayName) $group ($data.Texture ?? 'Maps/springobjects') $data.SpriteIndex $(if($data.Price -gt 0){"$($data.Price)"}) $desc
}
foreach($set in @(
    @('BC',$big,'大型制造物','TileSheets/Craftables'),@('W',$weap,'武器','TileSheets/weapons'),
    @('TR',$tr,'饰品','TileSheets/Objects_2'),@('S',$shirt,'上衣','Characters/Farmer/shirts'),
    @('P',$pants,'裤装','Characters/Farmer/pants'),@('T',$tool,'工具','TileSheets/tools'))){
    $prefix,$table,$group,$texture=$set
    foreach($id in $table.Keys){
        $data=$table[$id]
        $index=$data.SpriteIndex
        if($prefix -eq 'TR'){$index=$data.SheetIndex}
        if($prefix -eq 'T' -and $data.MenuSpriteIndex -ge 0){$index=$data.MenuSpriteIndex}
        $desc=if($IncludeDescriptions){Resolve-Label $data.Description}
        $note=switch($prefix){
            W {"伤害 $($data.MinDamage)–$($data.MaxDamage)"}
            T {"升级等级 $($data.UpgradeLevel)"}
            default {if($data.CanBeDyed){'可染色'}}
        }
        Add-Entry $prefix $id (Resolve-Label $data.DisplayName) $group ($data.Texture ?? $texture) $index $note $desc
    }
}
$hats=Get-Dict 'hats.zh-CN'
foreach($id in $hats.Keys){
    $f=$hats[$id] -split '/'
    Add-Entry H $id $f[5] '帽子' ($f[7] ?? 'Characters/Farmer/hats') ($f[6] ?? $id) '' $f[1]
}
$boots=Get-Dict 'Boots.zh-CN'
foreach($id in $boots.Keys){
    $f=$boots[$id] -split '/'
    Add-Entry B $id $f[6] '鞋靴' ($f[8] ?? 'Maps/springobjects') ($f[7] ?? $id) "防御 $($f[3]) · 免疫 $($f[4])" $f[1]
}
$sizes=@{chair='1x2';bench='2x2';armchair='2x2';couch='3x2';dresser='2x2';table='2x3';'long table'='5x3';painting='2x2';lamp='1x3';bookcase='2x3';rug='3x2';window='1x2';fireplace='2x5';sconce='1x2';torch='1x2'}
foreach($id in $fur.Keys){
    $f=$fur[$id] -split '/'
    $size=if($f[2] -eq '-1'){$sizes[$f[1]]}else{$f[2].Replace(' ','x')}
    $texture=if($f[9]){$f[9]}else{'TileSheets/furniture'}
    $index=if($f[8]){$f[8]}else{$id}
    Add-Entry F $id (Resolve-Label $f[7]) '家具' "${texture}:$size" $index '' ''
}
$materials=@{'-4'='任意鱼';'-5'='任意蛋';'-6'='任意奶';'-777'='任意野生种子'}
foreach($book in $craft,$cook){
    foreach($name in $book.Keys){
        $recipe=$book[$name] -split '/'
        $prefix=if($recipe[3] -eq 'true'){'BC'}else{'O'}
        $id=($recipe[2] -split ' ')[0]
        $row=$all["($prefix)$id"]
        if(!$row){throw "Unknown recipe $name $id"}
        $tokens=$recipe[0] -split ' '
        $ingredients=for($k=0;$k -lt $tokens.Length;$k+=2){
            $part=$tokens[$k]
            $label=if($materials[$part]){$materials[$part]}elseif($all["(O)$part"]){$all["(O)$part"][1]}elseif($all[$part]){$all[$part][1]}else{throw "Unknown ingredient $part in $name"}
            "$label ×$($tokens[$k+1])"
        }
        if($row[9]){$row[9]+='|';$row[10]+='|'}
        $row[9]+=$name
        $row[10]+=($ingredients -join '、')
        if([object]::ReferenceEquals($book,$cook)){$row[2]='烹饪'}
    }
}
function Get-Seasons($names){
    $words=@{spring='春';summer='夏';fall='秋';winter='冬'}
    $s=foreach($key in ($names -join ' ' -split ' ')){$words[$key]}
    if($s.Count -eq 4){return '四季'}
    return ($s -join '、')
}
foreach($id in $crops.Keys){
    $crop=$crops[$id]
    $target=$all["(O)$($crop.HarvestItemId)"]
    if($id -in '495','496','497','498','770','MixedFlowerSeeds','770'){$target=$all["(O)$id"]}
    $target[2]='作物'
    $target[6]=Get-Seasons $crop.Seasons
    $days=($crop.DaysInPhase|Measure-Object -Sum).Sum
    $target[8]="$days 天成熟"
    if($crop.RegrowDays -gt 0){$target[8]+=" · 每 $($crop.RegrowDays) 天再收"}
    $target[13]="种子 · $($all["(O)$id"][1])"
}
foreach($id in $trees.Keys){
    $tree=$trees[$id]
    $target=$all[$tree.Fruit[0].ItemId]
    $target[2]='作物'
    $target[6]=Get-Seasons $tree.Seasons
    $target[8]='果树 · 28 天成熟 · 应季每日结果'
    $target[13]="树苗 · $($all["(O)$id"][1])"
}
$places=@{Town='鹈鹕镇';Beach='海滩';Mountain='山区';Forest='煤矿森林';Sewer='下水道';BugLand='突变虫穴';Desert='沙漠';Woods='秘密森林';Railroad='铁路';WitchSwamp='女巫沼泽';Backwoods='小径';Submarine='潜艇';BoatTunnel='船坞';IslandSouth='姜岛南部';IslandSouthEast='姜岛东南';IslandSouthEastCave='海盗湾';IslandWest='姜岛西部';IslandNorth='姜岛北部';IslandFarmCave='姜岛农场洞穴';Caldera='火山口';UndergroundMine='矿井'}
foreach($id in $fish.Keys){
    $f=$fish[$id] -split '/'
    $row=$all["(O)$id"]
    $row[2]=if($ob[$id].Category -eq -4){'鱼类'}else{'水生采集'}
    if($f[1] -eq 'trap'){
        $row[5]='蟹笼';$row[6]='四季';$row[7]='不限'
        $row[13]=if($f[4] -eq 'ocean'){'海水'}else{'淡水'}
        continue
    }
    $time=$f[5] -split ' '
    $windows=for($j=0;$j -lt $time.Count;$j+=2){
        '{0:00}:{1:00}–{2:00}:{3:00}' -f [math]::Floor([int]$time[$j]/100),([int]$time[$j]%100),[math]::Floor([int]$time[$j+1]/100),([int]$time[$j+1]%100)
    }
    $row[5]=$windows -join '、'
    $row[6]=Get-Seasons $f[6]
    $row[7]=@{sunny='晴天';rainy='雨天';both='不限'}[$f[7]]
    $regions=foreach($place in $loc.Keys){
        if(!$places.ContainsKey($place)){continue}
        foreach($spawn in $loc[$place].Fish){
            if($spawn.ItemId -ne "(O)$id"){continue}
            $local=if($spawn.Season){Get-Seasons $spawn.Season}
                elseif($spawn.Condition -match 'LOCATION_SEASON Here ([a-z ]+)'){Get-Seasons $Matches[1]}
            if($local -and $local -ne $row[6]){"$($places[$place])（$local）"}else{$places[$place]}
        }
    }
    $row[13]=($regions|Select-Object -Unique) -join '、'
    if($id -eq '159'){$row[6]='夏'}
}
$dest=if($IncludeDescriptions){"$PSScriptRoot/../var/cache/Stardew/ValleyCatalog.tsv"}else{"$PSScriptRoot/../assets/maps/ValleyCatalog.tsv"}
[void][IO.Directory]::CreateDirectory([IO.Path]::GetDirectoryName($dest))
$all.Values|ForEach-Object {
    if(!$_.Value -and (!$_.GetType().IsArray -or $_.Length -ne 14 -or !$_[1] -or $_[4] -notmatch '^\d+$')){Write-Warning "Invalid row: $_"}
    (($_|ForEach-Object {([string]$_ -replace '[\r\n\t]+',' ').Trim()}) -join "`t").TrimEnd()
}|Set-Content $dest -Encoding utf8NoBOM
} finally {$mgr.Dispose()}
