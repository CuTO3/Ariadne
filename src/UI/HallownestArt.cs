using System;
using System.IO;
using System.Net;
using System.Security.Cryptography;
using System.Windows.Media.Imaging;

// Team Cherry's clean map, hosted by Hollow Knight Wiki. Cache outside source control.
internal static class HallownestArt {
    const string Url="https://cdn.wikimg.net/en/hkwiki/images/9/9c/Clean_map_updated.png";
    const string Digest="59428C9B4220F4B5F936B17B8C3F49C3C97C730B83A8F4E4EAD8D351B0518966";
    static readonly string file=Path.Combine(AppPaths.Root,"var","cache","Hallownest","world.png");
    static bool Valid(byte[] bytes){
        using(var sha=SHA256.Create())return BitConverter.ToString(sha.ComputeHash(bytes)).Replace("-","")==Digest;
    }
    internal static BitmapSource Load(){
        byte[] bytes=File.Exists(file)&&new FileInfo(file).Length==2662791?File.ReadAllBytes(file):null;
        if(bytes==null||!Valid(bytes)){
            var req=(HttpWebRequest)WebRequest.Create(Url);
            req.UserAgent="Ariadne/1.0 (Hollow Knight map viewer)";
            req.Timeout=15000;req.ReadWriteTimeout=15000;
            using(var response=req.GetResponse())
            using(var input=new BinaryReader(response.GetResponseStream()))bytes=input.ReadBytes(2662792);
            if(!Valid(bytes))throw new InvalidDataException("高清地图版本不匹配，请检查图源。");
            Directory.CreateDirectory(Path.GetDirectoryName(file));
            string temp=file+"."+Guid.NewGuid().ToString("N");
            try{
                File.WriteAllBytes(temp,bytes);
                if(File.Exists(file))File.Replace(temp,file,null);else File.Move(temp,file);
            }catch(IOException){if(!File.Exists(file))throw;}
            finally{if(File.Exists(temp))File.Delete(temp);}
        }
        using(var stream=new MemoryStream(bytes)){
            var image=BitmapFrame.Create(stream,BitmapCreateOptions.IgnoreColorProfile,BitmapCacheOption.OnLoad);
            image.Freeze();return image;
        }
    }
}