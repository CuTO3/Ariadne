# Run with PowerShell 7.3+ against a trusted local installation of Stardew Valley.
param([Parameter(Mandatory)][string]$GamePath)
$ErrorActionPreference='Stop'
[void][Reflection.Assembly]::LoadFrom((Resolve-Path "$GamePath/MonoGame.Framework.dll").Path)
$manager=[Microsoft.Xna.Framework.Content.ContentManager]::new([Microsoft.Xna.Framework.GameServiceContainer]::new(),"$GamePath/Content")
try {
    $lines=foreach($file in Get-ChildItem "$GamePath/Content/Characters/schedules" -Filter *.xnb){
        $name=$file.BaseName
        if($name -notmatch '^[A-Za-z]+$' -or $name -eq 'template'){continue}
        $data=$manager.Load[Collections.Generic.Dictionary[string,string]]("Characters/schedules/$name")
        foreach($key in ($data.Keys|Sort-Object)){
            # Retain only route facts, omitting dialogue, animation and facing.
            $route=foreach($cmd in $data[$key] -split '/'){
                if($cmd -match '^(GOTO|MAIL|NOT) '){$cmd}
                elseif($cmd -match '^(a?\d+ bed|(?:a?\d+ )?[A-Za-z_]+ \d+ \d+|a?\d+ \d+ \d+)( |$)'){$Matches[1]}
                else{throw "Unknown route instruction for $name $key"}
            }
            "$name`t$key`t$($route -join '/')"
        }
    }
    $lines|Set-Content "$PSScriptRoot/../assets/maps/ValleySchedules.tsv" -Encoding utf8NoBOM
    [void][Reflection.Assembly]::LoadFrom((Resolve-Path "$GamePath/StardewValley.GameData.dll").Path)
    $names=$manager.Load[Collections.Generic.Dictionary[string,string]]('Strings/Objects.zh-CN')
    $objects=$manager.Load[Collections.Generic.Dictionary[string,StardewValley.GameData.Objects.ObjectData]]('Data/Objects')
    $items=foreach($id in $objects.Keys){
        $obj=$objects[$id]
        $label=$names[($obj.DisplayName -split ':')[-1].TrimEnd(']')]
        $gift=$obj.CanBeGivenAsGift -and $obj.Type -notin 'Quest','Litter','Ring','interactive' -and ($obj.Type -ne 'asdf' -or $obj.ContextTags -contains 'book_item')
        "$id`t$label`t$($obj.Category)`t$($obj.Edibility)`t$($obj.Price)`t$([int]$gift)`t$($obj.ContextTags -join ' ')"
    }
    $extra=$manager.Load[Collections.Generic.Dictionary[string,string]]('Strings/1_6_Strings.zh-CN')
    $trinkets=$manager.Load[Collections.Generic.Dictionary[string,StardewValley.GameData.TrinketData]]('Data/Trinkets')
    $items+=foreach($id in $trinkets.Keys){
        $label=$extra[($trinkets[$id].DisplayName -split ':')[-1].TrimEnd(']')]
        "$id`t$label`t-100`t-300`t0`t1`tcategory_trinket"
    }
    $items|ForEach-Object {$_.TrimEnd()}|Set-Content "$PSScriptRoot/../assets/maps/ValleyObjects.tsv" -Encoding utf8NoBOM
    $tastes=$manager.Load[Collections.Generic.Dictionary[string,string]]('Data/NPCGiftTastes')
    $preferences=foreach($name in $tastes.Keys){
        if($name -like 'Universal_*'){continue}
        $list=($tastes[$name] -split '/')[1,3,5,7,9]
        "$name`t$($list -join '/')"
    }
    $preferences+="Universal`t$($tastes['Universal_Love','Universal_Like','Universal_Dislike','Universal_Hate','Universal_Neutral'] -join '/')"
    $preferences|ForEach-Object {$_.TrimEnd()}|Set-Content "$PSScriptRoot/../assets/maps/ValleyGifts.tsv" -Encoding utf8NoBOM
} finally {$manager.Dispose()}
