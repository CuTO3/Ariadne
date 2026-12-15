using System;
using System.IO;
using System.IO.Compression;
using System.Security.Cryptography;

internal static class SnapshotData {
    static string Hash(Stream input){
        using(var sha=SHA256.Create())return BitConverter.ToString(sha.ComputeHash(input));
    }
    public static void Pack(string root,bool fast){
        string data=Path.Combine(root,"data"),zip=Path.Combine(root,"data.zip");
        string staging=Path.Combine(root,"payload");
        Directory.CreateDirectory(staging);
        string file=Path.Combine(staging,"data");
        if(File.Exists(data))File.Move(data,file);else Directory.Move(data,file);
        ZipFile.CreateFromDirectory(staging,zip,fast?CompressionLevel.Fastest:CompressionLevel.Optimal,false);
        using(var input=File.OpenRead(zip))File.WriteAllText(zip+".sha256",Hash(input));
        // Validate against the staged originals before publishing the snapshot.
        using(var archive=ZipFile.OpenRead(zip)){
            foreach(var entry in archive.Entries){
                if(entry.Name.Length==0)continue;
                using(var a=entry.Open())
                using(var b=File.OpenRead(Path.Combine(staging,entry.FullName)))
                    if(Hash(a)!=Hash(b))throw new InvalidDataException("压缩校验失败，备份未保存。");
            }
        }
        Directory.Delete(staging,true);
    }
    public static T Read<T>(string snapshot,Func<string,T> read){
        string zip=Path.Combine(snapshot,"data.zip");
        bool shared=ChunkSnapshot.Present(snapshot);
        if(!shared&&!File.Exists(zip)){
            if(File.Exists(zip+".sha256"))throw new IOException("找不到备份压缩包。");
            return read(snapshot);
        }
        string temp=Path.Combine(Path.GetTempPath(),"ari-"+Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(temp);
        try{
            if(shared)ChunkSnapshot.Extract(snapshot,temp);
            else using(var input=File.OpenRead(zip)){
                if(!File.Exists(zip+".sha256")||Hash(input)!=File.ReadAllText(zip+".sha256"))
                    throw new InvalidDataException("备份校验失败，已停止读取。");
                SaveImport.Extract(zip,temp,true);
            }
            if(File.Exists(Path.Combine(snapshot,"partial")))File.WriteAllText(Path.Combine(temp,"partial"),"");
            return read(temp);
        }finally{Directory.Delete(temp,true);}
    }
}
