using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Net;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;

// Noita Map regular world DZI: 36352 x 73728, origin (-17920,-31744).
// A 512px chunk spans 40 map units. The final extra column belongs to the next world.
internal sealed class NoitaTerrain:Canvas {
    const string Url="https://regular-main-branch-middle.acidflow.stream/maps/regular-main-branch-middle/regular-main-branch-middle-2024-08-12-78633191_files/";
    readonly string cache=Path.Combine(AppPaths.Root,"var","cache","Noita","regular-20240812");
    readonly ScrollViewer view;
    readonly ScaleTransform zoom;
    readonly TextBlock status;
    readonly DispatcherTimer timer=new DispatcherTimer{Interval=TimeSpan.FromMilliseconds(45)};
    readonly Dictionary<string,Image> visible=new Dictionary<string,Image>();
    readonly Queue<string> pending=new Queue<string>();
    readonly HashSet<string> loading=new HashSet<string>();
    readonly HashSet<string> failed=new HashSet<string>();
    readonly HashSet<string> requested=new HashSet<string>();
    bool closed;
    internal NoitaTerrain(Window owner,ScrollViewer scroll,ScaleTransform scale,TextBlock message){
        Width=2800;Height=5760;ClipToBounds=true;IsHitTestVisible=false;
        view=scroll;zoom=scale;status=message;
        RenderOptions.SetBitmapScalingMode(this,BitmapScalingMode.NearestNeighbor);
        timer.Tick+=(s,e)=>{timer.Stop();UpdateTiles();};
        view.ScrollChanged+=(s,e)=>Schedule();
        owner.Loaded+=(s,e)=>Schedule();
        owner.Closed+=(s,e)=>{closed=true;timer.Stop();pending.Clear();};
    }
    void Schedule(){
        if(closed||Visibility!=Visibility.Visible)return;
        if(!timer.IsEnabled)timer.Start();
    }
    internal void Toggle(){
        Visibility=Visibility==Visibility.Visible?Visibility.Collapsed:Visibility.Visible;
        pending.Clear();failed.Clear();timer.Stop();
        if(Visibility==Visibility.Visible)Schedule();else status.Text="区域示意图";
    }
    void UpdateTiles(){
        double scale=zoom.ScaleX;
        double pixels=scale*VisualTreeHelper.GetDpi(view).DpiScaleX;
        int level=Math.Max(11,Math.Min(17,(int)Math.Ceiling(Math.Log(pixels*40/512,2))+17));
        var area=new Rect(view.HorizontalOffset/scale,view.VerticalOffset/scale,view.ViewportWidth/scale,view.ViewportHeight/scale);
        requested.Clear();
        pending.Clear();
        foreach(int z in new[]{11,level}.Distinct()){
            int span=40<<(17-z);
            int x0=Math.Max(0,(int)(area.Left/span)),y0=Math.Max(0,(int)(area.Top/span));
            for(int y=y0;y*span<Math.Min(5760,area.Bottom);y++)
            for(int x=x0;x*span<Math.Min(2800,area.Right);x++){
                string key=z+"/"+x+"_"+y+".webp";
                requested.Add(key);
                Image tile;
                if(!visible.TryGetValue(key,out tile)){
                    tile=new Image{Stretch=Stretch.Fill};
                    RenderOptions.SetBitmapScalingMode(tile,BitmapScalingMode.NearestNeighbor);
                    SetLeft(tile,x*span);SetTop(tile,y*span);
                    visible.Add(key,tile);Children.Add(tile);
                }
                SetZIndex(tile,z==level?18:11);
                if(tile.Source==null&&!loading.Contains(key)&&!failed.Contains(key))pending.Enqueue(key);
            }
        }
        // Keep the last sharp layer under the incoming tiles, never flash back
        // to the world overview while crossing a pyramid boundary.
        foreach(var key in visible.Keys.Where(k=>!requested.Contains(k)).ToArray()){
            var tile=visible[key];
            if(tile.Source!=null&&GetZIndex(tile)>11&&
                area.IntersectsWith(new Rect(GetLeft(tile),GetTop(tile),tile.Width,tile.Height))){
                SetZIndex(tile,12);
                continue;
            }
            Children.Remove(visible[key]);visible.Remove(key);
        }
        Pump();
    }
    void Pump(){
        if(closed||Visibility!=Visibility.Visible)return;
        while(loading.Count<4&&pending.Count>0)LoadTile(pending.Dequeue());
        if(loading.Count==0&&requested.Count>0&&requested.All(k=>visible[k].Source!=null)){
            foreach(var key in visible.Keys.Where(k=>!requested.Contains(k)).ToArray()){
                Children.Remove(visible[key]);visible.Remove(key);
            }
        }
        status.Text=loading.Count>0?"正在加载地形…":visible.Any(p=>failed.Contains(p.Key))?
            "部分地图未加载，切换底图可重试":"实景参考图 · Noita Map";
    }
    async void LoadTile(string key){
        loading.Add(key);
        BitmapSource source=null;
        try{source=await Task.Run(()=>Fetch(key));}
        catch(Exception){failed.Add(key);}
        loading.Remove(key);
        Image tile;
        if(!closed&&source!=null&&visible.TryGetValue(key,out tile)){
            int z=int.Parse(key.Split('/')[0]);
            double factor=(40<<(17-z))/512.0;
            tile.Width=source.PixelWidth*factor;tile.Height=source.PixelHeight*factor;
            tile.Source=source;
        }
        Pump();
    }
    static BitmapSource Decode(byte[] data,string key){
        using(var input=new MemoryStream(data)){
            var frame=BitmapFrame.Create(input,BitmapCreateOptions.IgnoreColorProfile,BitmapCacheOption.OnLoad);
            // DZI tiles include two overlapping pixels at each interior edge.
            int left=key.Contains("/0_")?0:2,top=key.EndsWith("_0.webp")?0:2;
            if(frame.PixelWidth>516||frame.PixelHeight>516)throw new InvalidDataException();
            var crop=new CroppedBitmap(frame,new Int32Rect(left,top,Math.Min(512,frame.PixelWidth-left),Math.Min(512,frame.PixelHeight-top)));
            crop.Freeze();return crop;
        }
    }
    BitmapSource Fetch(string key){
        string file=Path.Combine(cache,key);
        if(File.Exists(file)){
            try{return Decode(File.ReadAllBytes(file),key);}catch(Exception){}
        }
        var req=(HttpWebRequest)WebRequest.Create(Url+key);
        req.Timeout=req.ReadWriteTimeout=9000;
        req.UserAgent="Ariadne/1.0 (Noita map viewer)";
        using(var response=req.GetResponse())
        using(var stream=response.GetResponseStream())
        using(var buffer=new MemoryStream()){
            var block=new byte[16384];int n;
            while((n=stream.Read(block,0,block.Length))>0){
                if(buffer.Length+n>2097152)throw new InvalidDataException();
                buffer.Write(block,0,n);
            }
            var bytes=buffer.ToArray();
            var bitmap=Decode(bytes,key);
            try{Directory.CreateDirectory(Path.GetDirectoryName(file));File.WriteAllBytes(file,bytes);}
            catch(IOException){}catch(UnauthorizedAccessException){}
            return bitmap;
        }
    }
}
