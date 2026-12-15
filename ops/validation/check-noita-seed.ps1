$ErrorActionPreference='Stop'
$source=Get-Content -Raw -Encoding UTF8 "$PSScriptRoot/../../src/Parsing/NoitaSeed.cs"
Add-Type -TypeDefinition ($source + "
public static class SeedTest {
    public static string Parse(byte[] data){
        using(var stream=new MemoryStream(data))return NoitaSeed.Read(stream,data.Length);
    }
}")
$sample=[byte[]](9,0,0,0,8,0,0,0,7,0,0,0,24,124,208,171,217)
if([SeedTest]::Parse($sample) -ne '2094050265'){throw 'Unexpected seed'}
for($i=13;$i -le 16;$i++){$sample[$i]=255}
if([SeedTest]::Parse($sample) -ne '4294967295'){throw 'Unsigned seed'}
$sample[12]=99
if($null -ne [SeedTest]::Parse($sample)){throw 'Unsupported world version'}
if($null -ne [SeedTest]::Parse($sample[0..11])){throw 'Truncated world header'}
