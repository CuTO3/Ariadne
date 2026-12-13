using System;
using System.Linq;
using System.Windows;
using System.Windows.Input;
using System.Windows.Controls;
using System.Threading.Tasks;

public partial class AppWindow {
    bool recoveryMode;
    Button switchList;
    void SetupLibraryActions(){
        switchList=(Button)body.FindName("TimelineTitle");
        switchList.Click+=(s,e)=>{
            recoveryMode=!recoveryMode;
            Refresh();
        };
        history.MouseDoubleClick+=(s,e)=>{
            if(e.ChangedButton!=MouseButton.Left)return;
            var source=e.OriginalSource as DependencyObject;
            if(source==null)return;
            var row=ItemsControl.ContainerFromElement(history,source) as ListBoxItem;
            var entry=row==null?null:row.Content as BackupEntry;
            if(entry==null)return;
            history.SelectedItem=entry;
            e.Handled=true;
            NoteDialog(entry);
        };
        history.PreviewKeyDown+=(s,e)=>{
            var entry=history.SelectedItem as BackupEntry;
            if(e.Key!=Key.F2||entry==null)return;
            e.Handled=true;
            NoteDialog(entry);
        };
        AllowDrop=true;
        PreviewDragOver+=(s,e)=>{
            e.Effects=!busy&&LibraryGame!=null&&e.Data.GetDataPresent(DataFormats.FileDrop)?DragDropEffects.Copy:DragDropEffects.None;
            e.Handled=true;
        };
        PreviewDrop+=ImportDrop;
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
