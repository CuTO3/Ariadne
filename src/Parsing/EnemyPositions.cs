using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;

// Static scene placements. Local scene coordinates start at the bottom left.
// A room with no matched object stays available as a room-only reference.
internal sealed class EnemyPositions {
    internal readonly double X,Y,Width,Height;
    readonly string enemy,room;
    internal enum SpawnKind { Fixed, Random, Conditional }
    internal readonly SpawnKind Kind;
    internal readonly string Condition;
    internal string TypeLabel {get{
        return Kind==SpawnKind.Random?"随机刷新":Kind==SpawnKind.Conditional?"条件刷新":"固定刷新";
    }}
    readonly int act;
    static readonly ILookup<string,EnemyPositions> data=Load();
    EnemyPositions(string[] f){
        enemy=f[0];room=f[1];act=int.Parse(f[2]);
        X=double.Parse(f[3],CultureInfo.InvariantCulture);
        Y=double.Parse(f[4],CultureInfo.InvariantCulture);
        Width=int.Parse(f[5]);Height=int.Parse(f[6]);
        if(Width==0)return;
        Kind=(SpawnKind)Enum.Parse(typeof(SpawnKind),f[7],true);
        Condition=String.Join(" · ",new[]{act==2?"第二幕":act==3?"第三幕":null,
            f.Length>8?f[8]:null}.Where(t=>!String.IsNullOrEmpty(t)));
    }
    static ILookup<string,EnemyPositions> Load(){
        var entries=new List<EnemyPositions>();
        foreach(string resource in new[]{"EnemyPositions","HallownestPositions"}){
            var stream=typeof(EnemyPositions).Assembly.GetManifestResourceStream(resource);
            if(stream==null)continue;
            using(var reader=new StreamReader(stream)){
                string line;
                while((line=reader.ReadLine())!=null)
                    if(line.Length>0&&line[0]!='#')entries.Add(new EnemyPositions(line.Split('\t')));
            }
        }
        return entries.ToLookup(p=>p.enemy+"|"+p.room,StringComparer.OrdinalIgnoreCase);
    }
    internal System.Windows.Point Project(System.Windows.Rect bounds){
        return new System.Windows.Point(bounds.Left+bounds.Width*X/Width,bounds.Bottom-bounds.Height*Y/Height);
    }
    internal string Label {get{
        string[] zones={"左下","下方","右下","左侧","中央","右侧","左上","上方","右上"};
        return zones[(int)(Y/Height*3)*3+(int)(X/Width*3)]+"  X "+X+"  Y "+Y;
    }}
    bool Matches(bool third){return act==0||act==(third?3:2);}
    internal static IEnumerable<string> Rooms(string enemy,string rooms,bool third){
        if(third&&(enemy=="Shakra"||enemy=="Garmond_Zaza"))yield break;
        if(!third&&(enemy=="Garmond"||enemy=="Cloverstag White"||enemy=="Black Thread Core"))yield break;
        foreach(string id in rooms.Split(new[]{'·'},StringSplitOptions.RemoveEmptyEntries).Select(s=>s.Trim()).Distinct(StringComparer.OrdinalIgnoreCase)){
            var entries=data[enemy+"|"+id];
            if(!third&&id.Contains("_destroyed"))continue;
            if(SilkTerrain.Visible(id,third)&&(!entries.Any()||entries.Any(p=>p.Matches(third))))yield return id;
        }
    }
    internal static IEnumerable<EnemyPositions> In(string enemy,string room,bool third){
        return data[enemy+"|"+room].Where(p=>p.Width>0&&p.Height>0&&p.Matches(third));
    }
}
