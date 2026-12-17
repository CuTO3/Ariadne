using System;
using System.Collections.Generic;
using System.IO;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;

internal static class ValleyArt {
    sealed class Resident {
        internal readonly string Display, Birth, House;
        internal Resident(string display,string birth,string house){Display=display;Birth=birth;House=house;}
    }
    // Base homes and birthdays from Data/Characters. Marriage and moves can override the home.
    static readonly Dictionary<string,Resident> residents=new Dictionary<string,Resident>(StringComparer.OrdinalIgnoreCase){
        {"Abigail", new Resident("阿比盖尔", "秋季 13 日", "SeedShop")},
        {"Caroline", new Resident("卡洛琳", "冬季 7 日", "SeedShop")},
        {"Clint", new Resident("克林特", "冬季 26 日", "Blacksmith")},
        {"Demetrius", new Resident("德米特里厄斯", "夏季 19 日", "ScienceHouse")},
        {"Willy", new Resident("威利", "夏季 24 日", "FishShop")},
        {"Elliott", new Resident("艾利欧特", "秋季 5 日", "ElliottHouse")},
        {"Emily", new Resident("艾米丽", "春季 27 日", "HaleyHouse")},
        {"Evelyn", new Resident("艾芙琳", "冬季 20 日", "JoshHouse")},
        {"George", new Resident("乔治", "秋季 24 日", "JoshHouse")},
        {"Gus", new Resident("格斯", "夏季 8 日", "Saloon")},
        {"Haley", new Resident("海莉", "春季 14 日", "HaleyHouse")},
        {"Harvey", new Resident("哈维", "冬季 14 日", "HarveyRoom")},
        {"Jas", new Resident("贾斯", "夏季 4 日", "AnimalShop")},
        {"Jodi", new Resident("乔迪", "秋季 11 日", "SamHouse")},
        {"Alex", new Resident("亚历克斯", "夏季 13 日", "JoshHouse")},
        {"Kent", new Resident("肯特", "春季 4 日", "SamHouse")},
        {"Leah", new Resident("莉亚", "冬季 23 日", "LeahHouse")},
        {"Lewis", new Resident("刘易斯", "春季 7 日", "ManorHouse")},
        {"Linus", new Resident("莱纳斯", "冬季 3 日", "Tent")},
        {"Marnie", new Resident("玛妮", "秋季 18 日", "AnimalShop")},
        {"Maru", new Resident("玛鲁", "夏季 10 日", "ScienceHouse")},
        {"Pam", new Resident("潘姆", "春季 18 日", "Trailer")},
        {"Penny", new Resident("潘妮", "秋季 2 日", "Trailer")},
        {"Pierre", new Resident("皮埃尔", "春季 26 日", "SeedShop")},
        {"Robin", new Resident("罗宾", "秋季 21 日", "ScienceHouse")},
        {"Sam", new Resident("山姆", "夏季 17 日", "SamHouse")},
        {"Sebastian", new Resident("塞巴斯蒂安", "冬季 10 日", "SebastianRoom")},
        {"Shane", new Resident("谢恩", "春季 20 日", "AnimalShop")},
        {"Vincent", new Resident("文森特", "春季 10 日", "SamHouse")},
        {"Wizard", new Resident("法师", "冬季 17 日", "WizardHouse")},
        {"Dwarf", new Resident("矮人", "夏季 22 日", "Mine")},
        {"Sandy", new Resident("桑迪", "秋季 15 日", "SandyHouse")},
        {"Krobus", new Resident("科罗布斯", "冬季 1 日", "Sewer")},
        {"Leo", new Resident("雷欧", "夏季 26 日", "LeoTreeHouse,IslandHut")},
    };
    sealed class Area {
        internal readonly string Label;
        readonly Rect bounds;
        readonly int columns,rows;
        internal Area(string label,int left,int top,int width=0,int height=0,int tilesX=1,int tilesY=1){
            Label=label;bounds=new Rect(left,top,width,height);columns=tilesX;rows=tilesY;
        }
        internal Point Project(int x,int y){
            double u=x<0?.5:Math.Min(1,(x+.5)/columns);
            double v=y<0?.5:Math.Min(1,(y+.5)/rows);
            return new Point((bounds.Left+bounds.Width*u)/300,(bounds.Top+bounds.Height*v)/180);
        }
    }
    // Data/WorldMap Valley areas and Maps layer dimensions. Buildings use their
    // map anchors. Outdoor waypoints interpolate within the stylized area.
    static readonly Dictionary<string,Area> places=new Dictionary<string,Area>(StringComparer.OrdinalIgnoreCase){
        {"Town", new Area("鹈鹕镇", 147, 46, 97, 80, 130, 110)},
        {"Forest", new Area("煤矿森林", 47, 96, 76, 65, 120, 120)},
        {"Mountain", new Area("深山", 165, 26, 98, 18, 135, 41)},
        {"BusStop", new Area("巴士站", 115, 50, 30, 29, 65, 30)},
        {"Farm", new Area("农场", 68, 62, 50, 34, 80, 65)},
        {"Railroad", new Area("铁路", 140, 10, 46, 15, 70, 62)},
        {"Backwoods", new Area("偏远森林", 82, 38, 29, 24, 50, 40)},
        {"Woods", new Area("秘密森林", 28, 81, 19, 10, 60, 32)},
        {"Beach", new Area("海滩", 186, 137, 57, 31, 104, 50)},
        {"BeachNightMarket", new Area("夜市", 186, 137, 57, 31, 104, 50)},
        {"FarmHouse", new Area("农舍", 108, 73)},
        {"ElliottHouse", new Area("艾利欧特的小屋", 212, 141)},
        {"FishShop", new Area("鱼店", 204, 156)},
        {"Desert", new Area("卡利科沙漠", 36, 20)},
        {"SandyHouse", new Area("绿洲商店", 36, 20)},
        {"AnimalShop", new Area("玛妮的牧场", 103, 103)},
        {"LeahHouse", new Area("莉亚的小屋", 112, 114)},
        {"WizardHouse", new Area("法师塔", 51, 108)},
        {"AdventureGuild", new Area("冒险家公会", 220, 29)},
        {"ScienceHouse", new Area("木匠的商店", 175, 38)},
        {"SebastianRoom", new Area("塞巴斯蒂安的地下室", 175, 38)},
        {"Mine", new Area("矿井", 204, 26)},
        {"Mines", new Area("矿井", 204, 26)},
        {"Tent", new Area("莱纳斯的帐篷", 189, 29)},
        {"BathHouse_Entry", new Area("温泉入口", 147, 21)},
        {"BathHouse_MensLocker", new Area("温泉男更衣室", 147, 18)},
        {"BathHouse_WomensLocker", new Area("温泉女更衣室", 147, 18)},
        {"BathHouse_Pool", new Area("温泉浴池", 152, 20)},
        {"JoshHouse", new Area("河道街1号", 190, 91)},
        {"Blacksmith", new Area("铁匠铺", 215, 105)},
        {"CommunityCenter", new Area("社区中心", 186, 59)},
        {"HaleyHouse", new Area("柳巷2号", 164, 109)},
        {"Hospital", new Area("哈维的诊所", 172, 85)},
        {"HarveyRoom", new Area("哈维的公寓", 172, 85)},
        {"JojaMart", new Area("Joja超市", 218, 81)},
        {"ManorHouse", new Area("镇长的庄园", 192, 107)},
        {"MovieTheater", new Area("电影院", 219, 81)},
        {"ArchaeologyHouse", new Area("图书馆和博物馆", 222, 111)},
        {"Trailer", new Area("拖车", 200, 95)},
        {"Trailer_Big", new Area("潘姆的家", 200, 95)},
        {"SeedShop", new Area("皮埃尔的杂货店", 178, 85)},
        {"Sunroom", new Area("卡洛琳的日光室", 179, 85)},
        {"Saloon", new Area("星之果实餐吧", 179, 96)},
        {"SamHouse", new Area("柳巷1号", 154, 108)},
        {"Sewer", new Area("下水道", 176, 121)},
        {"LeoTreeHouse", new Area("雷欧的树屋", 186, 30)},
        {"IslandSouth", new Area("姜岛南部", 280, 165)},
        {"IslandNorth", new Area("姜岛北部", 280, 165)},
        {"IslandEast", new Area("姜岛东部", 280, 165)},
        {"IslandWest", new Area("姜岛西部", 280, 165)},
        {"IslandHut", new Area("姜岛小屋", 280, 165)},
        {"IslandShrine", new Area("姜岛神龛", 280, 165)},
    };
    public static string Name(string npc){
        if(npc=="Henchman")return "哥布林随从";
        Resident r;return residents.TryGetValue(npc??"",out r)?r.Display:npc;
    }
    public static string Birthday(string npc){
        Resident r;return residents.TryGetValue(npc??"",out r)?r.Birth:"未知";
    }
    public static string Home(string npc){
        Resident r;
        if(!residents.TryGetValue(npc??"",out r))return "未知";
        return r.House.Contains(",")?"姜岛小屋 / 雷欧的树屋":Place(r.House);
    }
    public static string Place(string location){
        Area area;return places.TryGetValue(location??"",out area)?area.Label:location;
    }
    public static Point? Position(string location,int x,int y){
        Area area;return places.TryGetValue(location??"",out area)?area.Project(x,y):(Point?)null;
    }
    static readonly Dictionary<string,ImageSource> images=new Dictionary<string,ImageSource>(StringComparer.OrdinalIgnoreCase);
    public static ImageSource Map { get{return SeasonMap("spring");} }
    public static ImageSource SeasonMap(string season){
        switch(season){
            case "summer":case "fall":case "winter":return Image("map-"+season);
            default:return Image("map-spring");
        }
    }
    public static ImageSource Portrait(string npc){
        if(String.Equals(npc,"Leo",StringComparison.OrdinalIgnoreCase))return Image("ParrotBoy");
        return residents.ContainsKey(npc??"")?Image(npc):null;
    }
    // The game's sheets use different cell strides. Only show the front
    // frame of hats and clothing, and the menu frame of each tool.
    public static ImageSource Item(string texture,int index){
        if(index<0)return null;
        string path=String.IsNullOrEmpty(texture)?"Maps/springobjects":texture.Replace('\\','/');
        string id=path+"#"+index;
        ImageSource found;
        if(images.TryGetValue(id,out found))return found;
        string[] spec=path.Split(':');
        int strideX=16,strideY=16,width=16,height=16,offsetY=0;
        bool furniture=false;
        switch(spec[0].ToLowerInvariant()){
            case "maps/springobjects":
            case "tilesheets/objects_2":
            case "tilesheets/tools":
            case "tilesheets/weapons":break;
            case "tilesheets/craftables":strideY=height=32;break;
            case "characters/farmer/hats":strideX=width=height=20;strideY=80;break;
            case "characters/farmer/shirts":strideX=width=height=8;strideY=32;break;
            case "characters/farmer/pants":strideX=192;strideY=688;offsetY=16;break;
            case "tilesheets/freecactuses":
            case "tilesheets/furniture":
            case "tilesheets/furniture_2":
            case "tilesheets/furniture_3":
            case "tilesheets/joja_furniture":
            case "tilesheets/junimo_furniture":
            case "tilesheets/retro_furniture":
            case "tilesheets/wizard_furniture":
            case "tilesheets/mannequin_furniture":furniture=true;break;
            default:return null;
        }
        if(furniture&&spec.Length>1){
            var cells=spec[1].Split('x');
            int w,h;
            if(cells.Length!=2||!int.TryParse(cells[0],out w)||!int.TryParse(cells[1],out h)||w<1||h<1||w>128||h>128)return null;
            width=16*w;height=16*h;
        }
        var sheet=Image("atlas-"+Path.GetFileName(spec[0])) as BitmapSource;
        if(sheet==null)return null;
        // The right half of the shirts sheet holds dye masks.
        int columns=sheet.PixelWidth/strideX/(strideX==8?2:1);
        if(columns==0||index/columns>sheet.PixelHeight/strideY)return null;
        int x=index%columns*strideX,y=index/columns*strideY+offsetY;
        if(x+width>sheet.PixelWidth||y+height>sheet.PixelHeight)return null;
        var icon=new CroppedBitmap(sheet,new Int32Rect(x,y,width,height));
        icon.Freeze();
        if(strideX==8){
            var mask=new CroppedBitmap(sheet,new Int32Rect(x+sheet.PixelWidth/2,y,width,height));
            var layer=new DrawingVisual();
            var bounds=new Rect(0,0,width,height);
            using(var dc=layer.RenderOpen()){dc.DrawImage(icon,bounds);dc.DrawImage(mask,bounds);}
            var shirt=new RenderTargetBitmap(width,height,96,96,PixelFormats.Pbgra32);
            shirt.Render(layer);shirt.Freeze();images[id]=shirt;return shirt;
        }
        images[id]=icon;return icon;
    }
    internal static ImageSource Sprite(string atlas,int x,int y,int w,int h){
        var source=Image("atlas-"+atlas) as BitmapSource;
        if(source==null||x+w>source.PixelWidth||y+h>source.PixelHeight)return null;
        var image=new CroppedBitmap(source,new Int32Rect(x,y,w,h));
        image.Freeze();return image;
    }
    static ImageSource Image(string key){
        ImageSource image;
        if(images.TryGetValue(key,out image))return image;
        var path=Path.Combine(AppPaths.Root,"var","cache","Stardew",key+".png");
        try{
            using(var stream=File.Exists(path)?File.OpenRead(path):typeof(ValleyArt).Assembly.GetManifestResourceStream("Valley"+key)){
                if(stream==null)return null;
                image=BitmapFrame.Create(stream,BitmapCreateOptions.IgnoreColorProfile,BitmapCacheOption.OnLoad);
                image.Freeze();images[key]=image;return image;
            }
        }catch(IOException){return null;}catch(UnauthorizedAccessException){return null;}
        catch(FileFormatException){return null;}catch(NotSupportedException){return null;}
    }
}
