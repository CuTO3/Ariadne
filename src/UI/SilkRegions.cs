using System;
using System.Collections.Generic;
using System.Linq;

// Key by the original atlas crop, never by the changing index in Act III.
internal sealed class SilkRegions {
    internal sealed class Region {
        internal readonly string Id,Title;
        internal readonly HashSet<string> Sprites,Rooms,Areas;
        internal Region(string row){
            var f=row.Split('\t');
            Id=f[0];Title=f[1];
            Sprites=new HashSet<string>(f[2].Split('|'));
            Rooms=new HashSet<string>(f[3].Split('|'),StringComparer.OrdinalIgnoreCase);
            Areas=new HashSet<string>(f[4].Split('|'));
        }
        internal bool Includes(object[] tile){return Sprites.Contains(tile[4]+","+tile[5]);}
        internal bool Label(string name,bool area){return (area?Areas:Rooms).Contains(name);}
    }
    internal readonly Region[] All;
    internal SilkRegions(string raw){
        All=raw.Split(new[]{'\n','\r'},StringSplitOptions.RemoveEmptyEntries)
            .Where(line=>line[0]!='#').Select(line=>new Region(line)).ToArray();
    }
}
