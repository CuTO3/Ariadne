using System;
using System.Drawing;
using System.IO;
using System.Linq;

internal static class GameIcons {
    public static Icon Find(Game game){
        string relative;
        switch(game.Preset){
            case "noita": relative=@"Noita\noita.exe";break;
            case "silksong": relative=@"Hollow Knight Silksong\Hollow Knight Silksong.exe";break;
            case "spire": relative=@"SlayTheSpire\SlayTheSpire.exe";break;
            default:return null;
        }
        try{
            var paths=Presets.SteamLibraries().Select(root=>Path.Combine(root,@"steamapps\common",relative));
            if(game.Preset=="spire")paths=new[]{Path.Combine(game.Source,"SlayTheSpire.exe")}.Concat(paths);
            string path=paths.FirstOrDefault(File.Exists);
            return path==null?null:Icon.ExtractAssociatedIcon(path);
        }catch(IOException){return null;}
        catch(UnauthorizedAccessException){return null;}
        catch(ArgumentException){return null;}
        catch(System.ComponentModel.Win32Exception){return null;}
    }
}
