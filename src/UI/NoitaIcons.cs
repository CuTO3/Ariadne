using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using System.Windows.Media.Imaging;

// Index only the installed game's artwork. Save-provided names are archive keys,
// never paths to open on disk. Decoded icons are frozen for the WPF UI thread.
internal sealed class NoitaIcons {
    readonly Dictionary<string,Tuple<long,int>> entries=new Dictionary<string,Tuple<long,int>>(StringComparer.OrdinalIgnoreCase);
    readonly Dictionary<string,BitmapSource> cache=new Dictionary<string,BitmapSource>(StringComparer.OrdinalIgnoreCase);
    readonly string path;
    internal NoitaIcons(string folder){
        if(folder==null)return;
        path=Path.Combine(folder,"data","data.wak");
        try{
            using(var r=new BinaryReader(File.OpenRead(path))){
                r.ReadInt32();
                int count=r.ReadInt32(),end=r.ReadInt32();
                r.ReadInt32();
                if(count<0||count>150000||end>r.BaseStream.Length)return;
                for(int i=0;i<count;i++){
                    long offset=r.ReadUInt32();
                    int size=r.ReadInt32(),length=r.ReadInt32();
                    if(length<1||length>512||r.BaseStream.Position+length>end)return;
                    string name=Encoding.UTF8.GetString(r.ReadBytes(length));
                    if(size>0&&size<1048576&&offset>=end&&offset+size<=r.BaseStream.Length&&
                        (name.StartsWith("data/ui_gfx/")||name.StartsWith("data/items_gfx/")||name=="data/enemies_gfx/mine.png")&&name.EndsWith(".png"))
                        entries[name]=Tuple.Create(offset,size);
                }
            }
        }catch(IOException){}catch(UnauthorizedAccessException){}
    }
    internal BitmapSource Get(string key){
        if(String.IsNullOrWhiteSpace(key))return null;
        if(key.EndsWith(".xml"))key=key.Substring(0,key.Length-4)+".png";
        Tuple<long,int> entry;
        if(!entries.TryGetValue(key,out entry))return null;
        lock(cache){
            BitmapSource image;
            if(cache.TryGetValue(key,out image))return image;
            try{
                using(var file=new BinaryReader(File.OpenRead(path))){
                    file.BaseStream.Position=entry.Item1;
                    using(var input=new MemoryStream(file.ReadBytes(entry.Item2))){
                        image=BitmapFrame.Create(input,BitmapCreateOptions.IgnoreColorProfile,BitmapCacheOption.OnLoad);
                        if(key=="data/enemies_gfx/mine.png"&&image.PixelWidth>=12&&image.PixelHeight>=12)
                            image=new CroppedBitmap(image,new System.Windows.Int32Rect(0,0,12,12));
                        image.Freeze();cache[key]=image;return image;
                    }
                }
            }catch(IOException){}catch(UnauthorizedAccessException){}catch(NotSupportedException){}catch(ArgumentException){}
            return null;
        }
    }
}
