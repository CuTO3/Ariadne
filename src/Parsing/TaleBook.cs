using System;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using System.Text.RegularExpressions;

// File layout references: crumblingstatue.github.io/FloweysTimeMachine/ (UT),
// github.com/tennaproject/tenna-editor/tree/main/src/data (DR). Zero-based lines.
internal static class TaleBook {
    internal static void Read(Game game,string root,AdventureBook book){
        if(!Directory.Exists(root))return;
        bool ut=game.Preset=="undertale";
        var files=Directory.GetFiles(root,"file*").Select(p=>new{Path=p,Name=Path.GetFileName(p).ToLowerInvariant()})
            .Where(f=>Regex.IsMatch(f.Name,ut?@"^file[09]$":@"^filech[1-5]_[0-59]$"))
            .OrderByDescending(f=>ut?0:f.Name[6]-'0').ThenBy(f=>f.Name).ToArray();
        var keys=files.Select(f=>{
            int slot=f.Name.Last()-'0';
            return (ut?"":"第 "+f.Name[6]+" 章 · ")+(slot==9?"自动存档":ut?"当前存档":(slot<3?"槽位 ":"通关 ")+(slot%3+1))+" · "+f.Name;
        }).ToArray();
        if(keys.Length==0)return;
        var file=files[Array.IndexOf(keys,book.Choose(keys))];
        if(new FileInfo(file.Path).Length>4000000)throw new InvalidDataException("存档大小异常");
        var a=File.ReadAllLines(file.Path);
        bool legacy=a.Length==10318;
        if(ut?a.Length!=549:(a.Length!=3055 && !(legacy && file.Name[6]=='1')))
            throw new InvalidDataException(file.Name+" 长度异常或版本未支持");
        Func<int,int> n=i=>{
            double v;
            if(!Double.TryParse(a[i],NumberStyles.Float,CultureInfo.InvariantCulture,out v)||Double.IsNaN(v)||v>Int32.MaxValue||v<Int32.MinValue)
                throw new InvalidDataException(file.Name+" 第 "+(i+1)+" 行无效");
            return (int)v;
        };
        int room=n(a.Length-2),seconds=n(a.Length-1)/30;
        book.Field("玩家",a[0].Trim());
        book.Field("游玩",String.Format("{0}:{1:00}:{2:00}",seconds/3600,seconds/60%60,seconds%60));
        if(ut)Undertale(book,n,room);
        else Delta(book,n,file.Name[6]-'0',legacy,room);
        book.Field("剧情值",a[ut?542:a.Length-3].Trim(),false);
        book.Field("存档文件",file.Name,false);
    }

