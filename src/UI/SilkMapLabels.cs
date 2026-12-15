using System;
using System.Collections.Generic;
using System.Linq;

// All anchors are fixed in map units. Only opacity changes with overlap or zoom.
internal sealed class SilkMapLabels {
    internal const double FadeStart=32,AreaLimit=38,DetailScale=100;
    internal static double AreaFade(double scale){
        return Math.Max(0,Math.Min(1,(AreaLimit-scale)/(AreaLimit-FadeStart)));
    }
    internal static bool Enabled(double scale,bool areas,bool rooms){
        return areas&&scale<AreaLimit||rooms&&scale>=DetailScale;
    }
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
    internal sealed class Label {
        internal readonly string Text,Alias;
        internal readonly double X,Y;
        internal readonly bool Minor;
        internal readonly int Tile;
        internal Label(string text,double x,double y,int tile,string alias=null,bool minor=false){
            Text=text;X=x;Y=y;Tile=tile;Alias=alias;Minor=minor;
        }
    }
    internal sealed class Catalog {
        internal readonly Label[] Areas,Rooms;
        readonly Dictionary<string,Label> byId;
        internal Catalog(Label[] areas,Label[] rooms){
            Areas=areas;Rooms=rooms;
            byId=Rooms.ToDictionary(r=>r.Text,StringComparer.OrdinalIgnoreCase);
        }
        internal Catalog(string raw,object[] bounds,object[] ids,bool updated){
            var indices=ids.Select((name,i)=>new {name,i}).ToDictionary(v=>(string)v.name,v=>v.i);
            var areas=new List<Label>();
            var rooms=new List<Label>();
            foreach(string row in raw.Split(new[]{'\r','\n'},StringSplitOptions.RemoveEmptyEntries)){
                if(row.StartsWith("#"))continue;
                var f=row.Split('\t');
                if(f[0]=="A"){
                    double x,y;
                    if(f[3]=="-"){x=int.Parse(f[4])/48.0;y=int.Parse(f[5])/48.0;}
                    else{
                        // A region's location is independent of the room label layer.
                        var b=(object[])bounds[indices[f[3]]];
                        x=Convert.ToDouble(b[0])+418+Convert.ToDouble(b[2])/2;
                        y=88-Convert.ToDouble(b[1])-Convert.ToDouble(b[3])/2;
                    }
                    areas.Add(new Label(f[2],x,y,-1,f[1],f[6]=="1"));
                }else if(f[0]=="R"&&SilkTerrain.Visible(f[1],updated)){
                    // HD safe insets use 96 pixels per map unit, not 48.
                    rooms.Add(new Label(f[1],(int.Parse(f[2])+int.Parse(f[4])*.5)/96,
                        (int.Parse(f[3])+int.Parse(f[5])*.5)/96,int.Parse(f[6])));
                }
            }
            Areas=areas.OrderByDescending(a=>a.Minor).ToArray();
            var ordered=rooms.OrderBy(r=>r.Text.Length).ThenBy(r=>r.Tile).ToList();
            int extraTile=832;
            if(updated)foreach(string id in ids){
                var anchor=SilkTerrain.Anchor(id);
                if(anchor!=null)ordered.Add(new Label(id,anchor[0]/48,anchor[1]/48,extraTile++));
            }
            Rooms=ordered.ToArray();
            byId=Rooms.ToDictionary(r=>r.Text,StringComparer.OrdinalIgnoreCase);
        }
        internal Label Room(string id){
            Label label;return id!=null&&byId.TryGetValue(id,out label)?label:null;
        }
        internal Label Area(string query){
            // Shellgrave is both an area and an exact scene ID. Bare IDs retain priority.
            if(query.StartsWith("area:",StringComparison.OrdinalIgnoreCase))query=query.Substring(5).Trim();
            if(query=="卡莎咯沙川")query="卡拉卡沙川";
            query=query.Replace('\'','’');
            return Areas.FirstOrDefault(a=>a.Alias==query||a.Text.Equals(query,StringComparison.OrdinalIgnoreCase));
        }
    }
    internal struct Box {
        internal readonly double X,Y,W,H;
        internal Box(double x,double y,double w,double h){X=x;Y=y;W=w;H=h;}
        internal bool Meets(Box b){return X<b.X+b.W+2&&X+W+2>b.X&&Y<b.Y+b.H+2&&Y+H+2>b.Y;}
    }
    readonly List<Box> taken=new List<Box>();
    readonly double scale;
    readonly Catalog catalog;
    internal Func<string,bool,bool> Include {get;set;}
    internal SilkMapLabels(double scale,Catalog catalog){this.scale=scale;this.catalog=catalog;}
    internal bool AvoidPins {get;set;}
    internal void Reserve(double x,double y,double w,double h){taken.Add(new Box(x,y,w,h));}

    // The layout rules are shared by WPF and standalone tests with synthetic font metrics.
    internal void Place(bool areas,bool rooms,string selected,
        Func<string,bool,double,Box> measure,Action<string,bool,Box,double> paint){
        if(!Enabled(scale,areas,rooms))return;
        bool area=scale<AreaLimit;
        var used=new HashSet<int>();
        Action<Label> put=label=>{
            if(Include!=null&&!Include(label.Text,area))return;
            if(!area&&!used.Add(label.Tile))return;
            double font=area?Math.Max(11,Math.Min(20,scale*1.14))*(label.Minor ? .82 : 1):13;
            var size=measure(label.Text,area,font);
            var box=new Box(label.X*scale-size.W/2,label.Y*scale-size.H/2,size.W,size.H);
            if(area&&AvoidPins){
                foreach(int step in new[]{0,-1,1}){
                    var candidate=new Box(box.X,box.Y+step*size.H,box.W,box.H);
                    if(taken.Any(candidate.Meets))continue;
                    box=candidate;break;
                }
            }
            double alpha=area?(label.Minor ? .65 : .80)*AreaFade(scale):(taken.Any(box.Meets) ? .39 : .61);
            taken.Add(box);
            paint(label.Text,area,box,alpha);
        };
        var focus=area?null:catalog.Room(selected);
        if(focus!=null)put(focus);
        foreach(var label in area?catalog.Areas:catalog.Rooms)put(label);
    }
}
