using System;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Animation;

public partial class AppWindow {
    Button refreshButton;
    void InstallRefreshButton(){
        refreshButton=(Button)body.FindName("RefreshLibrary");
        refreshButton.Click+=(s,e)=>RefreshLibrary();
        UpdateRefreshHint();
    }
    void UpdateRefreshHint(){
        refreshButton.ToolTip="刷新存档列表（"+shortcutKeys[ShortcutBindings.Refresh]+"）";
    }
    void RefreshLibrary(){
        if(busy||!refreshButton.IsEnabled||settings!=null)return;
        int ms=Transitions.Milliseconds;
        refreshButton.IsEnabled=false;
        try{
            Scan(true);
            if(ms>0){
                var rotation=new RotateTransform();
                ((UIElement)refreshButton.Content).RenderTransform=rotation;
                var spin=new DoubleAnimation(0,360,TimeSpan.FromMilliseconds(ms)){FillBehavior=FillBehavior.Stop};
                spin.Completed+=(s,e)=>refreshButton.IsEnabled=true;
                rotation.BeginAnimation(RotateTransform.AngleProperty,spin);
            }
        }catch{refreshButton.IsEnabled=true;throw;}
        if(ms<=0)refreshButton.IsEnabled=true;
    }
    static void Section(Panel rows,string title){
        var band=new StackPanel{Orientation=Orientation.Horizontal,HorizontalAlignment=HorizontalAlignment.Center,Margin=new Thickness(0,9,0,5)};
        for(int side=0;side<2;side++){
            if(side==1)band.Children.Add(new TextBlock{Text=title,FontSize=16,Opacity=.85,Margin=new Thickness(14,0,14,0)});
            var line=new Border{Width=72,Height=1,Opacity=.46,VerticalAlignment=VerticalAlignment.Center};
            line.SetResourceReference(Border.BackgroundProperty,"Theme58677A");
            band.Children.Add(line);
        }
        rows.Children.Add(band);
    }
    void ShowAbout(){
        var w=new Window{Owner=this,Icon=Icon,Title="关于归线",Width=510,Height=490,MinWidth=360,MinHeight=340,
            FontFamily=FontFamily,Foreground=Foreground,WindowStartupLocation=WindowStartupLocation.CenterOwner};
        w.SetResourceReference(BackgroundProperty,"ThemeFFFFFF");
        var panel=new StackPanel{Margin=new Thickness(30,18,30,24)};
        w.Content=new ScrollViewer{Content=panel,VerticalScrollBarVisibility=ScrollBarVisibility.Auto};
        Action<string,double> line=(text,size)=>panel.Children.Add(new TextBlock{Text=text,TextWrapping=TextWrapping.Wrap,
            TextAlignment=TextAlignment.Center,FontSize=size,Margin=new Thickness(0,4,0,4)});
        line("归 线",24);line("ARIADNE",34);
        line("完整版  ·  "+File.GetLastWriteTime(typeof(AppWindow).Assembly.Location).ToString("yyyy.MM.dd")+" 构建",15);
        panel.Children.Add(Choice("项目主页  ↗",()=>{
            try{System.Diagnostics.Process.Start("https://github.com/CuTO3/Ariadne");}
            catch(Exception ex){MessageBox.Show(w,ex.Message);}
        }));
        Section(panel,"特别鸣谢");
        line("SilksongCompletionMap · Pharloom Calculator · Fusion Pixel",16);
        Section(panel,"地图资源许可");
        foreach(string key in new[]{"MapLicense","NoitaLicense"}){
            using(var stream=typeof(AppWindow).Assembly.GetManifestResourceStream(key)){
                if(stream==null)continue;
                using(var reader=new StreamReader(stream))line(reader.ReadToEnd().Trim(),14);
            }
        }
        panel.Children.Add(Choice("返回",()=>w.Close()));
        w.ShowDialog();
    }
}