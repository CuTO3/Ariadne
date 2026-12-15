using System;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

internal sealed partial class ValleyBook {
    // Save order differs from the order of rows in the skills menu.
    static readonly string[] names={"耕种","钓鱼","采集","采矿","战斗"};
    static readonly string[] jobs=("畜牧人 农耕人 鸡舍大师 牧羊人 工匠 农业学家 "+
        "渔夫 捕猎者 垂钓者 海盗 水手 诱饵大师 护林人 收集者 伐木工人 萃取者 植物学家 追踪者 "+
        "矿工 地质学家 铁匠 勘探者 挖掘者 宝石专家 战士 侦查员 野蛮人 防御者 特技者 亡命徒").Split(' ');
    FrameworkElement SkillPage(){
        var board=new StackPanel{Width=942};
        var left=new StackPanel{Width=202,VerticalAlignment=VerticalAlignment.Center};
        var heading=Text(farm.Player,24);heading.FontWeight=FontWeights.Bold;
        left.Children.Add(heading);left.Children.Add(Text(farm.Farm+" 农场",18));
        int upgrade;
        int.TryParse(farm.House,out upgrade);
        var house=Picture(ValleyArt.Sprite("houses",16,144*Math.Max(0,Math.Min(2,upgrade)),144,144),112);
        house.HorizontalAlignment=HorizontalAlignment.Left;house.Margin=new Thickness(0,13,0,13);left.Children.Add(house);
        left.Children.Add(Text("累计收入",16));left.Children.Add(Text(farm.Earnings,22));
        var body=new DockPanel();body.Children.Add(left);
        var lines=new StackPanel();body.Children.Add(lines);
        foreach(int id in new[]{0,3,2,1,4}){
            int level=farm.Skills[names[id]];
            var line=new StackPanel{Orientation=Orientation.Horizontal,Height=61,ToolTip="累计经验  "+farm.Experience[id]};
            var label=Text(names[id],21);label.Width=62;line.Children.Add(label);
            line.Children.Add(Picture(ValleyArt.Sprite("Cursors",new[]{10,20,60,30,120}[id],428,10,10),31));
            for(int n=1;n<=10;n++){
                bool tier=n%5==0;
                var block=Rim(null,n<=level?Paint("EE8833"):Paint("E2B97C"),edge,2);
                block.Width=tier?42:26;block.Height=tier?42:31;block.Margin=new Thickness(5,0,0,0);
                if(tier){
                    int job=Enumerable.Range(id*6+(n==5?0:2),n==5?2:4).Where(farm.Professions.Contains).DefaultIfEmpty(-1).First();
                    if(job>=0){
                        block.Child=Picture(ValleyArt.Sprite("Cursors",16*(job%6),624+16*(job/6),16,16),32);
                        block.Background=light;block.ToolTip=jobs[job];
                    }else block.ToolTip=n+" 级 · "+(level>=n?"待选择职业":"未解锁");
                }
                line.Children.Add(block);
            }
            var number=Text(level.ToString(),21);number.Width=50;number.TextAlignment=TextAlignment.Center;line.Children.Add(number);
            var career=String.Join(" · ",Enumerable.Range(id*6,6).Where(farm.Professions.Contains).Select(j=>jobs[j]));
            var note=Text(career,16);note.Width=173;line.Children.Add(note);
            if(farm.Mastered.Contains(id)){
                var star=Text("★",25,Paint("AE5317"));star.ToolTip=names[id]+"精通已领取";line.Children.Add(star);
            }
            lines.Children.Add(line);
        }
        board.Children.Add(body);
        board.Children.Add(new Border{Height=2,Background=wood,Margin=new Thickness(0,10,0,16)});
        int rank=farm.MasteryLevel;
        bool unlocked=farm.Skills.Values.All(v=>v>=10)||farm.MasteryXp>0;
        var title=Text("精通   "+rank+" / 5         "+(!unlocked?"所有技能达到 10 级后解锁":
            "累计经验  "+farm.MasteryXp.ToString("N0")+(rank==5?"   ·   已满级":" / "+ValleyFarm.Thresholds[rank+1].ToString("N0"))+
            "         可领取  "+Math.Max(0,rank-Math.Max(farm.MasterySpent,farm.Mastered.Count))),18);
        board.Children.Add(title);
        var track=new Grid{Width=936,Height=14};
        int floor=ValleyFarm.Thresholds[rank];
        double progress=rank==5?1:Math.Max(0,farm.MasteryXp-floor)/(double)(ValleyFarm.Thresholds[rank+1]-floor);
        track.Children.Add(new Border{HorizontalAlignment=HorizontalAlignment.Left,Width=936*progress,Background=Paint("77AD39")});
        var bar=Rim(track,slot,edge,2);bar.Margin=new Thickness(0,9,0,13);board.Children.Add(bar);
        var mastery=new StackPanel{Orientation=Orientation.Horizontal};
        foreach(int id in new[]{0,3,2,1,4}){
            bool earned=farm.Mastered.Contains(id);
            var item=Text(names[id]+"精通  "+(earned?"已领取":"未领取"),16,earned?Paint("345E15"):ink);
            item.TextAlignment=TextAlignment.Center;
            var tile=Rim(item,earned?light:slot,wood,1,8);tile.Width=181;tile.Margin=new Thickness(3);mastery.Children.Add(tile);
        }
        board.Children.Add(mastery);
        return new Viewbox{Child=board,Stretch=Stretch.Uniform,Margin=new Thickness(10)};
    }
}
