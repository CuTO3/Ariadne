using System;
using System.IO;
using System.IO.Compression;
using System.Reflection;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Collections.Generic;

// Embedded Pharloom renderer and scene data by 北墨舟_mokuto (bmz233/silksong-world-map).
internal sealed class WorldViewer {
    const string Host="pharloom.ariadne.invalid";
    const string Home="https://"+Host+"/map.html";
    const string Revision="fd82700a2bfb8e3a73fef93d4d6165942849b9cb";
    static readonly object installLock=new object();
    static string PrepareScenes(){
        lock(installLock){
            string folder=Path.GetFullPath(Path.Combine(root,"scenes-"+Revision));
            var assembly=typeof(WorldViewer).Assembly;
            int count=0;
            foreach(string resource in assembly.GetManifestResourceNames()){
                if(!resource.StartsWith("WorldPart",StringComparison.Ordinal))continue;
                using(var stream=assembly.GetManifestResourceStream(resource))
                using(var zip=new ZipArchive(stream)){
                    foreach(var entry in zip.Entries){
                        string file=Path.GetFullPath(Path.Combine(folder,entry.FullName));
                        if(!file.StartsWith(folder+Path.DirectorySeparatorChar,StringComparison.OrdinalIgnoreCase))
                            throw new InvalidDataException(entry.FullName);
                        count++;
                        if(File.Exists(file)&&new FileInfo(file).Length==entry.Length)continue;
                        Directory.CreateDirectory(Path.GetDirectoryName(file));
                        string temp=file+"."+Guid.NewGuid().ToString("N")+".tmp";
                        try{
                            using(var input=entry.Open())
                            using(var output=File.Create(temp))input.CopyTo(output);
                            if(new FileInfo(temp).Length!=entry.Length)throw new InvalidDataException(entry.FullName);
                            if(File.Exists(file))File.Replace(temp,file,null);
                            else File.Move(temp,file);
                        }finally{if(File.Exists(temp))File.Delete(temp);}
                    }
                }
            }
            if(count!=2467)throw new InvalidDataException("实景资源不完整");
            InstallModule(folder,"map.html","WorldShell");
            InstallModule(folder,"renderer.js","WorldRenderer");
            InstallModule(folder,"input.js","WorldInput");
            InstallModule(folder,"bridge.js","WorldBridge");
            return folder;
        }
    }

    static readonly Dictionary<string,string> routes=new Dictionary<string,string>(StringComparer.OrdinalIgnoreCase);
    static WorldViewer(){
        using(var stream=typeof(WorldViewer).Assembly.GetManifestResourceStream("WorldViewer"))
        using(var input=new StreamReader(stream)){
            string line;
            while((line=input.ReadLine())!=null){
                var f=line.Split('\t');
                routes.Add(f[0],f[1]);
            }
        }
    }
    static void InstallModule(string folder,string name,string resource){
        using(var stream=typeof(WorldViewer).Assembly.GetManifestResourceStream(resource))
        using(var buffer=new MemoryStream()){
            stream.CopyTo(buffer);
            var file=Path.Combine(folder,name);
            var bytes=buffer.ToArray();
            if(File.Exists(file)&&System.Linq.Enumerable.SequenceEqual(bytes,File.ReadAllBytes(file)))return;
            string temp=file+"."+Guid.NewGuid().ToString("N")+".tmp";
            try{
                File.WriteAllBytes(temp,bytes);
                if(File.Exists(file))File.Replace(temp,file,null);
                else File.Move(temp,file);
            }finally{if(File.Exists(temp))File.Delete(temp);}
        }
    }

    static Assembly wpf;
    static readonly string root=Path.Combine(AppPaths.Root,"var","cache","WorldViewer");
    static FrameworkElement CreateBrowser(){
        if(wpf==null){
            string arch=IntPtr.Size==8?"x64":"x86";
            string bin=Path.Combine(root,"1.0.2903.40",arch);
            Directory.CreateDirectory(bin);
            using(var stream=typeof(WorldViewer).Assembly.GetManifestResourceStream("WebViewSdk"))
            using(var sdk=new ZipArchive(stream)){
                foreach(string name in new[]{"Microsoft.Web.WebView2.Core.dll","Microsoft.Web.WebView2.Wpf.dll","WebView2Loader.dll"}){
                    var entry=sdk.GetEntry(name=="WebView2Loader.dll"?"runtimes/win-"+arch+"/native/"+name:"lib/net462/"+name);
                    var path=Path.Combine(bin,name);
                    using(var buffer=new MemoryStream()){
                        using(var src=entry.Open())src.CopyTo(buffer);
                        var bytes=buffer.ToArray();
                        if(!File.Exists(path)||!System.Linq.Enumerable.SequenceEqual(bytes,File.ReadAllBytes(path)))
                            File.WriteAllBytes(path,bytes);
                    }
                }
            }
            var core=Assembly.LoadFrom(Path.Combine(bin,"Microsoft.Web.WebView2.Core.dll"));
            core.GetType("Microsoft.Web.WebView2.Core.CoreWebView2Environment").GetMethod("SetLoaderDllFolderPath").Invoke(null,new object[]{bin});
            wpf=Assembly.LoadFrom(Path.Combine(bin,"Microsoft.Web.WebView2.Wpf.dll"));
        }
        var browser=(FrameworkElement)wpf.CreateInstance("Microsoft.Web.WebView2.Wpf.WebView2");
        var props=wpf.CreateInstance("Microsoft.Web.WebView2.Wpf.CoreWebView2CreationProperties");
        props.GetType().GetProperty("UserDataFolder").SetValue(props,Path.Combine(root,"Profile"),null);
        browser.GetType().GetProperty("CreationProperties").SetValue(browser,props,null);
        return browser;
    }

