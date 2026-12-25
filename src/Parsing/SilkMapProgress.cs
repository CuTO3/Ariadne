using System;
using System.Linq;
using System.Collections.Generic;

public sealed class SilkMapProgress {
    readonly Dictionary<string,bool> flags=new Dictionary<string,bool>(StringComparer.OrdinalIgnoreCase);
    readonly Dictionary<string,int> values=new Dictionary<string,int>(StringComparer.OrdinalIgnoreCase);
    readonly HashSet<string> visited=new HashSet<string>(StringComparer.OrdinalIgnoreCase);
    bool hasScenes,hasVisits;

    static System.Collections.IList List(Dictionary<string,object> data,string key){
        object value;
        return data!=null&&data.TryGetValue(key,out value)?value as System.Collections.IList:null;
    }
    readonly Dictionary<string,string> evidence=new Dictionary<string,string>();
    static bool Positive(Dictionary<string,object> row,string key){
        object value;
        return row.TryGetValue(key,out value)&&value is int&&(int)value>0;
    }
    void ReadInventory(Dictionary<string,object> player){
        foreach(string field in new[]{"Collectables","MementosDeposited","QuestCompletionData"}){
            object block;
            if(!player.TryGetValue(field,out block))continue;
            var list=List(block as Dictionary<string,object>,"savedData");
            if(list==null)continue;
            if(field=="Collectables")flags["hasInventory"]=true;
            foreach(var record in list.OfType<Dictionary<string,object>>()){
                object name,raw;
                if(!record.TryGetValue("Name",out name)||!record.TryGetValue("Data",out raw))continue;
                var row=raw as Dictionary<string,object>;
                if(row==null)continue;
                string id=name as string;
                if(field=="QuestCompletionData"){
                    if(id=="Soul Snare"&&new[]{"WasEverCompleted","IsCompleted"}.Any(k=>row.ContainsKey(k)&&true.Equals(row[k])))
                        flags["snareDelivered"]=true;
                    continue;
                }
                if(id!="Memento Garmond"&&id!="Snare Soul Churchkeeper"&&id!="Snare Soul Bell Hermit")continue;
                flags["inventory:"+id]=true;
                if(field=="MementosDeposited"){
                    if(row.ContainsKey("IsDeposited")&&true.Equals(row["IsDeposited"]))evidence[id]="纪念品已存放";
                }else if(Positive(row,"Amount")||Positive(row,"AmountWhileHidden"))evidence[id]="背包持有记录";
                else if(Positive(row,"IsSeenMask"))evidence[id]="物品已查看记录";
            }
        }
    }
    internal readonly string CurrentArea;
    public SilkMapProgress(Dictionary<string,object> save,Dictionary<string,object> player){
        object area;
        if(player!=null&&player.TryGetValue("currentArea",out area))CurrentArea=area as string;
        foreach(var pair in player)if(pair.Value is bool)flags[pair.Key]=(bool)pair.Value;
        ReadInventory(player);
        var rooms=List(player,"scenesVisited");
        if(rooms!=null){hasVisits=true;visited.UnionWith(rooms.OfType<string>());}
        var mushrooms=Enumerable.Range(1,7).Select(n=>"MushroomQuestFound"+n).ToList();
        if(mushrooms.All(flags.ContainsKey)&&mushrooms.Select(k=>flags[k]).Distinct().Count()==1)
            flags["MushroomSeries"]=flags[mushrooms[0]];
        object raw;
        if(!save.TryGetValue("sceneData",out raw))return;
        var scene=raw as Dictionary<string,object>;
        if(scene==null)return;
        foreach(string field in new[]{"persistentBools","persistentInts"}){
            if(!scene.TryGetValue(field,out raw))continue;
            var list=List(raw as Dictionary<string,object>,"serializedList");
            if(list==null)continue;
            if(field=="persistentBools")hasScenes=true;
            foreach(var row in list.OfType<Dictionary<string,object>>()){
                object room,id,value;
                if(!row.TryGetValue("SceneName",out room)||!row.TryGetValue("ID",out id)||!row.TryGetValue("Value",out value))continue;
                string key=room+"|"+id;
                if(value is bool)flags[key]=(bool)value;
                if(value is int)values[key]=(int)value;
            }
        }
    }

    public int Resolve(object[] point,string key,Dictionary<string,SilkChecklist.Item> items,out string reason){
        string type=(string)point[0],scene=(string)point[1];
        bool done;
        string icon=point.Length>7?point[7] as string:null;
        if(icon=="Mossberry"){
            string flag=scene=="Bone_05b"?"mosstownAspidBerryCollected":scene=="Bonegrave"?"bonegraveAspidBerryCollected":scene=="Bonetown"?"bonetownAspidBerryCollected":null;
            if(flag!=null&&flags.TryGetValue(flag,out done)){reason="苔莓采集记录 · "+flag;return done?2:1;}
        }
        bool soul=icon=="Snare Soul Churchkeeper"||icon=="Snare Soul Bell Hermit";
        if(soul||icon=="Memento Garmond"){
            if(soul&&flags.ContainsKey("snareDelivered")){reason="Soul Snare 任务已交付";return 2;}
            if(evidence.TryGetValue(icon,out reason))return 2;
            if(flags.ContainsKey("hasInventory")&&!flags.ContainsKey("inventory:"+icon)){
                reason="未记录该物品";return 1;
            }
        }
        SilkChecklist.Item item;
        reason=type=="gate"?"通行条件，不代表已经通过":type=="silkheart"?"对应首领击败记录":"存档标记";
        if(key!=null&&flags.TryGetValue(key,out done))return done?2:1;
        if(key!=null&&items.TryGetValue(key,out item))return item.Done?2:1;
        if(type=="bench"||type=="mapper"){
            reason=type=="bench"?"仅判断房间到访，不代表坐过长椅":"仅判断房间到访，不代表购买地图";
            if(hasVisits)return visited.Contains(scene)?4:5;
        }
        if(point.Length>8&&point[8]!=null&&hasScenes){
            string id=(string)point[8];
            reason="场景记录 · "+id;
            if(flags.TryGetValue(id,out done))return done?2:1;
            // Uncollected pickups have no persistent record until first collected.
            if(id.Contains("Collectable Item Pickup")||type=="mask"||type=="spool"||type=="bellway")return 1;
        }
        int value;
        if(point.Length>9&&point[9]!=null&&values.TryGetValue((string)point[9],out value)){
            reason="念珠容器记录 · "+value;
            if(value==2||value==-1)return value==2?2:1;
        }
        reason="缺少可确认的独立记录 · 右键可手动标记";
        return 3;
    }
}
