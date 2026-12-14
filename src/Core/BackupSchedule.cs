using System;
using System.Collections.Generic;
using System.Linq;

internal static class BackupSchedule {
    // Only active slots affect a backup. Preview filters, display names and
    // disabled mappings can change without changing the next backup.
    static bool SamePath(string a,string b){
        return String.Equals((a??"").Replace('/','\\').TrimEnd('\\'),(b??"").Replace('/','\\').TrimEnd('\\'),StringComparison.OrdinalIgnoreCase);
    }
    static bool SameTargets(Game old,Game next){
        if(old.Preset!=next.Preset||old.Folder!=next.Folder||old.MultipleSlots!=next.MultipleSlots||
            !SamePath(old.Source,next.Source)||!SamePath(old.Vault,next.Vault))return false;
        if(!old.MultipleSlots)return Math.Max(1,old.SingleSlotId)==Math.Max(1,next.SingleSlotId);
        Func<Game,IEnumerable<SlotMapping>> active=g=>(g.Mappings??new SlotMapping[0]).Where(m=>m.Enabled).OrderBy(m=>m.Id);
        var before=active(old).ToArray();
        var after=active(next).ToArray();
        if(before.Length!=after.Length)return false;
        for(int i=0;i<before.Length;i++){
            if(before[i].Id!=after[i].Id||before[i].Folder!=after[i].Folder||
                !String.Equals(before[i].Item,after[i].Item,StringComparison.OrdinalIgnoreCase))return false;
        }
        return true;
    }
    public static void Replace(Dictionary<Game,DateTime> due,Game old,Game next,DateTime now){
        DateTime deadline=default(DateTime);
        bool carry=old!=null&&due.TryGetValue(old,out deadline)&&old.Minutes==next.Minutes&&SameTargets(old,next);
        if(old!=null)due.Remove(old);
        if(next.Removed||next.Minutes<=0)due.Remove(next);
        else due[next]=carry?deadline:now.AddMinutes(next.Minutes);
    }
}
