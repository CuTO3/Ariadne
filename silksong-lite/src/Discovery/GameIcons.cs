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
        string relative=@"Hollow Knight Silksong\Hollow Knight Silksong.exe";
        try{
            var libraries=Presets.SteamLibraries().ToArray();
            var paths=libraries.Select(root=>Path.Combine(root,@"steamapps\common",relative));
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
