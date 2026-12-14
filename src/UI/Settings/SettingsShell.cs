using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Markup;
using System.Windows.Media;

public partial class AppWindow {
    Grid settings;
    DockPanel settingsPane;
    Action settingsBack;
    Func<bool> leaveSettings;
    bool settingsFromHome;
    static readonly FontFamily SettingsFont=new FontFamily("Microsoft YaHei UI, Segoe UI");
    static readonly ControlTemplate SettingsButtonTemplate=(ControlTemplate)XamlReader.Parse(@"
<ControlTemplate xmlns='http://schemas.microsoft.com/winfx/2006/xaml/presentation' xmlns:x='http://schemas.microsoft.com/winfx/2006/xaml' TargetType='Button'>
 <Border x:Name='Edge' CornerRadius='7' Background='{TemplateBinding Background}' BorderBrush='{TemplateBinding BorderBrush}' BorderThickness='1' Padding='{TemplateBinding Padding}'>
  <ContentPresenter HorizontalAlignment='{TemplateBinding HorizontalContentAlignment}' VerticalAlignment='Center'/>
 </Border>
 <ControlTemplate.Triggers>
  <Trigger Property='IsMouseOver' Value='True'><Setter TargetName='Edge' Property='BorderBrush' Value='{DynamicResource Theme3974B4}'/></Trigger>
  <Trigger Property='IsKeyboardFocused' Value='True'><Setter TargetName='Edge' Property='BorderBrush' Value='{DynamicResource Theme3974B4}'/></Trigger>
  <Trigger Property='IsPressed' Value='True'><Setter TargetName='Edge' Property='Opacity' Value='.72'/></Trigger>
  <Trigger Property='IsEnabled' Value='False'><Setter Property='Opacity' Value='.45'/></Trigger>
 </ControlTemplate.Triggers>
</ControlTemplate>");
    bool CanLeaveSettings(){return leaveSettings==null||leaveSettings();}
    void SettingsNavigate(Action next){if(CanLeaveSettings())next();}
    void ReturnToApp(){
        Transitions.Before(this);
        body.Children.Remove(settings);settings=null;settingsPane=null;settingsBack=null;leaveSettings=null;
        AllowDrop=!settingsFromHome;
        foreach(UIElement child in body.Children)if(child!=landing&&child!=body.FindName("WindowActions")){
            child.Opacity=settingsFromHome?0:1;child.IsEnabled=!settingsFromHome;
        }
        landing.Visibility=settingsFromHome?Visibility.Visible:Visibility.Collapsed;
        if(settingsFromHome)landing.Focus();else slotList.Focus();
    }
    Button SettingsButton(string label,Action click,bool selected=false,bool primary=false){
        var button=new Button{Content=label,Template=SettingsButtonTemplate,Padding=new Thickness(12,6,12,6),
            MinHeight=33,FontSize=13,Cursor=Cursors.Hand,HorizontalContentAlignment=HorizontalAlignment.Center};
        button.SetResourceReference(Control.ForegroundProperty,primary?"PrimaryInk":"Theme1D1D1F");
        button.SetResourceReference(Control.BackgroundProperty,primary?"PrimaryFill":selected?"ThemeE5F0FF":"ThemeFFFFFF");
        button.SetResourceReference(Control.BorderBrushProperty,selected?"Theme3974B4":"ThemeCAD3DE");
        button.Click+=(s,e)=>click();
        return button;
    }
    static TextBlock SettingsText(string value,int size,bool bold=false,bool muted=false){
        var text=new TextBlock{Text=value,FontSize=size,TextWrapping=TextWrapping.Wrap,
            FontWeight=bold?FontWeights.SemiBold:FontWeights.Normal};
        text.SetResourceReference(TextBlock.ForegroundProperty,muted?"Theme58677A":"Theme1D1D1F");
        return text;
    }
    static Border SettingsSurface(UIElement content,Thickness padding){
        var border=new Border{Child=content,Padding=padding,CornerRadius=new CornerRadius(11),BorderThickness=new Thickness(1)};
        border.SetResourceReference(Border.BackgroundProperty,"ThemeFFFFFF");
        border.SetResourceReference(Border.BorderBrushProperty,"ThemeDEE3EA");
        return border;
    }
    StackPanel SettingsPage(string title,string subtitle,int section,Action back,bool sidebar=true){
        Transitions.Before(this);
        if(settings==null)settingsFromHome=landing.Visibility==Visibility.Visible;
        else body.Children.Remove(settings);
        landing.Visibility=Visibility.Collapsed;AllowDrop=false;
        foreach(UIElement child in body.Children)if(child!=landing&&child!=body.FindName("WindowActions")){
            child.Opacity=0;child.IsEnabled=false;
        }
        leaveSettings=null;settingsBack=back;
        settings=new Grid{Focusable=true,FocusVisualStyle=null,Margin=new Thickness(-28,-20,-28,-20)};
        System.Windows.Documents.TextElement.SetFontFamily(settings,SettingsFont);
        settings.SetResourceReference(Panel.BackgroundProperty,"Page");
        Panel.SetZIndex(settings,10);Grid.SetRowSpan(settings,4);body.Children.Add(settings);

        var shell=new DockPanel{Margin=new Thickness(30,20,30,22),MaxWidth=1230};
        settings.Children.Add(shell);
        var top=new StackPanel{Orientation=Orientation.Horizontal,Margin=new Thickness(0,0,0,20)};
        var exit=SettingsButton("← 返回",()=>SettingsNavigate(settingsBack));
        System.Windows.Shell.WindowChrome.SetIsHitTestVisibleInChrome(exit,true);
        top.Children.Add(exit);
        var name=SettingsText("设置",25,true);name.Margin=new Thickness(15,0,0,0);name.VerticalAlignment=VerticalAlignment.Center;
        name.SetResourceReference(TextBlock.FontFamilyProperty,"Heading");top.Children.Add(name);
        var ornament=new Image{Width=104,Height=17,Margin=new Thickness(12,3,0,0),IsHitTestVisible=false};
        ornament.SetResourceReference(Image.SourceProperty,"HollowTop");ornament.SetResourceReference(VisibilityProperty,"NightOnly");top.Children.Add(ornament);
        DockPanel.SetDock(top,Dock.Top);shell.Children.Add(top);

        if(sidebar){
            var side=new DockPanel{Width=180};
            var guide=SettingsButton("使用教程  ↗",ShowGuide);guide.HorizontalContentAlignment=HorizontalAlignment.Left;
            DockPanel.SetDock(guide,Dock.Bottom);side.Children.Add(guide);
            var groups=new StackPanel();side.Children.Add(groups);
            var context=SettingsText("当前游戏",11,false,true);context.Margin=new Thickness(2,0,0,7);groups.Children.Add(context);
            var current=SettingsText(LibraryGame==null?"暂无游戏":LibraryGame.Name,14,true);
            current.TextWrapping=TextWrapping.NoWrap;current.TextTrimming=TextTrimming.CharacterEllipsis;
            current.ToolTip=current.Text;groups.Children.Add(current);
            var picker=SettingsButton("切换 / 管理游戏  ›",()=>SettingsNavigate(()=>ListGames(true)));
            picker.Margin=new Thickness(0,9,0,18);picker.HorizontalContentAlignment=HorizontalAlignment.Left;groups.Children.Add(picker);
            var destinations=new Action[]{StorageOptions,VideoOptions,StartupOptions};
            var labels=new[]{"存档与备份","外观","启动"};
            for(int i=0;i<labels.Length;i++){
                var destination=destinations[i];
                bool active=i==section;
                var nav=SettingsButton(labels[i],()=>{if(!active)SettingsNavigate(destination);},active);
                nav.Margin=new Thickness(0,0,0,6);nav.HorizontalContentAlignment=HorizontalAlignment.Left;
                nav.IsEnabled=LibraryGame!=null;groups.Children.Add(nav);
            }
            var rail=SettingsSurface(side,new Thickness(13));rail.Margin=new Thickness(0,0,18,0);
            DockPanel.SetDock(rail,Dock.Left);shell.Children.Add(rail);
        }

        settingsPane=new DockPanel();
        shell.Children.Add(SettingsSurface(settingsPane,new Thickness(0)));
        var header=new StackPanel{Margin=new Thickness(22,17,22,11)};
        header.Children.Add(SettingsText(title,22,true));
        var sub=SettingsText(subtitle,12,false,true);sub.Margin=new Thickness(0,5,0,0);header.Children.Add(sub);
        DockPanel.SetDock(header,Dock.Top);settingsPane.Children.Add(header);
        var rows=new StackPanel{Margin=new Thickness(22,0,22,12)};
        var scroll=new ScrollViewer{Content=rows,VerticalScrollBarVisibility=ScrollBarVisibility.Auto,HorizontalScrollBarVisibility=ScrollBarVisibility.Disabled};
        settingsPane.Children.Add(scroll);
        settings.PreviewKeyDown+=(s,e)=>{
            if(e.Key!=Key.Escape||e.Handled||e.OriginalSource is TextBox||e.OriginalSource is ComboBox)return;
            e.Handled=true;SettingsNavigate(settingsBack);
        };
        settings.Focus();
        return rows;
    }
    void SettingsFooter(string description,out TextBlock note,out Button apply,Action save){
        var bar=new DockPanel{LastChildFill=true};
        apply=SettingsButton("应用",save,false,true);apply.MinWidth=84;
        DockPanel.SetDock(apply,Dock.Right);bar.Children.Add(apply);
        note=SettingsText(description,12,false,true);note.VerticalAlignment=VerticalAlignment.Center;note.Margin=new Thickness(0,0,10,0);
        bar.Children.Add(note);
        var footer=new Border{Child=bar,Padding=new Thickness(22,10,22,10),BorderThickness=new Thickness(0,1,0,0)};
        footer.SetResourceReference(Border.BorderBrushProperty,"ThemeDEE3EA");
        DockPanel.SetDock(footer,Dock.Bottom);
        settingsPane.Children.Insert(settingsPane.Children.Count-1,footer);
    }
    static void SettingsRow(Panel rows,string title,string hint,UIElement control,UIElement detailContent=null){
        var line=new DockPanel();
        if(control!=null){
            DockPanel.SetDock(control,Dock.Right);line.Children.Add(control);
            var element=control as FrameworkElement;if(element!=null)element.VerticalAlignment=VerticalAlignment.Center;
        }
        var copy=new StackPanel{VerticalAlignment=VerticalAlignment.Center,Margin=new Thickness(0,0,14,0)};
        copy.Children.Add(SettingsText(title,15,true));
        if(!String.IsNullOrEmpty(hint)){
            var detail=SettingsText(hint,12,false,true);detail.Margin=new Thickness(0,3,0,0);copy.Children.Add(detail);
        }
        if(detailContent!=null)copy.Children.Add(detailContent);
        line.Children.Add(copy);
        var row=new Border{Child=line,Padding=new Thickness(0,11,0,11),BorderThickness=new Thickness(0,0,0,1)};
        row.SetResourceReference(Border.BorderBrushProperty,"ThemeDEE3EA");rows.Children.Add(row);
    }
    bool ConfirmSettingsDiscard(){
        return MessageBox.Show(this,"还有未应用的更改。要放弃这些更改吗？","未应用的更改",
            MessageBoxButton.YesNo,MessageBoxImage.Question,MessageBoxResult.No)==MessageBoxResult.Yes;
    }
    static TextBox SettingsNumber(string label,int value){
        var box=new TextBox{Text=value.ToString(),Width=64,Height=32,FontSize=14,VerticalContentAlignment=VerticalAlignment.Center,
            TextAlignment=TextAlignment.Center,Padding=new Thickness(4,0,4,0),MaxLength=10};
        box.SetResourceReference(Control.BackgroundProperty,"ThemeE8EBF0");
        box.SetResourceReference(Control.ForegroundProperty,"Theme1D1D1F");
        box.SetResourceReference(Control.BorderBrushProperty,"ThemeCAD3DE");
        System.Windows.Automation.AutomationProperties.SetName(box,label);
        return box;
    }
}
