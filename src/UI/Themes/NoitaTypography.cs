using System;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Security.Cryptography;
using System.Windows.Media;

internal static class NoitaTypography {
    static readonly Lazy<FontFamily> Cached=new Lazy<FontFamily>(()=>new Pack("NoitaFont","Fusion Pixel 12px Mono zh-Hans",
        "fusion-pixel-12px-monospaced-zh_hans.otf","fusion-pixel-12px-zh-hans-2026.11.10",
        "1B71A1E61F71DA89455790FC585F88B2AEDBAE608F1785C8EB6EC104C43EBD7E").Load());
    static readonly Lazy<FontFamily> Custom=new Lazy<FontFamily>(()=>new Pack("EmberFont","Ariadne Ember",
        "AriadneEmber.otf","ariadne-ember-08558f0f",
        "08558F0F817C4BFDB8ACBA193F31631C996F4E92C9B96C275CB41ACE2D75EE73").Load());
    internal static FontFamily Family {get{return Cached.Value;}}
    internal static FontFamily Ember {get{return Custom.Value;}}

    internal static readonly Lazy<FontFamily> Mercy=new Lazy<FontFamily>(()=>new Pack("MercyFont","Ariadne Mercy",
        "AriadneMercy.otf","ariadne-mercy-v1","2760CEB2BEFB18A37D4ED4A33EB15B3BD056E2ED4196B1EDF9CFF228C2CAB987").Load());
    internal static readonly Lazy<FontFamily> Rune=new Lazy<FontFamily>(()=>new Pack("RuneFont","Ariadne Rune",
        "AriadneRune.otf","ariadne-rune-v1","16A5FCF8E87700B51D79F0269D147A25CD7FB82518FD261A4FE70CED87E39113").Load());
    internal static readonly Lazy<FontFamily> Summit=new Lazy<FontFamily>(()=>new Pack("SummitFont","Ariadne Summit",
        "AriadneSummit.otf","ariadne-summit-v1","9C2B48623F657225A38273995A292819AA245FD3DF740323981D3B9A662CBBE6").Load());
    internal static readonly Lazy<FontFamily> Thorn=new Lazy<FontFamily>(()=>new Pack("ThornFont","Ariadne Thorn",
        "AriadneThorn.otf","ariadne-thorn-v1","A59B1F2A7DC4FCFD0012987863A3BAAC42489EC2293886254F9C1DF2FEEAF3EA").Load());
    sealed class Pack {
        readonly string Resource,FamilyName,FileName,Version,Digest;
        readonly string[] Files;
        internal Pack(string resource,string family,string file,string version,string digest){
            Resource=resource;FamilyName=family;FileName=file;Version=version;Digest=digest;
            Files=new[]{file,"OFL.txt","LICENSES/ark-pixel/OFL.txt","LICENSES/cubic-11/OFL.txt","LICENSES/galmuri/LICENSE.txt"};
        }
        void Check(string folder){
            foreach(string name in Files)
                if(!File.Exists(Path.Combine(folder,name)))throw new InvalidDataException(name);
            using(var stream=File.OpenRead(Path.Combine(folder,FileName)))
            using(var sha=SHA256.Create())
                if(BitConverter.ToString(sha.ComputeHash(stream)).Replace("-","")!=Digest)
                    throw new InvalidDataException(FileName);
        }

        // Publish the font and all its license files together, once per release.
        void Prepare(string folder){
            if(!Directory.Exists(folder)){
                string temp=folder+"-"+Guid.NewGuid().ToString("N");
                Directory.CreateDirectory(temp);
                try{
                    using(var source=typeof(NoitaTypography).Assembly.GetManifestResourceStream(Resource)){
                        if(source==null)throw new FileNotFoundException(Resource);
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

        internal FontFamily Load(){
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
}
