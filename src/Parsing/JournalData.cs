using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using System.Windows.Media.Imaging;
using Row=System.Collections.Generic.Dictionary<string,object>;

internal static class JournalData {
    static readonly string[][] entries;
    static readonly BitmapSource[] icons;
    internal static readonly BitmapSource Ring;
    static JournalData(){
        var assembly=typeof(JournalData).Assembly;
        using(var stream=assembly.GetManifestResourceStream("JournalRing")){
            Ring=new WriteableBitmap(BitmapFrame.Create(stream,BitmapCreateOptions.None,BitmapCacheOption.OnLoad));
            Ring.Freeze();
        }
        using(var reader=new StreamReader(assembly.GetManifestResourceStream("JournalData")))
            entries=reader.ReadToEnd().Split(new[]{'\r','\n'},StringSplitOptions.RemoveEmptyEntries).Select(s=>s.Split('\t')).ToArray();
        using(var stream=assembly.GetManifestResourceStream("JournalIcons")){
            var atlas=BitmapFrame.Create(stream,BitmapCreateOptions.None,BitmapCacheOption.OnLoad);
            icons=new BitmapSource[entries.Length];
            for(int n=0;n<icons.Length;n++){
                var crop=new CroppedBitmap(atlas,new System.Windows.Int32Rect(n%20*40,n/20*40,40,40));
                icons[n]=new WriteableBitmap(crop);
                icons[n].Freeze();
            }
        }
    }
    internal static BitmapSource Icon(int n){
        return icons[n];
    }
    static object Get(Row row,string key){
        object value;return row!=null&&row.TryGetValue(key,out value)?value:null;
    }
    static Dictionary<string,Row> Index(Row data,string field,string list,string record){
        var index=new Dictionary<string,Row>();
        var rows=Get(Get(data,field) as Row,list) as System.Collections.IList;
        if(rows!=null)foreach(var r in rows.OfType<Row>()){
            string name=Get(r,"Name") as string;
            if(name!=null)index[name]=Get(r,record) as Row;
        }
        return index;
    }
    internal static void Add(List<SilkChecklist.Item> items,Row data){
        var enemies=Index(data,"EnemyJournalKillData","list","Record");
        var fish=Index(data,"ReelbugsDeposited","savedData","Data");
        for(int i=0;i<entries.Length;i++){
            var e=entries[i];int target=int.Parse(e[2]);bool fishing=target==0;
            Row record;
            (fishing?fish:enemies).TryGetValue(e[0],out record);
            int kills=Convert.ToInt32(Get(record,"Kills"));
            bool done=fishing?true.Equals(Get(record,"IsDeposited")):kills>=target;
            string state=fishing?(done?"已交付":"未交付"):
                (kills==0&&!true.Equals(Get(record,"HasBeenSeen"))?"未见过":kills+" / "+target);
            int note=e.Length>=12&&true.Equals(Get(data,"scholarAcolytesReleasedAct3"))?10:8;
            items.Add(new SilkChecklist.Item{Index=i,CurrentCount=kills,TargetCount=target,NoteEnglish=fishing?null:e[note],NoteChinese=fishing?null:e[note+1],English=e[5],Original=e[6],Description=e[7],Unseen=!fishing&&kills==0&&!true.Equals(Get(record,"HasBeenSeen")),Journal=fishing?4:3,Name=e[1],Area=e[3],Rooms=e[4],
                Group=e[3].Split('、')[0],Key="Journal · "+e[0],Done=done,GroupSummary=state});
        }
    }
}
