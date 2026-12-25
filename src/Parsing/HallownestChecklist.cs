using System;
using System.Collections.Generic;
using System.Linq;
using System.IO;
using Item=SilkChecklist.Item;

internal sealed class HallownestChecklist {
    readonly Hallownest world;
    readonly List<Item> rows=new List<Item>();
    readonly HashSet<string> active=new HashSet<string>();
    static IEnumerable<string[]> Table(string name){
        using(var reader=new StreamReader(typeof(Hallownest).Assembly.GetManifestResourceStream(name))){
            string line;
            while((line=reader.ReadLine())!=null)yield return line.Split('\t');
        }
    }
    bool Flag(string key){return world.Get(key)=="True";}
    int Num(string key){int n;return int.TryParse(world.Get(key),out n)?n:0;}
    HallownestChecklist(Hallownest save){
        world=save;
        object data,list;
        if(!world.Data.TryGetValue("sceneData",out data))return;
        var scenes=data as Dictionary<string,object>;
        if(scenes==null||!scenes.TryGetValue("persistentBoolItems",out list)||!(list is System.Collections.IList))return;
        foreach(var record in ((System.Collections.IList)list).OfType<Dictionary<string,object>>()){
            object scene,key,value;
            if(record.TryGetValue("sceneName",out scene)&&record.TryGetValue("id",out key)&&record.TryGetValue("activated",out value)&&true.Equals(value))
                active.Add(scene+"|"+key);
        }
    }
    internal static SilkChecklist.Report Read(string path){
        var save=new Hallownest(path);
        var book=new HallownestChecklist(save);
        book.Completion();book.Collectibles();book.Grubs();book.Journal();book.LinkBosses();
        return new SilkChecklist.Report{Items=book.rows,World=save,Completion=ProgressInfo.SilkCompletion(save.Player)};
    }
    Item Add(string group,string title,string key,bool done,string scene="",int points=0,string icon=""){
        var site=scene.Contains("·")?scene.Split('·').Select(s=>world.Find(s.Trim())).FirstOrDefault(x=>x!=null):world.Find(scene);
        if(icon==""&&!groupIcons.TryGetValue(group,out icon))icon=key.All(c=>char.IsLetterOrDigit(c)||c=='_')?key:"";
        var row=new Item{Group=group,Name=title,Key=key,Done=done,Rooms=scene,HKIcon=icon,Counts=points>0,Points=points,
            Area=site==null?null:site.Region,English=site==null?null:Hallownest.AreaNames[site.Area],Location=site==null?-1:Hallownest.Sites.IndexOf(site)};
        rows.Add(row);return row;
    }
    static readonly Dictionary<string,string> bossIcons=new Dictionary<string,string>{
        {"falseKnightDefeated","FalseKnight"},{"hornet1Defeated","Hornet"},{"defeatedDungDefender","DungDefender"},
        {"mageLordDefeated","MageLord"},{"defeatedMantisLords","MantisLord"},{"killedMimicSpider","MimicSpider"},
        {"killedInfectedKnight","InfectedKnight"},{"collectorDefeated","JarCollector"},{"defeatedMegaJelly","MegaJellyfish"},
        {"hornetOutskirtsDefeated","Hornet"},{"killedTraitorLord","TraitorLord"},{"killedBlackKnight","BlackKnight"},
        {"killedHiveKnight","HiveKnight"},{"killedGrimm","Grimm"},{"grimmChildLevel","NightmareGrimm"},
        {"Crossroads_04 · Battle Scene","BigFly"},{"Crossroads_09 · Battle Scene","Mawlek"},
        {"aladarSlugDefeated","GhostAladar"},{"xeroDefeated","GhostXero"},{"mumCaterpillarDefeated","GhostMarmu"},
        {"elderHuDefeated","GhostHu"},{"galienDefeated","GhostGalien"},{"noEyesDefeated","GhostNoEyes"},{"markothDefeated","GhostMarkoth"}
    };
    static readonly Dictionary<string,string> groupIcons=new Dictionary<string,string>{
        {"愚人斗兽场","colosseum"},{"鹿角站","station"},{"地图","map"},{"低语之根","root"},{"灵魂容器","vessel"},
        {"苍白矿石","ore"},{"护符槽","notch"},{"容器碎片","vesselFragments"},{"神居","hasGodfinder"}
    };
    void LinkBosses(){
        var journal=rows.Where(r=>r.Hunter).ToDictionary(r=>r.Key);
        foreach(var row in rows.Where(r=>!r.Hunter)){
            string id;
            if(!bossIcons.TryGetValue(row.Key,out id))continue;
            var entry=journal[id];row.HKIcon=id;row.English=entry.English;
            string scene=row.Key=="hornet1Defeated"?"Fungus1_04":row.Key=="hornetOutskirtsDefeated"?"Deepnest_East_Hornet":
                entry.Rooms.Split('·')[0].Trim();
            var site=world.Find(scene);
            if(site==null)continue;
            row.Rooms=scene;row.Location=Hallownest.Sites.IndexOf(site);row.Area=site.Region;
        }
    }
    void Grubs(){
        int i=0;
        foreach(var site in Hallownest.Sites.Where(s=>s.Type=="grub")){
            var row=Add("幼虫救援","幼虫 "+(++i).ToString("00")+(site.Id=="Ruins2_11"?" · 爱之塔（3 只）":""),site.Id,world.Rescued.Contains(site.Id),site.Id,0,"grub");
            row.Location=Hallownest.Sites.IndexOf(site);
            row.Grub=true;row.Area=site.Region+" · "+site.Id;row.GroupSummary=row.Done?"已有救援记录":"未救援";
        }
    }
    void Flags(string group,string keys,string titles,int points){
        var names=titles.Split(' ');int i=0;
        foreach(var key in keys.Split(' '))Add(group,names[i++],key,group=="战士之梦"?Num(key)>=2:Flag(key),"",points);
    }
    void Completion(){
        Flags("首领","falseKnightDefeated hornet1Defeated defeatedDungDefender mageLordDefeated defeatedMantisLords killedMimicSpider killedInfectedKnight collectorDefeated defeatedMegaJelly hornetOutskirtsDefeated killedTraitorLord killedBlackKnight killedHiveKnight killedGrimm",
            "假骑士 大黄蜂·守护者 粪虫防御者 灵魂大师 螳螂领主 诺斯克 残破容器 收藏家 乌姆 大黄蜂·哨兵 叛徒领主 守望者骑士 蜂巢骑士 剧团团长格林",1);
        Add("首领","格鲁兹之母","Crossroads_04 · Battle Scene",active.Contains("Crossroads_04|Battle Scene"),"Crossroads_04",1);
        Add("首领","躁郁的毛里克","Crossroads_09 · Battle Scene",active.Contains("Crossroads_09|Battle Scene"),"Crossroads_09",1);
        Add("首领","梦魇之王或放逐剧团","grimmChildLevel",Num("grimmChildLevel")>=4||Flag("destroyedNightmareLantern"),"",1);
        int id=0;
        foreach(var text in Table("HallownestCharms")){
            string key="gotCharm_"+(++id);
            bool done=id==36?Flag("gotQueenFragment")&&Flag("gotKingFragment"):Flag(key);
            bool heart=id==36&&Num("royalCharmState")==4,melody=id==40&&Flag("destroyedNightmareLantern");
            var item=Add("护符",heart?"虚空之心":melody?"无忧旋律":text[0],key,done,"",1,key);
            if(id>=23&&id<=25&&Flag(new[]{"fragileHealth_unbreakable","fragileGreed_unbreakable","fragileStrength_unbreakable"}[id-23])){
                item.HKIcon="gotCharm_"+(id+18);item.Name=item.Name.Replace("易碎","坚固");
            }
            if(id==40)item.HKIcon="gotCharm_"+(melody?48:43+Math.Min(4,Math.Max(1,Num("grimmChildLevel"))));
            item.English=heart?"Void Heart":melody?"Carefree Melody":item.Name.StartsWith("坚固")?text[1].Replace("Fragile","Unbreakable"):text[1];
        }
        Flags("能力","hasDash hasWalljump hasSuperDash hasDoubleJump hasAcidArmour hasKingsBrand hasShadowDash",
            "蛾翼披风 螳螂爪 水晶之心 帝王之翼 伊斯玛的眼泪 王者之印 暗影披风",2);
        Flags("骨钉技艺","hasDashSlash hasUpwardSlash hasCyclone","冲刺劈砍 强力劈砍 旋风劈砍",1);
        Flags("梦之钉","hasDreamNail dreamNailUpgraded mothDeparted","梦之钉 觉醒的梦之钉 先知的遗言",1);
        Flags("战士之梦","aladarSlugDefeated xeroDefeated mumCaterpillarDefeated elderHuDefeated galienDefeated noEyesDefeated markothDefeated",
            "戈布 泽若 马尔穆 胡长老 加利安 无眼 马科斯",1);
        Flags("守梦者","lurienDefeated monomonDefeated hegemolDefeated","守望者卢瑞恩 教师莫诺蒙 野兽赫拉",1);
        Flags("愚人斗兽场","colosseumBronzeCompleted colosseumSilverCompleted colosseumGoldCompleted","勇士的试炼 征服者的试炼 愚人的试炼",1);
        string[] spells={"复仇之魂","暗影之魂","荒芜俯冲","黑暗降临","嚎叫幽灵","深渊尖啸"};
        for(int i=0;i<6;i++){
            string key=new[]{"fireballLevel","quakeLevel","screamLevel"}[i/2];
            Add("法术",spells[i],key+" ≥ "+(i%2+1),Num(key)>i%2,"",1,"spell"+i);
        }
        for(int i=1;i<=4;i++){
            Add("骨钉强化",new[]{"锋利的骨钉","开刃的骨钉","螺旋骨钉","纯粹骨钉"}[i-1],"nailSmithUpgrades ≥ "+i,Num("nailSmithUpgrades")>=i,"",1,"nail"+i);
            Add("面具","额外面具 "+i,"maxHealthBase ≥ "+(5+i),Num("maxHealthBase")>=5+i,"",1);
            if(i<=3)Add("灵魂容器","灵魂容器 "+i,"MPReserveMax ≥ "+(33*i),Num("MPReserveMax")>=33*i,"",1);
        }
        Add("神居","神明调谐器","hasGodfinder",Flag("hasGodfinder"),"",1);
        for(int i=1;i<=5;i++){
            string key="bossDoorStateTier"+i;object state,completed;
            var door=world.Player.TryGetValue(key,out state)?state as Dictionary<string,object>:null;
            Add("神居",new[]{"大师万神殿","艺术家万神殿","贤者万神殿","骑士万神殿","圣巢万神殿"}[i-1],key+".completed",
                door!=null&&door.TryGetValue("completed",out completed)&&true.Equals(completed),"GG_Atrium",i==5?0:1);
        }
    }
    void Collectibles(){
        Flags("面具碎片","slyShellFrag1 slyShellFrag2 slyShellFrag3 slyShellFrag4 dreamReward7","斯莱·Ⅰ 斯莱·Ⅱ 斯莱·Ⅲ 斯莱·Ⅳ 先知·1500精华",0);
        Flags("容器碎片","slyVesselFrag1 slyVesselFrag2 dreamReward5 vesselFragStagNest","斯莱·Ⅰ 斯莱·Ⅱ 先知·900精华 鹿角虫巢穴",0);
        Flags("护符槽","notchShroomOgres salubraNotch1 salubraNotch2 salubraNotch3 salubraNotch4 colosseumBronzeCompleted notchFogCanyon gotGrimmNotch",
            "真菌荒地 萨鲁巴·Ⅰ 萨鲁巴·Ⅱ 萨鲁巴·Ⅲ 萨鲁巴·Ⅳ 勇士的试炼 雾之峡谷 格林剧团",0);
        Flags("地图","mapCrossroads mapGreenpath mapFogCanyon mapRoyalGardens mapFungalWastes mapCity mapWaterways mapMines mapDeepnest mapCliffs mapOutskirts mapRestingGrounds mapAbyss",
            "遗忘十字路 苍绿之径 雾之峡谷 王后花园 真菌荒地 泪水之城 皇家水道 水晶山峰 深邃巢穴 呼啸悬崖 王国边缘 安息之地 古老盆地",0);
        Flags("地图标记","hasQuill hasPinBench hasPinShop hasPinCocoon hasPinSpa hasPinStag hasPinGhost hasPinDreamPlant hasPinTram hasMarker_r hasMarker_b hasMarker_y hasMarker_w hasPinGuardian hasPinBlackEgg hasPinGrub",
            "羽毛笔 长椅 商店 生命茧 温泉 鹿角站 战士之梦 低语之根 电车 红色标记 蓝色标记 黄色标记 白色标记 守梦者 黑卵圣殿 收藏家的地图",0);
        Flags("鹿角站","openedTownBuilding openedCrossroads openedGreenpath openedFungalWastes openedRuins1 openedRestingGrounds openedRuins2 openedRoyalGardens openedDeepnest openedHiddenStation openedStagNest",
            "德特茅斯 遗忘十字路 苍绿之径 王后驿站 城市仓库 安息之地 国王驿站 王后花园 遥远的村庄 隐藏鹿角站 鹿角虫巢穴",0);
        Flags("关键道具","hasLantern slySimpleKey gotLurkerKey hasTramPass gotQueenFragment gotKingFragment hasDreamGate hasJournal hasHuntersMark",
            "光蝇灯笼 简单钥匙·斯莱 简单钥匙·苍白潜伏者 电车通行证 白色碎片·王后 白色碎片·国王 梦之门 猎人日志 猎人印记",0);
        Flags("坚固护符","fragileGreed_unbreakable fragileHealth_unbreakable fragileStrength_unbreakable","坚固贪婪 坚固心脏 坚固力量",0);
        Add("关键道具","店主的钥匙","hasSlykey / gaveSlykey",Flag("hasSlykey")||Flag("gaveSlykey"));
        Add("关键道具","华丽的钥匙","hasWhiteKey / usedWhiteKey",Flag("hasWhiteKey")||Flag("usedWhiteKey"));
        Add("关键道具","爱之钥","hasLoveKey / openedLoveDoor",Flag("hasLoveKey")||Flag("openedLoveDoor"));
        Add("苍白矿石","先知·300精华","dreamReward3",Flag("dreamReward3"));
        var labels=new Dictionary<string,string>{
            {"maskShards","面具碎片"},{"vesselFragments","容器碎片"},{"items","城市纹章"},{"whisperingRoots","低语之根"},
            {"relicsWanderersJournal","漫游者日记"},{"relicsHallownestSeal","圣巢印章"},{"relicsKingsIdol","国王雕像"},
            {"relicsArcaneEgg","神秘蛋"},{"rancidEggs","腐臭蛋"}};
        foreach(var f in Table("HallownestPickups")){
            string title=f[0]=="essentialsCollectibles"?(f[1].StartsWith("simpleKey")?"简单钥匙":"苍白矿石"):labels[f[0]];
            string group=title=="城市纹章"||title=="简单钥匙"?"关键道具":title;
            bool reward=f[2]=="",tuk=f[1]=="rancidEgg21"&&Num("permadeathMode")==0;
            string key=reward?f[3]:tuk?"tukDungEgg":f[2]+"|"+f[3];
            string location=reward?(key=="slyRancidEgg"?"斯莱":"先知"):tuk?"吐克":f[2];
            Add(group,title+" · "+location,key,reward||tuk?Flag(key):active.Contains(key),f[2],0,f[0].StartsWith("relics")||f[0]=="rancidEggs"?f[0]:"");
        }
    }
    void Journal(){
        var notes=new Dictionary<string,string[]>();
        try{
            var path=Path.Combine(HallownestIcons.Cache,"notes.tsv");
            if(File.Exists(path))foreach(string line in File.ReadLines(path)){
                var parts=line.Split('\t');if(parts.Length==5)notes[parts[0]]=parts;
            }
        }catch(IOException){}catch(UnauthorizedAccessException){}
        int index=0;
        foreach(var f in Table("HallownestJournal")){
            string key=f[0];
            bool seen=key=="ShadeJournal"||Flag("killed"+key)||(key=="HunterMark"&&Flag("hasHuntersMark"));
            int remaining;
            bool counted=int.TryParse(world.Get("kills"+key),out remaining);
            bool done=seen&&(key=="ShadeJournal"||key=="HunterMark"||(counted&&remaining<=0));
            string scenes=f.Length>6?f[6]:"";
            var areas=scenes.Split('·').Select(s=>world.Find(s.Trim())).Where(s=>s!=null).Select(s=>s.Region).Distinct().ToArray();
            var row=Add(index++>=146?"额外条目":areas.Length==1?areas[0]:areas.Length>1?"多个区域":"其他记录",f[2],key,done,scenes,0,key);
            if(key.StartsWith("VoidIdol_"))row.Name+=" · "+key.Substring(key.Length-1);
            row.Journal=3;row.Unseen=!seen;row.English=f[3];row.Area=areas.Length==0?row.English:string.Join("、",areas);
            row.GroupSummary=!seen?"未见过":done?"已完成":counted?"还需 "+remaining:"已发现";
            if(counted&&f.Length>7){
                row.TargetCount=Math.Max(int.Parse(f[7]),remaining);
                row.CurrentCount=done?row.TargetCount:Math.Max(0,row.TargetCount-remaining);
                row.GroupSummary=row.CurrentCount+"/"+row.TargetCount;
            }
            if(!done&&Flag("zoteDead")&&(key=="Zote"||key=="GreyPrince"||key.StartsWith("Zoteling"))){
                row.UnavailableReason="左特已死亡，本档无法再触发相应战斗。";row.Unseen=false;
            }
            string[] text;
            if(notes.TryGetValue(key,out text)){
                row.Description=text[1];row.Original=text[2];row.NoteChinese=text[3];row.NoteEnglish=text[4];
            }else row.Description="记录字段　killed"+key+" / kills"+key;
        }
    }
}