    readonly Window window;
    readonly Grid host;
    readonly TextBlock status;

    FrameworkElement browser;
    bool closed,ready;
    readonly List<string> queue=new List<string>();
    readonly System.Web.Script.Serialization.JavaScriptSerializer json=new System.Web.Script.Serialization.JavaScriptSerializer();
    internal WorldViewer(Window owner,Grid parent,TextBlock label,bool third){
        window=owner;host=parent;status=label;Command("act",third?3:2);
        owner.Closed+=Close;
        status.Text="正在载入实景 · 北墨舟_mokuto";
        Start();
    }
    internal void Command(string method,params object[] args){
        string script="window.ariadne && window.ariadne."+method+".apply(null,"+json.Serialize(args)+")";
        if(!ready)queue.Add(script);
        else Run(script);
    }
    internal void Focus(string room){
        string layer;
        if(routes.TryGetValue(room,out layer))Command("room",room.ToLowerInvariant(),layer);
        else status.Text="实景暂无该房间 · "+room;
    }
    async System.Threading.Tasks.Task<string> Execute(string script){
        var task=(System.Threading.Tasks.Task<string>)browser.GetType().GetMethod("ExecuteScriptAsync",new[]{typeof(string)}).Invoke(browser,new object[]{script});
        return await task;
    }
    async void Run(string script){
        try{await Execute(script);}
        catch(Exception){if(!closed)status.Text="实景渲染已停止，请重新打开";}
    }
    async void Start(){
        try{
            status.Text="正在准备本地实景资源…";
            var folder=await System.Threading.Tasks.Task.Run(()=>PrepareScenes());
            if(closed)return;
            status.Text="正在载入实景 · 北墨舟_mokuto";
            browser=CreateBrowser();browser.Visibility=Visibility.Hidden;host.Children.Add(browser);Panel.SetZIndex(browser,100);
            var type=browser.GetType();
            var init=Array.Find(type.GetMethods(),m=>m.Name=="EnsureCoreWebView2Async"&&m.GetParameters().Length==1);
            await (System.Threading.Tasks.Task)init.Invoke(browser,new object[]{null});
            if(closed)return;
            var core=type.GetProperty("CoreWebView2").GetValue(browser,null);
            var map=core.GetType().GetMethod("SetVirtualHostNameToFolderMapping");
            var access=Enum.Parse(map.GetParameters()[2].ParameterType,"DenyCors");
            map.Invoke(core,new object[]{Host,folder,access});
            var settings=core.GetType().GetProperty("Settings").GetValue(core,null);
            foreach(string key in new[]{"AreHostObjectsAllowed","IsWebMessageEnabled","IsPasswordAutosaveEnabled","IsGeneralAutofillEnabled"})
                settings.GetType().GetProperty(key).SetValue(settings,false,null);
            var ev=type.GetEvent("NavigationCompleted");
            ev.AddEventHandler(browser,Delegate.CreateDelegate(ev.EventHandlerType,this,GetType().GetMethod("Loaded")));
            type.GetProperty("Source").SetValue(browser,new Uri(Home),null);
        }catch(Exception ex){
            if(!closed){status.Text="实景加载失败，悬停查看原因";status.ToolTip=ex.GetBaseException().Message;}
        }
    }
    public async void Loaded(object sender,EventArgs args){
        if(closed)return;
        try{
            if((bool)args.GetType().GetProperty("IsSuccess").GetValue(args,null)){
                int applied=queue.Count;
                var init=String.Join(";",queue)+";window.ariadne.start()";
                if(await Execute(init)=="true"&&!closed){
                    ready=true;
                    if(queue.Count>applied)Run(String.Join(";",queue.GetRange(applied,queue.Count-applied)));
                    queue.Clear();
                    browser.Visibility=Visibility.Visible;
                    status.Text="实景 · 北墨舟_mokuto";
                    return;
                }
            }
        }catch(Exception){if(closed)return;}
        status.Text="本地实景加载失败，请切回地图后重试";
    }
    internal void Close(object sender,EventArgs args){
        if(closed)return;
        closed=true;window.Closed-=Close;
        if(browser!=null){host.Children.Remove(browser);((IDisposable)browser).Dispose();}
    }
}
