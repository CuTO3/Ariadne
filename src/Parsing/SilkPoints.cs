using System;
using System.Linq;
using System.Collections.Generic;
using Item=SilkChecklist.Item;

// https://hollowknight.wiki/w/Completion_(Silksong)
static class SilkPoints {
    const string Tools="Bone Necklace|Compass|Bell Bind|Rosary Magnet|Curve Claws|Straight Pin|Harpoon|Dead Mans Purse|Tri Pin|Mosscreep Tool 1|Flea Brew|Lifeblood Syringe|Dazzle Bind|Scuttlebrace|Cogwork Flier|Rosary Cannon|Revenge Crystal|Barbed Wire|Tack|Poison Pouch|Magnetite Dice|Quickbind|Thief Charm|White Ring|Sprintmaster|Weighted Anklet|Fractured Mask|Screw Attack|Flintstone|Wallcling|Spool Extender|Multibind|Musician Charm|Maggot Charm|Conch Drill|Longneedle|Sting Shard|Lava Charm|Thief Claw|Cogwork Saw|Shakra Ring|Lightning Rod|Reserve Bind|Wisp Lantern|Flea Charm|Brolly Spike|Pinstress Tool|WebShot|Quick Sling|Zap Imbuement|Pimpilo";
    public static void Add(List<Item> rows,Dictionary<string,object> d){
        Func<string,int> number=k=>d.ContainsKey(k)?Convert.ToInt32(d[k]):0;
        Action<string,string,string,bool> point=(group,name,key,done)=>{
            rows.RemoveAll(i=>i.Key==key);
            rows.Add(new Item{Counts=true,Group=group,Name=name,Key=key,Done=done});
        };
        foreach(var k in "hasDash hasNeedolin hasWalljump hasHarpoonDash hasSuperJump hasChargeSlash HasBoundCrestUpgrader CompletedRedMemory hasNeedleThrow hasThreadSphere hasParry hasSilkBomb hasSilkCharge hasSilkBossNeedle".Split(' ')){
            var item=rows.FirstOrDefault(i=>i.Key==k);
            string name=item!=null?item.Name:k=="CompletedRedMemory"?"永绽花":k=="HasBoundCrestUpgrader"?"灵丝之歌":"苍白之爪";
            point("hasNeedleThrow hasThreadSphere hasParry hasSilkBomb hasSilkCharge hasSilkBossNeedle".Split(' ').Contains(k)?"丝技":"能力与物品",name,k,number(k)>0);
        }
        Action<string,string,int,int> levels=(key,name,start,count)=>{
            for(int i=1;i<=count;i++)point("强化",name+" · "+i,key+" ≥ "+(start+i),number(key)>=start+i);
        };
        levels("silkMax","丝轴（每 2 片）",9,9);
        levels("maxHealthBase","面具（每 4 片）",5,5);
        levels("silkRegenMax","丝心",0,3);
        levels("nailUpgrades","骨针",0,4);
        levels("ToolPouchUpgrades","工具袋",0,4);
        levels("ToolKitUpgrades","制作套件",0,4);
        const string extra="悲恸之海 · 7%";
        var tools=new HashSet<string>(rows.Where(i=>i.Done&&i.Key.StartsWith("Tools · ")).Select(i=>i.Key.Split('·')[1].Trim()));
        foreach(var tool in (Tools+"|Treasure Tracker|Dustpilo|Salt Satchel|Linecaster|Deep Pearl").Split('|')){
            bool done=(tool=="Dead Mans Purse"&&tools.Contains("Shell Satchel"))||tools.Contains(tool)||tools.Contains(tool+" Upgraded")||
                (tool=="WebShot"&&tools.Any(t=>t.StartsWith("WebShot ")))||
                (tool=="Lifeblood Syringe"&&tools.Contains("Extractor"));
            point(Tools.Split('|').Contains(tool)?"工具收集":extra,tool,"Tools · "+tool+" · IsUnlocked",done);
        }
        foreach(var crest in "Reaper Wanderer Warrior Witch Toolmaster Spell Seafarer Seafarer_v2".Split(' ')){
            string key="ToolEquips · "+crest+" · IsUnlocked";
            var row=rows.FirstOrDefault(i=>i.Key==key);
            point(crest.StartsWith("Seafarer")?extra:"纹章",row==null?crest:row.Name,key,
                (row!=null&&row.Done)||(crest=="Seafarer_v2"&&number("upgradedSeafarerCrest")>0));
        }
    }
}
