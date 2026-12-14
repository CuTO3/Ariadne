using System;
using System.IO;

internal static class AppPaths {
    internal static readonly string Root=Path.GetDirectoryName(typeof(AppPaths).Assembly.Location);
    internal static readonly string Backups=Path.Combine(Root,"data");
    static readonly string runtime=Path.Combine(Root,"var");
    internal static readonly string Games=Config("games.xml");
    internal static readonly string Shortcuts=Config("shortcuts.txt");
    internal static readonly string Session=Resolve("data","last-view.json");
    internal static readonly string Startup=Config("startup.txt");
    internal static readonly string Appearance=Config("appearance.txt");
    internal static readonly string Background=Config("background.txt");
    internal static readonly string Effects=Config("effects.txt");
    internal static readonly string Motion=Config("motion.txt");
    // Keep using an installed map pack in place, including its download markers.
    internal static readonly string Art=Directory.Exists(Path.Combine(runtime,"SilksongArt"))
        ? Path.Combine(runtime,"SilksongArt") : Path.Combine(runtime,"cache","SilksongArt");

    internal static string MapMarks(string key){
        string name=key+".json";
        string legacy=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"SavingControllerMaps",name);
        return Resolve(Path.Combine("data","map-marks"),name,legacy);
    }

    static string Config(string name){return Resolve("config",name);}
    static string Resolve(string group,string name,string legacy=null){
        string old=legacy??Path.Combine(runtime,name);
        string folder=Path.Combine(runtime,group);
        string file=Path.Combine(folder,name);
        try{
            Directory.CreateDirectory(folder);
            if(!File.Exists(file)&&File.Exists(old)){
                // A presence flag must not be recreated after the user deletes it.
                if(name=="startup.txt")return old;
                File.Copy(old,file,false);
            }
        }catch(IOException){if(!File.Exists(file))return old;}
        catch(UnauthorizedAccessException){if(!File.Exists(file))return old;}
        return file;
    }
}