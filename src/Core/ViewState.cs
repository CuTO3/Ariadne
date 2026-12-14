public class Viewport {
    public double Scale,X,Y;
    public string Search,Region;
    public int Filter,Status;
    public int? Layers;
    public bool Hide,Notes;
    public bool HideAreas,HideRooms,HidePoints,UpdatedTerrain;
}
public sealed class LastView {
    public Viewport SilkPosition,NoitaPosition;
    public string Game,Slot,Backup,Checklist,Version,Category,Query,Noita,NoitaBackup;
    public bool Recovery,Map,Maximized;
    public int Scope,Mode;
    public double Width,Height,Left,Top;
}
