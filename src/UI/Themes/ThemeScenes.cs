using System;

internal static class ThemeScenes {
    // The first scene is the theme default. Light renders 素夜 as a daylight gradient.
    static readonly string[] light={"素夜"};
    static readonly string[] hollow={"素夜","虚空","畸芽","钢铁","海湾","圣堡","幽雾"};
    internal const string Snow="极夜雪原",Mine="翠晶矿洞",Lava="熔岩深窟";
    static readonly string[] noita={"星夜山谷",Snow,Mine,Lava};
    static readonly string[] farm={"晴日牧场","乡间小路","春日小镇","盛夏小镇","金秋小镇","冬雪小镇"};
    static readonly string[] spire={"暮色塔城"};

    static string[] Choices(string theme){
        switch(theme){
            case "light": return light;
            case "noita": return noita;
            case "spire": return spire;
            case "stardew": return farm;
            default: return hollow;
        }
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
