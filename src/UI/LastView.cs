using System;
using System.IO;
using System.Linq;
using System.Windows;
using System.Web.Script.Serialization;

public partial class AppWindow {
    static string sessionFile=AppPaths.Session;
    static LastView ReadSession(){
        try{return new JavaScriptSerializer().Deserialize<LastView>(File.ReadAllText(sessionFile))??new LastView();}
        catch(Exception){return new LastView();}
    }
    readonly System.Collections.Generic.Dictionary<string,LibraryPosition> positions=
        new System.Collections.Generic.Dictionary<string,LibraryPosition>(StringComparer.OrdinalIgnoreCase);
    void CaptureLibrary(Game game){
        if(game==null||String.IsNullOrEmpty(game.GameFolder)||Current==null)return;
        positions[game.GameFolder]=new LibraryPosition{
            Slot=Current.Vault,Backup=history.SelectedValue as string,Recovery=recoveryMode
        };
    }
    void LoadPositions(LastView state){
        if(state.Library!=null)
            foreach(var pair in state.Library)positions[pair.Key]=pair.Value;
        // Migrate sessions that only remembered the most recent game.
        if(!String.IsNullOrEmpty(state.Game)&&state.Slot!=null&&!positions.ContainsKey(state.Game))
            positions[state.Game]=new LibraryPosition{Slot=state.Slot,Backup=state.Backup,Recovery=state.Recovery};
    }
    void Remember(){
        if(resumeWindows!=null)return;
        CaptureLibrary(LibraryGame);
        try{
            var bounds=RestoreBounds;
            var state=new LastView{Library=positions,Game=LibraryGame==null?null:LibraryGame.GameFolder,Slot=Current==null?null:Current.Vault,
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
        resumeWindows=()=>{
            try{
                if(state.Checklist!=null){
                    var game=games.FirstOrDefault(x=>x.Preset==(state.Hallownest?VanillaSlots.HollowKnight:"silksong")&&!x.Removed);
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
