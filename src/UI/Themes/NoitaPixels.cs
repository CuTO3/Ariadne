using System;

// Paint at native pixel resolution, independent of window DPI. All coordinates
// are cells in the original artwork, not screen pixels.
internal sealed partial class NoitaPixels {
    internal readonly int Width,Height;
    internal readonly uint[] Data;
    NoitaPixels(int w,int h){Width=w;Height=h;Data=new uint[w*h];}

    void Dot(int x,int y,uint rgb){
        if(x>=0&&x<Width&&y>=0&&y<Height)Data[y*Width+x]=0xff000000u|rgb;
    }
    static uint Blend(uint a,uint b,int t,int span){
        uint result=0;
        for(int shift=0;shift<24;shift+=8){
            int start=(int)((a>>shift)&255),end=(int)((b>>shift)&255);
            result|=(uint)(start+(end-start)*t/span)<<shift;
        }
        return result;
    }

    // Hand-lettered Ariadne wordmark. The staggered serifs and lower-case
    // counters are drawn once, then bevelled and shaded on a finer pixel grid.
    internal static NoitaPixels Title(){
        string[] rows={
            "....##..... ........ ... ........ .......## ........ ........",
            "...####.... ........ .#. ........ ......### ........ ........",
            "..######... ........ ### ........ .....###. ........ ........",
            "..###.###.. ........ .#. ........ .....###. ........ ........",
            ".###..###.. .##..##. ... ..####.. ..######. .##.###. ..####..",
            ".###..###.. ######## .## .######. .#######. ######## .######.",
            ".###..###.. ####.##. ### ....###. ###..###. ###..### ###..###",
            ".########.. ###..... ### ..#####. ###..###. ###..### ########",
            ".########.. ###..... ### .######. ###..###. ###..### #######.",
            ".###..###.. ###..... ### ###.###. ###..###. ###..### ###.....",
            ".###..###.. ###..... ### ###.###. ###..###. ###..### ###..##.",
            ".###..###.. ###..... ### #######. .#######. ###..### .#######",
            "####..####. ###..... ### .####.## ..####.## ###..### ..####..",
            ".##....###. .#...... .#. ........ ......... .#....## ........",
            "........##. ........ ... ........ ......... ......#. ........"
        };
        int w=rows[0].Length*2,h=rows.Length*2;
        var p=new NoitaPixels(w+3,h+3);
        Func<int,int,bool> ink=(x,y)=>x>=0&&y>=0&&x<w&&y<h&&rows[y/2][x/2]=='#';
        for(int pass=0;pass<2;pass++)for(int y=0;y<h;y++)for(int x=0;x<w;x++){
            if(!ink(x,y))continue;
            if(pass==0){
                p.Dot(x+2,y+2,0x091527);p.Dot(x+2,y+1,0x091527);p.Dot(x+1,y+2,0x091527);
                continue;
            }
            int t=Math.Min(26,y+((x+y)%2==0?0:2));
            uint gold=t<12?Blend(0xffe480,0xff9956,t,12):Blend(0xff9956,0xba3f42,t-12,14);
            if(!ink(x,y-1)||!ink(x-1,y))gold=Blend(gold,0xfff2b1,2,3);
            else if(!ink(x+1,y)||!ink(x,y+1))gold=Blend(gold,0x89263b,1,2);
            p.Dot(x,y,gold);
        }
        return p;
    }
}
