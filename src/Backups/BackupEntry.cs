using System;
using System.IO;

public class BackupEntry {
    public string Path {get;set;}
    public string Date {get;set;}
    public string Time {get;set;}
    public string Kind {get;set;}
    public string Note {get;set;}
    public string Caption {get{return String.IsNullOrWhiteSpace(Note)?Kind:Note;}}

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
