using System;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Shapes;
using Card=WandConfig.Card;

internal static class WandCard {
    static readonly NoitaIcons art=OtherChecklists.noitaArt.Value;
    static readonly Brush Paper=AppWindow.Brush("#EEE9DF"),Gold=AppWindow.Brush("#FFD57C"),
        Green=AppWindow.Brush("#9BEC77"),Red=AppWindow.Brush("#FF8582"),Line=AppWindow.Brush("#94805F");
    static TextBlock Text(string s,Brush color=null,double size=16){
        return new TextBlock{Text=s,FontSize=size,Foreground=color??Paper,VerticalAlignment=VerticalAlignment.Center,
            Margin=new Thickness(3,1,3,1),TextTrimming=TextTrimming.CharacterEllipsis};
    }
    static Border Frame(UIElement child){
        var b=new Border{Child=child,Background=AppWindow.Brush("#100E0F"),BorderBrush=Line,BorderThickness=new Thickness(2),
            Padding=new Thickness(11),Margin=new Thickness(0,2,0,3),UseLayoutRounding=true};
        TextBlock.SetFontFamily(b,NoitaTypography.Ember);
        TextOptions.SetTextRenderingMode(b,TextRenderingMode.Grayscale);
        return b;
    }
    static FrameworkElement Cell(Card c,int size){
        string kind=c==null?"":WandAnalysis.Kind(c);
        var color=kind=="修正"?"#473043":kind=="多重施法"?"#26304B":kind=="投射物"?"#422525":"#342723";
        var grid=new Grid{Width=size-3,Height=size-3,Margin=new Thickness(1.5),Background=AppWindow.Brush(color)};
        grid.Children.Add(new Rectangle{Stroke=AppWindow.Brush(c==null?"#795043":"#946858"),StrokeThickness=1.5,
            StrokeDashArray=c==null?new DoubleCollection{2,1}:null});
        if(c==null)return grid;
        var icon=art.Get(c.Sprite)??art.Get(WandAnalysis.Sprite(c.Id));
        if(icon!=null){
            var image=WandWindow.Picture(icon,size-8,size-8);image.Margin=new Thickness(0);
            if(c.Uses==0&&!c.Permanent)image.Opacity=.45;
            grid.Children.Add(image);
        }else{
            var label=Text(c.Name,Paper,16);label.TextAlignment=TextAlignment.Center;grid.Children.Add(label);
        }
        if(c.Uses>=0&&!c.Permanent){
            var n=NoitaNumbers.Apply(Text(c.Uses.ToString(),c.Uses==0?Red:Paper,12),true);
            n.Margin=new Thickness(0);n.Background=AppWindow.Brush("#D8100D12");
            n.VerticalAlignment=VerticalAlignment.Top;n.HorizontalAlignment=HorizontalAlignment.Left;grid.Children.Add(n);
        }
        grid.ToolTip=new NoitaSpellTip(c);
        ToolTipService.SetInitialShowDelay(grid,140);ToolTipService.SetShowDuration(grid,30000);
        return grid;
    }
    static void Deck(Panel panel,WandConfig w,bool detail){
        var fixedCards=w.Cards.Where(c=>c.Permanent).ToArray();
        if(detail&&fixedCards.Length>0){
            var row=new WrapPanel{Margin=new Thickness(0,4,0,4)};
            row.Children.Add(Text("常驻施放   ",Gold));
            foreach(var c in fixedCards)row.Children.Add(Cell(c,detail?36:30));
            panel.Children.Add(row);
        }
        int slots=Math.Min(256,w.Slots);
        if(slots==0)return;
        var cards=new WrapPanel{Margin=new Thickness(0,7,0,0)};
        var bySlot=w.Cards.Where(c=>!c.Permanent).ToLookup(c=>c.Slot);
        for(int i=0;i<slots;i++)cards.Children.Add(Cell(bySlot[i].FirstOrDefault(),detail?36:30));
        panel.Children.Add(cards);
    }
    internal static Border Summary(WandConfig w){
        var body=new StackPanel();
        var head=new DockPanel();
        head.Children.Add(WandWindow.Picture(art.Get(w.Sprite),102,40));
        var stats=new StackPanel{Margin=new Thickness(14,0,16,0)};
        foreach(var pair in new[]{new[]{"乱序",w.Shuffle},new[]{"每次施放",w.Draw}}){
            var line=new StackPanel{Orientation=Orientation.Horizontal};
            var key=Text(pair[0]);key.Width=90;line.Children.Add(key);
            line.Children.Add(NoitaNumbers.Apply(Text(pair[1])));stats.Children.Add(line);
        }
        stats.Width=130;
        head.Children.Add(stats);
        if(w.Cards.Any(c=>c.Permanent)){
            var fixedRow=new WrapPanel{VerticalAlignment=VerticalAlignment.Center,MaxWidth=165};
            fixedRow.Children.Add(Text("常驻",Gold,14));
            foreach(var card in w.Cards.Where(c=>c.Permanent))fixedRow.Children.Add(Cell(card,30));
            DockPanel.SetDock(fixedRow,Dock.Right);head.Children.Add(fixedRow);
        }
        var title=new StackPanel{VerticalAlignment=VerticalAlignment.Center};
        title.Children.Add(Text(w.Name,Gold,17));
        if(!String.IsNullOrWhiteSpace(w.Note))title.Children.Add(Text(w.Note.Replace("\r","").Replace('\n',' '),Paper,14));
        head.Children.Add(title);body.Children.Add(head);
        Deck(body,w,false);
        var frame=Frame(body);
        var tip=new ToolTip{Padding=new Thickness(0),BorderThickness=new Thickness(0),Background=Brushes.Transparent,
            Placement=System.Windows.Controls.Primitives.PlacementMode.Right};
        frame.ToolTip=tip;
        frame.ToolTipOpening+=(s,e)=>{if(tip.Content==null)tip.Content=Detail(w);};
        ToolTipService.SetInitialShowDelay(frame,320);
        ToolTipService.SetShowDuration(frame,30000);
        return frame;
    }
    internal static void Stat(Panel panel,string key,string title,string value,Brush color){
        var row=new StackPanel{Orientation=Orientation.Horizontal};
        var icon=WandWindow.Picture(art.Get("data/ui_gfx/inventory/icon_"+key+".png"),18,18);
        icon.Margin=new Thickness(1,2,6,2);row.Children.Add(icon);
        var label=Text(title);label.Width=112;row.Children.Add(label);
        row.Children.Add(NoitaNumbers.Apply(Text(String.IsNullOrEmpty(value)?"—":value,color)));
        panel.Children.Add(row);
    }
    internal static Border Detail(WandConfig w){
        var body=new StackPanel{Width=324};
        body.Children.Add(Text(w.Name,Gold,18));
        var top=new DockPanel{Margin=new Thickness(0,10,0,6)};
        var portrait=WandWindow.Picture(art.Get(w.Sprite),150,48);
        portrait.LayoutTransform=new RotateTransform(90);
        DockPanel.SetDock(portrait,Dock.Right);top.Children.Add(portrait);
        var stats=new StackPanel();
        Stat(stats,"gun_shuffle","乱序",w.Shuffle,w.Shuffle=="是"?Red:Green);
        Stat(stats,"gun_actions_per_round","每次施放",w.Draw,Green);
        Stat(stats,"fire_rate_wait","施放延迟",w.Delay,Paper);
        Stat(stats,"reload_time","充能时间",w.Reload,Paper);
        Stat(stats,"mana_max","法力上限",w.MaxMana,Green);
        Stat(stats,"mana_charge_speed","法力回复",w.Charge,Green);
        Stat(stats,"gun_capacity","容量",w.Slots.ToString(),Green);
        Stat(stats,"spread_degrees","散射角度",String.IsNullOrEmpty(w.Spread)?"—":w.Spread+"°",Paper);
        double speed;
        if(double.TryParse(w.Speed,System.Globalization.NumberStyles.Float,System.Globalization.CultureInfo.InvariantCulture,out speed)&&speed!=1)
            Stat(stats,"speed_multiplier","速度倍率",speed.ToString("0.###")+" ×",Paper);
        top.Children.Add(stats);body.Children.Add(top);Deck(body,w,true);
        var frame=Frame(body);frame.VerticalAlignment=VerticalAlignment.Top;return frame;
    }
}
