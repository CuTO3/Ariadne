using System;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

internal sealed class MapLayers:Border {
    static readonly Brush[] colors={Brushes.Gold,Brushes.Salmon,Brushes.LightSkyBlue,Brushes.White,Brushes.SpringGreen,Brushes.Plum,Brushes.Orange,Brushes.Turquoise};
    internal static Brush ColorFor(int index){return colors[(index-1)%colors.Length];}
    readonly Button[] buttons;
    readonly int all;
    public int Mask {get;private set;}
    public Action Changed;
    public bool Includes(int n){return n>0&&(Mask&(1<<(n-1)))!=0;}
    WrapPanel atlasBar;
    internal void ShowPins(WorldPins pins,bool live){
        if(live){
            atlasBar=(WrapPanel)Child;
            var terrain=atlasBar.Children[0];atlasBar.Children.RemoveAt(0);
            pins.Header.Children.Add(terrain);Child=pins.Bar;
        }else{
            var terrain=pins.Header.Children[0];pins.Header.Children.RemoveAt(0);
            atlasBar.Children.Insert(0,terrain);Child=atlasBar;
        }
    }
    public void Select(int single,int? mask=null){
        Mask=(mask??(single<=0||single>=buttons.Length?all:1<<(single-1)))&all;
        for(int i=0;i<buttons.Length;i++){
            bool on=i==0?Mask==all:Includes(i);
            buttons[i].Tag=on?"on":"off";
            MapChrome.Paint(buttons[i],on);
            System.Windows.Automation.AutomationProperties.SetItemStatus(buttons[i],on?"已选中":"未选中");
        }
        if(Changed!=null)Changed();
    }
    public MapLayers(DockPanel parent,string[] labels,Func<int,ImageSource> icon,int first){
        DockPanel.SetDock(this,Dock.Top);parent.Children.Add(this);
        SetResourceReference(BackgroundProperty,"ThemeFFFFFF");
        SetResourceReference(BorderBrushProperty,"MapEdge");BorderThickness=new Thickness(0,0,0,1);
        Padding=new Thickness(7,5,7,5);
        var wrap=new WrapPanel();Child=wrap;
        buttons=new Button[labels.Length];all=(1<<(labels.Length-1))-1;
        var template=(ControlTemplate)parent.FindResource("MapCompact");
        for(int i=0;i<=labels.Length;i++){
            int n=i;
            string title=i==0?"全选":i==labels.Length?"清空":labels[i];
            var b=new Button{Height=30,MinWidth=28,Margin=new Thickness(1),FontSize=15,Template=template,Padding=new Thickness(3,2,3,2),
                Cursor=System.Windows.Input.Cursors.Hand,ToolTip=title+(i>0&&i<labels.Length?" · 右键仅显示此类":"")};
            System.Windows.Automation.AutomationProperties.SetName(b,title);
            var image=i==0||i==labels.Length||icon==null?null:icon(i);
            if(icon==null&&i>0&&i<labels.Length){
                var line=new StackPanel{Orientation=Orientation.Horizontal,Margin=new Thickness(3,0,3,0)};
                var swatch=new System.Windows.Shapes.Ellipse{Width=10,Height=10,Fill=ColorFor(i),Margin=new Thickness(0,0,5,0)};
                swatch.SetResourceReference(System.Windows.Shapes.Shape.StrokeProperty,"Theme58677A");
                line.Children.Add(swatch);
                line.Children.Add(new TextBlock{Text=title});b.Content=line;
            }else if(image is System.Windows.Media.Imaging.CroppedBitmap){
                b.Template=(ControlTemplate)parent.FindResource("MapSymbol");
                b.Width=31;b.Height=34;
                b.Content=new Image{Source=image,Width=26,Height=26};
            }else if(image!=null){
                // Pale game glyphs need a stable backing, even on the daylight theme.
                var glyph=new Border{Background=AppWindow.Brush("#253346"),
                    Child=new Image{Source=image,Width=21,Height=22}};
                glyph.SetResourceReference(CornerRadiusProperty,"MapSmall");
                b.Content=glyph;
            }
            else b.Content=title;
            if(i<labels.Length)buttons[i]=b;
            else MapChrome.Paint(b,false);
            b.Click+=(s,e)=>Select(0,n==0?all:n==labels.Length?0:Mask^(1<<(n-1)));
            if(n>0&&n<labels.Length)b.MouseRightButtonUp+=(s,e)=>{e.Handled=true;Select(n);};
            wrap.Children.Add(b);
        }
        Select(first);
    }

    // A separate control: terrain is not a point category and never changes Mask.
    internal Action<bool> AddTerrain(bool available,Action<bool> changed){
        var group=new StackPanel{Orientation=Orientation.Horizontal,Margin=new Thickness(0,0,6,0)};
        ((WrapPanel)Child).Children.Insert(0,group);
        if(!available){
            var unavailable=new Button{Template=buttons[0].Template,Height=30,Margin=new Thickness(1),
                Content="地形不可用",IsEnabled=false,Padding=new Thickness(4,2,4,2),
                ToolTip="缺少匹配的 pieces-hd.webp 图集，或系统无法解码。当前仅显示房间示意图。"};
            MapChrome.Paint(unavailable,false);
            ToolTipService.SetShowOnDisabled(unavailable,true);
            group.Children.Add(unavailable);
        }
        var options=new Button[2];
        bool active=false;
        Action<bool> select=updated=>{
            for(int i=0;i<2;i++){
                bool on=updated==(i==1);
                var b=options[i];
                MapChrome.Paint(b,on);
                b.FontWeight=on?FontWeights.Bold:FontWeights.Normal;
                System.Windows.Automation.AutomationProperties.SetItemStatus(b,on?"已选中":"未选中");
            }
            if(active==updated)return;
            active=updated;changed(updated);
        };
        for(int i=0;i<2;i++){
            bool after=i==1;
            string name=after?"第三幕 · 地图已更新":"第二幕 · 地图更新前";
            var b=options[i]=new Button{Content=after?"Act III":"Act II",Template=buttons[0].Template,
                Height=30,MinWidth=58,Padding=new Thickness(3,2,3,2),Margin=new Thickness(1),FontSize=15,Cursor=System.Windows.Input.Cursors.Hand,
                ToolTip=name+"。切换地形和怪物初始位置，个人笔记共用。"};
            System.Windows.Automation.AutomationProperties.SetName(b,name);
            b.Click+=(s,e)=>select(after);
            group.Children.Add(b);
        }
        select(false);return select;
    }
}
