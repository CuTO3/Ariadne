using System;
using System.IO;
using System.Globalization;

// https://noita.wiki.gg/wiki/Technical%3A_File_Formats
// Read just the version and seed from the FastLZ prefix, without expanding the world.
internal static class NoitaSeed {
    internal static string FromFolder(string root){
        string path=Path.Combine(root,"world",".stream_info");
        try{
            using(var file=File.Open(path,FileMode.Open,FileAccess.Read,FileShare.ReadWrite|FileShare.Delete))
                return Read(file,file.Length);
        }catch(IOException){}catch(UnauthorizedAccessException){}
        return null;
    }
    internal static string Read(Stream input,long size){
        if(size<10)return null;
        try{
            using(var r=new BinaryReader(input,System.Text.Encoding.UTF8,true)){
                if(r.ReadUInt32()!=size-8||r.ReadUInt32()<8)return null;
                var bytes=new byte[8];
                int first=r.ReadByte(),level=(first>>5)+1,used=0;
                if(level>2)return null;
                int token=first&31;
                while(used<8){
                    if(token<32){
                        for(int i=0;i<=token&&used<8;i++)bytes[used++]=r.ReadByte();
                    }else{
                        int length=(token>>5)+2;
                        if(length==9)return null; // A match longer than the remaining header is not needed for v24.
                        int offset=((token&31)<<8)+r.ReadByte()+1;
                        if(offset>used)return null;
                        for(int i=0;i<length&&used<8;i++){bytes[used]=bytes[used-offset];used++;}
                    }
                    if(used<8)token=r.ReadByte();
                }
                if(bytes[0]!=0||bytes[1]!=0||bytes[2]!=0||bytes[3]!=24)return null;
                uint seed=((uint)bytes[4]<<24)|((uint)bytes[5]<<16)|((uint)bytes[6]<<8)|bytes[7];
                return seed.ToString(CultureInfo.InvariantCulture);
            }
        }catch(EndOfStreamException){return null;}
    }
}
