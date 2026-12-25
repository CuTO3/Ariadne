﻿using System;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Web.Script.Serialization;

internal sealed class WandWindow:Window {
    internal static readonly string Folder=Path.Combine(AppPaths.Backups,"noita-wands");
    static readonly Brush Gold=AppWindow.Brush("#FFDA83"),Paper=AppWindow.Brush("#E8E1DB"),Dark=AppWindow.Brush("#17131D");

    readonly JavaScriptSerializer json=new JavaScriptSerializer();

    internal static TextBlock Label(string text,double size=15,Brush ink=null){
        return new TextBlock{Text=text,FontSize=size,Foreground=ink??Paper,VerticalAlignment=VerticalAlignment.Center,
            TextWrapping=TextWrapping.Wrap,Margin=new Thickness(4,3,4,3)};
    }
    internal static Image Picture(ImageSource source,int w,int h){
        var image=new Image{Source=source,Width=w,Height=h,Stretch=Stretch.Uniform,Margin=new Thickness(3)};
        RenderOptions.SetBitmapScalingMode(image,BitmapScalingMode.NearestNeighbor);
        return image;
    }
    static readonly ControlTemplate ActionTemplate=(ControlTemplate)System.Windows.Markup.XamlReader.Parse(
            @"<ControlTemplate xmlns='http://schemas.microsoft.com/winfx/2006/xaml/presentation' TargetType='Button'>
                <Border Name='frame' BorderThickness='1' BorderBrush='#938064' Background='#241D27' Padding='12,8'>
                    <ContentPresenter HorizontalAlignment='Center'/>
                </Border>
                <ControlTemplate.Triggers>
                    <Trigger Property='IsMouseOver' Value='True'><Setter TargetName='frame' Property='Background' Value='#483448'/></Trigger>
                    <Trigger Property='IsKeyboardFocused' Value='True'><Setter TargetName='frame' Property='BorderBrush' Value='#FFD57C'/></Trigger>
                </ControlTemplate.Triggers>
            </ControlTemplate>");
    static Button ActionButton(string text,Action click){
        var button=new Button{Content=text,Cursor=System.Windows.Input.Cursors.Hand,
            Margin=new Thickness(0,0,8,4),Foreground=text=="删除配置"?AppWindow.Brush("#FF9186"):Gold};
        button.Template=ActionTemplate;
        button.Click+=(s,e)=>click();
        return button;
    }
    internal string SavedPath;
    internal WandWindow(Window owner,WandConfig w,string path=null){
        Owner=owner;Icon=owner.Icon;WindowStartupLocation=WindowStartupLocation.CenterOwner;
        Title="法杖配置 · "+w.Name;Width=Math.Min(900,SystemParameters.WorkArea.Width);Height=Math.Min(630,SystemParameters.WorkArea.Height);
        MinWidth=735;MinHeight=410;Background=Dark;UseLayoutRounding=true;
        TextOptions.SetTextRenderingMode(this,TextRenderingMode.Grayscale);FontFamily=NoitaTypography.Ember;FontSize=16;
        var layout=new DockPanel{Margin=new Thickness(16)};
        Content=layout;
        var left=new ScrollViewer{Content=WandCard.Detail(w),VerticalScrollBarVisibility=ScrollBarVisibility.Auto,Width=370,
            HorizontalContentAlignment=HorizontalAlignment.Left,Margin=new Thickness(0,0,14,0)};
        layout.Children.Add(left);
        var right=new DockPanel();
        layout.Children.Add(right);
        var actions=new WrapPanel{Margin=new Thickness(0,10,0,0)};
        DockPanel.SetDock(actions,Dock.Bottom);right.Children.Add(actions);
        var body=new StackPanel();
        right.Children.Add(new ScrollViewer{VerticalScrollBarVisibility=ScrollBarVisibility.Auto,Content=body});
        var name=Input(w.Name,60);
        var note=Input(w.Note,1500);note.AcceptsReturn=true;note.TextWrapping=TextWrapping.Wrap;
        note.MinHeight=72;note.MaxHeight=134;note.VerticalScrollBarVisibility=ScrollBarVisibility.Auto;
        body.Children.Add(Label("法杖名称",16,Gold));body.Children.Add(name);
        body.Children.Add(Label("备注",16,Gold));body.Children.Add(note);
        body.Children.Add(Label("施法解析",18,Gold));
        foreach(var line in WandAnalysis.Lines(w)){
            var block=NoitaNumbers.Apply(Label(line,15));
            block.LineHeight=21;
            block.Margin=new Thickness(9,7,9,7);
            body.Children.Add(new Border{Child=block,Background=AppWindow.Brush("#231E2B"),
                BorderBrush=AppWindow.Brush("#69513C"),BorderThickness=new Thickness(2,0,0,0),Margin=new Thickness(0,2,4,2)});
        }
        bool discard=false;
        Closing+=(s,e)=>{
            if(!discard&&SavedPath==null&&(note.Text!=(w.Note??"")||name.Text!=(w.Name??"")))
                e.Cancel=MessageBox.Show(this,"放弃尚未保存的修改？","法杖配置",MessageBoxButton.YesNo,MessageBoxImage.Question)!=MessageBoxResult.Yes;
        };
        PreviewKeyDown+=(s,e)=>{if(e.Key==System.Windows.Input.Key.Escape)Close();};
        actions.Children.Add(ActionButton(path==null?"保存到库":"保存修改",()=>{
            if(String.IsNullOrWhiteSpace(name.Text)){name.Focus();return;}
            try{
                var copy=json.Deserialize<WandConfig>(json.Serialize(w));copy.Name=name.Text.Trim();copy.Note=note.Text;
                Directory.CreateDirectory(Folder);
                string target=path??Path.Combine(Folder,Guid.NewGuid().ToString("N")+".json");
                string temp=target+"."+Guid.NewGuid().ToString("N")+".tmp";
                try{
                    File.WriteAllText(temp,json.Serialize(copy));
                    if(path==null)File.Move(temp,target);else File.Replace(temp,target,null);
                }finally{if(File.Exists(temp))File.Delete(temp);}
                SavedPath=target;Close();
                if(path==null)WandLibrary.Open(owner,target);
            }catch(Exception ex){MessageBox.Show(this,ex.Message,"保存失败");}
        }));
        if(path==null)actions.Children.Add(ActionButton("查看保存库",()=>{Close();if(!IsVisible)WandLibrary.Open(owner,null);}));
        else actions.Children.Add(ActionButton("删除配置",()=>{
            if(MessageBox.Show(this,"从保存库删除「"+w.Name+"」？游戏存档不受影响。","删除配置",MessageBoxButton.YesNo,MessageBoxImage.Warning)!=MessageBoxResult.Yes)return;
            try{File.Delete(path);discard=true;SavedPath="";Close();}
            catch(Exception ex){MessageBox.Show(this,ex.Message,"删除失败");}
        }));
        actions.Children.Add(ActionButton("关闭",Close));
    }
    static TextBox Input(string text,int max){
        return new TextBox{Text=text??"",MaxLength=max,Padding=new Thickness(8,6,8,6),Background=AppWindow.Brush("#100E0F"),
            Margin=new Thickness(0,1,4,10),CaretBrush=Paper,Foreground=Paper,BorderBrush=AppWindow.Brush("#917958")};
    }
}
