using System;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Imaging;

internal static class GameIcons {
    public static ImageSource Find(Game game){
        string relative;
        switch(game.Preset){
            case VanillaSlots.HollowKnight: relative=@"Hollow Knight\hollow_knight.exe";break;
            case "blasphemous": relative=@"Blasphemous\Blasphemous.exe";break;
            case "undertale": relative=@"Undertale\UNDERTALE.exe";break;
            case "deltarune": relative=@"DELTARUNE\DELTARUNE.exe";break;
            case VanillaSlots.Celeste: relative=@"Celeste\Celeste.exe";break;
            case StardewFarms.Preset: relative=@"Stardew Valley\Stardew Valley.exe";break;
            case "noita": relative=@"Noita\noita.exe";break;
            case "silksong": relative=@"Hollow Knight Silksong\Hollow Knight Silksong.exe";break;
            case "spire": relative=@"SlayTheSpire\SlayTheSpire.exe";break;
            case "spire2":
            case "spire2mod": relative=@"Slay the Spire 2\SlayTheSpire2.exe";break;
            case "cultist": relative=@"Cultist Simulator\cultistsimulator.exe";break;
            default:return null;
        }
        try{
            var libraries=Presets.SteamLibraries().ToArray();
            if(game.Preset=="noita"||game.Preset==VanillaSlots.HollowKnight){
                // Steam stores its library icon under the app ID and artwork hash.
                foreach(string library in libraries){
                    string cache=Path.Combine(library,"appcache","librarycache",game.Preset=="noita"?"881100":"367520");
                    if(!Directory.Exists(cache))continue;
                    foreach(string file in Directory.GetFiles(cache,"*.jpg").OrderBy(x=>x)){
                        if(!System.Text.RegularExpressions.Regex.IsMatch(Path.GetFileNameWithoutExtension(file),@"^[0-9a-fA-F]{40}$"))continue;
                        try{
                            using(var stream=File.OpenRead(file)){
                                var frame=BitmapFrame.Create(stream,BitmapCreateOptions.PreservePixelFormat,BitmapCacheOption.OnLoad);
                                if(frame.PixelWidth!=frame.PixelHeight)continue;
                                frame.Freeze();
                                return frame;
                            }
                        }catch(FileFormatException){}catch(NotSupportedException){}catch(IOException){}
                    }
                }
            }
            var paths=libraries.Select(root=>Path.Combine(root,@"steamapps\common",relative));
            if(game.Preset=="spire")paths=new[]{Path.Combine(game.Source,"SlayTheSpire.exe")}.Concat(paths);
            string path=paths.FirstOrDefault(File.Exists);
            if(path==null)return null;
            using(var icon=Icon.ExtractAssociatedIcon(path)){
                return icon==null?null:Imaging.CreateBitmapSourceFromHIcon(icon.Handle,Int32Rect.Empty,BitmapSizeOptions.FromEmptyOptions());
            }
        }catch(IOException){return null;}
        catch(UnauthorizedAccessException){return null;}
        catch(ArgumentException){return null;}
        catch(System.ComponentModel.Win32Exception){return null;}
    }
}
