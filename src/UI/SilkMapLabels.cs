using System;
using System.Collections.Generic;
using System.Linq;

// Layout in canvas DIPs, never stored in the save or the atlas. A named area uses
// one room as its anchor, NOT a blanket assignment of every room with that prefix.
internal sealed class SilkMapLabels {
    internal const double DetailScale=38;
    static readonly string[] anchors={
        "蚀阶 Coral_11","雪灵山 Peak_06","壳木林 Shellwood_02","灰沼 Greymoor_12",
        "深坞 Bellshrine_05","远野 Bone_East_09","腐汁泽 Shadow_11","深渊 Abyss_05",
        "圣歌盟地 Song_11","圣堡工厂 Under_12","髓骨洞窟 Bone_10","纺络湾 Bay_06",
        "罪石牢狱 Slab_03","低语书库 Library_08","罪途 Dust_Chef","摇篮圣所 Cradle_03",
        "织巢 Weave_02","卡拉卡沙川 Coral_41","机枢核心 Cog_Bench","腐殖渠 Aqueduct_02",
        "翠庭 Clover_18","高庭 Hang_16","忆廊 Arborium_08","白愈厅 Ward_01",
        "沙噬虫道 Crawl_02","苔藓洞穴 Tut_03","火灵竹丛 Wisp_04","苍湖 Aqueduct_05",
        "迷瘴 Dust_Maze_01","远野边际 Sprintmaster_Cave","苔栖乡 Mosstown_01",
        "钟心镇 Belltown","骸底镇 Bonetown","甲壳墓 Shellgrave","中途酒馆 Halfway_01",
        "废鸣管风琴 Organ_01","无名镇 Abandoned_Town"
    };
    // Descriptions for exact, unambiguous scene IDs, not official room titles.
    // Keep the original searchable ID visible, including any directional suffix.
    static readonly Dictionary<string,string> descriptions=new Dictionary<string,string>{
        {"Bay_Shop","商店"},{"Bay_Island_Lab","实验室"},{"Bay_Island_Tavern_Interior","酒馆内厅"},
        {"Bay_Mansion_Interior","宅邸内厅"},{"Bay_Mansion_Basement","宅邸地下室"},{"Bay_Raft","木筏"},
        {"Belltown_Room_pinsmith","针匠铺"},{"Belltown_basement","钟心镇地下室"},
        {"Cog_Bench","长椅"},{"Room_Diving_Bell","潜水钟"},{"Room_Diving_Bell_Abyss","深渊潜水钟"},
        {"Room_Forge","锻造室"},{"Dust_Maze_crossing","迷瘴路口"},{"Dust_Maze_Last_Hall","迷瘴末厅"},
        {"Ant_Merchant","商人"},{"Bonegrave_Gate","墓地大门"},{"Coral_Judge_Arena","审判场"},
        {"Bone_East_Weavehome_Basement","织巢地下室"},{"Bay_Island_Basement","岛屿地下室"}
    };
    internal static string Describe(string id){
        string description;
        return descriptions.TryGetValue(id,out description)?description+" · "+id:id;
    }
    // Existing island captions sit over water, in 3840 x 2544 atlas pixels.
    static readonly string[] islands={"悲恸之海","蓝岛","堡垒","旗舰","海藻林","石柱岛","酒馆","双子岛","巨蚌","礁区","宅邸"};
    static readonly int[,] pixels={{3180,102},{3463,178},{3459,625},{3458,1110},{3095,1692},
        {3003,208},{3005,479},{2998,696},{3005,927},{3012,1212},{3005,1403}};
    internal struct Box {
        internal readonly double X,Y,W,H;
        internal Box(double x,double y,double w,double h){X=x;Y=y;W=w;H=h;}
        internal bool Meets(Box b){return X<b.X+b.W+2&&X+W+2>b.X&&Y<b.Y+b.H+2&&Y+H+2>b.Y;}
    }
    readonly List<Box> taken=new List<Box>();
    readonly double scale;
    readonly Predicate<string> visible;
    readonly Func<string,double[]> fixedAnchor;
    internal SilkMapLabels(double scale,Predicate<string> visible=null,Func<string,double[]> fixedAnchor=null){
        this.scale=scale;this.visible=visible;this.fixedAnchor=fixedAnchor;
    }
    internal void Reserve(double x,double y,double w,double h){taken.Add(new Box(x,y,w,h));}
    static IEnumerable<Box> Slots(Box at,double gap,int limit,bool area){
        yield return at;
        if(gap==0)yield break;
        for(int i=1;i<=limit;i++){
            double d=gap*i;
            yield return new Box(at.X,at.Y-d,0,0);
            yield return new Box(at.X,at.Y+d,0,0);
            if(!area)yield break;
            foreach(int side in new[]{-1,1}){
                yield return new Box(at.X+d*side,at.Y,0,0);
                yield return new Box(at.X+d*side*.7,at.Y-d*.7,0,0);
                yield return new Box(at.X+d*side*.7,at.Y+d*.7,0,0);
            }
        }
    }
    // Measure and paint callbacks keep the same layout testable without WPF.
    internal void Place(object[] bounds,object[] ids,bool areas,bool rooms,int selected,
        Func<string,bool,Box> measure,Action<string,bool,Box,Box> paint){
        bool detail=rooms&&scale>=DetailScale;
        if(!areas&&!detail)return;
        var positions=new Dictionary<string,Box>(StringComparer.OrdinalIgnoreCase);
        for(int i=0;i<ids.Length;i++){
            var id=(string)ids[i];
            if(visible!=null&&!visible(id))continue;
            var anchor=fixedAnchor==null?null:fixedAnchor(id);
            if(anchor!=null){
                // Explicit terrain anchors stay put; omit rather than shift on collision.
                positions[id]=new Box(anchor[0]*scale/48,anchor[1]*scale/48,0,0);
                continue;
            }
            var b=(object[])bounds[i];
            double w=Convert.ToDouble(b[2]),h=Convert.ToDouble(b[3]);
            positions[(string)ids[i]]=new Box((Convert.ToDouble(b[0])+418+w/2)*scale,
                (88-Convert.ToDouble(b[1])-h/2)*scale,w*scale,h*scale);
        }
        Action<string,bool,Box> place=(name,area,at)=>{
            var size=measure(name,area);
            // At overview scale the dense point cloud leaves little room over
            // central areas. Try nearby clear space and connect displaced captions.
            double gap=area?Math.Min(scale,8):Math.Min(at.H/2,size.H+4);
            int limit=area?(int)Math.Ceiling(Math.Min(48,scale*5)/gap):1;
            foreach(var origin in Slots(at,gap,limit,area)){
                var box=new Box(origin.X-size.W/2,origin.Y-size.H/2,size.W,size.H);
                if(box.X<0||box.Y<0||box.X+box.W>80*scale||box.Y+box.H>53*scale||taken.Any(box.Meets))continue;
                taken.Add(box);paint(name,area,box,at);break;
            }
        };
        var shownBounds=new HashSet<Box>();
        if(detail&&selected>=0&&selected<ids.Length&&positions.ContainsKey((string)ids[selected])){
            string id=(string)ids[selected];
            shownBounds.Add(positions[id]);
            place(Describe(id),false,positions[id]);
        }
        if(areas){
            for(int i=0;i<islands.Length;i++)
                place(islands[i],true,new Box(pixels[i,0]*scale/48,pixels[i,1]*scale/48,0,0));
            foreach(string anchor in anchors){
                var pair=anchor.Split(' ');Box at;
                if(positions.TryGetValue(pair[1],out at)||
                    (pair[1]=="Cradle_03"&&positions.TryGetValue("Cradle_03_Destroyed",out at)))place(pair[0],true,at);
            }
        }
        if(!detail)return;
        // Larger rooms win ties. Prefer the base scene over suffixes sharing its bounds.
        foreach(var room in positions.OrderByDescending(r=>r.Value.W*r.Value.H).ThenBy(r=>r.Key.Length)){
            if(selected>=0&&selected<ids.Length&&room.Key==(string)ids[selected])continue;
            var at=room.Value;
            if((at.W!=0&&at.W*at.H<420)||!shownBounds.Add(at))continue;
            place(Describe(room.Key),false,at);
        }
    }
}
