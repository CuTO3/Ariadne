using System;

// Original scenery on the same 416 x 268 cell grid as the valley. The light
// sources sit off the menu axis. No per-frame work or external images.
internal sealed partial class NoitaPixels {
    internal static NoitaPixels Landscape(string scene){
        var p=new NoitaPixels(416,268);
        switch(scene){
            case ThemeScenes.Snow: p.Snowfield();break;
            case ThemeScenes.Mine: p.CrystalMine();break;
            case ThemeScenes.Lava: p.Magma();break;
            default:return Valley();
        }
        // Shade the readings at the foot of the settings panel without
        // drawing a visible box or dimming the light sources on either side.
        p.Light(208,205,134,60,0x101427u,48);
        p.Light(113,157,58,97,0x0d1521u,33);
        p.Light(303,157,58,97,0x0d1521u,33);
        return p;
    }
    void Line(int x,int y,int length,uint color){
        int end=Math.Min(Width,x+length);
        for(int i=Math.Max(0,x);i<end;i++)Dot(i,y,color);
    }
    void Wash(uint top,uint bottom){
        for(int y=0;y<Height;y++)Line(0,y,Width,Blend(top,bottom,y,Height-1));
    }
    void Light(int cx,int cy,int rx,int ry,uint color,int power){
        for(int y=Math.Max(0,cy-ry);y<Math.Min(Height,cy+ry);y++)
            for(int x=Math.Max(0,cx-rx);x<Math.Min(Width,cx+rx);x++){
                double dx=(x-cx)/(double)rx,dy=(y-cy)/(double)ry;
                double strength=1-dx*dx-dy*dy;
                if(strength>0)Dot(x,y,Blend(Data[y*Width+x],color,(int)(power*strength*strength),100));
            }
    }
    // Even/odd scanline fill for stepped rock faces, tree silhouettes and ice.
    void Shape(uint color,params int[] xy){
        int top=Height,last=0;
        for(int i=1;i<xy.Length;i+=2){top=Math.Min(top,xy[i]);last=Math.Max(last,xy[i]);}
        int[] edges=new int[xy.Length/2];
        for(int y=Math.Max(0,top);y<Math.Min(last,Height);y++){
            int count=0;
            for(int i=0,j=xy.Length-2;i<xy.Length;j=i,i+=2){
                int a=xy[i+1],b=xy[j+1];
                if((a>y)!=(b>y))edges[count++]=xy[i]+(y-a)*(xy[j]-xy[i])/(b-a);
            }
            Array.Sort(edges,0,count);
            for(int k=0;k<count;k+=2)Line(edges[k],y,edges[k+1]-edges[k],color);
        }
    }
    void Fir(int x,int y,int height,uint shade,uint cap){
        int layers=height<35?4:7;
        Line(x-1,y,3,shade);
        for(int i=layers;i>0;i--){
            int top=y-height+height*(i-1)/(layers+2);
            int bottom=top+height*3/(layers+2);
            int w=Math.Max(1,height*(i+1)/(layers*6));
            Shape(shade,x,top,x+w,bottom,x+w/2,bottom-1,x,bottom-3,x-w/2,bottom-1,x-w,bottom);
            if(w>3&&i<layers){
                Shape(cap,x,top,x-w,bottom,x-w/2,bottom-4,x-w/3,bottom-4);
                Shape(cap,x+w/2,(top+bottom)/2,x+w,bottom,x+w/2,bottom-3);
            }
        }
    }
    void Snowfield(){
        var r=new Random(181);
        Wash(0x111831u,0x425577u);
        Light(355,81,125,121,0x7dafd8u,70);
        // Aurora curtains, a pale disk and scudding high clouds.
        for(int x=0;x<Width;x++){
            double wave=14*Math.Sin(x*.023)+6*Math.Sin(x*.061);
            int end=47+(int)wave+x/17;
            int strength=(int)(20+16*Math.Sin(x*.036))+r.Next(5);
            for(int y=0;y<end;y++){
                int f=strength*y*y/(end*end);
                Dot(x,y,Blend(Data[y*Width+x],0x75e7e5u,f,100));
            }
        }
        for(int y=-15;y<=15;y++){
            int w=(int)Math.Sqrt(234-y*y);
            Line(350-w,75+y,2*w+1,0xd4efffu);
        }
        for(int i=0;i<28;i++)Line(r.Next(294,392),r.Next(80,96),r.Next(3,51),0x749ec4u);
        Ridge(r,0x39486du,0,0,108,29,88,73,142,104,126,165,164,213,148,235,157,282,125,335,153,416,90);
        Shape(0x263455u,0,125,29,119,72,65,91,93,100,90,129,135,155,158,181,183,230,206,0,228);
        Shape(0x4e638cu,0,150,31,116,72,65,62,101,48,116,52,113,30,146);
        Shape(0xa5c9e1u,21,130,72,65,91,93,79,86,72,90,71,79,61,98,55,96,48,111,43,109);
        Shape(0x51648bu,70,72,91,93,100,90,128,138,104,110,107,120,93,103,88,106);
        Shape(0x293956u,243,199,308,148,337,114,346,122,388,82,416,123,416,230);
        Shape(0x536b92u,307,151,337,114,346,122,388,82,375,104,370,104,363,124,350,130,341,127);
        Shape(0xb5d8f0u,352,116,388,82,403,103,389,96,384,103,381,100,377,106,366,111);
        for(int i=0;i<95;i++){
            int x=r.Next(416),y=r.Next(114,185);
            if(x<122||x>310)Line(x,y,r.Next(1,6),0x354568u);
        }
        for(int i=0;i<140;i++)Fir(r.Next(416),r.Next(196,206),r.Next(7,27),0x202d4du,0x405379u);
        // Frozen lake: broken bands of light receding between snow banks.
        for(int y=199;y<268;y++)Line(0,y,Width,Blend(0x566f99u,0x1d2542u,y-199,69));
        for(int i=0;i<165;i++)Line(r.Next(416),r.Next(200,257),r.Next(1,23),i%3==0?0x7596bbu:0x344668u);
        Shape(0x91b2d4u,0,156,46,167,102,204,201,222,258,238,0,268);
        Shape(0x425681u,0,163,72,193,106,211,185,225,263,238,315,268,0,268);
        Shape(0x91b7d2u,234,225,322,208,375,175,416,169,416,268,321,234);
        Shape(0x41577cu,212,230,327,214,399,178,416,176,416,268,237,268);
        Shape(0x202d4bu,0,184,75,210,114,227,217,238,292,230,375,207,416,203,416,268,0,268);
        Shape(0x131c32u,0,218,94,244,165,258,254,263,355,240,416,232,416,268,0,268);
        foreach(int x in new[]{-4,13,33,56,68,87,327,348,365,387,401,417}){
            int edge=Math.Min(x,416-x);
            Fir(x,200+edge/3,Math.Max(18,99-edge+r.Next(-12,20)),0x14223cu,0x7796b5u);
        }
        for(int i=0;i<525;i++){
            int x=r.Next(416),y=r.Next(268);
            if(x>115&&x<301&&r.Next(4)>0)continue;
            Line(x,y,i%16==0?2:1,i%4==0?0xcbe2efu:0x718badu);
        }
    }
    void Crystal(int x,int y,int lean,int height,int radius){
        int tx=x+lean,ty=y-height,top=Math.Max(4,radius*2);
        Shape(0x1a946fu,x-radius,y,tx-radius,ty+top,tx,ty,tx+radius,ty+top-2,x+radius,y);
        Shape(0x0c504bu,x,y,tx+2,ty+top+4,tx+radius,ty+top-2,x+radius,y);
        Shape(0x70ec9cu,tx-radius,ty+top,tx,ty,tx+radius,ty+top-2,tx+2,ty+top+4);
        Shape(0xcaffc2u,tx-radius,ty+top,tx,ty,tx+2,ty+top+4);
        Shape(0x42cd89u,x-radius,y,tx-radius,ty+top,tx-radius+2,ty+top+1,x-radius+1,y);
    }
    void CrystalMine(){
        var r=new Random(953);
        Wash(0x0c1421u,0x153b39u);
        Light(68,154,132,131,0x248765u,73);Light(360,90,109,127,0x3eb778u,71);
        // Distant workings: buried galleries, support beams and an old lift.
        for(int x=32;x<390;x+=52){
            int baseY=r.Next(65,135);
            Shape(0x11252bu,x,baseY,x+8,baseY-4,x+10,210,x-4,210);
            Shape(0x11252bu,x-3,baseY+5,x+27,baseY-19,x+30,baseY-16,x,baseY+15);
        }
        for(int i=0;i<35;i++)Line(42,138+i,79-i/2,0x143936u);
        for(int y=0;y<117;y++){Dot(93,y,0x081820u);Dot(105,y,0x081820u);}
        for(int y=115;y<=129;y++){
            if(y<118||y>126)Line(89,y,22,0x09191du);
            else foreach(int x in new[]{90,95,103,109})Line(x,y,2,0x0b1e22u);
        }
        for(int i=0;i<300;i++){
            int x=r.Next(416),y=r.Next(210);
            if(x<140||x>285)Dot(x,y,r.Next(3)==0?0x8fdfa2u:0x387e6au);
        }
        Shape(0x102426u,0,0,416,0,416,122,386,102,375,52,343,42,324,83,312,48,258,31,215,47,165,35,145,60,82,43,60,105,0,140);
        for(int i=0;i<85;i++){
            int x=r.Next(416),h=r.Next(4,36);
            Shape(0x0a1a20u,x-7,0,x+9,0,x,h);
        }
        for(int x=0;x<416;x+=5){
            int h=r.Next(3,27);
            for(int y=0;y<h;y++)Line(x,y,1+h/9,0x08171cu);
        }
        // Slabs of shale and mineral seams along both walls.
        for(int side=0;side<2;side++)for(int y=0;y<240;){
            int width=(int)(44+17*Math.Cos(y*.046+side*3))+r.Next(12);
            int thick=r.Next(6,19);
            int a=side==0?0:416-width;
            uint face=y%3==0?0x153833u:0x13282bu;
            for(int k=0;k<thick;k++){
                Line(a,y+k,width,k==0?0x28604au:face);
                Line(a+(side==0?0:width/2),y+k,width/2,0x0c1d23u);
            }
            for(int j=0;j<8;j++){
                int px=r.Next(a,a+width),py=r.Next(y,y+thick);
                Line(px,py,r.Next(1,6),j%3==0?0x225140u:0x0b2025u);
            }
            y+=thick;
        }
        for(int x=273;x<370;x++){
            int y=147-(x-273)/17;
            Line(x,y,1,0x143136u);Line(x,y+2,1,0x0b171cu);
            if(x%13<2)for(int k=-3;k<36;k++)Dot(x,y+k,0x0c1c20u);
        }
        for(int y=205;y<268;y++)Line(0,y,416,Blend(0x22574au,0x081921u,y-205,58));
        for(int i=0;i<250;i++)Line(r.Next(416),r.Next(205,268),r.Next(1,13),i%5==0?0x449177u:0x11332du);
        Light(71,187,83,82,0x39e585u,43);Light(361,141,82,83,0x39fc8du,48);
        Crystal(52,197,-19,46,8);Crystal(60,199,5,83,12);Crystal(72,194,26,52,8);Crystal(80,196,34,24,5);
        Crystal(378,151,13,69,10);Crystal(364,149,-12,84,12);Crystal(352,146,-28,45,7);Crystal(343,145,-34,22,5);
        Shape(0x0a191eu,0,186,56,181,95,189,149,211,93,241,148,268,0,268);
        Shape(0x0a181cu,416,127,355,142,318,143,348,168,356,194,325,218,280,241,264,268,416,268);
        Shape(0x24604au,0,186,53,179,95,188,149,211,100,198,65,197,38,189);
        Shape(0x205943u,416,128,355,143,318,143,335,150,388,141);
        for(int i=0;i<78;i++){
            int x=r.Next(2)==1?r.Next(17,122):r.Next(310,403);
            int y=(x<180?179+(x-53)/3:142-(x-350)/7)+r.Next(3,19);
            Line(x,y,r.Next(1,8),i%4==0?0x286453u:0x13352bu);
        }
        for(int i=0;i<62;i++){
            int x=r.Next(320,411),y=149-Math.Max(0,x-364)/4;
            for(int j=0;j<r.Next(3,21);j++)Dot(x,y+j,0x216043u);
        }
        for(int i=0;i<54;i++){
            int x=r.Next(2)==1?r.Next(114,143):r.Next(274,331);
            Line(x,r.Next(210,252),r.Next(1,7),i%3==0?0x4bb874u:0x286450u);
        }
        for(int i=0;i<65;i++){
            int x=r.Next(0,416),h=r.Next(5,21);
            Shape(0x07141au,x-9,268,x,268-h,x+8,268);
        }
    }
    void Magma(){
        var r=new Random(271);
        Wash(0x130f20u,0x482033u);
        Light(77,132,126,168,0xca4f28u,80);Light(350,175,132,124,0xf95220u,85);
        // The cavern opens to the right, behind dark basalt pillars.
        for(int i=0;i<28;i++){
            int x=r.Next(416),y=r.Next(154,211),w=r.Next(5,20);
            Shape(0x371924u,x,y,x+w,y-r.Next(8),x+w+6,240,x-5,240);
        }
        for(int x=0;x<416;x++){
            int lip=(int)(31+13*Math.Cos(.037*x))+r.Next(4);
            for(int y=0;y<lip;y++)Dot(x,y,0x160f1bu);
            if(x%7==0)Shape(0x160f1bu,x-6,lip-7,x,lip+r.Next(2,21),x+8,lip-8);
        }
        for(int i=0;i<3;i++){
            int x=new[]{54,78,335}[i],top=new[]{62,72,108}[i],w=new[]{17,4,9}[i];
            Light(x,top+55,54,139,0xff9225u,77);
            for(int y=top;y<226;y++){
                int offset=x+r.Next(-1,2);
                Line(offset-2,y,w+4,0xd8481du);Line(offset,y,w,0xff9322u);
                Line(offset+1,y,1+w/3,0xffda52u);
                if(r.Next(4)==0)Line(offset+r.Next(w),y,2,0xffeda1u);
            }
        }
        Shape(0x211222u,0,0,107,0,123,40,89,71,38,62,31,99,0,126);
        Shape(0x100e19u,0,0,91,0,73,42,49,45,36,84,24,93,10,159,0,161);
        Shape(0x210f1eu,416,0,360,0,317,26,305,53,315,84,303,103,369,117,382,155,416,151);
        Shape(0x120f1bu,416,0,378,0,377,55,353,82,368,93,383,88,398,131,416,132);
        for(int side=0;side<2;side++){
            int origin=side==0?38:304;
            for(int i=0;i<110;i++){
                int x=r.Next(origin,origin+64);
                int y=(side==0?60:101)+(x-origin)/5-r.Next(0,14);
                Line(x,y,r.Next(1,6),i%3==0?0x371622u:0x1a101du);
                if(i%8==0)Shape(0x2d1321u,x-3,y,x+4,y,x,y+r.Next(5,18));
            }
        }
        uint[] streaks={0x982320u,0xe64016u,0xff6821u,0xffd14eu};
        for(int y=209;y<268;y++){
            Line(0,y,416,Blend(0xffb632u,0xa52b20u,y-209,59));
            for(int j=0;j<18;j++)Line(r.Next(416),y,r.Next(1,26),streaks[r.Next(4)]);
        }
        for(int i=0;i<235;i++){
            int x=r.Next(416),y=r.Next(65,240);
            if(x<127||x>277)Line(x,y,r.Next(1,3),i%4==0?0xffda5au:0xff7926u);
        }
        // Sharp shelves keep a dark strip underneath the return action.
        Shape(0x250f1au,78,217,113,204,152,201,174,192,242,202,265,191,307,206,335,218,234,213,163,216);
        for(int side=0;side<2;side++){
            int x=0;
            while(x<130){
                int w=r.Next(10,24),h=110-x*4/5+r.Next(-17,20);
                int left=side==0?x:416-x-w;
                int baseY=side==0?242:257;
                for(int k=0;k<w;k++){
                    int top=baseY-h+Math.Abs(w/2-k)/3;
                    for(int y=top;y<baseY;y++)Dot(left+k,y,k<w/3?0x27121eu:0x150e19u);
                    Line(left+k,top,1,k%5==0?0xff8126u:0xbd411bu);
                    if(k==w-2)for(int y=top;y<top+r.Next(4,28);y++)Dot(left+k,y,0x662020u);
                }
                x+=w-1;
            }
        }
        for(int i=0;i<170;i++){
            int x=r.Next(416),y=r.Next(179,244);
            if(x<127||x>285||y>224){
                uint old=Data[y*Width+x]&0xffffffu;
                if(old==0x27121eu||old==0x150e19u)Line(x,y,r.Next(1,5),i%2==0?0x411824u:0x1a0c17u);
            }
        }
        Shape(0x110c16u,0,212,72,223,142,236,175,229,209,239,273,234,297,224,361,233,416,213,416,268,0,268);
        Shape(0x341520u,63,222,141,235,177,229,210,238,175,233,145,242);
        Shape(0x67201bu,206,238,274,233,296,223,284,239);
        Shape(0x2e1320u,308,254,360,233,394,219,388,232,364,234,351,246);
        Shape(0x2e1320u,0,220,83,232,144,258,66,241,0,230);
        for(int i=0;i<46;i++){
            int x=r.Next(2)==1?r.Next(112,160):r.Next(267,320);
            Dot(x,r.Next(179,211),i%3==0?0xffb740u:0xba4325u);
        }
    }
}
