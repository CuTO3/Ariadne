using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Card=WandConfig.Card;

internal static class WandAnalysis {
    static readonly Dictionary<string,string[]> names=Load("NoitaWands"), actions=Load("NoitaActions");
    static Dictionary<string,string[]> Load(string resource){
        var map=new Dictionary<string,string[]>(StringComparer.OrdinalIgnoreCase);
        using(var reader=new StreamReader(typeof(WandAnalysis).Assembly.GetManifestResourceStream(resource))){
            string line;
            while((line=reader.ReadLine())!=null){
                var fields=line.Split('\t');map.Add(fields[0],fields);
            }
        }
        return map;
    }
    internal static string Name(string sprite){
        var key=(sprite??"").Replace('\\','/').Split('/').Last().Split('.')[0];
        string[] fields;
        if(names.TryGetValue(key,out fields))return fields[1];
        switch(key.ToLowerInvariant()){
            case "handgun":return "火花短杖";
            case "bomb_wand":return "引火杖";
            case "wand_good_1":return "贤者之杖";
            case "wand_good_2":return "星辰之杖";
            default:return "无名魔杖";
        }
    }
    static readonly Dictionary<string,string> types=new Dictionary<string,string>{
        {"MODIFIER","修正"},{"DRAW_MANY","多重施法"},{"PROJECTILE","投射物"},{"STATIC_PROJECTILE","静态投射物"},
        {"UTILITY","实用"},{"MATERIAL","材料"},{"PASSIVE","被动"},{"OTHER","特殊"}
    };
    static string TypeId(Card c){
        string[] a;
        return actions.TryGetValue(c.Id??"",out a)?a[1]:"";
    }
    internal static string Kind(Card c){
        string label;
        return types.TryGetValue(TypeId(c),out label)?label:"未知";
    }
    static string Cost(int value){return value<0?"回复 "+(-value):"耗蓝 "+value;}
    internal static string[] Info(string id){
        string[] row;
        return actions.TryGetValue(id??"",out row)?row:null;
    }
    internal static string Sprite(string id){
        var row=Info(id);
        return row!=null&&row[6]!=""?row[6]:"data/ui_gfx/gun_actions/"+id+".png";
    }
    static int Mana(Card c,string[] a){
        int cost=int.Parse(a[2]);
        return c.Permanent?Math.Min(0,cost):cost;
    }
    static bool Passive(Card c){return TypeId(c)=="PASSIVE";}
    // A root draw cannot wrap. Only extra draws can reclaim the discard pile.
    // Cards already in this shot's hand stay out until the shot ends.
    sealed class Cycle {
        readonly Queue<Card> deck;
        readonly List<Card> discarded=new List<Card>(),hand=new List<Card>();
        readonly Card[] always;
        readonly double limit;
        readonly List<string> warnings=new List<string>();
        int cost;
        bool wrapped,partial;
        internal Cycle(Card[] cards,Card[] permanent,double maxMana){
            deck=new Queue<Card>(cards);always=permanent;limit=maxMana;
        }
        Card Take(bool allowWrap){
            if(deck.Count==0&&allowWrap&&discarded.Count>0){
                foreach(var c in discarded.OrderBy(x=>x.Slot))deck.Enqueue(c);
                discarded.Clear();wrapped=true;
            }
            while(deck.Count>0){
                var c=deck.Dequeue();
                string[] a;
                if(c.Uses==0){discarded.Add(c);continue;}
                if(actions.TryGetValue(c.Id??"",out a)){
                    if(cost+Mana(c,a)>limit){
                        warnings.Add("法力不足，跳过 "+c.Name);
                        discarded.Add(c);continue;
                    }
                    cost+=Mana(c,a);
                }
                hand.Add(c);
                return c;
            }
            return null;
        }
        static string Prefix(List<string> mods){
            return mods.Count==0?"":"（"+String.Join("、",mods)+"）";
        }
        string Group(int count,bool allowWrap,int depth){
            var parts=new List<string>();
            for(int i=0;i<count&&!partial;i++){
                string part=Draw(allowWrap,depth);
                if(part.Length>0)parts.Add(part);
            }
            return String.Join(" + ",parts);
        }
        string Draw(bool allowWrap,int depth){
            if(depth>64){partial=true;return "嵌套过深";}
            var mods=new List<string>();
            bool mark=false;
            while(true){
                bool before=wrapped;
                Card c=Take(allowWrap);
                if(!before&&wrapped)mark=true;
                if(c==null){
                    if(mods.Count>0)warnings.Add(Prefix(mods)+"没有可追加抽取的法术");
                    return "";
                }
                string name=c.Name??c.Id??"未知法术";
                string[] a;
                if(!actions.TryGetValue(c.Id??"",out a)){partial=true;return Prefix(mods)+name;}
                var id=c.Id.ToUpperInvariant();
                if(id=="ALPHA"||id=="GAMMA"){
                    Card copy=id=="ALPHA"?(discarded.FirstOrDefault()??hand.First()):(deck.LastOrDefault()??hand.Last());
                    if(copy==c||!actions.TryGetValue(copy.Id??"",out a)){
                        partial=true;return Prefix(mods)+name+"（复制目标不确定）";
                    }
                    name+="复制"+copy.Name;
                    id=copy.Id.ToUpperInvariant();
                }
                if(a[1]=="PASSIVE"){allowWrap=true;continue;}
                if(id=="MU"||(a[1]=="MODIFIER"&&a[3]=="draw"&&a[4]=="1")){
                    mods.Add(name);allowWrap=true;continue;
                }
                string text=(mark?"回绕 → ":"")+Prefix(mods)+name;
                if(a[3]=="dynamic"){partial=true;return text;}
                int extra=int.Parse(a[4]);
                if(extra==0)return text;
                string payload=Group(extra,true,depth+1);
                if(payload.Length==0)return text+"〔无可抽法术〕";
                string next=a[3]=="timer"?" 定时 → ":a[3]=="death"?" 消亡 → ":a[3]=="hit_world"?" 命中 → ":" → ";
                return text+next+(extra>1?"［"+payload+"］":payload);
            }
        }
        internal IEnumerable<string> Run(int draw){
            int round=0;
            while(deck.Count>0){
                cost=0;warnings.Clear();
                int extra=0;
                foreach(var c in always){
                    string[] a;
                    if(!actions.TryGetValue(c.Id??"",out a)||a[3]=="dynamic"||(a[3]!="draw"&&a[3]!="stop")){
                        yield return "常驻效果会改变抽牌，无法确定分组。";yield break;
                    }
                    cost+=Mana(c,a);
                    if(int.Parse(a[4])>1)extra+=int.Parse(a[4]);
                }
                var parts=new List<string>();
                if(extra>0)parts.Add(Group(extra,true,0));
                parts.Add(Group(draw,false,0));
                string chain=String.Join(" + ",parts.Where(x=>x.Length>0));
                if(chain.Length>0)yield return "第 "+(++round)+" 次  ·  "+(partial?"部分解析":Cost(cost))+"\n"+chain;
                foreach(string warning in warnings.Distinct())yield return warning;
                if(partial){yield return "遇到动态或未知法术，后续抽牌未推演。";yield break;}
                if(wrapped){yield return "回绕结束，法杖进入充能。";yield break;}
                // Single-use spells exhausted by this shot cannot be drawn again.
                bool fired=hand.Select(TypeId).Any(t=>t=="PROJECTILE"||t=="STATIC_PROJECTILE"||t=="MATERIAL");
                discarded.AddRange(hand.Where(c=>c.Uses!=1||(!fired&&TypeId(c)!="UTILITY"&&TypeId(c)!="OTHER")));
                hand.Clear();
            }
        }
    }
    internal static IEnumerable<string> Lines(WandConfig w){
        var deck=w.Cards.Where(c=>!c.Permanent).OrderBy(c=>c.Slot).ToArray();
        var always=w.Cards.Where(c=>c.Permanent).ToArray();
        var passive=w.Cards.Where(Passive).ToArray();
        if(passive.Length>0)yield return "被动  ·  "+String.Join("、",passive.Select(c=>c.Name))+"，持杖生效";
        var active=always.Where(c=>!Passive(c)).ToArray();
        if(active.Length>0)yield return "常驻  ·  "+String.Join("、",active.Select(c=>c.Name))+"，每次施放生效";
        if(deck.Length==0){yield return "没有普通法术槽装入法术。";yield break;}
        if(deck.All(Passive))yield break;
        var spent=deck.Where(c=>c.Uses==0).ToArray();
        if(spent.Length>0)yield return "次数耗尽  ·  "+String.Join("、",spent.Select(c=>c.Name))+"，跳过直接施放";
        foreach(var c in deck){
            switch((c.Id??"").ToUpperInvariant()){
                case "MU":yield return "μ  ·  复制全部修正";break;
                case "OMEGA":yield return "Ω  ·  复制本杖全部法术";break;
                case "PHI":yield return "Φ  ·  复制全部投射物";break;
                case "SIGMA":yield return "Σ  ·  复制全部静态投射物";break;
                case "TAU":yield return "τ  ·  复制后两张法术";break;
                case "ZETA":yield return "ζ  ·  随机复制其他法杖上的法术";break;
            }
        }
        if(w.Shuffle!="否"){
            yield return "乱序抽取  ·  每次基础抽取 "+w.Draw+" 张，组合会随洗牌变化。";
            yield return String.Join("    ",deck.Where(c=>!Passive(c)).GroupBy(Kind).Select(g=>g.Key+" × "+g.Count()));
            yield break;
        }
        int draw;
        if(!int.TryParse(w.Draw,out draw)||draw<1||draw>256){yield return "缺少有效的每次施放数。";yield break;}
        yield return "顺序抽取  ·  每次按满蓝估算";
        double limit;
        if(!double.TryParse(w.MaxMana,System.Globalization.NumberStyles.Float,System.Globalization.CultureInfo.InvariantCulture,out limit))
            limit=double.PositiveInfinity;
        foreach(var line in new Cycle(deck,always,limit).Run(draw))yield return line;
    }
}
