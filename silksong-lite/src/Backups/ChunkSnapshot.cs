using System;
using System.IO;
using System.IO.Compression;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using System.Security.Cryptography;
using System.Text;

// Each snapshot owns a complete set of names. The filesystem tracks shared
// blocks, including references in the recycle bin, without a mutable refcount DB.
internal static class ChunkSnapshot {
    const string Index="blocks.v1";
    const int Min=16384,Max=262144;
    static readonly uint[] Gear=MakeGear();
    static uint[] MakeGear(){
        var table=new uint[256];
        uint seed=0x913ac571;
        for(int i=0;i<256;i++){
            seed^=seed<<13;seed^=seed>>17;seed^=seed<<5;
            table[i]=seed;
        }
        return table;
    }
    [DllImport("kernel32.dll",CharSet=CharSet.Unicode,SetLastError=true)]
    static extern bool CreateHardLink(string link,string existing,IntPtr reserved);
    public static bool Present(string root){
        return File.Exists(Path.Combine(root,Index))||Directory.Exists(Path.Combine(root,"blocks"));
    }
    static string Hex(byte[] hash){return BitConverter.ToString(hash).Replace("-","");}
    static InvalidDataException Damaged(){
        return new InvalidDataException("去重备份索引或共享数据块校验失败，已停止读取。");
    }
    static void CheckBlock(string path,string key,byte[] buffer,Stream output){
        SavePaths.Guard(path);
        if(!File.Exists(path))throw Damaged();
        using(var file=File.OpenRead(path))
        using(var input=new DeflateStream(file,CompressionMode.Decompress))
        using(var sha=SHA256.Create()){
            int size=0,n;
            while(size<Max&&(n=input.Read(buffer,size,Max-size))>0)size+=n;
            if(size==0||input.ReadByte()!=-1||Hex(sha.ComputeHash(buffer,0,size))!=key)throw Damaged();
            output.Write(buffer,0,size);
        }
    }
    sealed class Writer {
        readonly Dictionary<string,string> prior=new Dictionary<string,string>();
        readonly string folder;
        readonly BinaryWriter index;
        readonly byte[] buffer=new byte[Max],verify=new byte[Max],read=new byte[65536];
        public Writer(string root,BinaryWriter index){
            this.index=index;
            folder=Directory.CreateDirectory(Path.Combine(root,"blocks")).FullName;
            foreach(string snapshot in Directory.GetDirectories(Path.GetDirectoryName(root),"backup_*")){
                string blocks=Path.Combine(snapshot,"blocks");
                if(!Directory.Exists(blocks))continue;
                SavePaths.Guard(blocks);
                foreach(string path in Directory.EnumerateFiles(blocks,"*.blk"))
                    prior[Path.GetFileNameWithoutExtension(path)]=path;
            }
        }
        void Block(int size){
            byte[] digest;
            using(var sha=SHA256.Create())digest=sha.ComputeHash(buffer,0,size);
            index.Write(digest);
            string key=Hex(digest),path=Path.Combine(folder,key+".blk");
            if(File.Exists(path))return;
            string source;
            bool linked=false;
            if(prior.TryGetValue(key,out source)){
                SavePaths.Guard(source);
                linked=CreateHardLink(path,source,IntPtr.Zero);
                if(!linked){
                    int error=Marshal.GetLastWin32Error();
                    // A concurrent delete or the filesystem link limit starts a fresh copy.
                    if(error!=2&&error!=3&&error!=1142)
                        throw new IOException("无法共享数据块，请使用支持硬链接的磁盘或选择 ZIP。错误码 "+error);
                }
            }
            if(linked){
                // Never repair a shared block in place. A fresh source can still be backed up.
                try{CheckBlock(path,key,verify,Stream.Null);return;}
                catch(InvalidDataException){File.Delete(path);}
            }
            using(var file=new FileStream(path,FileMode.CreateNew,FileAccess.Write))
            using(var output=new DeflateStream(file,CompressionLevel.Optimal))
                output.Write(buffer,0,size);
            CheckBlock(path,key,verify,Stream.Null);
        }
        public void Add(string path,string name){
            SavePaths.Guard(path);
            bool directory=Directory.Exists(path);
            index.Write(name);
            if(directory){
                index.Write(-1L);
                foreach(string child in Directory.EnumerateFileSystemEntries(path))
                    Add(child,name+"/"+Path.GetFileName(child));
                return;
            }
            using(var input=File.OpenRead(path)){
                index.Write(input.Length);
                index.Write(File.GetLastWriteTimeUtc(path).Ticks);
                // Content-defined boundaries resynchronize after insertions.
                int count,size=0;
                uint rolling=0;
                while((count=input.Read(read,0,read.Length))>0){
                    for(int i=0;i<count;i++){
                        byte b=read[i];
                        buffer[size++]=b;
                        rolling=unchecked((rolling<<1)+Gear[b]);
                        if(size==Max||(size>=Min&&(rolling&65535)==0)){
                            Block(size);size=0;rolling=0;
                        }
                    }
                }
                if(size>0)Block(size);
            }
        }
    }
    public static void Pack(string root){
        string path=Path.Combine(root,Index),data=Path.Combine(root,"data");
        using(var index=new BinaryWriter(new FileStream(path,FileMode.CreateNew),Encoding.UTF8)){
            new Writer(root,index).Add(data,"data");
        }
        using(var file=File.OpenRead(path))
        using(var sha=SHA256.Create())File.WriteAllText(path+".sha256",Hex(sha.ComputeHash(file)));
        if(File.Exists(data))File.Delete(data);else Directory.Delete(data,true);
    }
    public static void Extract(string root,string target){
        string path=Path.Combine(root,Index);
        SavePaths.Guard(path);SavePaths.Guard(path+".sha256");
        if(!File.Exists(path)||!File.Exists(path+".sha256"))throw Damaged();
        using(var file=File.OpenRead(path))
        using(var sha=SHA256.Create())
        using(var reader=new BinaryReader(file,Encoding.UTF8)){
            if(file.Length==0||Hex(sha.ComputeHash(file))!=File.ReadAllText(path+".sha256"))throw Damaged();
            file.Position=0;
            var buffer=new byte[Max];
            var seen=new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            while(file.Position<file.Length){
                string name=reader.ReadString();
                if((seen.Count==0?name!="data":!name.StartsWith("data/",StringComparison.Ordinal))||!seen.Add(name))throw Damaged();
                foreach(string part in name.Split('/'))
                    if(part.Length==0||part.EndsWith(".")||part.EndsWith(" ")||part.IndexOfAny(Path.GetInvalidFileNameChars())>=0)throw Damaged();
                string dest=Path.Combine(target,name.Replace('/',Path.DirectorySeparatorChar));
                SavePaths.Guard(dest);
                long length=reader.ReadInt64();
                if(length==-1){Directory.CreateDirectory(dest);continue;}
                if(length<0)throw Damaged();
                var time=new DateTime(reader.ReadInt64(),DateTimeKind.Utc);
                using(var output=new FileStream(dest,FileMode.CreateNew,FileAccess.Write)){
                    while(output.Position<length){
                        string key=Hex(reader.ReadBytes(32));
                        if(key.Length!=64)throw Damaged();
                        CheckBlock(Path.Combine(root,"blocks",key+".blk"),key,buffer,output);
                    }
                    if(output.Position!=length)throw Damaged();
                }
                File.SetLastWriteTimeUtc(dest,time);
            }
        }
    }
}
