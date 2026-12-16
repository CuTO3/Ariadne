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
            .Where(f=>ut?f.Name=="file0"||f.Name=="file9":game.Number>0?Slots.DeltaFiles(game.Number).Contains(f.Name):Regex.IsMatch(f.Name,@"^filech[1-5]_[0-5]$"))
            .OrderByDescending(f=>ut?0:f.Name[6]-'0').ThenBy(f=>f.Name).ToArray();
        var keys=files.Select(f=>{
            int slot=f.Name.Last()-'0';
            if(ut)return (slot==0?"手动存档":"进程快照")+" · "+f.Name;
            return "第 "+f.Name[6]+" 章 · 槽 "+(slot%3+1)+(slot<3?" · 玩家存档":" · 通关存档");
        }).ToArray();
        if(keys.Length==0)return;
        var file=files[Array.IndexOf(keys,book.Choose(keys))];
        if(new FileInfo(file.Path).Length>4000000)throw new InvalidDataException("存档大小异常");
        var a=File.ReadAllLines(file.Path);
        bool legacy=!ut&&file.Name[6]=='1'&&a.Length>=10318&&a.Length<=10328;
        if(ut?a.Length!=549:(!legacy&&(a.Length<3055||a.Length>3065)))
            throw new InvalidDataException(file.Name+" 长度异常或版本未支持");
        Func<int,double> number=i=>{
            double v;
            if(!Double.TryParse(a[i],NumberStyles.Float,CultureInfo.InvariantCulture,out v)||Double.IsNaN(v)||v>Int32.MaxValue||v<Int32.MinValue)
                throw new InvalidDataException(file.Name+" 第 "+(i+1)+" 行无效");
            return v;
        };
        Func<int,int> n=i=>(int)number(i);
        int room=n(a.Length-2),seconds=n(a.Length-1)/30;
        book.Field("存档",keys[Array.IndexOf(files,file)],ut||game.Number==0);
        book.Field(ut?"玩家":"创造者",a[0].Trim());
        if(!ut)book.Field("容器",a[1].Trim(),false);
        book.Field("游玩",String.Format("{0}:{1:00}:{2:00}",seconds/3600,seconds/60%60,seconds%60));
        if(ut)Undertale(book,n,room);
        else Delta(book,n,number,file.Name[6]-'0',legacy,room);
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
                b.Add(b.Chapter>0?DeltaCategory(Int32.Parse(parts[0])):"区域收集",parts[1],items[0]+" · "+zone,parts.Length>3?value-threshold+1>=Int32.Parse(parts[3]):value>=threshold,parts[1].Contains("宝箱")?"▣":"✦",
                    zone,x+.145+(col-(columns-1)*.5)*.081,y+(items.Length<=4?.226:.155+row*.092),count);
            }
        }
    }
    static string Name(string[] names,int id){return id>0 && id<names.Length && names[id]!=null?names[id]:"#"+id;}
    static void Inventory(AdventureBook b,Func<int,int> n,string group,string[] names,int start,int step,int size,string icon){
        foreach(var g in Enumerable.Range(0,size).Select(i=>n(start+i*step)).Where(id=>id>0&&(b.Chapter==0||id!=999)).GroupBy(id=>id))
            b.Add(b.Chapter>0&&(group=="背包"||group=="仓库")?"物品":group,Name(names,g.Key),(b.Chapter>0&&group!="仓库"?"背包":group)+" · ID "+g.Key,null,icon,progress:g.Count().ToString());
    }
    static void Undertale(AdventureBook b,Func<int,int> n,int room){
        string[] names="空|怪物糖果|Croquet Roll|树枝|绷带|Rock Candy|Pumpkin Rings|蜘蛛甜甜圈|Stoic Onion|Ghost Fruit|蜘蛛果汁|奶油糖肉桂派|褪色缎带|玩具刀|坚韧手套|男子汉头巾|雪人块|好棒冰|Puppydough Icecream|双棒冰|单棒冰|肉桂面包|提米薄片|被遗弃的蛋派|旧芭蕾裙|芭蕾舞鞋|积分卡|烦人的狗|狗狗沙拉|狗狗残渣 1|狗狗残渣 2|狗狗残渣 3|狗狗残渣 4|狗狗残渣 5|狗狗残渣 6|太空食物|方便面|螃蟹苹果|热狗…？|热猫|华丽汉堡|海茶|星星芭菲|传说英雄|模糊眼镜|破损的笔记本|污渍围裙|焦黑平底锅|牛仔帽|空枪|心形挂坠|磨损的匕首|真刀|挂坠|糟糕的回忆|梦想|安黛因的信|安黛因的信 EX|薯片|垃圾食品|神秘钥匙|脸排|热狗面团|蜗牛派|提米盔甲".Split('|');
        b.Field("LV · HP",n(1)+" · "+n(2)+" / "+n(3));
        b.Field("EXP · 金币",n(9)+" · "+n(10)+" G");
        b.Field("击杀",n(11).ToString());
        b.Field("攻击 · 防御",(n(4)+n(5))+" · "+(n(6)+n(7)));
        int[] ids={6,12,18,31,46,56,61,68,83,86,94,110,114,116,128,139,145,155,164,176,183,196,211,216,219,231,232,235,236,246,251};
        var saves="遗迹入口|落叶堆|老鼠洞|家|雪镇 · 箱子路|意大利面|狗屋|雪镇|瀑布 · 检查点|长廊|水晶|桥|垃圾场|静谧区|提米村|实验室入口|岩浆室|核心远景|差评区|蜘蛛入口|酒店大厅|核心分岔口|核心出口|城堡电梯|新家|最后的长廊|王座入口|王座厅|终点|真实验室|真实验室 · 卧室".Split('|');
        int save=Array.IndexOf(ids,room);
        b.Field("房间",(save<0?"":saves[save]+" ")+"#"+room);
        b.Field("装备",Name(names,n(28))+" · "+Name(names,n(29)),false);
        Route(b,"地下世界 · 区域示意",n,
            "遗迹|64:怪物糖果:1:4|130:褪色缎带|132:玩具刀|133:派:2",
            "雪镇|95:雪堆金币|113:沙发金币",
            "瀑布|135:旧芭蕾裙|134:被遗弃的蛋派|136:芭蕾舞鞋|138:太空食物:2:2",
            "热域|139:方便面|140:焦黑平底锅|141:污渍围裙|472:空枪|473:牛仔帽|474:神秘钥匙|475:脸排",
            "核心|142:垃圾桶中的华丽汉堡|143:垃圾桶中的金币",
            "新家|144:匕首 / 真刀|145:挂坠");
        Action<int,string,string> encounter=(index,name,labels)=>{
            var options=labels.Split('|');
            int value=n(index);
            string state=value>=0&&value<options.Length?options[value]:"";
            b.Add("遭遇记录",name,state.Length>0?state:"记录值 "+value,null,"♥");
        };
        encounter(44,"训练人偶","初始状态|击破|交谈|人偶离开");
        encounter(75,"Toriel","初始状态|地下室||逃离|击杀|饶恕");
        encounter(82,"Doggo","初始状态|击杀|饶恕");
        encounter(83,"Dogamy & Dogaressa","初始状态|击杀|饶恕");
        encounter(84,"Greater Dog","初始状态|击杀|饶恕|无视");
        encounter(87,"Snowdrake","初始状态|为笑话发笑|击杀");
        encounter(111,"Shyren","初始状态|击杀|继续哼唱");
        string[] areas={"遗迹","雪镇","瀑布","热域与核心"};
        for(int i=0;i<4;i++)b.Add("区域击杀",areas[i],"区域计数",null,"✧",progress:n(232+i).ToString());
        b.Add("装备",Name(names,n(28)),"武器 · AT "+n(4)+" + "+n(5),null,"⚔");
        b.Add("装备",Name(names,n(29)),"防具 · DF "+n(6)+" + "+n(7),null,"◇");
        Inventory(b,n,"背包",names,12,2,8,"▣");
        Inventory(b,n,"次元箱 A",names,330,1,10,"▣");
        Inventory(b,n,"次元箱 B",names,342,1,10,"▣");
    }
    static string DeltaCategory(int flag){
        switch(flag){
            case 115:case 116:case 117:return "关键物品";
            case 108:case 119:case 129:case 130:case 1062:return "武器";
            case 104:case 105:case 109:case 118:case 120:case 134:case 141:
            case 1067:case 1177:case 1181:case 1826:case 1831:case 1833:return "防具";
            case 1040:case 1042:case 1043:case 1227:return "照片";
            case 1620:case 1621:return "线索";
            case 1907:return "暗影水晶";
            case 112:case 142:case 1004:case 1028:case 1030:case 126:case 127:case 131:return "宝箱与奖励";
            default:return flag>=1500&&flag<1600||flag==1610?"宝箱与奖励":"物品";
        }
    }
    // Recruit ID, name, required spares. Zero denotes a story flag.
    static readonly string[] recruits={
        "5:Rudinn:0|6:Hathy:0|11:Ponman:0|13:Rabbick:0|14:Bloxer:0|15:Jigsawry:0|22:Rudinn Ranger:0|23:Head Hathy:0",
        "30:Ambyu-Lance:4|31:Poppup:3|32:Tasque:5|33:Werewire:6|34:Maus:3|35:Virovirokun:4|36:Swatchling:5|40:Werewerewire:1|42:Tasque Manager:1|44:Mauswheel:1",
        "54:Shadowguy:25|55:Shuttah:2|56:Zapper:2|57:Ribbick:3|58:Watercooler:1|59:Pippins:5|60:Elnina:0|61:Lanino:0",
        "62:Guei:3|63:Balthizard:5|64:Bibliox:3|65:Mizzle:2|66:Wicabel:2|67:Winglade:2|68:Organikk:3|69:Miss Mizzle:1",
        "70:Floradinn:2|71:Leafling:2|72:Shi:4|73:Shinobeetle:3|74:Kawkaw:2|75:Sheary:2|76:Netskie:1|77:Terakota:1"
    };
    static void Monsters(AdventureBook b,Func<int,double> flag){
        if(b.Chapter==1){
            // Chapter 1 tracks encounters. Recruitment begins in Chapter 2.
            foreach(var pair in new[]{"500:Rudinn","501:Hathy","502:Ponman","505:Rabbick","506:Bloxer","507:Rudinn Ranger","508:Head Hathy"}){
                var p=pair.Split(':');int id=Int32.Parse(p[0]);
                int value=(int)flag(id);
                bool count=id==500||id==502;
                b.Add("怪物",p[1],count?"第 1 章 · 战斗次数":"第 1 章 · 遭遇记录",value>0,"♠",progress:count?value.ToString():null);
            }
            return;
        }
        for(int i=0;i<b.Chapter;i++)foreach(string record in recruits[i].Split('|')){
            var p=record.Split(':');
            int goal=Int32.Parse(p[2]);
            double value=flag(600+Int32.Parse(p[0]));
            bool done=value>=1;
            string state=value<0?"已失去":done?"已招募":value>0?"招募中":"未招募";
            string progress=goal>0&&value>=0?(int)Math.Round(Math.Min(1,value)*goal)+" / "+goal:null;
            b.Add("怪物",p[1],"第 "+(i+1)+" 章 · "+state,done,"♠",progress:progress);
        }
    }
    static void Delta(AdventureBook b,Func<int,int> n,Func<int,double> number,int chapter,bool legacy,int room){
        b.Chapter=chapter;
        // V1 has four 54-value character blocks followed by three bullet settings.
        // V2 has five 62-value character blocks and the same three settings.
        int stride=legacy?54:62,offset=legacy?316:552;
        Func<int,int> flag=i=>n(offset+i);
        string[] party={"","Kris","Susie","Ralsei","Noelle"};
        b.Field("章节","第 "+chapter+" 章 · "+(n(15)!=0?"黑暗世界":"光明世界"));
        b.Field("持有金钱",n(10)+" D$ · "+n(offset-23)+" $");
        b.Field("光明世界 · LV",n(offset-24).ToString(),false);
        b.Field("光明世界 · HP",n(offset-22)+" / "+n(offset-21),n(15)==0);
        b.Field("队伍",String.Join(" · ",Enumerable.Range(7,3).Select(n).Where(i=>i>0&&i<party.Length).Select(i=>party[i])));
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
        Monsters(b,i=>number(offset+i));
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
            if(chapter>=4&&i<4)b.Add("暗影水晶","第 "+(i+1)+" 章","本存档记录",flag(1646+i)>0,"♦");
        }
        for(int j=7;j<=9;j++){
            int id=n(j);
            if(id<=0||id>=party.Length||(legacy&&id==4))continue;
            int pos=16+stride*id;
            string hp=n(pos)+" / "+n(pos+1);
            b.Field(party[id]+" · HP",hp,n(15)!=0);
            b.Add("队伍",party[id],"攻击 "+n(pos+2)+" · 防御 "+n(pos+3)+" · 魔法 "+n(pos+4),null,"♥",progress:hp);
        }
        string[] keys="空|手机|蛋|破碎蛋糕|残缺钥匙 A|门钥匙|残缺钥匙 B|残缺钥匙 C|Lancer|Rouxls Kaard|空磁盘|载入的磁盘|密钥生成器|暗影水晶|Starwalker|纯净水晶|奇怪的控制器|后台通行证|旅行票|Lancer Con|剪刀|黄色碎片|靴油|红色飞溅|Bromide R|花瓣羽毛|Perp Book|蓝线|列车计划|黄色钥匙|乐谱|攀爬爪|神秘钥匙|Bromide F".Split('|');
        string[] food="空|黑暗糖果|复活薄荷|光亮碎片|手册|破碎蛋糕|顶级蛋糕|旋转蛋糕|黑暗汉堡|Lancer 饼干|巨型沙拉|梅花三明治|红心甜甜圈|钻石巧克力|最爱三明治|Rouxls Roux|CD 贝果|人偶|Kris 茶|Noelle 茶|Ralsei 茶|Susie 茶|双黑汉堡|光明糖果|管家果汁|意面代码|Java 饼干|Tension Bit|Tension Gem|Tension Max|复活粉尘|Revive Brite|S Poison|狗狗钞票|电视晚餐|Pipis|Flat Soda|TV Slop|豪华自助餐|Deluxe Dinner|Punch Bowl|Flavigne|绿茶|橙汁".Split('|');
        Array.Resize(ref food,71);
        "Ancient Sweet|Rhapsotea|Scarlixir|Bitter Tear|Schadenbrot|Tree Cake|S Potion|Raw Moon|Phanta|Flowery Soda|Shika Cola".Split('|').CopyTo(food,60);
        string[] weapons="空|木剑|鬃毛斧|红围巾|Everybody Weapon|幽灵剑|勇气斧|恶魔刀|Trefoil|破布围巾|精致围巾|扭曲之剑|雪戒|荆棘指环|弹跳剑|应援围巾|机械剑|自动斧|纤维围巾|破布围巾 2|断剑|木偶围巾|冰冻指环|Saber10|毒斧|弹力围巾|黑色碎片".Split('|');
        string[] armor="空|琥珀卡|骰子手环|粉色缎带|白缎带|铁镣铐|鼠标币|Jevilstail|银卡|双缎带|发光腕带|锁子甲|B.Shot 领结|尖刺手环|银表|Tension Bow|人偶|暗金手环|天空斗篷|尖刺镣铐|磨损领结|Dealmaker|皇家别针|暗影斗篷|磁石|Ginger Guard|蓝缎带|Tenna 领带".Split('|');
        Array.Resize(ref weapons,55);Array.Resize(ref armor,55);
        "木剑 2|Thatchet|蓝鞋|Aqua Knife|花围巾|破损围巾|镀金玫瑰|Mistle WP".Split('|').CopyTo(weapons,30);
        "Jingle Blade|Scarf Mark|Justice Axe|Winglade|Absorb Ax".Split('|').CopyTo(weapons,50);
        "Monarch Rbn|True Tie|Dog Widow|红缎带|Netskie 帽|Seth Specs|黄帽|O Glove|绿围裙".Split('|').CopyTo(armor,30);
        "Waferguard|Mystic Band|Power Band|Princess Rbn|Gold Widow".Split('|').CopyTo(armor,50);
        Inventory(b,n,"武器",weapons,legacy?237:355,legacy?4:2,legacy?13:48,"⚔");
        Inventory(b,n,"防具",armor,legacy?238:356,legacy?4:2,legacy?13:48,"◇");
        Inventory(b,n,"关键物品",keys,legacy?236:330,legacy?4:2,13,"♦");
        Inventory(b,n,"背包",food,legacy?235:329,legacy?4:2,13,"▣");
        if(!legacy)Inventory(b,n,"仓库",food,451,1,72,"▣");
    }
}