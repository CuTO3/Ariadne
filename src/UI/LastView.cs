using System;
using System.IO;
using System.Linq;
using System.Windows;
using System.Web.Script.Serialization;

public class Viewport {
    public double Scale,X,Y;
    public string Search;
    public int Filter,Status;
    public int? Layers;
    public bool Hide,Notes;
}
public sealed class LastView {
    public Viewport SilkPosition,NoitaPosition;
    public string Game,Slot,Backup,Checklist,Version,Category,Query,Noita,NoitaBackup;
    public bool Recovery,Map,Maximized;
    public int Scope,Mode;
    public double Width,Height,Left,Top;
}
public partial class AppWindow {
    static string sessionFile=Path.Combine(root,"var","last-view.json");
    static LastView ReadSession(){
        try{return new JavaScriptSerializer().Deserialize<LastView>(File.ReadAllText(sessionFile))??new LastView();}
        catch(Exception){return new LastView();}
    }
    void Remember(){
        if(resumeWindows!=null)return;
        try{
            var bounds=RestoreBounds;
            var state=new LastView{Game=LibraryGame==null?null:LibraryGame.GameFolder,Slot=Current==null?null:Current.Vault,
                Backup=history.SelectedValue as string,Recovery=recoveryMode,Width=bounds.Width,Height=bounds.Height,
                Top=bounds.Top,Left=bounds.Left,Maximized=WindowState==WindowState.Maximized};
            var windows=Application.Current.Windows.Cast<Window>().ToList();
            var silk=windows.OfType<SilkWindow>().LastOrDefault();
            if(silk!=null)silk.Capture(state);
            var noita=windows.OfType<NoitaMap>().LastOrDefault();
            if(noita!=null){state.Noita=noita.Slot;state.NoitaBackup=noita.Backup;state.NoitaPosition=noita.CaptureView();}
            string tmp=sessionFile+".tmp";
            File.WriteAllText(tmp,new JavaScriptSerializer().Serialize(state));
            if(File.Exists(sessionFile))File.Replace(tmp,sessionFile,null);else File.Move(tmp,sessionFile);
        }catch(Exception ex){System.Diagnostics.Trace.WriteLine(ex.Message);}
    }
    void Resume(LastView state){
        var area=SystemParameters.WorkArea;
        if(state.Width>=MinWidth&&state.Height>=MinHeight){
            Width=Math.Min(area.Width,state.Width);Height=Math.Min(area.Height,state.Height);
            WindowStartupLocation=WindowStartupLocation.Manual;
            Left=Math.Max(area.Left,Math.Min(area.Right-Width,state.Left));
            Top=Math.Max(area.Top,Math.Min(area.Bottom-Height,state.Top));
            if(state.Maximized)WindowState=WindowState.Maximized;
        }
        var slot=slotList.Items.Cast<Game>().FirstOrDefault(x=>x.Vault==state.Slot);
        if(slot!=null){
            slotList.SelectedItem=slot;recoveryMode=state.Recovery;Refresh();
            if(history.Items.Cast<BackupEntry>().Any(x=>x.Path==state.Backup))history.SelectedValue=state.Backup;
            if(history.SelectedItem!=null)history.ScrollIntoView(history.SelectedItem);
        }
        resumeWindows=()=>{
            try{
                if(state.Checklist!=null){
                    var game=games.FirstOrDefault(x=>x.Preset=="silksong"&&!x.Removed);
                    if(game!=null){
                        var slots=Slots.Read(game);
                        var target=slots.FirstOrDefault(x=>x.Vault==state.Checklist);
                        if(target!=null&&(state.Version==null?target.Live:Saves.History(target).Contains(state.Version))){
                            var window=new SilkWindow(this,slots,target,state.Version);
                            window.RestoreView=state;
                            Track(window);
                        }
                    }
                }
                if(state.Noita!=null){
                    var game=games.FirstOrDefault(x=>x.Preset=="noita"&&!x.Removed);
                    var target=game==null?null:Slots.Read(game).FirstOrDefault(x=>x.Vault==state.Noita);
                    if(target!=null&&(state.NoitaBackup==null||Saves.History(target).Contains(state.NoitaBackup)))
                        Track(new NoitaMap(this,target,state.NoitaBackup==null?null:BackupEntry.Read(state.NoitaBackup),state.NoitaPosition));
                }
            }catch(Exception ex){Log("上次的窗口无法恢复 · "+ex.Message);}
        };
    }
    void Track(Window window){
        EventHandler close=(s,e)=>window.Close();
        Closed+=close;
        window.Closed+=(s,e)=>Closed-=close;
        window.Show();
    }
}
