using System;

internal static class ThemeScenes {
    // The first scene is the theme default. Light renders 素夜 as a daylight gradient.
    static readonly string[] light={"素夜","杏白","晴空","薄荷","晚樱"};
    static readonly string[] hollow={"素夜","虚空","畸芽","钢铁","海湾","圣堡","幽雾"};
    static readonly string[] noita={"矿井入口","圣山","煤矿","沙漠金字塔"};
    static readonly string[] farm={"晴日牧场","乡间小路","朝霞牧场","黄昏牧场","雨天牧场","繁星牧场","春日农舍","海滩鱼店","巫师塔","山间湖泊"};
    static readonly string[] spire={"焰冠港湾","林间营火","商人帐篷","遗迹宝库","塔内回廊"};

    static string[] Choices(string theme){
        switch(theme){
            case "light": return light;
            case "noita": return noita;
            case "spire": return spire;
            case "stardew": return farm;
            case "hollowknight":return new[]{"泪水之城"};
            case "cultist":return new[]{"烛影密仪"};
            case "celeste":return new[]{"星落山巅"};
            case "blasphemous":return new[]{"赤月教堂"};
            case "undertale":return new[]{"地底回廊"};
            case "deltarune":return new[]{"暗之喷泉"};
            default: return hollow;
        }
    }
    // Each atlas holds four scenes in reading order at the end of its theme list.
    internal static int AtlasIndex(string theme,string scene){
        var names=Choices(theme);
        return Array.IndexOf(names,scene)-(names.Length-4);
    }
    internal static string Default(string theme){
        return Choices(theme)[0];
    }
    internal static string Resolve(string theme,string scene){
        var choices=Choices(theme);
        return Array.IndexOf(choices,scene)>=0?scene:choices[0];
    }
    internal static string Step(string theme,string scene,int direction){
        var choices=Choices(theme);
        int index=Array.IndexOf(choices,scene);
        if(index<0)return choices[0];
        return choices[(index+choices.Length+direction)%choices.Length];
    }
}
