using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

// Local to the checklist, its menus and modeless detail windows. ThemeFFFFFF
// is replaced by Appearance.Apply even when two themes share a font or scene.
// Observe that resource instead of retaining windows in a static event.
internal static class JournalSkin {
    static readonly DependencyProperty Surface=DependencyProperty.RegisterAttached(
        "Surface",typeof(Brush),typeof(JournalSkin),new PropertyMetadata(null,(d,e)=>Apply((FrameworkElement)d)));
    internal static void Bind(Control control){
        Apply(control);
        control.SetResourceReference(Surface,"ThemeFFFFFF");
        control.SetResourceReference(Control.FontFamilyProperty,"BodyFont");
        control.SetResourceReference(Control.ForegroundProperty,"JournalInk");
        control.UseLayoutRounding=true;
    }
    static SolidColorBrush Paint(string hex){
        var brush=new SolidColorBrush((Color)ColorConverter.ConvertFromString("#"+hex));
        brush.Freeze();return brush;
    }
    static void Apply(FrameworkElement host){
        var r=host.Resources;
        string theme=Appearance.Theme;
        if((string)r["JournalTheme"]==theme)return;
        r["JournalTheme"]=theme;
        bool pixel=theme=="noita"||theme=="stardew",spire=theme=="spire",light=theme=="light";
        // Sheet, rail, ink, quiet, accent, line, hover, selected, complete, thumb, portrait.
        string palette;
        if(AdventureTheme.Has(theme))palette=AdventureTheme.Palette(theme);
        else switch(theme){
            case "light":palette="FFFFFF EEF4FA 192F47 465E76 125599 C3D4E4 EDF4FA DDEDFB 096747 7791AD 34445B";break;
            case "noita":palette="171627 1F1B30 F4EBF6 C7BFD9 FFD27C 5C4C69 30283F 45334C 90E2BC B899B9 38263D";break;
            case "stardew":palette="FFE7A6 FFD282 472014 733E20 8D300E 914B29 FFD380 F3B967 33581C A7582B F1B25C";break;
            case "spire":palette="172932 13232C F5F1E7 BFDEEB FFD878 537382 223E4B 2D5061 93E9CC 86B5BB 16343F";break;
            default:palette="101117 101117 F5F1E7 D2CED2 FFF6E2 494953 202129 34343F 8EE0CC 908D98 192131";break;
        }
        string[] keys="Sheet Rail Ink Quiet Accent Line Hover Selected Done Thumb Portrait".Split();
        string[] colors=palette.Split();
        for(int i=0;i<keys.Length;i++)r["Journal"+keys[i]]=Paint(colors[i]);
        r["JournalTabInk"]=light?Brushes.White:r["JournalAccent"];
        r["JournalTabFill"]=light?r["JournalAccent"]:r["JournalSelected"];
        r["JournalTabRule"]=pixel||spire?r["JournalAccent"]:Brushes.Transparent;
        r["JournalRailFill"]=theme=="hollow"?new SolidColorBrush(Color.FromArgb(160,8,9,16)):r["JournalRail"];
        r["JournalFrameLine"]=theme=="hollow"?Brushes.Transparent:r["JournalLine"];
        r["JournalRadius"]=new CornerRadius(pixel?0:spire?4:8);
        r["JournalThumbRadius"]=new CornerRadius(pixel?0:4);
        r["JournalTitleSize"]=pixel?24.0:28.0;
        r["JournalSmall"]=pixel?16.0:14.0;
        r["JournalStatus"]=pixel?16.0:15.0;
        r["JournalPointer"]=Geometry.Parse(pixel?"M0,0 H4 V3 H8 V6 H4 V9 H0 Z":
            spire?"M4,0 L8,6 4,12 0,6 Z":light?"M0,0 H3 V18 H0 Z":"M0,0 Q2,6 8,8 Q2,10 0,16 Q4,8 0,0");
        if(theme=="noita")r["Heading"]=r["BodyFont"]=NoitaTypography.Ember;
        else {r.Remove("Heading");r.Remove("BodyFont");}
        TextOptions.SetTextFormattingMode(host,pixel?TextFormattingMode.Display:TextFormattingMode.Ideal);
        TextOptions.SetTextRenderingMode(host,theme=="noita"?TextRenderingMode.Grayscale:pixel?TextRenderingMode.Aliased:TextRenderingMode.Auto);
    }
}
