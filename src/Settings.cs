using System;
using K=Keen.VRage.Core.Input.KeyboardInputs;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;
using System.Reflection;
using System.Linq;
using Keen.VRage.Core;
using Keen.VRage.Library.Utils;
using Keen.VRage.DCS.Components;
using Keen.Game2.Client.UI.Library;
using Keen.VRage.UI.Screens;

namespace HorizonsCompass {
internal static class Shortcuts {
    static bool held;
    static int request;
    // Read the game's own keyboard state. Apply commands only during the UI update.
    internal static void Poll(Keen.VRage.Input.InputDeviceManager devices){
        var keyboard=devices.Keyboard;
        if(keyboard==null){held=false;return;}
        if(!keyboard.GetDigitalState(K.Control)||!keyboard.GetDigitalState(K.Shift)){
            held=false;
            return;
        }
        bool settings=keyboard.GetDigitalState(K.F8);
        int choice=Options.At(13);
        bool toggle=choice<8 && keyboard.GetDigitalState(choice switch {
            0=>K.H,1=>K.C,2=>K.K,3=>K.J,4=>K.U,5=>K.F6,6=>K.F7,_=>K.F9
        });
        if(!settings&&!toggle){held=false;return;}
        if(!held)System.Threading.Interlocked.Exchange(ref request,settings?1:2);
        held=true;
    }
    internal static void Apply(){
        int action=System.Threading.Interlocked.Exchange(ref request,0);
        if(action==1)CompassScreen.Toggle();
        if(action==2&&!CompassScreen.Showing)Options.Change(0,1);
    }
}
internal sealed class SettingsModel:ScreenViewModel {
    public SettingsModel():base(null){}
}
public sealed class CompassScreen:ScreenView {
    static CompassScreen current;
    static bool pending;
    static Action closeEmbedded;
    // GameAppComponent and GetSharedUI are non-public in SE2 4.1.1.97.
    internal static class GameUI {
        static readonly Type App=Type.GetType("Keen.Game2.GameAppComponent, SpaceEngineers2",true);
        internal static readonly MethodInfo GetApp=typeof(Entity).GetMethods()
            .Single(m=>m.Name=="Get" && m.IsGenericMethodDefinition && m.GetParameters().Length==1
                && m.GetParameters()[0].ParameterType==typeof(StringId)).MakeGenericMethod(App);
        internal static readonly MethodInfo GetUI=App.GetMethod("GetSharedUI",
            BindingFlags.Instance|BindingFlags.NonPublic|BindingFlags.Public,null,Type.EmptyTypes,null)
            ??throw new MissingMethodException(App.FullName,"GetSharedUI");
        internal static SharedUIComponent Resolve(){
            var app=GetApp.Invoke(Singleton<VRageCore>.Instance.Engine,new object[]{default(StringId)});
            return (SharedUIComponent)GetUI.Invoke(app,null);
        }
    }
    static bool TryEmbed(SharedUIComponent ui){
        // The top screen can be a notification overlay even with the plugin list open.
        var field=typeof(SharedUIComponent).GetField("_activeScreenHandles",BindingFlags.Instance|BindingFlags.NonPublic);
        if(!(field?.GetValue(ui) is System.Collections.Generic.IEnumerable<ScreenHandle> handles))return false;
        return EmbedPanel(handles.Select(h=>h.ScreenView).OfType<ContentControl>().Where(h=>h.IsEffectivelyVisible).ToArray());
    }
    internal static bool EmbedPanel(ContentControl[] hosts){
        foreach(string name in new[]{"PluginDetailsScreen","PluginConfigurationScreen","PluginsScreen"}){
            var host=hosts.LastOrDefault(h=>h.GetType().FullName=="Pulsar.Modern.Screens."+name+"."+name);
            if(!(host?.Content is Control original))continue;
            var grid=original as Grid;
            Control panel=null;
            void Close(){
                if(closeEmbedded==null)return;
                closeEmbedded=null;
                if(grid!=null)grid.Children.Remove(panel);
                else if(host.Content==panel)host.Content=original;

            }
            panel=BuildPanel(Close);
            panel.ZIndex=1000;
            panel.DetachedFromVisualTree+=(s,e)=>{if(closeEmbedded==(Action)Close)closeEmbedded=null;};
            closeEmbedded=Close;
            try{
                if(grid!=null){
                    Grid.SetColumnSpan(panel,Math.Max(1,grid.ColumnDefinitions.Count));
                    Grid.SetRowSpan(panel,Math.Max(1,grid.RowDefinitions.Count));
                    grid.Children.Add(panel);
                }else host.Content=panel;
            }catch{closeEmbedded=null;throw;}

            return true;
        }
        return false;
    }
    internal static bool Showing=>closeEmbedded!=null || current!=null || pending;
    internal static void Toggle(){
        if(closeEmbedded!=null)closeEmbedded();
        else if(current!=null)current.Dispose();
        else OpenSettings();
    }
    internal static void OpenSettings(){
        if(Showing)return;
        pending=true;
        try{
            var ui=GameUI.Resolve();
            try{if(TryEmbed(ui))return;}catch(Exception ex){Plugin.Error("Pulsar embed",ex);}
            ui.CreateScreen<CompassScreen>(new SettingsModel(),true,ScreenLayer.Top,true,false);
        }catch(Exception ex){Plugin.Error("settings dialog",ex);}
        finally{pending=false;}
    }
    public CompassScreen(){
        ZIndex=100;
        Content=BuildPanel(()=>Dispose());
        AttachedToVisualTree+=(s,e)=>{current=this;};
        DetachedFromVisualTree+=(s,e)=>{if(current==this)current=null;};
    }
    internal static Control BuildPanel(Action close){
        IBrush Paint(string hex)=>new SolidColorBrush(Color.Parse(hex));
        var accent=Paint("#52E5FF");
        var pale=Paint("#DDEEFF");
        var idle=Paint("#233D54");
        var hover=Paint("#38637D");
        TextBlock Label(string name,double size,IBrush ink)=>new TextBlock{
            Text=name,FontSize=size,Foreground=ink,VerticalAlignment=VerticalAlignment.Center};
        Border Choice(string name,double width,Action click){
            var text=Label(name,19,accent);
            text.HorizontalAlignment=HorizontalAlignment.Center;
            var b=new Border{Background=idle,CornerRadius=new CornerRadius(3),Width=width,Height=37,Child=text};
            b.PointerEntered+=(s,e)=>b.Background=hover;
            b.PointerExited+=(s,e)=>b.Background=idle;
            b.PointerPressed+=(s,e)=>{if(e.GetCurrentPoint(b).Properties.IsLeftButtonPressed){e.Handled=true;click();}};
            return b;
        }
        var list=new StackPanel{Spacing=4,Width=610};
        var header=new DockPanel{Height=54};
        var done=Choice("Done",100,close);
        DockPanel.SetDock(done,Dock.Right);
        header.Children.Add(done);
        header.Children.Add(Label("HORIZONS COMPASS",26,accent));
        list.Children.Add(header);
        void Section(string name){
            var heading=Label(name,15,accent);
            heading.Margin=new Thickness(12,7,0,3);
            list.Children.Add(heading);
        }
        var values=new TextBlock[14];
        var status=Label("",15,pale);
        void Refresh(){
            for(int i=0;i<14;i++){
                values[i].Text=Options.Label(i);
                values[i].Foreground=i<6&&!Options.On(i)?Paint("#B0BDCB"):accent;
            }
            status.Text=Options.SaveFailed?"Settings could not be saved":"Saves automatically   ·   Ctrl + Shift + F8 to close";
        }
        void Adjust(int i,int delta){Options.Change(i,delta);Refresh();}
        for(int i=0;i<14;i++){
            if(i==0)Section("DISPLAY");
            if(i==6)Section("SIZE & POSITION");
            if(i==9)Section("APPEARANCE");
            if(i==13)Section("SHORTCUT");
            int index=i;
            var row=new StackPanel{Orientation=Orientation.Horizontal,Spacing=6,
                Background=Paint(i%2==0?"#182E44":"#13283D")};
            var title=Label(Options.Names[i],19,pale);
            title.Width=276;
            title.Margin=new Thickness(14,0,0,0);
            row.Children.Add(title);
            if(i>=6)row.Children.Add(Choice("−",46,()=>Adjust(index,-1)));
            var val=Choice("",i<6?314:210,()=>Adjust(index,1));
            values[i]=(TextBlock)val.Child;
            row.Children.Add(val);
            if(i>=6)row.Children.Add(Choice("+",46,()=>Adjust(index,1)));
            list.Children.Add(row);
        }
        var footer=new DockPanel{Height=56};
        var reset=Choice("Restore defaults",188,()=>Adjust(14,0));
        DockPanel.SetDock(reset,Dock.Right);
        footer.Children.Add(reset);
        footer.Children.Add(status);
        list.Children.Add(footer);
        Refresh();
        var panel=new Border{Background=Paint("#0C1C2F"),BorderBrush=accent,BorderThickness=new Thickness(1),
           CornerRadius=new CornerRadius(8),Padding=new Thickness(26,16),Child=list};
        return new Border{Background=Paint("#99040B14"),Padding=new Thickness(32),
            Child=new Viewbox{Stretch=Stretch.Uniform,StretchDirection=StretchDirection.DownOnly,Child=panel}};
    }
}
}
