using System;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

internal sealed class MapLayers:Border {
    readonly Button[] buttons;
    readonly int all;
    readonly bool themed;
    public int Mask {get;private set;}
    public Action Changed;
    public bool Includes(int n){return n>0&&(Mask&(1<<(n-1)))!=0;}
    public void Select(int single,int? mask=null){
        Mask=(mask??(single<=0||single>=buttons.Length?all:1<<(single-1)))&all;
        for(int i=0;i<buttons.Length;i++){
            bool on=i==0?Mask==all:Includes(i);
            buttons[i].Opacity=on?1:themed ? .8 : .58;
            buttons[i].Background=AppWindow.Brush(themed?(on?"#E5F0FF":"#FFFFFF"):(on?"#244763":"#17293E"));
            buttons[i].BorderBrush=AppWindow.Brush(themed?(on?"#104C97":"#CAD3DE"):(on?"#75C7F8":"#3F546C"));
        }
        if(Changed!=null)Changed();
    }
    public MapLayers(DockPanel parent,string[] labels,Func<int,ImageSource> icon,int first,bool themed=false){
        this.themed=themed;
        DockPanel.SetDock(this,Dock.Top);parent.Children.Add(this);
        Background=AppWindow.Brush(themed?"#FFFFFF":"#101C2B");Padding=new Thickness(7,5,7,5);
        var wrap=new WrapPanel();Child=wrap;
        buttons=new Button[labels.Length];all=(1<<(labels.Length-1))-1;
        var template=(ControlTemplate)System.Windows.Markup.XamlReader.Parse(@"<ControlTemplate xmlns='http://schemas.microsoft.com/winfx/2006/xaml/presentation' xmlns:x='http://schemas.microsoft.com/winfx/2006/xaml' TargetType='Button'>
          <Border x:Name='b' BorderThickness='1' CornerRadius='5' Background='{TemplateBinding Background}' BorderBrush='{TemplateBinding BorderBrush}' Padding='3,2'><ContentPresenter HorizontalAlignment='Center' VerticalAlignment='Center'/></Border>
          <ControlTemplate.Triggers><Trigger Property='IsMouseOver' Value='True'><Setter TargetName='b' Property='BorderBrush' Value='"+(themed?"{DynamicResource Theme104C97}":"White")+@"'/></Trigger></ControlTemplate.Triggers>
        </ControlTemplate>");
        for(int i=0;i<=labels.Length;i++){
            int n=i;
            string title=i==0?"全选":i==labels.Length?"清空":labels[i];
            var b=new Button{Height=30,MinWidth=28,Margin=new Thickness(1),FontSize=15,Template=template,Foreground=themed?AppWindow.Brush("#1D1D1F"):Brushes.White,
                Cursor=System.Windows.Input.Cursors.Hand,ToolTip=title+(i>0&&i<labels.Length?" · 右键仅显示此类":"")};
            System.Windows.Automation.AutomationProperties.SetName(b,title);
            var image=i==0||i==labels.Length||icon==null?null:icon(i);
            if(icon==null&&i>0&&i<labels.Length){
                var line=new StackPanel{Orientation=Orientation.Horizontal,Margin=new Thickness(3,0,3,0)};
                line.Children.Add(new System.Windows.Shapes.Ellipse{Width=10,Height=10,Fill=new Brush[]{null,Brushes.Gold,Brushes.Salmon,Brushes.LightSkyBlue,Brushes.White,Brushes.SpringGreen}[i],Margin=new Thickness(0,0,5,0)});
                line.Children.Add(new TextBlock{Text=title});b.Content=line;
            }else if(themed&&image!=null){
                // Pale game glyphs need a stable backing, even on the daylight theme.
                b.Content=new Border{Background=AppWindow.Brush("#253346"),CornerRadius=new CornerRadius(3),
                    Child=new Image{Source=image,Width=21,Height=22}};
            }else if(image!=null)b.Content=new Image{Source=image,Width=21,Height=22};
            else b.Content=title;
            if(i<labels.Length)buttons[i]=b;
            else{b.Background=AppWindow.Brush(themed?"#FFFFFF":"#17293E");b.BorderBrush=AppWindow.Brush(themed?"#CAD3DE":"#3F546C");}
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
                Content="地形不可用",IsEnabled=false,Background=AppWindow.Brush("#FFFFFF"),
                Foreground=AppWindow.Brush("#58677A"),BorderBrush=AppWindow.Brush("#CAD3DE"),
                ToolTip="缺少匹配的 pieces-hd.webp 图集，或系统无法解码。当前仅显示房间示意图。"};
            ToolTipService.SetShowOnDisabled(unavailable,true);
            group.Children.Add(unavailable);return ignored=>{};
        }
        var options=new Button[2];
        bool active=false;
        Action<bool> select=updated=>{
            for(int i=0;i<2;i++){
                bool on=updated==(i==1);
                var b=options[i];
                b.Background=AppWindow.Brush(on?"#E5F0FF":"#FFFFFF");
                b.Foreground=AppWindow.Brush(on?"#104C97":"#58677A");
                b.BorderBrush=AppWindow.Brush(on?"#104C97":"#CAD3DE");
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
                Height=30,MinWidth=58,Margin=new Thickness(1),FontSize=15,Cursor=System.Windows.Input.Cursors.Hand,
                ToolTip=name+"。仅预览地形，点位与笔记共用，不代表当前剧情进度。"};
            System.Windows.Automation.AutomationProperties.SetName(b,name);
            b.Click+=(s,e)=>select(after);
            group.Children.Add(b);
        }
        select(false);return select;
    }
}