    // Serpentine region diagram. Pins describe the region, not world coordinates.
    static void Route(AdventureBook b,string zone,Func<int,int> n,params string[] nodes){
        for(int i=0;i<nodes.Length;i++){
            string[] items=nodes[i].Split('|');
            double x=.03+(i<3?i:5-i)*.325,y=i<3?.065:.55;
            b.Room(zone,items[0],x,y,.29,.38);
            for(int j=1;j<items.Length;j++){
                string[] parts=items[j].Split(':');
                int value=n(Int32.Parse(parts[0]));
                int threshold=parts.Length>2?Int32.Parse(parts[2]):1;
                string count=null;
                if(parts.Length>3)count=Math.Max(0,value-threshold+1)+" / "+parts[3];
                int col=(j-1)%3,row=(j-1)/3;
                int columns=Math.Min(3,items.Length-1-row*3);
                b.Add("区域收集",parts[1],items[0]+" · "+zone,value>=threshold,parts[1].Contains("宝箱")?"▣":"✦",
                    zone,x+.145+(col-(columns-1)*.5)*.081,y+(items.Length<=4?.226:.155+row*.092),count);
            }
        }
    }
    static string Name(string[] names,int id){return id>0 && id<names.Length && names[id]!=null?names[id]:"#"+id;}
    static void Inventory(AdventureBook b,Func<int,int> n,string group,string[] names,int start,int step,int size,string icon){
        foreach(var g in Enumerable.Range(0,size).Select(i=>n(start+i*step)).Where(id=>id>0).GroupBy(id=>id))
            b.Add(group,Name(names,g.Key),group+" · ID "+g.Key,null,icon,progress:g.Count().ToString());
    }
    static void Undertale(AdventureBook b,Func<int,int> n,int room){
        string[] names="空|怪物糖果|Croquet Roll|树枝|绷带|Rock Candy|Pumpkin Rings|蜘蛛甜甜圈|Stoic Onion|Ghost Fruit|蜘蛛果汁|奶油糖肉桂派|褪色缎带|玩具刀|坚韧手套|男子汉头巾|雪人块|好棒冰|Puppydough Icecream|双棒冰|单棒冰|肉桂面包|提米薄片|被遗弃的蛋派|旧芭蕾裙|芭蕾舞鞋|积分卡|烦人的狗|狗狗沙拉|狗狗残渣 1|狗狗残渣 2|狗狗残渣 3|狗狗残渣 4|狗狗残渣 5|狗狗残渣 6|太空食物|方便面|螃蟹苹果|热狗…？|热猫|华丽汉堡|海茶|星星芭菲|传说英雄|模糊眼镜|破损的笔记本|污渍围裙|焦黑平底锅|牛仔帽|空枪|心形挂坠|磨损的匕首|真刀|挂坠|糟糕的回忆|梦想|安黛因的信|安黛因的信 EX|薯片|垃圾食品|神秘钥匙|脸排|热狗面团|蜗牛派|提米盔甲".Split('|');
        b.Field("LV · HP",n(1)+" · "+n(2)+" / "+n(3));
        b.Field("EXP · 金币",n(9)+" · "+n(10)+" G");
        b.Field("击杀",n(11).ToString());
        b.Field("房间",(room==6?"遗迹入口 ":room==68?"雪镇 ":room==219?"新家 ":room==231?"最后的长廊 ":"")+"#"+room);
        b.Field("装备",Name(names,n(28))+" · "+Name(names,n(29)),false);
        Route(b,"地下世界 · 区域示意",n,
            "遗迹|64:怪物糖果:1:4|130:褪色缎带|132:玩具刀|133:派:2",
            "雪镇|95:雪堆金币|113:沙发金币",
            "瀑布|135:旧芭蕾裙|134:被遗弃的蛋派|136:芭蕾舞鞋|138:太空食物:2:2",
            "热域|139:方便面|140:焦黑平底锅|141:污渍围裙|472:空枪|473:牛仔帽|474:神秘钥匙|475:脸排",
            "核心|142:垃圾桶中的华丽汉堡|143:垃圾桶中的金币",
            "新家|144:匕首 / 真刀|145:挂坠");
        string[] areas={"遗迹","雪镇","瀑布","热域与核心"};
        for(int i=0;i<4;i++)b.Add("区域击杀",areas[i],"区域计数",null,"✧",progress:n(232+i).ToString());
        b.Add("装备",Name(names,n(28)),"武器 · AT "+n(4)+" + "+n(5),null,"⚔");
        b.Add("装备",Name(names,n(29)),"防具 · DF "+n(6)+" + "+n(7),null,"◇");
        Inventory(b,n,"背包",names,12,2,8,"▣");
        Inventory(b,n,"次元箱 A",names,330,1,10,"▣");
        Inventory(b,n,"次元箱 B",names,342,1,10,"▣");
    }
    static void Delta(AdventureBook b,Func<int,int> n,int chapter,bool legacy,int room){
        int stride=legacy?54:62,offset=legacy?315:552;
        Func<int,int> flag=i=>n(offset+i);
        string[] party={"","Kris","Susie","Ralsei","Noelle"};
        b.Field("章节","第 "+chapter+" 章 · "+(n(15)!=0?"黑暗世界":"光明世界"));
        b.Field("持有金钱",n(10)+" D$ · "+n(offset-23)+" $");
        string location;
        switch(legacy?10000+room:room){
            case 10407:location="Card Castle · 王座室";break;
            case 10283:location="Kris 的房间";break;
            case 20031:location="Toriel 的家";break;
            case 20043:location="小镇 · 地堡";break;
            case 20072:location="Castle Town";break;
            case 20181:location="Queen's Mansion · 地下室";break;
            case 30108:location="Snow Zone";break;
            case 40281:location="教堂 · 泰坦前";break;
            case 50231:location="花之城堡 · 最终存档点";break;
            default:location="";break;
        }
        b.Field("房间",(location.Length>0?location+" ":"")+"#"+room);
        string zone="第 "+chapter+" 章 · 区域示意";
        switch(chapter){
            case 1:
                Route(b,zone,flag,"悬崖|100:光亮碎片","原野|104:白缎带|109:骰子手环|117:残缺钥匙 C",
                    "小镇商店|115:残缺钥匙 A","森林|103:破碎蛋糕|108:破布围巾|116:残缺钥匙 B",
                    "纸牌城堡|105:铁镣铐|113:梅花三明治|114:复活薄荷","地下牢房|112:Jevil 奖励");break;
            case 2:
                Route(b,zone,flag,"赛博原野|118:发光腕带|119:纤维围巾|120:第二条发光腕带",
                    "垃圾场|126:垃圾桶 · 20 D$|127:垃圾桶 · 80 D$|128:垃圾桶 · CD 贝果",
                    "赛博城|129:破布围巾 2|130:弹跳剑|131:垃圾桶 · 20 D$|132:垃圾桶 · CD 贝果|134:粉色缎带",
                    "女王宅邸|139:光亮碎片|141:锁子甲","地下室|142:Spamton NEO 奖励");break;
            case 3:
                Route(b,zone,flag,"电视世界|1004:观众宝藏|1020:力量羊角包","棋盘挑战|1028:Ramb 奖励 1|1030:Ramb 奖励 2",
                    "摄影任务|1040:英雄照片|1042:泉水照片|1043:仙人掌照片|1227:蚁狮照片",
                    "后台|1062:Saber10|1067:暗影斗篷","演播厅|1177:Tenna 领带|1178:豪华自助餐|1181:蓝缎带");break;
            case 4:
                Route(b,zone,flag,"礼拜堂|1517:礼拜宝箱|1537:金钱喷泉宝箱","图书馆|1539:通道宝箱|1540:图书馆宝箱",
                    "画廊|1545:画廊宝箱","预言迷宫|1581:迷宫宝箱|1586:右侧通道宝箱|1587:小传说宝箱",
                    "预言厅|1590:Jackenstein 宝箱|1610:预言宝箱","线索|1620:Noelle 的线索|1621:Alphys 的线索");break;
            case 5:
                Route(b,zone,flag,"花园|1826:Netskie 帽|1828:绿茶|1829:复活薄荷","水域入口|1830:入口绿茶|1831:红缎带",
                    "攀爬区|1833:攀爬区 Netskie 帽","禅境|1837:Tension Max","隐藏挑战|1907:Pink 的暗影水晶");break;
        }
        int[] eggs={911,918,930,931,941};
        for(int i=0;i<chapter;i++){
            if(chapter>1)b.Add("隐藏收集","第 "+(i+1)+" 章 · 蛋","本存档记录",flag(eggs[i])>0,"○");
            if(chapter>=4)b.Add("暗影水晶","第 "+(i+1)+" 章","本存档记录",flag(i==4?1907:1646+i)>0,"♦");
        }
        for(int j=7;j<=9;j++){
            int id=n(j);
            if(id<=0||id>=party.Length||(legacy&&id==4))continue;
            int pos=16+stride*id;
            string hp=n(pos)+" / "+n(pos+1);
            b.Field(party[id]+" · HP",hp,id==1);
            b.Add("队伍",party[id],"攻击 "+n(pos+2)+" · 防御 "+n(pos+3)+" · 魔法 "+n(pos+4),null,"♥",progress:hp);
        }
        string[] keys="空|手机|蛋|破碎蛋糕|残缺钥匙 A|门钥匙|残缺钥匙 B|残缺钥匙 C|Lancer|Rouxls Kaard|空磁盘|载入的磁盘|密钥生成器|暗影水晶|Starwalker|纯净水晶|奇怪的控制器|后台通行证|旅行票|Lancer Con|剪刀|黄色碎片|靴油|红色飞溅|Bromide R|花瓣羽毛|Perp Book|蓝线|列车计划|黄色钥匙|乐谱|攀爬爪|神秘钥匙|Bromide F".Split('|');
        string[] food="空|黑暗糖果|复活薄荷|光亮碎片|手册|破碎蛋糕|顶级蛋糕|旋转蛋糕|黑暗汉堡|Lancer 饼干|巨型沙拉|梅花三明治|红心甜甜圈|钻石巧克力|最爱三明治|Rouxls Roux|CD 贝果|人偶|Kris 茶|Noelle 茶|Ralsei 茶|Susie 茶|双黑汉堡|光明糖果|管家果汁|意面代码|Java 饼干|Tension Bit|Tension Gem|Tension Max|复活粉尘|Revive Brite|S Poison|狗狗钞票|电视晚餐|Pipis|Flat Soda|TV Slop|豪华自助餐|Deluxe Dinner|Punch Bowl|Flavigne|绿茶|橙汁".Split('|');
        Array.Resize(ref food,71);
        "Ancient Sweet|Rhapsotea|Scarlixir|Bitter Tear|Schadenbrot|Tree Cake|S Potion|Raw Moon|Phanta|Flowery Soda|Shika Cola".Split('|').CopyTo(food,60);
        Inventory(b,n,"关键物品",keys,legacy?233:330,legacy?4:2,13,"♦");
        Inventory(b,n,"背包",food,legacy?232:329,legacy?4:2,13,"▣");
        if(!legacy)Inventory(b,n,"仓库",food,451,1,72,"▣");
    }
}