using System;
using System.IO;
using System.Text.Json;

namespace HorizonsCompass {
internal static class Options {
    static string path=>Path.Combine(Plugin.Folder,"settings.json");
    internal static readonly string[] Names={"Compass","GPS diamonds","On foot","In cockpit","Heading","Pitch","Scale","Ribbon width","Top offset","Opacity","Accent","North","Palette","Toggle key","Restore defaults"};
    static readonly string[] Colors={"Cyan","Ice","Gold","Orange","Mint","Rose","White"};
    static readonly string[] Keys={"H","C","K","J","U","F6","F7","F9","Off"};
    static readonly int[] Max={1,1,1,1,1,1,16,16,30,10,6,7,3,8,0};
    static int[] Defaults()=>new[]{1,1,1,1,1,1,6,6,3,9,0,0,0,0,0};
    static int[] values=Defaults();
    internal static bool SaveFailed;
    internal static int At(int i)=>values[i];
    internal static bool On(int i)=>values[i]!=0;
    internal static bool Gps=>On(1);
    internal static string Label(int i){
        int v=At(i);
        switch(i){
            case 6:return (70+5*v)+"%";
            case 7:return (70+5*v)+"%";
            case 8:return v+"%";
            case 9:return v*10+"%";
            case 10:return Colors[v];
            case 11:return v==0?"Accent":Colors[v-1];
            case 12:return new[]{"Standard","Blue / amber","White / blue","High contrast"}[v];
            case 13:return v==8?"Off":"Ctrl + Shift + "+Keys[v];
            case 14:return "Enter";
            default:return v==1?"On":"Off";
        }
    }
    internal static void Load(){
        try{
            if(Plugin.Folder==null || !File.Exists(path))return;
            var saved=JsonSerializer.Deserialize<int[]>(File.ReadAllText(path));
            if(saved==null)return;
            for(int i=0;i<Math.Min(saved.Length,Max.Length);i++)values[i]=Math.Clamp(saved[i],0,Max[i]);
        }catch(Exception e){Plugin.Error("settings load",e);}
    }
    static void Save(){
        try{
            Directory.CreateDirectory(Plugin.Folder);
            File.WriteAllText(path+".tmp",JsonSerializer.Serialize(values));
            File.Move(path+".tmp",path,true);
            SaveFailed=false;
        }catch(Exception e){SaveFailed=true;Plugin.Error("settings save",e);}
    }
    internal static void Change(int row,int step){
        if(row==14)values=Defaults();
        else {int count=Max[row]+1;values[row]=(At(row)+count+step)%count;}
        Save();
    }
}
}
