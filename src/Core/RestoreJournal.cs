using System;
using System.IO;
using System.Text;
using System.Linq;

internal static class RestoreJournal {
    static readonly object sync=new object();
    static string Clean(string s){
        return (s??"").Replace('\r',' ').Replace('\n',' ').Replace('\t',' ').Trim();
    }
    internal static string Describe(Game game,string snapshot){
        string title=Path.GetFileName(snapshot);
        try{
            var entry=BackupEntry.Read(snapshot);
            title=entry.Caption+" · "+entry.Date+" "+entry.Time;
        }catch(Exception){/* The failed read must not prevent logging the attempt. */}
        string gameName=game.Name??game.Preset??"自定义游戏";
        if(!String.IsNullOrEmpty(game.SlotName)&&!gameName.EndsWith(game.SlotName))
            gameName+=" · "+game.SlotName;
        return Clean(gameName)+"\t"+Clean(title)+"\t"+Clean(snapshot);
    }
    internal static void Append(string description,Exception failure){
        string result=failure==null?"成功":"失败";
        string line=DateTimeOffset.Now.ToString("yyyy-MM-dd HH:mm:ss.fff zzz")+"\t"+result+"\t"+description;
        if(failure!=null)line+="\t"+Clean(failure.Message);
        lock(sync){
            string file=AppPaths.RestoreLog;
            Directory.CreateDirectory(Path.GetDirectoryName(file));
            SavePaths.Guard(file);
            using(var stream=new FileStream(file,FileMode.Append,FileAccess.Write,FileShare.Read)){
                byte[] data=Encoding.UTF8.GetBytes(line+Environment.NewLine);
                stream.Write(data,0,data.Length);
                stream.Flush(true);
            }
        }
    }
    internal static string[] Read(){
        lock(sync){
            return File.Exists(AppPaths.RestoreLog)?File.ReadAllLines(AppPaths.RestoreLog,Encoding.UTF8).Reverse().ToArray():new string[0];
        }
    }
}
