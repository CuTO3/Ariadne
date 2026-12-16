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
    internal static void Bind(AdventureBook book){
        foreach(var row in book.Rows)row.Icon=Frame(Key(row));
    }
}