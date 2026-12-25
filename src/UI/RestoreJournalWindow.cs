using System;
using System.Linq;
using System.Windows;
using System.Windows.Controls;

public partial class AppWindow {
    static string FormatRestoreRecord(string line){
        var parts=line.Split('\t');
        if(parts.Length<5)return line;
        return parts[1]+"　"+parts[2]+"　"+parts[0].Split('.')[0]+Environment.NewLine+
            parts[3]+(parts.Length>5?Environment.NewLine+parts[5]:"");
    }
    void ShowRestoreJournal(){
        string[] lines;
        try{lines=RestoreJournal.Read();}
        catch(Exception ex){MessageBox.Show(this,"无法读取回档日志 · "+ex.Message);return;}
        var window=new Window{Title="回档日志",Owner=this,Icon=Icon,Width=840,Height=540,MinWidth=480,MinHeight=320,
            WindowStartupLocation=WindowStartupLocation.CenterOwner,Background=Background,Foreground=Appearance.Ink("#1D1D1F"),FontFamily=FontFamily,FontSize=16};
        var panel=new DockPanel{Margin=new Thickness(24)};
        var search=new TextBox{Padding=new Thickness(8,5,8,5),ToolTip="搜索游戏、槽位、备注、日期或结果"};
        var heading=Heading("回档日志",23);
        var count=new TextBlock{Margin=new Thickness(0,10,0,10)};
        foreach(var element in new FrameworkElement[]{heading,count,search}){
            DockPanel.SetDock(element,Dock.Top);panel.Children.Add(element);
        }
        var list=new ListBox{Margin=new Thickness(0,12,0,0),Background=Appearance.Ink("#FFFFFF"),Foreground=Appearance.Ink("#1D1D1F"),BorderThickness=new Thickness(0)};
        ScrollViewer.SetHorizontalScrollBarVisibility(list,ScrollBarVisibility.Disabled);
        var text=new FrameworkElementFactory(typeof(TextBlock));
        text.SetBinding(TextBlock.TextProperty,new System.Windows.Data.Binding("Label"));
        text.SetBinding(FrameworkElement.ToolTipProperty,new System.Windows.Data.Binding("Details"));
        text.SetValue(TextBlock.TextWrappingProperty,TextWrapping.Wrap);
        text.SetValue(TextBlock.MarginProperty,new Thickness(6));
        list.ItemTemplate=new DataTemplate{VisualTree=text};
        panel.Children.Add(list);
        Action filter=()=>{
            var matches=lines.Where(line=>line.IndexOf(search.Text.Trim(),StringComparison.OrdinalIgnoreCase)>=0)
                .Select(line=>new {Label=FormatRestoreRecord(line),Details=line.Replace("\t",Environment.NewLine)}).ToArray();
            list.ItemsSource=matches;
            count.Text=(lines.Length==0?"暂无回档记录":matches.Length+" / "+lines.Length+" 条")+"　搜索游戏、槽位、备注、日期或结果";
        };
        search.TextChanged+=(s,e)=>filter();filter();
        window.Content=panel;window.ShowDialog();
    }
}
