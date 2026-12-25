using System;
using System.IO;

public class BackupEntry : System.ComponentModel.INotifyPropertyChanged {
    static readonly System.Threading.SemaphoreSlim readers=new System.Threading.SemaphoreSlim(2);
    public event System.ComponentModel.PropertyChangedEventHandler PropertyChanged;
    Game game;
    string summary;
    internal static BackupEntry TimelineRow(Game g,string path){
        var entry=Read(path);
        if(g!=null&&!String.IsNullOrEmpty(g.Preset))entry.game=g;
        return entry;
    }
    public string Summary {
        get{
            if(summary==null&&game!=null){summary="";LoadSummary();}
            return summary??"";
        }
    }
    async void LoadSummary(){
        await System.Threading.Tasks.Task.Yield();
        await readers.WaitAsync();
        try{
            summary=await System.Threading.Tasks.Task.Run(()=>SnapshotData.Read(Path,root=>
                ProgressInfo.Timeline(game,System.IO.Path.Combine(root,"data"))));
        }catch(Exception){summary="";}
        finally{readers.Release();}
        var notify=PropertyChanged;
        if(notify!=null)notify(this,new System.ComponentModel.PropertyChangedEventArgs("Summary"));
    }
    public string Path {get;set;}
    public string Date {get;set;}
    public string Time {get;set;}
    public string Kind {get;set;}
    public string Note {get;set;}
    public string Caption {get{return String.IsNullOrWhiteSpace(Note)?Kind:Note;}}

    static bool LoadCounts(){
        try{return !File.Exists(AppPaths.RestoreCounts)||File.ReadAllText(AppPaths.RestoreCounts).Trim()!="0";}
        catch(IOException){return true;}catch(UnauthorizedAccessException){return true;}
    }
    internal static bool ShowCounts=LoadCounts();
    internal static void ToggleCounts(){
        File.WriteAllText(AppPaths.RestoreCounts,ShowCounts?"0":"1");
        ShowCounts=!ShowCounts;
    }
    public string CountLabel {
        get{
            if(!ShowCounts)return "";
            try{
                long recorded=Saves.RestoreCount(Path);
                string legacy=System.IO.Path.Combine(Path,"restore-history.txt");
                if(!File.Exists(legacy))return "回档 "+recorded+" 次";
                SavePaths.Guard(legacy);
                int inferred;
                if(int.TryParse(File.ReadAllText(legacy),out inferred)&&inferred>0)
                    return "回档 "+checked(recorded+inferred)+" 次";
                return "回档 "+recorded+" 次";
            }
            catch(Exception){return "";}
        }
    }
    public string Details {get{return Date+"   "+Time;}}
    public static BackupEntry Read(string path){
        string stamp=System.IO.Path.GetFileName(path).Substring(7);
        DateTime time;
        if(stamp.Length<19 || !DateTime.TryParseExact(stamp.Substring(0,19),"yyyyMMdd_HHmmss_fff",System.Globalization.CultureInfo.InvariantCulture,System.Globalization.DateTimeStyles.None,out time))
            time=Directory.GetCreationTime(path);
        string kind="历史备份",file=System.IO.Path.Combine(path,"kind.txt");
        if(File.Exists(file))kind=File.ReadAllText(file);
        string noteFile=System.IO.Path.Combine(path,"note.txt");

        return new BackupEntry{Path=path,Note=File.Exists(noteFile)?File.ReadAllText(noteFile):"",Date=time.ToString("yyyy-MM-dd"),Time=time.ToString("HH:mm:ss"),Kind=kind};
    }
}
