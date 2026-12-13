using System;
using System.IO;
using System.Windows;
using System.Windows.Media;
using System.Collections.Generic;
using System.Windows.Media.Imaging;

internal static class SilkArt {
    static readonly string directory=Path.Combine(AppWindow.root,"var","SilksongArt");
    static readonly Dictionary<string,BitmapImage> cache=new Dictionary<string,BitmapImage>();
    static readonly Dictionary<string,string> aliases=new Dictionary<string,string>{
        {"hasNeedolin","Ability Needolin"},{"hasDash","Ability Sprint"},{"hasWalljump","Ability Wall Jump"},
        {"hasSuperJump","Ability Super Jump"},{"hasChargeSlash","Ability Needle Strike"},{"hasHarpoonDash","Ability Harpoon Dash"},
        {"hasDoubleJump","Ability Faydown Cloak"},{"hasBrolly","Ability Drifters Cloak"},{"hasQuill","Quill"},
        {"hasNeedleThrow","Silk Spear"},{"hasThreadSphere","Thread Sphere"},{"hasParry","Parry"},{"hasSilkCharge","Silk Charge"},
        {"hasSilkBomb","Silk Bomb"},{"hasSilkBossNeedle","Silk Boss Needle"},{"HasBoundCrestUpgrader","Melody Sylphsong"},
        {"CompletedRedMemory","Flower Heart"},{"silkMax","Silk Spool"},{"maxHealthBase","Heart Piece"},
        {"silkRegenMax","Silk Heart"},{"nailUpgrades","Pale_Oil"},{"ToolPouchUpgrades","Tool Pouch Pickup"},
        {"ToolKitUpgrades","Tool Kit Pickup"},{"WebShot","WebShot Forge"},{"Dazzle Bind","Dazzle Bind Upgraded"},
        {"Seafarer_v2","Seafarer"}
    };
    internal static void Reset(){cache.Clear();outlined.Clear();}
    public static BitmapImage Load(string file){
        if(String.IsNullOrEmpty(file)||file.IndexOfAny(Path.GetInvalidFileNameChars())>=0)return null;
        BitmapImage image;
        if(cache.TryGetValue(file,out image))return image;
        try{
            using(var stream=File.OpenRead(Path.Combine(directory,file))){
                image=new BitmapImage();
                image.BeginInit();image.CacheOption=BitmapCacheOption.OnLoad;
                image.StreamSource=stream;image.EndInit();image.Freeze();
            }
        }catch(Exception){image=null;}
        cache[file]=image;return image;
    }
    static readonly HashSet<string> silkSkills=new HashSet<string>{
        "Silk Bomb","Silk Boss Needle","Silk Charge","Silk Spear","Thread Sphere","Parry"
    };
    static readonly Dictionary<string,ImageSource> outlined=new Dictionary<string,ImageSource>();
    static ImageSource OutlinedIcon(string name,BitmapImage source){
        ImageSource result;
        if(outlined.TryGetValue(name,out result))return result;
        // Offset the alpha mask around the silhouette, leaving the original sprite on top.
        double scale=33.0/Math.Max(source.PixelWidth,source.PixelHeight);
        var bounds=new Rect(0,0,scale*source.PixelWidth,scale*source.PixelHeight);
        var drawing=new DrawingGroup();
        var mask=new ImageBrush(source);
        var ink=new SolidColorBrush(Color.FromRgb(43,62,87));
        using(var dc=drawing.Open()){
            for(int i=0;i<12;i++){
                double angle=i*Math.PI/6;
                dc.PushTransform(new TranslateTransform(0.55*Math.Cos(angle),0.55*Math.Sin(angle)));
                dc.PushOpacityMask(mask);
                dc.DrawRectangle(ink,null,bounds);
                dc.Pop();dc.Pop();
            }
            dc.DrawImage(source,bounds);
        }
        result=new DrawingImage(drawing);
        result.Freeze();
        outlined[name]=result;
        return result;
    }
    public static ImageSource Icon(SilkChecklist.Item item){
        string key=item.Key.Split('≥')[0].Trim(),name;
        if(item.Group=="跳蚤救援")key="pin_flea";
        else if(key.StartsWith("Tool")){var parts=key.Split('·');if(parts.Length==3)key=parts[1].Trim();}
        if(!aliases.TryGetValue(key,out name))name=key;
        var icon=Load(name+".png");
        return icon!=null&&(silkSkills.Contains(name)||item.Key.StartsWith("ToolEquips · "))?OutlinedIcon(name,icon):icon;
    }
}
