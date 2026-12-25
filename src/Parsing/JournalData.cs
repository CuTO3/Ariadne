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
        var inventory=Index(data,"Collectables","savedData","Data");
        bool third=true.Equals(Get(data,"blackThreadWorld"));
        // Optional duels and Verdania: see hollowknight.wiki/w/{Shakra,Garmond_&_Zaza,Palestag}.
        Row pins;
        bool leftDuel=true.Equals(Get(data,"HasMelodyArchitect"))&&true.Equals(Get(data,"HasMelodyConductor"))&&
            true.Equals(Get(data,"HasMelodyLibrarian"))&&Index(data,"QuestCompletionData","savedData","Data").TryGetValue("Fine Pins",out pins)&&
            (true.Equals(Get(pins,"IsCompleted"))||true.Equals(Get(pins,"WasEverCompleted")));
        var unavailable=new Dictionary<string,string>();
        if(Equals(Get(data,"permadeathMode"),0))
            unavailable["Abyss Mass"]="蒙召救主只在钢魂模式出现，当前存档为普通模式。";
        if(third)unavailable["Shakra"]="已进入第三幕，无法再与沙克拉决斗。";
        if(third||leftDuel)unavailable["Garmond_Zaza"]=third?"已进入第三幕，无法再与加蒙德和扎扎决斗。":
            "已集齐三段旋律并完成 Fine Pins，决斗机会已结束。";
        if(true.Equals(Get(data,"defeatedCloverDancers"))&&false.Equals(Get(data,"defeatedWhiteCloverstag")))
            unavailable["Cloverstag White"]="已击败三叶草舞者，无法再返回记忆中挑战苍白苜鹿。";
        for(int i=0;i<entries.Length;i++){
            var e=entries[i];int target=int.Parse(e[2]);bool fishing=target==0;
            Row record;
            (fishing?fish:enemies).TryGetValue(e[0],out record);
            int kills=Convert.ToInt32(Get(record,"Kills"));
            bool done=fishing?true.Equals(Get(record,"IsDeposited")):kills>=target;
            string reason=null;
            if(!done&&!fishing)unavailable.TryGetValue(e[0],out reason);
            Row stock;
            bool caught=fishing&&(done||(inventory.TryGetValue(e[0],out stock)&&
                (Convert.ToInt32(Get(stock,"Amount"))>0||Convert.ToInt32(Get(stock,"AmountWhileHidden"))>0)));
            string state=fishing?(done?"已交付 1/1":caught?"已取得 1/1":"未取得 0/1"):
                (kills==0&&!true.Equals(Get(record,"HasBeenSeen"))?"未见过":kills+" / "+target);
            int note=e.Length>=12&&true.Equals(Get(data,"scholarAcolytesReleasedAct3"))?10:8;
            items.Add(new SilkChecklist.Item{Index=i,UnavailableReason=reason,CurrentCount=kills,TargetCount=target,NoteEnglish=fishing?null:e[note],NoteChinese=fishing?null:e[note+1],English=e[5],Original=e[6],Description=e[7],Unseen=fishing?!caught:reason==null&&kills==0&&!true.Equals(Get(record,"HasBeenSeen")),Journal=fishing?4:3,Bait=fishing&&e.Length>8?e[8]:null,Name=e[1],Area=e[3],AllRooms=e[4],ThirdAct=third,EnemyId=fishing?null:e[0],
                Rooms=fishing?e[4]:String.Join(" · ",EnemyPositions.Rooms(e[0],e[4],third)),
                Group=e[3].Split('、')[0],Key="Journal · "+e[0],Done=done,GroupSummary=state});
        }
    }
}
