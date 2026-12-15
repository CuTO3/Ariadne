using System;
using System.IO;
using System.IO.Compression;
using System.Net;
using System.Security.Cryptography;
using System.Windows;
using System.Windows.Controls;
using System.Threading.Tasks;

internal static class ArtDownload {
    const string revision="1bc0157ba007f84daa1178f9ec0a2d8475e57cc1";
    const string wiki="https://cdn.wikimg.net/en/hkwiki/images/";
    static readonly string dir=AppPaths.Art;
    static string Fetch(string url,string expected){
        string tmp=Path.GetTempFileName();
        try{
            using(var client=new WebClient()){
                client.Headers[HttpRequestHeader.UserAgent]="SilksongLite/1.0";
                client.DownloadFile(url,tmp);
            }
            using(var hash=SHA256.Create())
            using(var file=File.OpenRead(tmp))
                if(BitConverter.ToString(hash.ComputeHash(file)).Replace("-","")!=expected)
                    throw new InvalidDataException("资源校验失败，未安装。");
            return tmp;
        }catch{File.Delete(tmp);throw;}
    }
    static void Icon(string name,string url,string hash){
        var path=Path.Combine(dir,name+".png");
        if(File.Exists(path))return;
        var tmp=Fetch(wiki+url,hash);
        try{File.Copy(tmp,path,true);}finally{File.Delete(tmp);}
    }
    internal static void Extract(string zip){
        Directory.CreateDirectory(dir);
        using(var archive=ZipFile.OpenRead(zip)){
            string prefix="SilksongCompletionMap-"+revision+"/";
            foreach(var entry in archive.Entries){
                if(entry.FullName==prefix+"NOTICE.md"||entry.FullName==prefix+"web/img/map.webp"||
                    (entry.FullName.StartsWith(prefix+"web/img/icons/",StringComparison.Ordinal)&&entry.Name.EndsWith(".png")))
                    entry.ExtractToFile(Path.Combine(dir,entry.Name),true);
            }
        }
        if(!File.Exists(Path.Combine(dir,"map.webp")))throw new InvalidDataException("未找到地图。");
        File.WriteAllText(Path.Combine(dir,"installed"),revision);
    }
    static void Install(){
        ServicePointManager.SecurityProtocol|=SecurityProtocolType.Tls12;
        if(!File.Exists(Path.Combine(dir,"installed"))||!File.Exists(Path.Combine(dir,"map.webp"))){
            string zip=Fetch("https://codeload.github.com/mrtinotano/SilksongCompletionMap/zip/"+revision,
                "0F48B66653EC91239AC3156283C633C4DCF36E0E7EB961A5C128D7CA30F8555E");
            try{Extract(zip);}finally{File.Delete(zip);}
        }
        var atlas=Path.Combine(dir,"pieces-hd.webp");
        if(!File.Exists(atlas)){
            var tmp=Fetch("https://raw.githubusercontent.com/betorzdev/pharloom-calculator/aad18023b2032249d4b61d228c71371fcb1f3eb3/assets/map/pieces-hd.webp","73AF6F21A6A658B7E6898B942571F905403C61201503ECD7903DE37E4C46C7E4");
            try{File.Copy(tmp,atlas,true);}finally{File.Delete(tmp);}
        }
        Icon("Flea Charm","a/a4/Egg_of_Flealia.png","6B7CA6C543C4728E446D8475A0806D945EDBFBD87DDA8FBFD087E45F326D345A");
        Icon("Linecaster","e/e4/Linecaster.png","BC944E3CA7DA96DDD71E9DF78A96AE35D1F096C3A3F3B8BF2D28EFA8A22365EA");
        Icon("Mosscreep Tool 1","1/13/Druid%27s_Eye.png","A4C07628B176B082D5D9C717BB749556583BB58364BFF82195F9F399F772064F");
    }
    internal static void AddButton(Window owner,Panel panel){
        if(File.Exists(Path.Combine(dir,"complete"))&&File.Exists(Path.Combine(dir,"pieces-hd.webp")))return;
        var button=AppWindow.Button("下载贴图",false,()=>{});
        button.ToolTip="从 GitHub 和 Hollow Knight Wiki 获取地图与图标，约 10 MB。不会上传存档。";
        panel.Children.Add(button);
        button.Click+=async(s,e)=>{
            button.IsEnabled=false;button.Content="下载中…";
            try{
                await Task.Run((Action)Install);
                File.WriteAllText(Path.Combine(dir,"complete"),revision);
                button.Visibility=Visibility.Collapsed;
                if(owner.IsVisible)MessageBox.Show(owner,"贴图已安装，重新打开探索清单即可查看。");
            }catch(Exception ex){
                button.Content="重试下载";button.IsEnabled=true;
                if(owner.IsVisible)MessageBox.Show(owner,"贴图下载未完成，仍可正常管理存档。请稍后重试。\n"+ex.Message);
            }finally{SilkArt.Reset();}
        };
    }
}
