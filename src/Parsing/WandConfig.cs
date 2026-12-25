using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Xml;

internal sealed class WandConfig {
    public string Name,Note,Sprite,Shuffle,Draw,Delay,Reload,Mana,MaxMana,Charge,Spread,Speed,Capacity;
    public List<Card> Cards=new List<Card>();
    public sealed class Card {
        public string Id,Name,Sprite;
        public int Slot,Uses;
        public bool Permanent;
    }
    static int Number(XmlElement e,string key,int fallback){
        int n;
        return e!=null&&int.TryParse(e.GetAttribute(key),out n)?n:fallback;
    }
    static string Seconds(string frames){
        double n;
        return double.TryParse(frames,NumberStyles.Float,CultureInfo.InvariantCulture,out n)?
            (n/60).ToString("0.00",CultureInfo.InvariantCulture)+" 秒":"—";
    }
    internal int Slots {
        get{
            int total;
            int capacity=int.TryParse(Capacity,out total)?Math.Max(0,total-Cards.Count(c=>c.Permanent)):0;
            return Math.Max(capacity,Cards.Where(c=>!c.Permanent).Select(c=>c.Slot+1).DefaultIfEmpty().Max());
        }
    }
    internal static WandConfig Read(XmlElement ability,XmlElement gun,string name,Func<string,string> label){
        var action=ability.SelectSingleNode("gunaction_config") as XmlElement;
        Func<string,string> stat=k=>action==null?"":action.GetAttribute(k);
        var w=new WandConfig{Name=name,Sprite=ability.GetAttribute("sprite_file"),
            Shuffle=gun.GetAttribute("shuffle_deck_when_empty")=="1"?"是":"否",
            Draw=gun.GetAttribute("actions_per_round"),Delay=Seconds(stat("fire_rate_wait")),
            Reload=Seconds(gun.GetAttribute("reload_time")),Mana=ability.GetAttribute("mana"),
            MaxMana=ability.GetAttribute("mana_max"),Charge=ability.GetAttribute("mana_charge_speed"),
            Capacity=gun.GetAttribute("deck_capacity"),Spread=stat("spread_degrees"),Speed=stat("speed_multiplier")};
        int next=0;
        foreach(XmlElement spell in ability.ParentNode.SelectNodes(".//ItemActionComponent[@action_id!='']")){
            var item=spell.ParentNode.SelectSingleNode("ItemComponent") as XmlElement;
            string id=spell.GetAttribute("action_id");
            var c=new Card{Id=id,Name=label(id),Uses=Number(item,"uses_remaining",-1),
                Sprite=item==null?"":item.GetAttribute("ui_sprite"),Permanent=Number(item,"permanently_attached",0)==1,
                Slot=Number(item,"inventory_slot.x",next)};
            if(!c.Permanent){
                if(c.Slot<0||c.Slot>255||w.Cards.Any(x=>!x.Permanent&&x.Slot==c.Slot))c.Slot=next;
                next=Math.Max(next,c.Slot+1);
            }
            w.Cards.Add(c);
        }
        return w;
    }
}
