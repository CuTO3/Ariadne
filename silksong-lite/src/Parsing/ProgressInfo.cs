using System;
using System.IO;
using System.Xml;
using System.Linq;
using System.Text;
using System.Globalization;
using System.Collections.Generic;
using System.Security.Cryptography;
using System.Web.Script.Serialization;

public static class ProgressInfo {
    const int Limit=24*1024*1024;
    static byte[] Bytes(string path){
        using(var file=File.Open(path,FileMode.Open,FileAccess.Read,FileShare.ReadWrite|FileShare.Delete)){
            if(file.Length>Limit)throw new InvalidDataException();
            using(var reader=new BinaryReader(file))return reader.ReadBytes((int)file.Length);
        }
    }
    static Dictionary<string,object> Json(string text){
        var parser=new JavaScriptSerializer{MaxJsonLength=Limit,RecursionLimit=200};
        return parser.Deserialize<Dictionary<string,object>>(text.TrimStart('\uFEFF',' ','\t','\n','\r'));
    }
    static string Field(Dictionary<string,object> data,string key){
        object value;
        return data!=null&&data.TryGetValue(key,out value)?Convert.ToString(value,CultureInfo.InvariantCulture):"";
    }
    static void Add(List<string> fields,string label,string value){
        if(!String.IsNullOrWhiteSpace(value))fields.Add(label+" "+value);
    }
    static string Hours(string raw){
        double seconds;
        if(!double.TryParse(raw,NumberStyles.Float,CultureInfo.InvariantCulture,out seconds)||seconds<0||seconds>1e10)return "";
        long minutes=(long)(seconds/60);
        return minutes>=60?minutes/60+" 小时 "+minutes%60+" 分":minutes+" 分";
    }
    internal static Dictionary<string,object> SilkData(Game g,string root){
        var bytes=Bytes(Path.Combine(root,"user"+g.Number+".dat"));
        string json;
        if(bytes.Length>22&&bytes[0]==0&&bytes[17]==6){
            int offset=22;
            while(offset<27 && offset<bytes.Length && (bytes[offset++]&128)!=0){}
            if(offset>=bytes.Length-1 || bytes[bytes.Length-1]!=11)throw new InvalidDataException();
            var cipher=Convert.FromBase64String(Encoding.ASCII.GetString(bytes,offset,bytes.Length-offset-1));
            using(var aes=Aes.Create()){
                aes.Mode=CipherMode.ECB;aes.Key=Encoding.ASCII.GetBytes("UKu52ePUBwetZ9wNX88o54dnfKRu0T1l");
                using(var decrypt=aes.CreateDecryptor())json=Encoding.UTF8.GetString(decrypt.TransformFinalBlock(cipher,0,cipher.Length));
            }
        }else json=Encoding.UTF8.GetString(bytes);
        return Json(json);
    }
    internal static string SilkCompletion(Dictionary<string,object> data){
        decimal value;
        string raw=Field(data,"completionPercentage");
        if(!decimal.TryParse(raw,NumberStyles.Float,CultureInfo.InvariantCulture,out value)||value<0)return "未记录";
        return value.ToString("0.############################",CultureInfo.InvariantCulture)+"%";
    }
    static void Silksong(Game g,string root,List<string> fields){
        var data=SilkData(g,root)["playerData"] as Dictionary<string,object>;
        Add(fields,"游玩",Hours(Field(data,"playTime")));
        Add(fields,"完成度",SilkCompletion(data));
        Add(fields,"面具上限",Field(data,"maxHealth"));
        Add(fields,"重生点",Field(data,"respawnScene"));
    }
    public class Detail {
        public string Key {get;set;}
        public string Value {get;set;}
        public string Alias {get;set;}
        public string DisplayName {get{return String.IsNullOrWhiteSpace(Alias)?Key:Alias;}}
        public bool Checked {get;set;}
        public bool DefaultVisible {get;set;}
        public string FieldId {get;set;}
        public Detail(string key,string value){Key=key;Value=value;FieldId=key;}
    }
    static void Flatten(List<Detail> rows,string key,object value){
        var map=value as Dictionary<string,object>;
        if(map!=null && map.Count>0){
            foreach(var pair in map)Flatten(rows,key.Length==0?pair.Key:key+"."+pair.Key,pair.Value);
            return;
        }
        var array=value as System.Collections.IList;
        if(array!=null && array.Count>0){
            for(int i=0;i<array.Count;i++)Flatten(rows,key+"["+i+"]",array[i]);
            return;
        }
        rows.Add(new Detail(key,map!=null?"{}":array!=null?"[]":value==null?"null":Convert.ToString(value,CultureInfo.InvariantCulture)));
    }
    public static List<Detail> All(Game g,string root){
        var rows=new List<Detail>();
        rows.Add(new Detail("游戏与槽位",g.Name));
        rows.Add(new Detail("读取位置",root));
        foreach(var field in Read(g,root).Split(new[]{"  ·  "},StringSplitOptions.RemoveEmptyEntries)){
            int cut=field.IndexOf(' ');
            rows.Add(new Detail(cut<0?"状态":field.Substring(0,cut),cut<0?field:field.Substring(cut+1)){DefaultVisible=true});
        }
        Action<string,Action> read=(label,action)=>{
            try{action();}catch(Exception ex){rows.Add(new Detail(label+" · 读取失败",ex.Message));}
        };
            read("槽位文件",()=>Flatten(rows,"",SilkData(g,root)));
        var seen=new Dictionary<string,int>();
        foreach(var row in rows){
            string key=row.Key;
            int number;seen.TryGetValue(key,out number);seen[key]=number+1;
            row.FieldId=number==0?key:key+" #"+(number+1);
        }
        return rows;
    }
    public static string Read(Game g,string root){
        var fields=new List<string>();
        try{
            if(g.Preset=="silksong"&&g.Number>0)Silksong(g,root,fields);
        }catch(Exception){/* An incomplete or newer save must still be available for backup. */}
        return String.Join("  ·  ",fields);
    }
}
