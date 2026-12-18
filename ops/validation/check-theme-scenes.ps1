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
$noita=@('矿井入口','圣山','煤矿','沙漠金字塔')
$farm=@('晴日牧场','乡间小路','朝霞牧场','黄昏牧场','雨天牧场','繁星牧场','春日农舍','海滩鱼店','巫师塔','山间湖泊')
$light=@('素夜','杏白','晴空','薄荷','晚樱')
$spire=@('焰冠港湾','林间营火','商人帐篷','遗迹宝库','塔内回廊')
$scenes=@{hollowknight='泪水之城';cultist='烛影密仪';celeste='星落山巅';blasphemous='赤月教堂';undertale='地底回廊';deltarune='暗之喷泉'}
$candidates=@($scenes.Values)+$hollow+$noita+$farm+$light+$spire+@('暮色塔城','沉渊','藤蔓','春日小镇','冬雪小镇','星夜山谷','翠晶矿洞','血月山谷','unknown','',$null)
foreach($key in $scenes.Keys){[ThemeSceneTests]::Check($key,@($scenes[$key]),$candidates)}
[ThemeSceneTests]::Check('stardew',$farm,$candidates)
[ThemeSceneTests]::Check('light',$light,$candidates)
[ThemeSceneTests]::Check('hollow',$hollow,$candidates)
[ThemeSceneTests]::Check('noita',$noita,$candidates)
[ThemeSceneTests]::Check('spire',$spire,$candidates)
Write-Host 'Theme defaults, profile fallback and both cycle directions OK.'
