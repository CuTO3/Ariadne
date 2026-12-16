using System;
using System.Linq;
using System.Collections.Generic;

// One immutable choice of save source per read. The map never reopens the live save.
internal sealed class AdventureBook {
    internal sealed class Chamber {
        public string Zone,Name,Tiles;
        public double X,Y,W,H;
    }
    internal readonly List<ExploreRow> Rows=new List<ExploreRow>();
    internal readonly List<ProgressInfo.Detail> Fields=new List<ProgressInfo.Detail>();
    internal readonly List<Chamber> Rooms=new List<Chamber>();
    internal string Preset;
    internal int Chapter;
    internal void Terrain(string area,string roomName,string tiles){
        var chamber=Rooms.LastOrDefault(r=>r.Zone==area&&r.Name==roomName);
        if(chamber!=null)chamber.Tiles=tiles;
    }
    internal string[] Choices=new string[0];
    internal string Selected;
    internal string Choose(string[] keys){
        Choices=keys;
        if(!keys.Contains(Selected))Selected=keys.FirstOrDefault();
        return Selected;
    }
    internal void Field(string label,string value,bool visible=true){
        if(!String.IsNullOrWhiteSpace(value))Fields.Add(new ProgressInfo.Detail(label,value){DefaultVisible=visible});
    }
    internal void Add(string group,string name,string detail,bool? done,string icon,string area=null,double x=-1,double y=-1,string progress=null){
        Rows.Add(new ExploreRow(group,name,detail,done){Glyph=icon,Zone=area,X=x,Y=y,Progress=progress});
    }
    internal void Room(string area,string name,double x,double y,double width,double height){
        Rooms.Add(new Chamber{Zone=area,Name=name,X=x,Y=y,W=width,H=height});
    }
    internal static bool Supports(Game g){
        return g!=null&&(g.Preset=="celeste"||g.Preset=="undertale"||g.Preset=="deltarune"||g.Preset=="blasphemous");
    }
    internal static AdventureBook Read(Game game,string root,string key){
        var book=new AdventureBook{Selected=key,Preset=game.Preset};
        switch(game.Preset){
            case "celeste":CelesteBook.Read(game,root,book);break;
            case "blasphemous":PenitentBook.Read(game,root,book);break;
            case "undertale":case "deltarune":TaleBook.Read(game,root,book);break;
            default:book.Rows.AddRange(OtherChecklists.Read(game,root));break;
        }
        return book;
    }
}
