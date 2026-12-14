# Exercise the production placement code with the packaged atlas. Font metrics are
# approximated here; actual WPF text measurement and rendering require Windows.
$ErrorActionPreference='Stop'
$root=Split-Path -Parent (Split-Path -Parent $PSScriptRoot)
$atlas=Get-Content -Raw -Encoding UTF8 (Join-Path $root 'assets/maps/Pharloom.json') | ConvertFrom-Json
$layout=Get-Content -Raw -Encoding UTF8 (Join-Path $root 'src/UI/SilkMapLabels.cs')
[xml]$sidebar=Get-Content -Raw -Encoding UTF8 (Join-Path $root 'src/UI/SilkMap.xaml')
$code=Get-Content -Raw -Encoding UTF8 (Join-Path $root 'src/UI/SilkMap.cs')
foreach($m in [regex]::Matches($code,'bar.FindName\("([^"]+)"\)')){
    $name=$m.Groups[1].Value
    if($sidebar.SelectNodes("//*[@*[local-name()='Name']='$name']").Count -ne 1){throw "Missing or ambiguous sidebar control: $name"}
}
foreach($m in [regex]::Matches($layout,'"(?:[^" ]+ ([a-zA-Z0-9_]+)"|([a-zA-Z0-9_]+)","[^"]+"\})')){
    $id=$m.Groups[1].Value+$m.Groups[2].Value
    if($id -cnotin $atlas[3]){throw "Missing anchor: $id"}
}
Add-Type -TypeDefinition ($layout + @'
public static class CheckSilkMap {
    public static void Test(object[] atlas){
        object[] ids=(object[])atlas[3],bounds=(object[])atlas[0];
        if(ids.Length!=bounds.Length||ids.Distinct().Count()!=ids.Length)throw new Exception("Invalid scene index");
        foreach(int scale in new[]{6,10,37,38,55,240}){
            for(int mask=0;mask<4;mask++){
                bool areas=(mask&1)!=0,rooms=(mask&2)!=0;
                var layout=new SilkMapLabels(scale);
                var occupied=new List<SilkMapLabels.Box>();
                foreach(object[] p in (object[])atlas[1]){
                    double x=(Convert.ToDouble(p[3])+418)*scale,y=(88-Convert.ToDouble(p[4]))*scale;
                    double size=Math.Min(34,scale*(scale>=22 ? .8 : .5));
                    layout.Reserve(x-size/2,y-size/2,size,size);
                    occupied.Add(new SilkMapLabels.Box(x-size/2,y-size/2,size,size));
                }
                int regions=0,scenes=0;
                layout.Place(bounds,ids,areas,rooms,-1,
                    (text,area)=>new SilkMapLabels.Box(0,0,10+text.Length*(area?15:7),22),
                    (text,area,box,at)=>{
                        if(occupied.Any(box.Meets))throw new Exception("Collision: "+text);
                        if(box.X<0||box.Y<0||box.X+box.W>80*scale||box.Y+box.H>53*scale)throw new Exception("Outside map");
                        occupied.Add(box);
                        if(area)regions++;else scenes++;
                    });
                if((regions>0)!=areas||(scenes>0)!=(rooms&&scale>=38))throw new Exception("Wrong zoom or toggle state");
                if(mask==3)Console.WriteLine("Scale {0}: {1} zones, {2} rooms",scale,regions,scenes);
            }
        }
    }
}
'@)
$raw=[object[]]::new(4)
foreach($i in 0,1,3){
    $raw[$i]=[object[]]::new($atlas[$i].Count)
    for($j=0;$j -lt $raw[$i].Count;$j++){$raw[$i][$j]=$atlas[$i][$j].PSObject.BaseObject}
}
[CheckSilkMap]::Test($raw)
