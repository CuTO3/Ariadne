# Optional -Atlas points to an existing pieces-hd.webp. No graphics are redistributed.
param([string]$Atlas)
$ErrorActionPreference='Stop'
$root=Split-Path -Parent (Split-Path -Parent $PSScriptRoot)
$map=Get-Content -Raw -Encoding UTF8 (Join-Path $root 'assets/maps/Pharloom.json') | ConvertFrom-Json
$source=Get-Content -Raw -Encoding UTF8 (Join-Path $root 'src/UI/SilkTerrain.cs')
$labels=Get-Content -Raw -Encoding UTF8 (Join-Path $root 'src/UI/SilkMapLabels.cs')
# Compile both pure classes in one assembly, keeping their using directives at the top.
$body=$labels.Substring($labels.IndexOf('internal sealed class SilkMapLabels'))
Add-Type -TypeDefinition ("using System.Linq;`n" + $source + $body + @'
public static class CheckSilkTerrain {
    static void Assert(bool ok,string message){
        if(!ok)throw new Exception(message);
    }
    public static void Run(object[] cells,object[] bounds,string[] ids,string atlas,string raw){
        // Golden SHA-256 of [x,y,w,h,u,v] tuples (Int32 LE) in HTML paint order,
        // independently generated from ea1ab1dc js/map.js and js/rooms.js.
        string before="bce8f97c4ce2b95ea91b5dafef2a7f4c749ed4c441ed62df491ea144df531fc1";
        string after="92293036773cdc8554b5504fd89c95fd22e2e581061965ed3975a41e4a1a9ef4";
        Assert(cells.Length==832&&SilkTerrain.Digest(cells)==before,"Before layout");
        var result=SilkTerrain.Updated(cells);
        Assert(result.Length==829&&SilkTerrain.Digest(result)==after,"After layout or drawing order");
        Assert(SilkTerrain.Digest(cells)==before,"Base map mutated");
        Assert(SilkTerrain.Digest(SilkTerrain.Updated(cells))==after,"Repeat switch changed data");
        Assert(cells.Except(result).Count()==14&&result.Except(cells).Count()==11,"Delta sizes");
        foreach(object[] cell in result){
            int x=(int)cell[0],y=(int)cell[1],w=(int)cell[2],h=(int)cell[3],u=(int)cell[4],v=(int)cell[5];
            Assert(x>=0&&y>=0&&w>0&&h>0&&x+w<=3840&&y+h<=2544,"Canvas bounds");
            Assert(u>=0&&v>=0&&2*(u+w)<=4096&&2*(v+h)<=4112,"HD crop bounds");
        }
        foreach(string id in new[]{"Cog_08","Cog_Dancers","Cradle_03","Tube_Hub"}){
            Assert(SilkTerrain.Visible(id,false)&&!SilkTerrain.Visible(id,true),"Inactive old scene: "+id);
            string changed=id+"_Destroyed";
            Assert(!SilkTerrain.Visible(changed,false)&&SilkTerrain.Visible(changed,true),"Updated scene: "+changed);
        }
        Assert(ids.Count(id=>SilkTerrain.Anchor(id)!=null)==11,"Replacement anchor count");
        foreach(bool updated in new[]{false,true}){
            Assert(!SilkTerrain.Visible("Cog_11_Destroyed",updated),"Dark scene exposed");
            Assert(SilkTerrain.Visible("Crawl_08",updated),"Unrelated room lost");
            var catalog=new SilkMapLabels.Catalog(raw,bounds,ids,updated);
            var labels=new SilkMapLabels(110,catalog);
            var names=new HashSet<string>();
            labels.Place(false,true,"Cog_08_Destroyed",
                (name,area,font)=>new SilkMapLabels.Box(0,0,80,18),
                (name,area,box,alpha)=>{
                    Assert(SilkTerrain.Visible(name,updated),"Inactive room label: "+name);
                    if(name=="Cog_08_Destroyed")Assert(Math.Abs(box.X+box.W/2-1280*110.0/48)<0.001&&Math.Abs(box.Y+box.H/2-529.5*110/48)<0.001,"Wrong anchor");
                    names.Add(name);
                });
            Assert(names.Contains("Cog_08_Destroyed")==updated,"Selection filtering");
        }
        Assert(SilkTerrain.Updated(cells.Reverse().ToArray())==null,"Unexpected cell layout accepted");
        using(var invalid=new MemoryStream(new byte[]{1,2,3}))Assert(!SilkTerrain.Matches(invalid),"Invalid image accepted");
        if(!String.IsNullOrEmpty(atlas)){
            using(var file=File.OpenRead(atlas))Assert(SilkTerrain.Matches(file),"Different atlas digest");
            Console.WriteLine("Original HD atlas digest matched. WPF decoding still requires Windows.");
        }
        Console.WriteLine("Silk terrain: 832 -> 829 -> 832; ordered cell digests, bounds, rejection and region-specific room labels passed.");
    }
}
'@)
# Normalise PowerShell JSON numbers to JavaScriptSerializer's Int32.
$cells=[object[]]::new($map[2].Count)
for($i=0;$i -lt $cells.Length;$i++){$cells[$i]=[object[]]([int[]]$map[2][$i])}
$bounds=[object[]]::new($map[0].Count)
for($i=0;$i -lt $bounds.Length;$i++){$bounds[$i]=$map[0][$i].PSObject.BaseObject}
$raw=Get-Content -Raw -Encoding UTF8 (Join-Path $root 'assets/maps/PharloomLabels.tsv')
[CheckSilkTerrain]::Run($cells,$bounds,[string[]]$map[3],$Atlas,$raw)
