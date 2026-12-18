using System;
using System.IO;

internal static class PlayClock {
    static bool Read(){
        try{return !File.Exists(AppPaths.Clock)||File.ReadAllText(AppPaths.Clock).Trim()!="0";}
        catch(IOException){return true;}catch(UnauthorizedAccessException){return true;}
    }
    internal static volatile bool ShowSeconds=Read();
    internal static void Toggle(){
        Directory.CreateDirectory(Path.GetDirectoryName(AppPaths.Clock));
        File.WriteAllText(AppPaths.Clock,ShowSeconds?"0":"1");
        ShowSeconds=!ShowSeconds;
    }
    internal static string Format(long seconds,bool clock=false){
        if(seconds<0)return "";
        long h=seconds/3600,m=seconds/60%60,s=seconds%60;
        if(clock)return h+":"+m.ToString("00")+(ShowSeconds?":"+s.ToString("00"):"");
        return (h>0?h+" 小时 ":"")+m+" 分"+(ShowSeconds?" "+s+" 秒":"");
    }
}
