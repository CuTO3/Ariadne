$ErrorActionPreference='Stop'
$root=Split-Path -Parent (Split-Path -Parent $PSScriptRoot)
$rules=Get-Content -LiteralPath (Join-Path $root 'src/UI/Themes/ThemeScenes.cs') -Raw -Encoding UTF8
Add-Type -TypeDefinition ($rules + @'
public static class ThemeSceneTests {
    public static void Check(string theme, string[] scenes, string[] candidates){
        if(ThemeScenes.Default(theme)!=scenes[0])throw new Exception(theme+" default");
        foreach(string scene in candidates){
            string expected=Array.IndexOf(scenes,scene)<0?scenes[0]:scene;
            if(ThemeScenes.Resolve(theme,scene)!=expected)throw new Exception(theme+" rejected or leaked "+scene);
        }
        for(int i=0;i<scenes.Length;i++){
            string next=scenes[(i+1)%scenes.Length];
            if(ThemeScenes.Step(theme,scenes[i],1)!=next || ThemeScenes.Step(theme,next,-1)!=scenes[i])
                throw new Exception(theme+" cycle at "+scenes[i]);
        }
    }
}
'@)
$hollow=@('素夜','虚空','畸芽','钢铁','海湾','圣堡','幽雾')
$noita=@('星夜山谷','极夜雪原','翠晶矿洞','熔岩深窟')
$farm=@('晴日牧场','乡间小路','春日小镇','盛夏小镇','金秋小镇','冬雪小镇')
$candidates=$hollow+$noita+$farm+@('暮色塔城','unknown','',$null)
[ThemeSceneTests]::Check('stardew',$farm,$candidates)
[ThemeSceneTests]::Check('light',@('素夜'),$candidates)
[ThemeSceneTests]::Check('hollow',$hollow,$candidates)
[ThemeSceneTests]::Check('noita',$noita,$candidates)
[ThemeSceneTests]::Check('spire',@('暮色塔城'),$candidates)
Write-Host 'Theme defaults, profile fallback and both cycle directions OK.'
