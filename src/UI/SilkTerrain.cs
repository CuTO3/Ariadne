using System;
using System.Collections.Generic;
using System.IO;
using System.Security.Cryptography;

// Manual preview of act3MapUpdated, NOT an inference about the player's progress.
// Derived from betorzdev/pharloom-calculator @ ea1ab1dc2fcc220b1ad331af9b728ffc8975a702
// js/map.js (PIECES and CELLS) & js/rooms.js (dark/off/hide), MIT, see Pharloom.LICENSE.
// Indices refer to the original 832 full sprites. Match by (w,h,sx,sy), preserving
// PIECES order. All replacements are mainland cells: destination (x-94,y+95).
internal static class SilkTerrain {
    const string AtlasHash="73af6f21a6a658b7e6898b942571f905403c61201503ecd7903de37e4c46c7e4";
    const string LayoutHash="bce8f97c4ce2b95ea91b5dafef2a7f4c749ed4c441ed62df491ea144df531fc1";
    static readonly Dictionary<int,string> removed=new Dictionary<int,string>{
        {72,"Cradle_03"},{77,"Cog_09"},{109,"Cradle_01"},{166,"Cog_Dancers_Top"},
        {242,"Cradle_02"},{245,"Tube_Hub_right"},{277,"Cog_08"},{350,"Cog_Dancers"},
        {366,"Song_Tower_01"},{535,"Cog_08_top"},{592,"Tube_Hub"},{687,"Cradle_02b"},
        {689,"Tube_Hub_Top"},{788,"Tube_Hub_Shortcut"}
    };
    sealed class Piece {
        internal readonly int Before;
        internal readonly string Scene;
        internal readonly object[] Cell;
        internal readonly double[] Anchor;
        internal Piece(int before,string id,int x,int y,int w,int h,int u,int v,double ax,double ay){
            Before=before;Scene=id;Cell=new object[]{x,y,w,h,u,v};Anchor=new[]{ax,ay};
        }
    }
    // Anchor coordinates are measured inside opaque portions of each individual
    // replacement and its room bounds. Cog_11_Destroyed is dark; never draw it.
    static readonly Piece[] additions={
        new Piece(117,"Cog_Dancers_Destroyed",1246,607,66,34,1178,1453,1279,631.5),
        new Piece(362,"Cog_08_Destroyed",1252,482,57,127,1798,0,1280,529.5),
        new Piece(488,"Tube_Hub_Destroyed",1313,357,89,54,583,1040,1356,387),
        new Piece(741,"Cog_09_Destroyed",1253,412,52,66,1332,781,1279,454),
        new Piece(768,"Cradle_01_Destroyed",1249,324,50,35,1320,1415,1276.5,349),
        new Piece(768,"Cog_10_Destroyed",1312,467,21,148,1105,0,1322,551),
        new Piece(774,"Cog_09_Destroyed_bot_right",1286,461,26,20,348,1890,1305,477),
        new Piece(792,"Song_Tower_Destroyed",1255,362,47,50,1135,1097,1278,397.5),
        new Piece(792,"Cradle_03_Destroyed",1246,236,55,90,592,442,1276.5,318.5),
        new Piece(817,"Song_Tower_Destroyed_Top",1257,356,31,15,1861,1994,1270,361),
        new Piece(828,"Song_Tower_Destroyed_Bot",1258,405,12,9,623,2045,1265,411)
    };
    static readonly HashSet<string> oldNames=new HashSet<string>(removed.Values,StringComparer.OrdinalIgnoreCase);
    static readonly Dictionary<string,double[]> anchors=new Dictionary<string,double[]>(StringComparer.OrdinalIgnoreCase);
    static SilkTerrain(){foreach(var piece in additions)anchors.Add(piece.Scene,piece.Anchor);}

    internal static bool Visible(string scene,bool updated){
        if(String.Equals(scene,"Cog_11_Destroyed",StringComparison.OrdinalIgnoreCase))return false;
        return updated?!oldNames.Contains(scene):!anchors.ContainsKey(scene);
    }
    internal static double[] Anchor(string scene){
        double[] point;return anchors.TryGetValue(scene,out point)?point:null;
    }
    static string Hash(Stream input){
        using(var sha=SHA256.Create())return BitConverter.ToString(sha.ComputeHash(input)).Replace("-","").ToLowerInvariant();
    }
    internal static bool Matches(Stream atlas){return Hash(atlas)==AtlasHash;}
    internal static string Digest(object[] cells){
        using(var bytes=new MemoryStream())
        using(var output=new BinaryWriter(bytes)){
            foreach(object[] cell in cells){
                if(cell.Length!=6)return "";
                foreach(object field in cell)output.Write((int)field);
            }
            output.Flush();bytes.Position=0;return Hash(bytes);
        }
    }
    internal static object[] Updated(object[] cells){
        if(cells.Length!=832||Digest(cells)!=LayoutHash)return null;
        var next=new List<object[]>(829);
        int k=0;
        for(int i=0;i<cells.Length;i++){
            while(k<additions.Length&&additions[k].Before==i)next.Add(additions[k++].Cell);
            if(!removed.ContainsKey(i))next.Add((object[])cells[i]);
        }
        return next.ToArray();
    }
}
