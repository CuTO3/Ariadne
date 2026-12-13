using System;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Threading.Tasks;

public partial class AppWindow {
    Button silkButton;
    void ShowSilkChecklist(){
        var slot=Current;
        if(slot==null||slot.Preset!="silksong"||!slot.Live)return;
        var w=new Window{Owner=this,Icon=Icon,Title="丝之歌 · 探索清单",Width=880,Height=650,MinWidth=680,MinHeight=430,
            WindowStartupLocation=WindowStartupLocation.CenterOwner,Background=Background,FontFamily=FontFamily,FontSize=14};
        var panel=new DockPanel{Margin=new Thickness(22)};
        w.Content=panel;
        var head=new StackPanel();DockPanel.SetDock(head,Dock.Top);panel.Children.Add(head);
        head.Children.Add(Heading(slot.Name,21));
        var tools=new DockPanel{Margin=new Thickness(0,14,0,10)};head.Children.Add(tools);
        var category=new ComboBox{Width=164,Margin=new Thickness(0,0,8,0)};
        var state=new ComboBox{Width=110,Margin=new Thickness(0,0,8,0),ItemsSource=new[]{"全部状态","未达成","已达成"},SelectedIndex=0};
        var search=new TextBox{Padding=new Thickness(6),ToolTip="搜索名称、房间或原始字段"};
        tools.Children.Add(category);tools.Children.Add(state);
        tools.Children.Add(new TextBlock{Text="搜索  ",VerticalAlignment=VerticalAlignment.Center});tools.Children.Add(search);
        var summary=new TextBlock{Text="正在读取…",Margin=new Thickness(0,0,0,10),TextWrapping=TextWrapping.Wrap};
        head.Children.Add(summary);
        var table=new DataGrid{IsReadOnly=true,CanUserAddRows=false,AutoGenerateColumns=false,RowHeight=32,Background=Brush("White"),
            BorderThickness=new Thickness(0),GridLinesVisibility=DataGridGridLinesVisibility.Horizontal,HorizontalGridLinesBrush=Brush("#EEF1F5"),HeadersVisibility=DataGridHeadersVisibility.Column};
        foreach(var key in new[]{"State","Group","Name","Key"})
            table.Columns.Add(new DataGridTextColumn{Header=key=="State"?"状态":key=="Group"?"分类":key=="Name"?"项目 / 房间":"存档标记",
                Binding=new System.Windows.Data.Binding(key),Width=key=="State"?new DataGridLength(80):key=="Group"?new DataGridLength(106):new DataGridLength(key=="Name"?1:1.45,DataGridLengthUnitType.Star)});
        panel.Children.Add(table);
        w.Loaded+=async (s,e)=>{
            try{
                var rows=await Task.Run(()=>SilkChecklist.Read(slot,slot.Source));
                if(!w.IsVisible)return;
                var groups=rows.Select(x=>x.Group).Distinct().ToList();
                category.ItemsSource=new[]{"全部分类"}.Concat(groups).ToList();category.SelectedIndex=0;
                Action update=()=>{
                    var filtered=rows.Where(x=>category.SelectedIndex==0||x.Group==(string)category.SelectedItem).ToList();
                    string term=search.Text.Trim();
                    var visible=filtered.Where(x=>(state.SelectedIndex==0||x.Done==(state.SelectedIndex==2))&&
                        (x.Name+" "+x.Key+" "+x.Group).IndexOf(term,StringComparison.OrdinalIgnoreCase)>=0).ToList();
                    summary.Text="已达成 "+filtered.Count(x=>x.Done)+" / "+filtered.Count+" 项    ·    当前显示 "+visible.Count+" 项    ·    仅统计此存档中可读取的标记";
                    table.ItemsSource=visible;
                };
                category.SelectionChanged+=(a,b)=>update();state.SelectionChanged+=(a,b)=>update();search.TextChanged+=(a,b)=>update();update();
            }catch(Exception ex){summary.Text="读取失败 · "+ex.Message;}
        };
        w.ShowDialog();
    }
}
