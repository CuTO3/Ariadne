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
$terrain=Get-Content -Raw -Encoding UTF8 (Join-Path $root 'src/UI/SilkTerrain.cs')
$raw=Get-Content -Raw -Encoding UTF8 (Join-Path $root 'assets/maps/PharloomLabels.tsv')
$body=$layout.Substring($layout.IndexOf('internal sealed class SilkMapLabels'))
Add-Type -TypeDefinition ("using System.Linq;`n" + $terrain + $body + @'
public static class CheckSilkMap {
    static void Assert(bool ok,string reason){if(!ok)throw new Exception(reason);}
    static bool Near(double a,double b){return Math.Abs(a-b)<.000001;}
    public static void Test(object[] bounds,string[] ids,object[] tiles,string raw){
        Assert(ids.Length==943&&ids.Distinct().Count()==ids.Length&&ids.Length==bounds.Length,"Scene IDs");
        foreach(var line in raw.Split('\n').Where(x=>x.StartsWith("R\t"))){
            var cols=line.Split('\t');int id=Array.IndexOf(ids,cols[1]);
            var tile=(object[])tiles[int.Parse(cols[6])];
            int x=int.Parse(cols[2]),y=int.Parse(cols[3]),w=int.Parse(cols[4]),h=int.Parse(cols[5]);
            Assert(id>=0&&w>0&&h>0&&x>=2*(int)tile[0]&&y>=2*(int)tile[1]&&
                x+w<=2*((int)tile[0]+(int)tile[2])&&y+h<=2*((int)tile[1]+(int)tile[3]),"Outside tile: "+cols[1]);
        }
        foreach(bool updated in new[]{false,true}){
            var catalog=new SilkMapLabels.Catalog(raw,bounds,ids,updated);
            Assert(catalog.Areas.Length==50&&catalog.Rooms.Length==(updated?524:517),"Unexpected coverage");
            var sands=catalog.Area("Sands of Karak");
            Assert(sands!=null&&sands==catalog.Area("卡拉卡沙川")&&sands==catalog.Area("卡莎咯沙川"),"Bilingual lookup");
            Assert(catalog.Area("area:Shellgrave")!=null&&ids.Contains("Shellgrave"),"Area/scene disambiguation");
            Assert(catalog.Area("Hunter's March")!=null&&catalog.Area("Grand Gate")!=null,"Area names");
            Assert(catalog.Room("Room_Forge")==null&&ids.Contains("Room_Forge"),"Unverified rooms must be lookup only");
            var crawl=catalog.Room("Crawl_08");
            Assert(Near(crawl.X,578.5/96)&&Near(crawl.Y,2768.5/96),"HD anchor conversion");
            foreach(var label in catalog.Rooms){
                var b=(object[])bounds[Array.IndexOf(ids,label.Text)];
                double l=Convert.ToDouble(b[0])+418,r=l+Convert.ToDouble(b[2]),bottom=88-Convert.ToDouble(b[1]),top=bottom-Convert.ToDouble(b[3]);
                Assert(label.X>=l&&label.X<=r&&label.Y>=top&&label.Y<=bottom,"Outside scene: "+label.Text);
                Assert(SilkTerrain.Visible(label.Text,updated),"Inactive room: "+label.Text);
            }
            int unique=catalog.Rooms.Select(v=>v.Tile).Distinct().Count();
            foreach(double scale in new[]{6,10,26,32,35,37.99,38,55,80,99.99,100,120,240}){
                for(int mask=0;mask<4;mask++){
                    bool areas=(mask&1)!=0,rooms=(mask&2)!=0;
                    var layout=new SilkMapLabels(scale,catalog);
                    // Entire world occupied: no room may move, no area may disappear.
                    layout.Reserve(0,0,80*scale,53*scale);
                    var labels=new HashSet<string>();
                    layout.Place(areas,rooms,"Clover_18_right",
                        (name,area,size)=>{
                            if(name=="Sands of Karak")Assert(Near(size,Math.Max(11,Math.Min(20,scale*1.14))),"Area type size");
                            if(!area)Assert(size==13,"Room type size");
                            return new SilkMapLabels.Box(0,0,100,22);
                        },(name,area,box,alpha)=>{
                            var anchor=area?catalog.Area(name):catalog.Room(name);
                            Assert(labels.Add(name)&&anchor!=null,"Missing or duplicate caption: "+name);
                            Assert(Near(box.X+box.W/2,anchor.X*scale)&&Near(box.Y+box.H/2,anchor.Y*scale),"Shifted label: "+name);
                            double expected=area?(anchor.Minor ? .65 : .8)*Math.Min(1,(38-scale)/6):.39;
                            Assert(alpha>0&&Near(alpha,expected),"Opacity at "+scale);
                        });
                    Assert(labels.Count==(scale<38&&areas?50:scale>=100&&rooms?unique:0),"Threshold or switch mismatch at "+scale);
                    Assert(labels.Contains("Sands of Karak")== (areas&&scale<38),"Missing major area");
                    if(rooms&&scale>=100)Assert(labels.Contains("Clover_18_right")&&!labels.Contains("Clover_18"),"Selection priority");
                }
            }
            var clear=new SilkMapLabels(120,catalog);
            double selected=0;
            clear.Place(false,true,"Crawl_08",(name,area,font)=>new SilkMapLabels.Box(0,0,72,18),
                (name,area,box,alpha)=>{if(name=="Crawl_08")selected=alpha;});
            Assert(Near(selected,.61),"Unobstructed label opacity");
            Console.WriteLine("Act {0}: {1} trusted anchors, {2} distinct tiles, 50 areas, 13 zooms x 4 switch combinations.",updated?"III":"II",catalog.Rooms.Length,unique);
        }
    }
}
'@)
$bounds=[object[]]::new($atlas[0].Count)
for($i=0;$i -lt $bounds.Length;$i++){$bounds[$i]=$atlas[0][$i].PSObject.BaseObject}
$tiles=[object[]]::new($atlas[2].Count)
for($i=0;$i -lt $tiles.Length;$i++){$tiles[$i]=[object[]]([int[]]$atlas[2][$i])}
[CheckSilkMap]::Test($bounds,[string[]]$atlas[3],$tiles,$raw)
