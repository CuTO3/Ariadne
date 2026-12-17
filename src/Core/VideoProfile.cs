public class VideoProfile {
    public string Theme="hollow", Scene="素夜";
    public int Frost, Blur, Brightness=100, Duration=250;
    public bool SkipHome;
    public string HollowScene,NoitaScene,FarmScene,LightScene,SpireScene;
    public void RememberScene(){
        if(Theme=="light")LightScene=Scene;
        if(Theme=="spire")SpireScene=Scene;
        if(Theme=="hollow")HollowScene=Scene;
        if(Theme=="stardew")FarmScene=Scene;
        if(Theme=="noita")NoitaScene=Scene;
    }
}
