using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;

public static class SilkChecklist {
    public class Item {
        public System.Windows.Media.ImageSource Icon {get{return HKIcon!=null?HallownestIcons.Load(HKIcon):Journal==0?SilkArt.Icon(this):JournalData.Icon(Index);}}
        internal string HKIcon;
        internal bool Grub;
        internal int Points;
        public int Journal,Index;
        public bool Unseen;
        internal int CurrentCount,TargetCount;
        public string UnavailableReason {get;set;}
        public bool Unavailable {get{return UnavailableReason!=null;}}
        internal string TrackerState {get{return Journal==4?State:Unavailable?"0/0":TargetCount>0?CurrentCount+"/"+TargetCount:Bait??State;}}
        public string Badge {get{
            if(Journal==4)return State;
            if(Unavailable)return "0/0";
            if(TargetCount>0)return CurrentCount+" / "+TargetCount;
            if(Hunter&&!Done&&State.StartsWith("还需 "))return State;
            return Done?"✓":"";
        }}
        public string OverviewTip {get{
            string place=String.IsNullOrEmpty(Area)?Group:AreaLabel;
            return Name+"  ·  "+State+(String.IsNullOrEmpty(place)?"":"\n"+place);
        }}
        public bool Fishing {get{return Journal==4;}}
        public bool Hunter {get{return Journal==3;}}
        public System.Windows.Media.ImageSource Ring {get{return Hunter?JournalData.Ring:null;}}
        public string NoteEnglish,NoteChinese;
        public string English,Description,Original;
        public string Area {get;set;}
        public string Bait {get;set;}
        public string AreaLabel {get{return Bait==null?Area:Area+"  ·  "+Bait;}}
        public string BaitHint {get{
            switch(Bait){
                case "投线器饵":return "投线器饵（普通饵） · 获得投线器时自带";
                case "熔岩饵":return "熔岩饵 · 交付 22 种后领取，在熔岩中使用";
                case "蓝血饵":return "蓝血饵 · 交付 36 种后领取钥匙，在庄园卧室取得";
                case "投线器饵 / 熔岩饵":return "普通水域用投线器饵，熔岩中用熔岩饵";
                default:return Bait;
            }
        }}
        internal string EnemyId,AllRooms;
        internal bool ThirdAct;
        public string Rooms {get;set;}
        public int Location=-1;
        public List<Item> Children {get;set;}
        public bool Branch {get{return Children!=null;}}
        public string GroupSummary {get;set;}
        public string LocationHint {get{return Location>=0?"定位 ↗":"";}}
        public bool Counts {get;set;}
        public string Group {get;set;}
        public string Name {get;set;}
        public string Key {get;set;}
        public bool Done {get;set;}
        public string Mark {get{return Journal==4?"":Unavailable?"—":Done?"✓":"○";}}
        public System.Windows.Media.Brush StateInk {get{return Appearance.Ink(Tint);}}
        public string Tint {get{return Done?"#13765C":"#65748A";}}
        public string State {get{return Unavailable?"本档不可收集 · 0/0":GroupSummary??(Done?"已达成":"未达成");}}
    }
    static readonly Dictionary<string,string> labels=new Dictionary<string,string>{
        {"PinCocoon","茧标记"},{"PinSpa","温泉标记"},{"PinFleaPeaklands","山峰地区跳蚤标记"},
        {"PinFleaBlastedlands","荒芜地区跳蚤标记"},{"FleaFestival","跳蚤节"},{"Mr Mushroom","蘑菇先生"},
        {"Cloakless","无披风形态"},{"Cursed","诅咒形态"},{"WardKey","病区钥匙"},
        {"CoralBridgeGuard1","珊瑚桥守卫 1"},{"CoralBridgeGuard2","珊瑚桥守卫 2"},
        {"GreyWarrior","灰色战士"},{"MementoSprintmaster","冲刺大师纪念品"},
        {"hasDash","冲刺"},{"hasWalljump","蹬墙跳"},{"hasDoubleJump","二段跳"},{"hasSuperJump","超级跳"},
        {"hasBrolly","滑翔"},{"hasNeedolin","针琴"},{"hasChargeSlash","蓄力斩"},{"hasHarpoonDash","钩爪"},
        {"hasQuill","羽毛笔"},{"hasJournal","猎人日志"},{"hasParry","格挡"},{"hasNeedleThrow","投针"},
        {"hasSilkBomb","丝爆弹"},{"hasThreadSphere","丝线风暴"},{"hasSilkCharge","蓄力丝技"},
        {"defeatedMossMother","苔藓之母"},{"defeatedBellBeast","钟道兽"},{"defeatedLace1","蕾丝 · 初战"},
        {"defeatedLastJudge","最后审判者"},{"defeatedCogworkDancers","机枢舞者"},{"defeatedPhantom","幻影"},
        {"defeatedTrobbio","特罗比奥"},{"defeatedTormentedTrobbio","苦痛的特罗比奥"},{"defeatedSeth","赛斯"},
        {"MossGrotto","苔藓石窟"},{"Greymoor","灰沼"},{"DeepDocks","深坞"},{"Bellhart","钟心镇"},
        {"Shellwood","甲壳林"},{"Slab","石牢"},{"Abyss","深渊"},{"Citadel","圣堡"},{"Cradle","摇篮"},
        {"Cogwork","机枢核心"},{"Belltown","钟心镇"},{"Docks","深坞"},{"BoneBottom","骸底镇"},
        {"Hunter","猎人"},{"Reaper","收割者"},{"Wanderer","流浪者"},{"Witch","女巫"},{"Warrior","战士"}
    };
    static string Label(string name){
        string translated;
        return labels.TryGetValue(name,out translated)?translated:Regex.Replace(name,@"(?<=[a-z])(?=[A-Z])"," ");
    }
    public class Report {
        public string Completion;
        internal Hallownest World;
        public SilkMapProgress Map;
        public List<Item> Items;
    }
    public static Report Read(Game slot,string root){
        var save=ProgressInfo.SilkData(slot,root);
        var data=save["playerData"] as Dictionary<string,object>;
        if(data==null)throw new FormatException("缺少 playerData");
        var items=new List<Item>();
        foreach(var pair in data){
            if(!(pair.Value is bool))continue;
            string key=pair.Key,group=null,name=key;
            if(key.StartsWith("visited")){group="区域探索";name=key.Substring(7);}
            else if(key.StartsWith("Has")&&key.EndsWith("Map")){group="区域地图";name=key.Substring(3,key.Length-6);}
            else if(key=="uncagedGiantFlea"){group="跳蚤救援";name="巨型跳蚤";}
            else if(key.StartsWith("SavedFlea_")){group="跳蚤救援";name=key.Substring(10);}
            else if(key.StartsWith("defeated",StringComparison.OrdinalIgnoreCase)){group="战斗记录";if(!labels.ContainsKey(key))name=key.Substring(8);}
            else if(key.StartsWith("Unlocked")&&(key.EndsWith("Station")||key.EndsWith("Tube"))){
                bool station=key.EndsWith("Station");group=station?"钟道站":"管道";
                name=key.Substring(8,key.Length-8-(station?7:4));
            }else if(key.StartsWith("hasPin")||key.StartsWith("hasMarker")){group="地图标记";name=key.Substring(3);}
            else if(key.StartsWith("Collected",StringComparison.OrdinalIgnoreCase)){group="收集记录";name=key.Substring(9);}
            else if(labels.ContainsKey(key))group="能力与装备";
            if(key=="CollectedDockDemoKey"||key.StartsWith("hasMarker_")||key=="Cloakless")group="其他标记";
            if(group!=null)items.Add(new Item{Group=group,Name=Label(name),Key=key,Done=(bool)pair.Value});
        }
        AddRecords(items,data,"Tools","工具","IsUnlocked");
        AddRecords(items,data,"ToolEquips","纹章与形态","IsUnlocked");
        AddRecords(items,data,"QuestCompletionData","任务记录","IsCompleted");
        SilkPoints.Add(items,data);
        JournalData.Add(items,data);
        return new Report{
            Map=new SilkMapProgress(save,data),
            Completion=ProgressInfo.SilkCompletion(data),
            Items=items.OrderBy(i=>i.Group).ThenBy(i=>i.Name).ToList()
        };
    }
    static void AddRecords(List<Item> items,Dictionary<string,object> data,string field,string group,string flag){
        object value;
        if(!data.TryGetValue(field,out value))return;
        var block=value as Dictionary<string,object>;
        if(block==null||!block.TryGetValue("savedData",out value))return;
        var records=value as System.Collections.IList;
        if(records==null)return;
        foreach(var row in records.OfType<Dictionary<string,object>>()){
            object name,record,state;
            if(!row.TryGetValue("Name",out name)||name==null||!row.TryGetValue("Data",out record))continue;
            var flags=record as Dictionary<string,object>;
            if(flags==null||!flags.TryGetValue(flag,out state)||!(state is bool))continue;
            items.Add(new Item{Group=group,Name=Label(name.ToString()),Key=field+" · "+name+" · "+flag,Done=(bool)state});
        }
    }
}
