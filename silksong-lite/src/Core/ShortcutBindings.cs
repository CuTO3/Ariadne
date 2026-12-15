using System;
using System.IO;
using System.Linq;

internal static class ShortcutBindings {
    internal const int Backup=0,Refresh=1,Settings=2;
    static readonly string[] names={"backup","refresh","settings"};
    internal static string[] Defaults(){return new[]{"Ctrl+B","F5","Ctrl+,"};}

    // Keep native navigation, editing, IME and history rename (F2) available.
    internal static bool Supported(string key){
        if(String.IsNullOrEmpty(key))return false;
        if(key=="Ctrl+,")return true;
        if(key.StartsWith("Ctrl+",StringComparison.Ordinal)){
            string letter=key.Substring(key.StartsWith("Ctrl+Shift+",StringComparison.Ordinal)?11:5);
            return letter.Length==1&&letter[0]>='A'&&letter[0]<='Z'&&
                "ACVXYZ".IndexOf(letter[0])<0;
        }
        for(int i=1;i<=11;i++)if(i!=2&&i!=10&&key=="F"+i)return true;
        return false;
    }

    static bool Valid(string[] keys){
        return keys.Length==names.Length&&keys.All(Supported)&&keys.Distinct().Count()==keys.Length;
    }
    internal static string[] Load(string file){
        try{
            string[] lines=File.ReadAllLines(file);
            if(lines.Length==names.Length){
                var keys=new string[names.Length];
                foreach(string line in lines){
                    int eq=line.IndexOf('=');
                    int index=eq<0?-1:Array.IndexOf(names,line.Substring(0,eq));
                    if(index<0||keys[index]!=null)return Defaults();
                    keys[index]=line.Substring(eq+1);
                }
                if(Valid(keys))return keys;
            }
        }catch(IOException){}catch(UnauthorizedAccessException){}
        return Defaults();
    }
    internal static void Save(string file,string[] keys){
        if(!Valid(keys))throw new ArgumentException("快捷键无效或重复");
        string temp=file+"."+Guid.NewGuid().ToString("N")+".tmp";
        try{
            File.WriteAllLines(temp,names.Select((name,i)=>name+"="+keys[i]));
            if(File.Exists(file))File.Replace(temp,file,null);
            else File.Move(temp,file);
        }finally{if(File.Exists(temp))File.Delete(temp);}
    }
}
