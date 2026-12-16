using System;
using System.Linq;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Shapes;
using System.Threading.Tasks;

internal sealed partial class AdventureMap {
    const string Overview="全章地图";
    bool Delta {get{return book.Preset=="deltarune";}}
    // Locations are layout bounds on a chapter atlas. Dotted links indicate travel,
    // not pixel coordinates. Board stages and secret areas have separate parents.
    sealed class Sheet {
        internal readonly Rect Box;
        internal readonly int Parent;
        internal ImageSource Image;
        internal string Error;
        internal Sheet(int x,int y,int w,int h,int parent=-1){
            Box=new Rect(x,y,w,h);Parent=parent;
        }
    }
    static Sheet[] Plan(int chapter){
        switch(chapter){
        case 1:return new[]{
            new Sheet(42,74,262,405),new Sheet(374,106,672,124,0),new Sheet(1110,62,415,270,1),
            new Sheet(408,353,990,242,2),new Sheet(62,620,504,22,3),
            new Sheet(140,730,825,390,4),new Sheet(1160,675,270,476,5)};
        case 2:return new[]{
            new Sheet(45,95,284,440),new Sheet(415,80,530,262,0),new Sheet(1030,78,515,430,1),
            new Sheet(80,612,1420,220,2),new Sheet(525,905,420,322,3)};
        case 3:return new[]{
            new Sheet(40,72,360,255),new Sheet(461,115,1090,141,0),new Sheet(610,360,290,341,1),
            new Sheet(75,394,173,300,2),new Sheet(310,834,335,316,2),new Sheet(1064,380,90,320,2),
            new Sheet(820,905,695,61,2),new Sheet(30,950,225,128,4),new Sheet(1305,400,225,253,1)};
        case 4:return new[]{
            new Sheet(70,80,320,406),new Sheet(530,72,920,552,0),
            new Sheet(65,708,825,461,1),new Sheet(1065,689,370,498,2)};
        default:return new[]{
            new Sheet(62,85,528,372),new Sheet(926,75,355,463,0),new Sheet(115,590,1170,607,0)};
        }
    }
    Sheet[] sheets;
    bool closed;
    string lastFilter;
    int fullIndex=-1,requested=-1;
    void FocusDetail(){
        if(scale<1.7||closed)return;
        var visible=new Rect(view.HorizontalOffset,view.VerticalOffset,view.ViewportWidth,view.ViewportHeight);
        int best=-1;double area=0;
        for(int i=0;i<sheets.Length;i++){
            var hit=Rect.Intersect(visible,Bounds(sheets[i]));
            if(!hit.IsEmpty&&hit.Width*hit.Height>area){area=hit.Width*hit.Height;best=i;}
        }
        if(best>=0)LoadDetail(best);
    }
    ImageSource fullImage;
    readonly System.Threading.SemaphoreSlim loading=new System.Threading.SemaphoreSlim(1);
    async Task LoadSheet(int index,bool detail){
        await loading.WaitAsync();
        try{
            if(closed||detail&&requested!=index)return;
            var art=await Task.Run(()=>TaleAtlas.Load("deltarune",regions[index],detail?18000000:1600000));
            if(closed||detail&&requested!=index)return;
            if(detail){fullImage=art;fullIndex=index;}
            else sheets[index].Image=art;
        }catch(Exception ex){sheets[index].Error=ex.Message;}
        finally{loading.Release();}
        if(!closed)Draw();
    }
    async void LoadChapter(){
        for(int i=0;i<sheets.Length&&!closed;i++)await LoadSheet(i,false);
    }
    double AtlasHeight {get{return sheets.Max(s=>s.Box.Bottom)+42;}}
    double Unit {get{return Math.Min(canvas.Width/1600,canvas.Height/AtlasHeight);}}
    Rect Bounds(Sheet sheet){
        Rect r=sheet.Box;
        return new Rect((canvas.Width-1600*Unit)/2+r.X*Unit,(canvas.Height-AtlasHeight*Unit)/2+r.Y*Unit,r.Width*Unit,r.Height*Unit);
    }
    void CenterSheet(int index){
        if(index<0||view.ActualWidth<1)return;
        if(index==0){scale=1;Draw();view.ScrollToTop();view.ScrollToLeftEnd();return;}
        var sheet=sheets[index-1];
        double fit=Math.Min(view.ActualWidth/1600,view.ActualHeight/AtlasHeight);
        scale=Math.Max(1,.87*Math.Min(view.ActualWidth/sheet.Box.Width,view.ActualHeight/sheet.Box.Height)/fit);
        Draw();
        var b=Bounds(sheet);
        view.ScrollToHorizontalOffset(b.X+b.Width/2-view.ActualWidth/2);
        view.ScrollToVerticalOffset(b.Y+b.Height/2-view.ActualHeight/2);
        LoadDetail(index-1);
    }
    async void LoadDetail(int i){
        if(requested==i)return;
        requested=i;
        if(fullIndex!=i)await LoadSheet(i,true);
    }
    static Image Sprite(ImageSource src,double size){
        var im=new Image{Source=src,Width=size,Height=size,Stretch=Stretch.Uniform,Margin=new Thickness(0,0,6,0)};
        RenderOptions.SetBitmapScalingMode(im,BitmapScalingMode.NearestNeighbor);return im;
    }
    void DrawChapter(){
        var boxes=sheets.Select(Bounds).ToArray();
        for(int i=1;i<sheets.Length;i++){
            var a=boxes[sheets[i].Parent];var b=boxes[i];
            Point start=new Point(a.X+a.Width/2,a.Y-13),end=new Point(b.X+b.Width/2,b.Y-13);
            Put(new Line{X1=start.X,Y1=start.Y,X2=end.X,Y2=end.Y,Stroke=Brushes.MediumTurquoise,Opacity=.76,StrokeThickness=1.6,StrokeDashArray=new DoubleCollection{3,4}},0,0);
        }
        for(int i=0;i<sheets.Length;i++){
            int n=i;var sheet=sheets[i];var b=boxes[i];
            var photo=new Image{Width=b.Width,Height=b.Height,Source=fullIndex==i?fullImage:sheet.Image,Stretch=Stretch.Uniform};
            RenderOptions.SetBitmapScalingMode(photo,scale<2?BitmapScalingMode.LowQuality:BitmapScalingMode.NearestNeighbor);
            Put(photo,b.X,b.Y);
            var tag=new StackPanel{Orientation=Orientation.Horizontal};
            var loot=book.Rows.Where(r=>HasPoint(r)&&TaleAtlas.Region(r)==regions[i]).ToArray();
            int done=loot.Count(r=>r.Done==true);
            var star=DeltaIcons.Frame(loot.Length==0?"savepoint-0":done==loot.Length?"treasurebox-1":"treasurebox-0");
            if(star!=null)tag.Children.Add(Sprite(star,15));
            string title=regions[i]+(loot.Length>0?"  "+done+"/"+loot.Length:"")+(sheet.Image!=null?"":sheet.Error==null?" …":" · 加载失败");
            tag.Children.Add(new TextBlock{Text=title,FontSize=13,Foreground=zones.SelectedIndex==i+1?Brushes.Gold:Brushes.White});
            var jump=new Border{Child=tag,Background=AppWindow.Brush("#ED12162B"),Padding=new Thickness(5,2,5,2),
                Cursor=System.Windows.Input.Cursors.Hand,ToolTip=sheet.Error??"点击聚焦分区"};
            jump.MouseLeftButtonDown+=(s,e)=>{e.Handled=true;Jump(n);};
            photo.MouseLeftButtonDown+=(s,e)=>{if(e.ClickCount==2){e.Handled=true;Jump(n);}};
            Panel.SetZIndex(jump,2);
            jump.Measure(new Size(double.PositiveInfinity,double.PositiveInfinity));
            Put(jump,Math.Max(0,Math.Min(canvas.Width-jump.DesiredSize.Width,b.X+(b.Width-jump.DesiredSize.Width)/2)),Math.Max(0,b.Y-24));
        }
    }
    void Jump(int n){
        if(zones.SelectedIndex==n+1)CenterSheet(n+1);
        else zones.SelectedIndex=n+1;
    }
}
