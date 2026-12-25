using System;
using System.Collections.Generic;
using System.IO;
using System.Text.RegularExpressions;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Xml;

internal static class NoitaNumbers {
    static readonly Lazy<Dictionary<char,BitmapSource>> regular=new Lazy<Dictionary<char,BitmapSource>>(()=>Load(false));
    static readonly Lazy<Dictionary<char,BitmapSource>> small=new Lazy<Dictionary<char,BitmapSource>>(()=>Load(true));
    static Dictionary<char,BitmapSource> Load(bool tiny){
        var glyphs=new Dictionary<char,BitmapSource>();
        var dir=OtherChecklists.NoitaFolder.Value;
        if(dir==null)return glyphs;
        var file=Path.Combine(dir,"data","fonts",tiny?"font_small_numbers":"font_pixel_noshadow");
        try{
            var xml=new XmlDocument{XmlResolver=null};
            using(var reader=XmlReader.Create(file+".xml",new XmlReaderSettings{DtdProcessing=DtdProcessing.Prohibit,MaxCharactersInDocument=2000000}))
                xml.Load(reader);
            BitmapSource atlas;
            using(var input=File.OpenRead(file+".png"))
                atlas=BitmapFrame.Create(input,BitmapCreateOptions.IgnoreColorProfile,BitmapCacheOption.OnLoad);
            foreach(XmlElement entry in xml.SelectNodes("/FontData/QuadChar")){
                Func<string,int> get=k=>int.Parse(entry.GetAttribute(k));
                var ch=(char)get("id");
                if("0123456789.+-".IndexOf(ch)<0)continue;
                var glyph=new CroppedBitmap(atlas,new Int32Rect(get("rect_x"),get("rect_y")+(tiny?0:2),get("rect_w"),6));
                glyph.Freeze();glyphs[ch]=glyph;
            }
        }catch(IOException){}catch(UnauthorizedAccessException){}catch(XmlException){}catch(FormatException){}
        catch(ArgumentException){}catch(NotSupportedException){}catch(OverflowException){}
        return glyphs;
    }
    static readonly Regex numbers=new Regex(@"[+-]?[0-9]+(?:\.[0-9]+)?");
    internal static TextBlock Apply(TextBlock block,bool tiny=false){
        var text=block.Text;
        if(!numbers.IsMatch(text))return block;
        var glyphs=(tiny?small:regular).Value;
        if(glyphs.Count==0)return block;
        block.Inlines.Clear();
        System.Windows.Automation.AutomationProperties.SetName(block,text);
        int start=0;
        foreach(Match m in numbers.Matches(text)){
            if(m.Index>start)block.Inlines.Add(new Run(text.Substring(start,m.Index-start)));
            var row=new StackPanel{Orientation=Orientation.Horizontal,UseLayoutRounding=true};
            foreach(char ch in m.Value){
                BitmapSource glyph;
                if(!glyphs.TryGetValue(ch,out glyph)){block.Text=text;return block;}
                var cell=new Border{Width=glyph.PixelWidth*2,Height=12,Background=block.Foreground,
                    OpacityMask=new ImageBrush(glyph),SnapsToDevicePixels=true};
                RenderOptions.SetBitmapScalingMode(cell,BitmapScalingMode.NearestNeighbor);
                row.Children.Add(cell);
            }
            block.Inlines.Add(new InlineUIContainer(row){BaselineAlignment=BaselineAlignment.Center});
            start=m.Index+m.Length;
        }
        if(start<text.Length)block.Inlines.Add(new Run(text.Substring(start)));
        return block;
    }
}
