using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Xml;

internal static class CelesteBook {
    static readonly string[] Titles={"序幕","被遗弃的城市","旧址","天空度假山庄","黄金山脊","镜之寺庙","沉思","山顶","尾声","核心","再见"};
    static readonly string[] Maps={"Intro","ForsakenCity","OldSite","CelestialResort","GoldenRidge","MirrorTemple","Reflection","Summit","Epilogue","Core","LostLevels"};
    static string Time(string raw){
        long ticks;
        if(!long.TryParse(raw,out ticks)||ticks<0)return "—";
        var t=TimeSpan.FromTicks(ticks);
        return ((long)t.TotalHours)+t.ToString(@"\:mm\:ss");
    }
    static string Value(XmlNode node,string path){
        var child=node.SelectSingleNode(path);return child==null?"":child.InnerText;
    }
    static bool? Flag(XmlElement node,string name){
        bool b;return bool.TryParse(node.GetAttribute(name),out b)?(bool?)b:null;
    }
    internal static void Read(Game game,string root,AdventureBook book){
        string path=Directory.Exists(root)?Path.Combine(root,Path.GetFileName(game.SlotName??game.Source)):root;
        var doc=new XmlDocument{XmlResolver=null};
        using(var reader=XmlReader.Create(path,new XmlReaderSettings{DtdProcessing=DtdProcessing.Prohibit,XmlResolver=null,MaxCharactersInDocument=67108864}))
            doc.Load(reader);
        var data=doc.DocumentElement;
        if(data==null||data.Name!="SaveData"||data["Areas"]==null)throw new InvalidDataException("无效的蔚蓝主档。");
        book.Field("角色",Value(data,"Name"));
        book.Field("游玩",Time(Value(data,"Time")));
        book.Field("死亡",Value(data,"TotalDeaths"));
        book.Field("草莓",Value(data,"TotalStrawberries"));
        book.Field("金草莓",Value(data,"TotalGoldenStrawberries"));
        book.Field("跳跃",Value(data,"TotalJumps"),false);
        book.Field("冲刺",Value(data,"TotalDashes"),false);
        book.Field("蹬墙跳",Value(data,"TotalWallJumps"),false);
        var current=data["LastArea_Safe"]??data["LastArea"];
        var session=data["CurrentSession_Safe"]??data["CurrentSession"];
        int last=-1;
        if(current!=null){
            if(!int.TryParse(current.GetAttribute("ID"),out last))last=-1;
            string side=current.GetAttribute("Mode");
            string chapter=last>=0&&last<Titles.Length?Titles[last]+(Sides(last)?" · "+(side=="BSide"?"B":side=="CSide"?"C":"A")+" 面":""):current.GetAttribute("SID");
            book.Field("最近章节",chapter);
            if(session!=null)book.Field("当前房间",session.GetAttribute("Level"));
        }
        string folder=Path.GetDirectoryName(game.Source??path);
        if(Directory.Exists(game.Source))folder=game.Source;
        string maps=Path.GetFullPath(Path.Combine(folder??"","..","Content","Maps"));
        int hearts=0,tapes=0,clears=0,knownHearts=0,knownTapes=0,knownClears=0;
        var gems=data.SelectNodes("SummitGems/boolean");
        foreach(XmlElement chapter in data.SelectNodes("Areas/AreaStats")){
            int id;
            if(!int.TryParse(chapter.GetAttribute("ID"),out id)||id<0||id>=Titles.Length)continue;
            bool sides=Sides(id);
            var modes=chapter.SelectNodes("Modes/AreaModeStats");
            for(int side=0;side<Math.Min(modes.Count,sides?3:1);side++){
                var stats=(XmlElement)modes[side];
                string name=Titles[id]+(sides?" · "+"ABC"[side]+" 面":"");
                var layout=Layout.Load(Path.Combine(maps,(id==10?"":id+new[]{"","H","X"}[side]+"-")+Maps[id]+".bin"));
                if(layout!=null)layout.Draw(book,name);
                string details="死亡 "+stats.GetAttribute("Deaths")+" · 游玩 "+Time(stats.GetAttribute("TimePlayed"));
                if(stats.GetAttribute("BestTime")!=""&&stats.GetAttribute("BestTime")!="0")details+=" · 最佳 "+Time(stats.GetAttribute("BestTime"));
                var clear=Flag(stats,"Completed");
                if(clear.HasValue)knownClears++;
                if(clear==true)clears++;
                book.Add("章节",name,details,clear,"⛰",layout==null?null:name);
                if(sides){
                    if(side==0){
                        var tape=Flag(chapter,"Cassette");if(tape==true)tapes++;
                        if(tape.HasValue)knownTapes++;
                        Place(book,name,"磁带","磁带","▣",tape,layout==null?null:layout.Find("cassette"));
                    }
                    var heart=Flag(stats,"HeartGem");if(heart==true)hearts++;
                    if(heart.HasValue)knownHearts++;
                    var spot=layout==null?null:layout.Find(id==1&&side==0?"birdForsakenCityGem":id==6&&side==0?"reflectionHeartStatue":"blackGem");
                    Place(book,name,"水晶之心","水晶之心","♥",heart,spot);
                }
                if(id==7&&side==0)for(int j=0;j<6;j++){
                    var spot=layout==null?null:layout.Items.FirstOrDefault(e=>e.Tag=="summitgem"&&e.Gem==j);
                    Place(book,name,"山顶宝石","宝石 "+(j+1),"◆",j<gems.Count?(bool?)(gems[j].InnerText=="true"):null,spot);
                }
                var berries=new HashSet<string>(stats.SelectNodes("Strawberries/EntityID").Cast<XmlElement>().Select(e=>e.GetAttribute("Key")));
                if(layout!=null){
                    foreach(var spot in layout.Items.Where(e=>e.Tag=="strawberry"||e.Tag=="goldenBerry")){
                        string type=spot.Tag=="goldenBerry"?"金草莓":spot.Moon?"月亮莓":"草莓";
                        Place(book,name,type,spot.Winged?"飞翼草莓":type,type=="草莓"?"🍓":type=="月亮莓"?"☾":"★",berries.Remove(spot.Key),spot);
                    }
                }
                if(id==1&&side==0){
                    // The dashless berry is spawned by the memorial controller at runtime.
                    Place(book,name,"金草莓","飞翼金草莓","★",berries.Remove("end:4"),layout==null?null:layout.Items.FirstOrDefault(e=>e.Key=="end:4"));
                }
                foreach(string key in berries)book.Add("已摘草莓",name+" · "+key,"仅有存档记录",true,"🍓");
            }
        }
        if(knownClears==27)book.Field("章节通关",clears+" / 27");
        if(knownHearts==24)book.Field("水晶之心",hearts+" / 24");
        if(knownTapes==8)book.Field("磁带",tapes+" / 8");
    }
    static bool Sides(int id){return id>=1&&id<=7||id==9;}
    static void Place(AdventureBook book,string chapter,string group,string kind,string icon,bool? done,Spot spot){
        string title=chapter+" · "+kind;
        if(spot!=null)book.Add(group,title+" · "+spot.Key,chapter+" · 房间 "+spot.Room,done,icon,chapter,spot.X,spot.Y);
        else book.Add(group,title,"无可用的地图点位",done,icon);
    }
    sealed class Spot {
        internal string Tag,Key,Room;
        internal int Gem;
        internal bool Moon,Winged;
        internal double X,Y;
    }
    sealed class Room {
        internal string Name,Tiles;
        internal double X,Y,W,H;
    }
    // BinaryPacker: CELESTE MAP header, shared string table, recursive elements.
    // Decode the solid layer only. Scenery and backgrounds can be skipped.
    sealed class Layout {
        readonly List<Room> rooms=new List<Room>();
        internal readonly List<Spot> Items=new List<Spot>();
        internal Spot Find(string tag){return Items.FirstOrDefault(e=>e.Tag==tag);}
        string[] keys;
        int budget=250000,remainingTiles=1048576;
        internal static Layout Load(string file){
            try{
                if(!File.Exists(file)||new FileInfo(file).Length>16777216)return null;
                using(var r=new BinaryReader(File.OpenRead(file))){
                    if(r.ReadString()!="CELESTE MAP")return null;
                    r.ReadString();
                    var layout=new Layout();
                    layout.keys=new string[r.ReadUInt16()];
                    for(int i=0;i<layout.keys.Length;i++)layout.keys[i]=r.ReadString();
                    layout.Element(r,0,null,"");
                    return layout.rooms.Count==0?null:layout;
                }
            }catch(IOException){}catch(UnauthorizedAccessException){}catch(InvalidDataException){}catch(FormatException){}catch(ArgumentException){}catch(OverflowException){}catch(InvalidCastException){}
            return null;
        }
        string Lookup(BinaryReader r){
            int i=r.ReadUInt16();
            if(i>=keys.Length)throw new InvalidDataException();
            return keys[i];
        }
        object Attribute(BinaryReader r,bool solids){
            switch(r.ReadByte()){
                case 0:case 1:return r.ReadByte();
                case 2:return r.ReadInt16();
                case 3:return r.ReadInt32();
                case 4:return r.ReadSingle();
                case 5:return Lookup(r);
                case 6:return r.ReadString();
                case 7:
                    int bytes=r.ReadUInt16();
                    if(!solids){r.BaseStream.Seek(bytes,SeekOrigin.Current);return null;}
                    if((bytes&1)!=0)throw new InvalidDataException();
                    var text=new System.Text.StringBuilder();
                    for(int i=0;i<bytes;i+=2){
                        int repeat=r.ReadByte();
                        if(text.Length+repeat>262144)throw new InvalidDataException();
                        text.Append((char)r.ReadByte(),repeat);
                    }
                    return text.ToString();
                default:throw new InvalidDataException();
            }
        }
        void Element(BinaryReader r,int depth,Room room,string parent){
            if(depth>32||--budget<0)throw new InvalidDataException();
            string tag=Lookup(r);
            bool level=tag=="level"&&parent=="levels";
            bool entity=room!=null&&parent=="entities"&&(tag=="cassette"||tag=="blackGem"||tag=="birdForsakenCityGem"||tag=="reflectionHeartStatue"||tag=="summitgem"||tag=="strawberry"||tag=="goldenBerry"||tag=="memorialTextController");
            var attrs=level||entity?new Dictionary<string,object>():null;
            int count=r.ReadByte();
            for(int i=0;i<count;i++){
                string key=Lookup(r);
                bool solids=room!=null&&parent=="level"&&tag=="solids"&&key=="innerText";
                object v=Attribute(r,solids);
                if(solids&&v is string)ReadTiles(room,(string)v);
                if(attrs!=null)attrs[key]=v;
            }
            if(attrs!=null){
                Func<string,int> n=k=>attrs.ContainsKey(k)?Convert.ToInt32(attrs[k]):0;
                if(level){
                    string name=attrs.ContainsKey("name")?Convert.ToString(attrs["name"]):"";
                    room=new Room{Name=name.StartsWith("lvl_")?name.Substring(4):name,X=n("x"),Y=n("y"),W=n("width"),H=n("height")};
                    if(room.W<=0||room.H<=0)throw new InvalidDataException();
                    rooms.Add(room);
                }else if(n("fake")==0){
                    Items.Add(new Spot{Room=room.Name,Tag=tag,Key=room.Name+":"+n("id"),X=room.X+n("x"),Y=room.Y+n("y"),Gem=n("gem"),Winged=n("winged")!=0,Moon=n("moon")!=0});
                }
            }
            int children=r.ReadUInt16();
            for(int i=0;i<children;i++)Element(r,depth+1,room,tag);
        }
        void ReadTiles(Room room,string raw){
            // Celeste omits trailing empty cells. Restore the 8px grid before scaling the room.
            int w=(int)room.W/8,h=(int)room.H/8;
            long size=(long)(w+1)*h;
            if(raw.Length==0||w==0||h==0||raw.Length>262144||size>262144||size>remainingTiles)return;
            remainingTiles-=(int)size;
            var tiles=new System.Text.StringBuilder((int)size);
            using(var lines=new StringReader(raw)){
                for(int i=0;i<h;i++){
                    if(i>0)tiles.Append('\n');
                    string row=lines.ReadLine()??"";
                    int used=Math.Min(w,row.Length);
                    tiles.Append(row,0,used).Append('0',w-used);
                }
            }
            room.Tiles=tiles.ToString();
        }
        internal void Draw(AdventureBook book,string area){
            double x=rooms.Min(r=>r.X),y=rooms.Min(r=>r.Y);
            double w=rooms.Max(r=>r.X+r.W)-x,h=rooms.Max(r=>r.Y+r.H)-y;
            foreach(var room in rooms){
                book.Room(area,room.Name,(room.X-x)/w,(room.Y-y)/h,room.W/w,room.H/h);
                if(room.Tiles!=null)book.Terrain(area,room.Name,room.Tiles);
            }
            foreach(var e in Items){e.X=(e.X-x)/w;e.Y=(e.Y-y)/h;}
        }
    }
}
