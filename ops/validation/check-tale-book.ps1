param([string]$Undertale,[string]$Deltarune)
$ErrorActionPreference = 'Stop'
$parser = Get-Content -Raw -Encoding UTF8 (Join-Path $PSScriptRoot '../../src/Parsing/TaleBook.cs')
$refs = @{}
if ($PSVersionTable.PSEdition -eq "Desktop") { $refs.ReferencedAssemblies = @("System.dll","System.Core.dll") }
Add-Type @refs -TypeDefinition ($parser + @"
internal class Game { public string Preset;public int Number=0; }
internal static class Slots {
    internal static string[] DeltaFiles(int number){throw new InvalidOperationException();}
}
internal class AdventureBook {
    public int Chapter;
    public string[] Choices;
    public string Pick;
    public string Choose(string[] keys){ Choices=keys;return Pick??keys[0]; }
    public Dictionary<string,string> Fields=new Dictionary<string,string>();
    public List<string> Items=new List<string>();
    public int Points;
    public List<string> Groups=new List<string>();
    public void Field(string k,string v,bool visible=true){Fields[k]=v;}
    double l,t,r,d;
    public void Room(string area,string name,double x,double y,double width,double height){
        l=x;t=y;r=x+width;d=y+height;
        if(l<0||t<0||r>1||d>1)throw new Exception(name);
    }
    public void Add(string group,string name,string detail,bool? done,string icon,string area=null,double x=-1,double y=-1,string progress=null){
        if(area!=null){
            if(x<l||x>r||y<t||y>d)throw new Exception(name);
            Points++;
        }
        Groups.Add(group+" "+name);
        Items.Add(name+" "+done+" "+progress);
    }
}
public static class TaleCheck {
    public static int Check(string root,string preset,bool fixture){
        var g=new Game{Preset=preset};
        var first=new AdventureBook();
        TaleBook.Read(g,root,first);
        if(first.Choices==null)throw new Exception("No save");
        foreach(string key in first.Choices){
            var b=new AdventureBook{Pick=key};
            TaleBook.Read(g,root,b);
            if(b.Points<8||!b.Fields.ContainsKey("游玩"))throw new Exception(key);
            if(fixture){
                if(preset=="deltarune"){
                    if(!b.Groups.Contains("怪物 Rudinn")||!b.Groups.Contains("关键物品 蛋")||!b.Groups.Contains("物品 黑暗糖果")||
                       !b.Groups.Contains("武器 木剑")||!b.Groups.Contains("防具 琥珀卡")||b.Items.Any(x=>x.StartsWith("#999 ")))throw new Exception("DR categories");
                    if(key.Contains("第 2 章")&&!b.Items.Contains("Werewire False 3 / 6"))throw new Exception("Fractional recruitment");
                }
                if(b.Items.Any(x=>x.StartsWith("#100 ")))throw new Exception("Legacy bullet values in inventory");
                if(b.Fields["游玩"]!="1:00:00")throw new Exception("Frames");
                if(preset=="undertale"){
                    if(!b.Items.Contains("派 False ")||!b.Items.Contains("怪物糖果 False 2 / 4")||!b.Items.Contains("玩具刀  2"))throw new Exception("UT");
                }else if(!b.Items.Contains("蛋  1")||!b.Items.Contains(key.Contains("第 1 章")?"白缎带 True ":"纤维围巾 True "))throw new Exception(key);
            }
        }
        return first.Choices.Length;
    }
}
"@)
$dir = [IO.Directory]::CreateDirectory((Join-Path ([IO.Path]::GetTempPath()) ([guid]::NewGuid().ToString()))).FullName
try {
    foreach($length in 549,10318,3055){
        $a = [string[]](@("0 ")*$length)
        $a[0]="TEST"
        $a[-1]="1.08e+05 "
        switch($length){
            549 {$name="file0";$a[64]="2";$a[133]="1";$a[330]=$a[331]="13"}
            10318 {$name="filech1_0";$a[232]=$a[233]="100";$a[235]=$a[237]=$a[238]="1";$a[236]="2";$a[316+104]="1"}
            3055 {$name="filech2_1";$a[329]=$a[355]=$a[356]="1";$a[353]="999";$a[552+633]="0.5";$a[330]="2";$a[552+119]="1"}
        }
        [IO.File]::WriteAllLines((Join-Path $dir $name),$a)
    }
    [TaleCheck]::Check($dir,"undertale",$true)
    [TaleCheck]::Check($dir,"deltarune",$true)
} finally { Remove-Item -LiteralPath $dir -Recurse -Force }
if($Undertale){[TaleCheck]::Check($Undertale,"undertale",$false)}
if($Deltarune){[TaleCheck]::Check($Deltarune,"deltarune",$false)}