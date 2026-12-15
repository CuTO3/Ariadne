using System;
using System.Windows;
using System.Collections.Generic;

internal sealed class VersionChoice {
    public string Label {get;set;}
    public string Root,Path;
    public string Description {get;set;}
    internal static List<VersionChoice> For(Game slot,Window owner){
        var choices=new List<VersionChoice>();
        if(slot.Live)choices.Add(new VersionChoice{Label="当前存档",Description="当前存档",Root=slot.Source});
        try{
            foreach(string path in Saves.History(slot)){
                var entry=BackupEntry.Read(path);
                choices.Add(new VersionChoice{Label=String.IsNullOrWhiteSpace(entry.Note)?entry.Kind+" #"+(choices.Count+(slot.Live?0:1)):entry.Note.Replace("\r"," ").Replace("\n"," "),Path=path,Root=System.IO.Path.Combine(path,"data"),
                    Description=entry.Details+"  ·  "+entry.Caption});
            }
        }catch(Exception ex){MessageBox.Show(owner,ex.Message);}
        return choices;
    }
}
