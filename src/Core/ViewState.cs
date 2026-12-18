public class Viewport {
    public double Scale,X,Y;
    public string Search,Region;
    public int Filter,Status;
    public int? Layers;
    public bool HideAreas,HideRooms,UpdatedTerrain;
}
public sealed class LibraryPosition {
    public string Slot,Backup;
    public bool Recovery;
}
public sealed class LastView {
    public System.Collections.Generic.Dictionary<string,LibraryPosition> Library;
    public Viewport SilkPosition,NoitaPosition;
    public string Game,Slot,Backup,Checklist,Version,Category,Query,Noita,NoitaBackup;
    public bool Recovery,Map,Maximized,Hallownest;
    public int Scope,Mode;
    public double Width,Height,Left,Top;
}
