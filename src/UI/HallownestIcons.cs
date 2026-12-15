using System;
using System.Collections.Generic;
using System.IO;
using System.Windows.Media;
using System.Windows.Media.Imaging;

internal static class HallownestIcons {
    internal static readonly string Cache=Path.Combine(AppPaths.Root,"var","cache","Hallownest");
    static readonly Dictionary<string,ImageSource> images=new Dictionary<string,ImageSource>();
    internal static ImageSource Load(string key){
        if(string.IsNullOrEmpty(key))return null;
        ImageSource image;
        if(images.TryGetValue(key,out image))return image;
        var path=Path.Combine(Cache,key+".png");
        if(!File.Exists(path))return null;
        try{
            using(var stream=File.OpenRead(path)){
                var frame=BitmapFrame.Create(stream,BitmapCreateOptions.IgnoreColorProfile,BitmapCacheOption.OnLoad);
                frame.Freeze();images[key]=frame;return frame;
            }
        }catch(IOException){return null;}catch(UnauthorizedAccessException){return null;}
        catch(FileFormatException){return null;}catch(NotSupportedException){return null;}
    }
}