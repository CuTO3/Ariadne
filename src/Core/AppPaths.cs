using System;
using System.IO;

internal static class AppPaths {
    internal static readonly string Root=Path.GetDirectoryName(typeof(AppPaths).Assembly.Location);
    internal static readonly string Backups=Path.Combine(Root,"data");
    static readonly string runtime=Path.Combine(Root,"var");
    internal static readonly string Games=Config("Discovery/Game","games.xml");
    internal static readonly string Shortcuts=Config("Core/ShortcutBindings","shortcuts.txt");
    internal static readonly string RestoreLog=Path.Combine(runtime,"data","restore.log");
    internal static readonly string Session=Resolve("data","last-view.json");
    internal static readonly string Startup=Config("UI/Landing","startup.txt");
    internal static readonly string Appearance=Config("UI/Themes/Appearance","appearance.txt");
    internal static readonly string Background=Config("UI/Themes/ThemeScenes","background.txt");
    internal static readonly string Effects=Config("UI/Settings/BackgroundOptions","effects.txt");
    internal static readonly string RestoreCounts=Config("Backups/BackupEntry","restore-counts.txt");
    internal static readonly string Clock=Config("Core/PlayClock","play-clock.txt");
    internal static readonly string Motion=Config("UI/Themes/Transitions","motion.txt");
    // Keep using an installed map pack in place, including its download markers.
    internal static readonly string Art=Directory.Exists(Path.Combine(runtime,"SilksongArt"))
        ? Path.Combine(runtime,"SilksongArt") : Path.Combine(runtime,"cache","SilksongArt");

    internal static string MapMarks(string key){
        string name=key+".json";
        string legacy=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"SavingControllerMaps",name);
        return Resolve(Path.Combine("data","map-marks"),name,legacy);
    }

    // Mirror src/<module>.cs. Local settings always take precedence over legacy files.
    static string Config(string module,string oldName){
        string relative=module.Replace('/',Path.DirectorySeparatorChar)+"_config"+Path.GetExtension(oldName);
        string target=Path.Combine(runtime,"config","src",relative);
        if(File.Exists(target))return target;
        string old=Path.Combine(runtime,"config",oldName);
        if(!File.Exists(old))old=Path.Combine(runtime,oldName);
        try{
            Directory.CreateDirectory(Path.GetDirectoryName(target));
            if(File.Exists(old)){
                string pending=target+"."+Guid.NewGuid().ToString("N")+".tmp";
                try{File.Copy(old,pending);File.Move(pending,target);}
                finally{if(File.Exists(pending))File.Delete(pending);}
            }
        }catch(IOException){if(!File.Exists(target)&&File.Exists(old))return old;}
        catch(UnauthorizedAccessException){if(!File.Exists(target)&&File.Exists(old))return old;}
        return target;
    }

    static string Resolve(string group,string name,string legacy=null){
        string old=legacy??Path.Combine(runtime,name);
        string folder=Path.Combine(runtime,group);
        string file=Path.Combine(folder,name);
        try{
            Directory.CreateDirectory(folder);
            if(!File.Exists(file)&&File.Exists(old)){
                File.Copy(old,file,false);
            }
        }catch(IOException){if(!File.Exists(file))return old;}
        catch(UnauthorizedAccessException){if(!File.Exists(file))return old;}
        return file;
    }
}
