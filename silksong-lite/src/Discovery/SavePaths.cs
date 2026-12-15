using System.IO;

public static class SavePaths {
    public static void Guard(string p){
        for(var d=new FileInfo(p) as FileSystemInfo; d!=null; d=d is FileInfo ? ((FileInfo)d).Directory : ((DirectoryInfo)d).Parent)
            if((Directory.Exists(d.FullName)||File.Exists(d.FullName)) && (File.GetAttributes(d.FullName)&FileAttributes.ReparsePoint)!=0)
                throw new IOException("路径含符号链接或联接点："+d.FullName);
    }
}
