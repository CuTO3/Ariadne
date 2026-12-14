using System;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Threading.Tasks;

public partial class AppWindow {
    bool recoveryMode;
    Button switchList,deleteCustom;
    void SetupLibraryActions(StackPanel gameActions,WrapPanel backupActions){
        switchList=Button("恢复备份",false,()=>{
            recoveryMode=!recoveryMode;
            Refresh();
        });
        switchList.ToolTip="切换普通备份与回档前自动保存的记录";
        backupActions.Children.Add(switchList);
        deleteCustom=Button("删除自定义游戏",false,DeleteCustom);
        deleteCustom.Foreground=Brush("#A33531");
        gameActions.Children.Add(deleteCustom);
        AllowDrop=true;
        PreviewDragOver+=(s,e)=>{
            e.Effects=!busy&&LibraryGame!=null&&e.Data.GetDataPresent(DataFormats.FileDrop)?DragDropEffects.Copy:DragDropEffects.None;
            e.Handled=true;
        };
        PreviewDrop+=ImportDrop;
    }
    void DeleteCustom(){
        var game=LibraryGame;
        if(busy||game==null||!String.IsNullOrEmpty(game.Preset))return;
        timer.Stop();
        try{
            if(MessageBox.Show(this,"删除「"+game.Name+"」的配置并停止自动备份？原存档和备份文件会保留。",
                "删除自定义游戏",MessageBoxButton.OKCancel,MessageBoxImage.Warning,MessageBoxResult.Cancel)!=MessageBoxResult.OK)return;
            var updated=games.Where(g=>g!=game).ToList();
            SaveConfig(updated);
            games=updated;due.Remove(game);Bind(null);
            status.Text="已删除自定义游戏配置";
        }catch(Exception ex){status.Text=ex.Message;}
        finally{timer.Start();}
    }
    async void ImportDrop(object sender,DragEventArgs e){
        e.Handled=true;
        if(busy||LibraryGame==null)return;
        var files=e.Data.GetData(DataFormats.FileDrop) as string[];
        if(files==null||files.Length!=1){status.Text="请每次拖入一个文件、文件夹或 ZIP。";return;}
        var slots=slotList.Items.Cast<Game>().ToArray();
        var selected=Current;
        busy=true;body.IsEnabled=false;status.Text="正在识别存档…";
        try{
            var target=await Task.Run(()=>SaveImport.Import(slots,selected,files[0]));
            recoveryMode=false;slotList.SelectedItem=target;Refresh();
            status.Text="已导入到 "+target.SlotName;
        }catch(Exception ex){status.Text="导入失败 · "+ex.Message;}
        finally{busy=false;body.IsEnabled=true;}
    }
}
