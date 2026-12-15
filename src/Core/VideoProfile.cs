public class VideoProfile {
    public string Theme="hollow", Scene="素夜";
    public int Frost, Blur, Brightness=100, Duration=250;
    public bool SkipHome;
    public string HollowScene,NoitaScene;
    public void RememberScene(){
        if(Theme=="hollow")HollowScene=Scene;
        if(Theme=="noita")NoitaScene=Scene;
    }
}
