using System;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Security.Cryptography;
using System.Windows.Media;

internal static class NoitaTypography {
    const string FamilyName="Fusion Pixel 12px Mono zh-Hans";
    const string FileName="fusion-pixel-12px-monospaced-zh_hans.otf";
    const string Version="fusion-pixel-12px-zh-hans-2026.11.10";
    const string Digest="1B71A1E61F71DA89455790FC585F88B2AEDBAE608F1785C8EB6EC104C43EBD7E";
    static readonly string[] Files={FileName,"OFL.txt","LICENSES/ark-pixel/OFL.txt",
        "LICENSES/cubic-11/OFL.txt","LICENSES/galmuri/LICENSE.txt"};
    static readonly Lazy<FontFamily> Cached=new Lazy<FontFamily>(Load);
    internal static FontFamily Family {get{return Cached.Value;}}

    static void Check(string folder){
        foreach(string name in Files)
            if(!File.Exists(Path.Combine(folder,name)))throw new InvalidDataException(name);
        using(var stream=File.OpenRead(Path.Combine(folder,FileName)))
        using(var sha=SHA256.Create())
            if(BitConverter.ToString(sha.ComputeHash(stream)).Replace("-","")!=Digest)
                throw new InvalidDataException(FileName);
    }

    // Publish the font and all its license files together, once per release.
    static void Prepare(string folder){
        if(!Directory.Exists(folder)){
            string temp=folder+"-"+Guid.NewGuid().ToString("N");
            Directory.CreateDirectory(temp);
            try{
                using(var source=typeof(NoitaTypography).Assembly.GetManifestResourceStream("NoitaFont")){
                    if(source==null)throw new FileNotFoundException("NoitaFont");
                    using(var archive=new ZipArchive(source,ZipArchiveMode.Read)){
                        foreach(string name in Files){
                            var entry=archive.GetEntry(name);
                            if(entry==null)throw new InvalidDataException(name);
                            string file=Path.Combine(temp,name);
                            Directory.CreateDirectory(Path.GetDirectoryName(file));
                            entry.ExtractToFile(file);
                        }
                    }
                }
                Check(temp);
                try{Directory.Move(temp,folder);}
                catch(IOException){if(!Directory.Exists(folder))throw;} // Another instance finished first.
            }finally{if(Directory.Exists(temp))Directory.Delete(temp,true);}
        }
        Check(folder);
    }

    static FontFamily Load(){
        try{
            string folder=Path.Combine(AppPaths.Root,"var","cache","fonts",Version);
            Prepare(folder);
            var typeface=new GlyphTypeface(new Uri(Path.Combine(folder,FileName),UriKind.Absolute));
            if(typeface.FamilyNames.Values.Contains(FamilyName)){
                var location=new Uri(folder+Path.DirectorySeparatorChar,UriKind.Absolute);
                return new FontFamily(location,"./#"+FamilyName);
            }
        }catch(IOException){}
         catch(InvalidDataException){}
         catch(UnauthorizedAccessException){}
         catch(System.Security.SecurityException){}
         catch(CryptographicException){}
         catch(ArgumentException){}
         catch(FormatException){}
         catch(NotSupportedException){}
         catch(System.Runtime.InteropServices.COMException){}
        return new FontFamily("Microsoft YaHei UI, SimSun, Segoe UI");
    }
}
