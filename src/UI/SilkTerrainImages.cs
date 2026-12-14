using System;
using System.IO;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;

// One immutable pair shared by map windows. Decode the exact stream verified
// below: arbitrary same-size WebP sheets need not have the same sprite layout.
internal sealed class SilkTerrainImages {
    internal readonly ImageSource Before,After;
    readonly BitmapImage source;
    readonly object[] beforeCells,afterCells;
    static SilkTerrainImages cached;
    internal ImageSource Filter(bool updated,SilkRegions.Region region){
        if(region==null)return updated?After:Before;
        return Render(source,updated?afterCells:beforeCells,region);
    }
    SilkTerrainImages(BitmapImage atlas,object[] original,object[] updated){
        source=atlas;beforeCells=original;afterCells=updated;
        Before=Render(atlas,original);After=Render(atlas,updated);
    }
    internal static SilkTerrainImages Load(object[] cells){
        if(cached!=null)return cached;
        try{
            var updated=SilkTerrain.Updated(cells);
            if(updated==null)return null;
            using(var file=File.OpenRead(Path.Combine(AppPaths.Art,"pieces-hd.webp"))){
                if(!SilkTerrain.Matches(file))return null;
                file.Position=0;
                var atlas=new BitmapImage();
                atlas.BeginInit();atlas.CacheOption=BitmapCacheOption.OnLoad;atlas.StreamSource=file;atlas.EndInit();
                if(atlas.PixelWidth!=4096||atlas.PixelHeight!=4112)return null;
                atlas.Freeze();
                cached=new SilkTerrainImages(atlas,cells,updated);
            }
        }catch(IOException){return null;}
        catch(UnauthorizedAccessException){return null;}
        catch(NotSupportedException){return null;}
        catch(FormatException){return null;}
        catch(ArgumentException){return null;}
        catch(InvalidOperationException){return null;}
        catch(System.Runtime.InteropServices.COMException){return null;}
        return cached;
    }
    static ImageSource Render(BitmapImage atlas,object[] cells,SilkRegions.Region region=null){
        var group=new DrawingGroup();
        using(var dc=group.Open()){
            dc.DrawRectangle(Brushes.Transparent,null,new Rect(0,0,3840,2544));
            foreach(object[] b in cells){
                if(region!=null&&!region.Includes(b))continue;
                var crop=new Int32Rect((int)b[4]*2,(int)b[5]*2,(int)b[2]*2,(int)b[3]*2);
                var tile=new CroppedBitmap(atlas,crop);
                tile.Freeze();
                dc.DrawImage(tile,new Rect((int)b[0],(int)b[1],(int)b[2],(int)b[3]));
            }
        }
        var image=new DrawingImage(group);image.Freeze();return image;
    }
}
