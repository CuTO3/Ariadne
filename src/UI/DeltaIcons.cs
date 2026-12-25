using System;
using System.Collections.Generic;
using System.IO;
using System.Windows.Media;
using System.Windows.Media.Imaging;

internal static class DeltaIcons {
    static readonly Dictionary<string,ImageSource> cache=new Dictionary<string,ImageSource>();
    internal static ImageSource Frame(string key){
        ImageSource result;
        if(cache.TryGetValue(key,out result))return result;
        string path=Path.Combine(AppPaths.Root,"var","cache","Tale","Icons",key+".rgba");
        try{
            if(!File.Exists(path)||new FileInfo(path).Length>65540)return null;
            var b=File.ReadAllBytes(path);
            if(b.Length<8)return null;
            int w=BitConverter.ToUInt16(b,0),h=BitConverter.ToUInt16(b,2);
            if(w<1||h<1||(long)w*h*4+4!=b.Length)return null;
            var pixels=new byte[b.Length-4];
            for(int i=0;i<pixels.Length;i+=4){
                pixels[i]=b[i+6];pixels[i+1]=b[i+5];pixels[i+2]=b[i+4];pixels[i+3]=b[i+7];
            }
            result=BitmapSource.Create(w,h,96,96,PixelFormats.Bgra32,null,pixels,w*4);
            result.Freeze();cache[key]=result;
            return result;
        }catch(IOException){return null;}catch(UnauthorizedAccessException){return null;}
    }
    static string Key(ExploreRow row){
        string n=row.Name;
        if(row.Group=="怪物")return n.Replace(' ','_')+"-0";
        if(row.Group=="队伍"){
            int i=Array.IndexOf(new[]{"","Kris","Susie","Ralsei","Noelle"},n);
            return i>0?"equipchar-"+i:"heart-0";
        }
        if(n=="蛋"||n.EndsWith("· 蛋"))return "egg-0";
        if(row.Group=="暗影水晶"||n.Contains("暗影水晶")||n.Contains("碎片"))return "dmenu_items-5";
        if(n.Contains("宝箱")||n.Contains("宝藏")||n.Contains("奖励"))return "treasurebox-"+(row.Done==true?1:0);
        if(n.Contains("D$")||n.Contains("金钱"))return "itemBag-1";
        if(row.Group=="武器"||n.Contains("剑")||n.Contains("围巾"))return "shopicon-0";
        if(row.Group=="防具"||n.Contains("缎带")||n.Contains("手环")||n.Contains("锁子甲")||n.Contains("帽")||n.Contains("铁镣"))return "dmenu_items-4";
        if(n.Contains("钥匙")||row.Group=="关键物品")return "dmenu_items-16";
        if(n.Contains("复活"))return "heart-0";
        if(n.Contains("照片")||n.Contains("线索"))return "dmenu_items-24";
        if(row.Area.StartsWith("仓库 ·"))return "treasurebox-0";
        return "itemBag-0";
    }
    internal static void Bind(AdventureBook book,bool delta){
        foreach(var row in book.Rows)row.Icon=TaleItemIcons.Get(row)??(delta?Frame(Key(row)):null);
    }
}
// Compact, offline pixel art. 1 = shadow, 2 = base, 3 = glint, 4 = detail.
internal static class TaleItemIcons {
    static readonly string[] shapes={
        "糖果|Candy|Sweet:22......22/232.22.232/1222332221/.12232221./1222222221/221.11.122",
        "蛋糕|Cake|派:....44..../...4444.../..333333../.33332223./3332222223/2223333332/4444444444/3333333333/1111111111",
        "汉堡|三明治|面包:..222222../.23222322./2222322222/1111111111/4444444444/.333..333./2222222222/.11111111.",
        "甜甜圈|贝果|饼干:..22222../.2322422./222333222/242...232/222...222/122...242/122422221/.1222221./..11111..",
        "茶|汁|Soda|Cola|Potion|Poison|tea|lixir|Bowl:..3333../...22.../...22.../..2332../.233222./.344442./.244442./.244442./..1111..",
        "蛋|Pipis:...33.../..3333../.333332./.333332./33333322/33333222/23332221/.222221./..1111..",
        "钥匙|密钥:......222./.....23322/.....32..2/.....22..2/....222221/...221.11./..221...../.2222...../221.1...../.22.......",
        "水晶|碎片|Gem:....3..../...332.../..33222../.3322221./332222211/232222211/.2322211./..22211../...211.../....1....",
        "斧|Axe| Ax|Thatchet:...22..2../..2322222./.23223211./.222221.../..112222../...441122./..44...11./.44......./44........",
        "剑|刀|匕首|Blade|Saber|Knife|武器:........33/.......332/......3321/.....3321./....3321../.4.3321.../..4321..../..244...../.22..4..../44........",
        "围巾|Scarf|头巾:..222222../.23333222./.22222221./..111221../....222.../...2221.../.22221..../22211...../2.2.......",
        "缎带|领结|Rbn|Bow|Tie:22......22/232....232/2322442222/1222442221/.11222211./..22..22../.22....22./.12....21.",
        "手环|戒|指环|表|镣铐|Band|腕带:...444.../..43344../.2244412./23.....22/23.....22/22.....21/.22...21./..22221../...111...",
        "帽:..22222../..23322../..22222../..44444../222222222/111111111",
        "甲|裙|斗篷|防具:..2...2../.232.222./233222222/121242121/..22221../..23221../..22221../.2222221./.1111111.",
        "眼镜|Specs|Dealmaker:2222.4444/233242334/2322.4324/.11...11.",
        "信|票|照片|通行证|卡:333333333/233333332/323333323/332343233/333444333/332333233/223333322",
        "笔记|手册|Book|线索|乐谱:.2222222/23333332/22222222/23244412/23222212/23222212/23222212/22222222/13333331",
        "复活|Revive|挂坠:.222..222./2322222322/2322222222/2222222221/.22222221./..222221../...2221.../....21....",
        "棒冰|Icecream:.2222./233222/232222/232222/222222/122221/..44../..44../..11..",
        "枪:333333333/222222222/122211111/.221.2.../.2211..../221....../221......",
        "树枝|花瓣:.......22/..2...23./..22.22../...222.../...22.222/..22222../.22....../22.......",
        "锅:......333/.....3222/....32222/....22222/....12221/...22111./..22...../.22....../22.......",
        "手套|Glove|爪:...22..../.222222../.2322222./.2322222./.2222222./22222222./.2222221./..44444../..11111..",
        "手机|磁盘|控制器:.222222./23333332/23444432/23444432/23444432/22222222/22.33.22/22222222/.111111.",
        "宝箱|奖励|宝藏:.22222222./2332222232/2422222242/4444444444/1213443121/1212442121/1212222121/1111111111",
        "鞋|靴:..2222.../..2322.../..2322.../..244222./..2222222/..3333333/..1111111",
        "面|沙拉|晚餐|食物|食品|Dinner:..3.3.3../.3.3.3.../..44444../.4444444./333333333/.2322221./..22221../...111...",
        "绷带|薄片|薯片:.......22/......232/.....2321/....4441./...4441../..4441.../.2321..../2321...../121......",
        "热狗|热猫|Roll:......222./....223322/...2244422/..22444221/.22444221./22444221../2442221.../.22211....",
        "狗|人偶|热猫:2......2/22....22/23222232/22222222/23222232/22133122/12244221/.122221.",
        "苹果|Fruit|Onion:....22.../...22..../.444.444./433444444/434444444/444444444/.4444444./..44.44..",
        "雪人块|月|Moon:...33.../..3333../.313313./..3443../.333333./33311333/33333333/.222222.",
        "巧克力|Bit:..222222../..232232../..211211../..233233../..211211../..444444../..344444../..111111..",
        "剪刀:3.....3/23...32/.23.32./..232../...4.../.22.22./2.222.2/.22.22.",
        "关键物品|隐藏收集:....3..../...232.../..22322../222343222/.224442../..23432../.2211122./.21...12.",
        "物品|背包|仓库|区域收集|装备:..22222../...222.../..44444../.2322222./232244222/232444422/222244221/122222221/.1111111."
    };
    static readonly string[][] terms=Array.ConvertAll(shapes,s=>s.Split(':')[0].Split('|'));
    static readonly Dictionary<string,ImageSource> images=new Dictionary<string,ImageSource>();
    static readonly uint[] palette={0xfffa667c,0xff5cdffe,0xff92ef86,0xffffbd54,0xffd397ff,0xffff8acf};
    internal static ImageSource Get(ExploreRow row){
        string group=row.Group,name=row.Name;
        if(group=="怪物"||group=="队伍")return null;
        string key=group+"|"+name;
        ImageSource image;
        if(images.TryGetValue(key,out image))return image;
        string fallback=group=="暗影水晶"?"水晶":group;
        foreach(string match in new[]{name,fallback}){
          for(int n=0;n<shapes.Length;n++){
            string[] tags=terms[n];
            if(!Array.Exists(tags,match.Contains))continue;
            string shape=shapes[n];
            int cut=shape.IndexOf(':');
            int seed=0;
            foreach(char c in name)seed=(seed*31+c)%997;
            uint color=palette[seed%palette.Length];
            if(name.Contains("红")||tags[0]=="复活")color=palette[0];
            else if(name.Contains("蓝"))color=palette[1];
            else if(name.Contains("绿"))color=palette[2];
            else if(name.Contains("白"))color=0xffdedeee;
            else if(name.Contains("粉"))color=palette[5];
            else if(tags[0]=="汉堡"||tags[0]=="钥匙"||tags[0]=="宝箱"||name.Contains("黄"))color=palette[3];
            uint[] colors={0,0xff47415f,color,0xfffff9ec,0xffffd763};
            if(color==palette[3])colors[4]=0xffe86343;
            string[] lines=shape.Substring(cut+1).Split('/');
            var pixels=new uint[144];
            for(int y=0;y<lines.Length;y++)
                for(int x=0;x<lines[y].Length;x++)
                    if(lines[y][x]!='.')pixels[(y+(12-lines.Length)/2)*12+x+(12-lines[y].Length)/2]=colors[lines[y][x]-'0'];
            image=BitmapSource.Create(12,12,96,96,PixelFormats.Bgra32,null,pixels,48);
            image.Freeze();images[key]=image;return image;
          }
        }
        return null;
    }
}
