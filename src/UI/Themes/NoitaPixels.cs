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

    // Anchor points define each skyline; a small random walk breaks up long
    // slopes. Dark rock seams follow the gradient rather than crossing the sky.
    void Ridge(Random random,uint face,uint seam,params int[] points){
        int drift=0;
        for(int i=0;i<points.Length-2;i+=2){
            int start=points[i],end=points[i+2],dy=points[i+3]-points[i+1];
            for(int x=start;x<end;x++){
                drift=(drift*3+random.Next(-5,6))/4;
                int h=points[i+1]+dy*(x-start)/(end-start)+drift;
                for(int y=h;y<Height;y++)Dot(x,y,face);
                if(seam==0||random.Next(6)!=0)continue;
                int len=random.Next(3,21),offset=random.Next(2,13);
                for(int k=0;k<len;k++){
                    int xx=x-k,yy=h+offset+k*(dy>0?-1:1);
                    for(int j=0;j<1+(len-k)/6;j++){
                        int row=yy+j;
                        if(xx>=0&&row>=0&&row<Height&&Data[row*Width+xx]==(0xff000000u|face))
                            Dot(xx,row,seam);
                    }
                }
            }
        }
    }

    internal static NoitaPixels Valley(){
        var p=new NoitaPixels(416,268);
        var random=new Random(729);
        for(int y=0;y<p.Height;y++){
            uint sky=y<105?Blend(0x161429,0x2a2036,y,105):Blend(0x2a2036,0x4c3348,y-105,163);
            for(int x=0;x<p.Width;x++)p.Dot(x,y,sky);
        }
        uint[] stars={0x504960,0x62596e,0x777288,0xa79dae,0xd8d3dc};
        for(int i=0;i<620;i++){
            int x=random.Next(416),y=random.Next(208);
            if(x>139&&x<277&&y>42&&random.Next(5)!=0)continue;
            int level=random.Next(stars.Length);
            p.Dot(x,y,stars[level]);
            if(level==4&&random.Next(9)==0){
                p.Dot(x-1,y,stars[0]);p.Dot(x+1,y,stars[0]);
                p.Dot(x,y-1,stars[1]);p.Dot(x,y+1,stars[1]);
            }
        }
        p.Ridge(random,0x413950,0,0,74,60,103,90,85,121,139,151,130,170,151,
            206,163,251,186,278,162,320,145,345,168,383,155,416,121);
        p.Ridge(random,0x1a192b,0,0,85,43,76,57,58,68,49,82,15,89,45,103,65,
            119,103,128,98,154,143,163,167,181,171,209,187,240,197,273,182,
            295,148,304,150,319,116,327,137,336,142,357,193,367,186,379,202,405,149,416,111);
        // A broken miners' span across the ravine, with two amber lamps.
        for(int x=140;x<194;x++){
            int y=210-(x-167)*(x-167)/180;
            p.Dot(x,y,0x333349);p.Dot(x,y+2,0x23243a);
            if(x%8==0)for(int k=-2;k<5;k++)p.Dot(x,y+k,0x323248);
        }
        p.Ridge(random,0x282d43,0x22263b,0,32,9,44,22,69,34,78,40,73,57,111,
            74,126,101,167,115,171,141,195,151,201,162,233,180,229,191,202,205,221,232,232,265,265,416,270);
        p.Ridge(random,0x202339,0x1d2033,0,51,14,86,23,97,27,128,45,149,59,165,
            72,193,96,213,125,224,158,250,184,270,416,273);
        p.Ridge(random,0x151523,0x1b1c2e,0,273,247,272,264,258,286,254,312,241,
            329,245,360,230,375,232,397,212,409,177,416,164);
        foreach(int x in new[]{151,190}){
            int y=210-(x-167)*(x-167)/180;
            for(int i=1;i<=9;i++)p.Dot(x,y-i,0x101221);
            p.Dot(x,y-8,0xffc16d);p.Dot(x,y-7,0xda764c);
        }
        return p;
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
