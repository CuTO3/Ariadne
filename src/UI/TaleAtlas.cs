using System;
using System.IO;
using System.Linq;
using System.Net;
using System.Windows.Media.Imaging;

// Community maps are loaded from their original sites and cached outside the executable.
internal static class TaleAtlas {
    static readonly string[] maps={
        "Ruins|Home|Snowdin|Snowdin_Town|Waterfall|Hotland|MTT_Resort|CORE|New_Home|True_Lab",
        "Field|Forest|Great_Board|Card_Castle|Hometown",
        "Cyber_Field|Cyber_City|Queen's_Mansion|Hometown",
        "TV_World|Green_Room|Desert_Board|Island_Board|City_Board|Round_3",
        "Dark_Sanctuary|2nd_Sanctuary|3rd_Sanctuary",
        "Garden|Ice_Palace"
    };
    internal static string[] Regions(AdventureBook book){
        int chapter=book.Chapter;
        return maps[chapter].Split('|').Select(s=>s.Replace('_',' ')).ToArray();
    }
    internal static string Region(ExploreRow row){
        if(row==null)return null;
        switch(row.Area.Split('·')[0].Trim()){
            case "遗迹":return "Ruins";
            case "雪镇":return row.Name=="沙发金币"?"Snowdin Town":"Snowdin";
            case "瀑布":return "Waterfall";
            case "热域":return "Hotland";
            case "核心":return "CORE";
            case "新家":return "New Home";
            case "原野":return "Field";
            case "森林":return "Forest";
            case "纸牌城堡":case "地下牢房":return "Card Castle";
            case "赛博原野":return "Cyber Field";
            case "赛博城":return "Cyber City";
            case "女王宅邸":case "地下室":return "Queen's Mansion";
            case "电视世界":return "TV World";
            case "花园":return "Garden";
            default:return null;
        }
    }
    internal static BitmapImage Load(string preset,string region){
        string key=region.Replace(' ','_');
        if(!maps.Any(s=>s.Split('|').Contains(key)))throw new InvalidDataException();
        string dir=Path.Combine(AppPaths.Root,"var","cache","Tale");
        Directory.CreateDirectory(dir);
        string path=Path.Combine(dir,key+".png");
        bool local=File.Exists(path);
        byte[] data;
        if(local)data=File.ReadAllBytes(path);
        else using(var client=new WebClient()){
            client.Headers[HttpRequestHeader.UserAgent]="Ariadne/1.0 (+https://github.com/CuTO3/Ariadne)";
            data=client.DownloadData("https://"+preset+".wiki/images/"+Uri.EscapeDataString(key)+"_map.png");
        }
        if(data.Length<24||data[0]!=137||data[1]!=80||data[2]!=78||data[3]!=71)throw new InvalidDataException("地图格式无效");
        int w=IPAddress.NetworkToHostOrder(BitConverter.ToInt32(data,16)),h=IPAddress.NetworkToHostOrder(BitConverter.ToInt32(data,20));
        if(w<=0||h<=0||w>60000||h>60000)throw new InvalidDataException("地图尺寸无效");
        var image=new BitmapImage();
        using(var stream=new MemoryStream(data)){
            image.BeginInit();image.CacheOption=BitmapCacheOption.OnLoad;image.StreamSource=stream;
            image.DecodePixelWidth=Math.Max(1,(int)(w*Math.Min(1,Math.Sqrt(22000000d/w/h))));
            image.EndInit();image.Freeze();
        }
        if(!local)try{File.WriteAllBytes(path,data);}catch(IOException){}catch(UnauthorizedAccessException){}
        return image;
    }
}