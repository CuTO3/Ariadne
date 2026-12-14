# Synthetic DIPs only: no WPF window, save data or local marks required.
$ErrorActionPreference='Stop'
$root=Split-Path -Parent (Split-Path -Parent $PSScriptRoot)
$layout=Get-Content -Raw -Encoding UTF8 (Join-Path $root 'src/UI/SilkPointPlacement.cs')
Add-Type -TypeDefinition ($layout + @'
public static class TestSilkPoint {
    public static int Run(){
        int count=0;
        var b=new SilkPointPlacement();
        foreach(double w in new[]{340,425,480,515,815,1920})
        foreach(double h in new[]{265,320,740,1080})
        foreach(double x in new[]{0,1,32,w*.25,w*.5,w*.77,w-1,w-.01})
        foreach(double y in new[]{0,1,32,h*.25,h*.5,h*.77,h-1,h-.01})
        foreach(double size in new[]{116,180,320,650}){
            if(!b.Place(w,h,x,y,size))throw new Exception("Missing visible card");
            if(b.Left<9.99||b.Top<9.99||b.Left+b.Width>w-9.99||b.Top+b.Height>h-9.99)
                throw new Exception("Clipped");
            if(b.Left<x+30&&b.Left+b.Width>x-30&&b.Top<y+30&&b.Top+b.Height>y-30)
                throw new Exception("Obscured point");
            if(b.Height<=0||b.Height>size||b.Width<210)throw new Exception("Invalid size");
            count++;
        }
        if(b.Place(450,300,-1,1,150)||b.Place(450,300,450,1,150)||b.Place(450,300,1,300,150)
            ||b.Place(450,300,1,-1,150)||b.Place(0,0,0,0,150))throw new Exception("Offscreen card");
        return count+5;
    }
}
'@)
"Point detail geometry: $([TestSilkPoint]::Run()) checks"
