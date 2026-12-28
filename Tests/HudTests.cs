using Avalonia;
using Avalonia.Headless;
using Avalonia.Controls;
using Avalonia.Media;
using Avalonia.Media.Imaging;
using System;
using System.Reflection;
// Stand-in for the optional Pulsar host. This file is excluded from plugin builds.
namespace Pulsar.Modern.Screens.PluginsScreen {
    sealed class PluginsScreen : ContentControl {}
}
namespace HorizonsCompass {
public class HudTests {
 public static void Run(){
    AppBuilder.Configure<Application>().UseHeadless(new AvaloniaHeadlessPlatformOptions {UseHeadlessDrawing=true}).SetupWithoutStarting();
    ShortcutTests.Run();
    var f=new Plugin.Frame{Ship=359.8,View=83,Pitch=-12,Visible=true,HasNorth=true,Basis=new Navigation(-System.Numerics.Vector3.UnitZ),Points=new[]{new Keen.VRage.Library.Mathematics.Vector3D(0,100,0)}};
    if(CompassScreen.GameUI.GetUI.ReturnType!=typeof(Keen.Game2.Client.UI.Library.SharedUIComponent)
        || CompassScreen.GameUI.GetApp.ReturnType!=CompassScreen.GameUI.GetUI.DeclaringType)
        throw new Exception("Game settings API changed");
    f.VehiclePosition=new Keen.VRage.Library.Mathematics.Vector3D(-100,0,0);
    foreach(int x in new[]{-50,0,50}){
        f.Position=new Keen.VRage.Library.Mathematics.Vector3D(x,0,0);
        if(Math.Abs(f.Bearing(f.Points[0],true)-45)>1e-5 ||
           Math.Abs(f.Bearing(f.Points[0],false)-Navigation.Wrap(Math.Atan2(-x,100)*180/Math.PI))>1e-4)
            throw new Exception("GPS bearing origin mismatch");
    }
    f.Position=f.VehiclePosition=default;
    Console.WriteLine("Game UI binding and GPS origin checks passed.");
    var overlay=new ContentControl();
    if(CompassScreen.EmbedPanel(new[]{overlay}))throw new Exception("Unexpected embed target");
    foreach(Control original in new Control[]{new Grid(),new Border()}){
        var host=new Pulsar.Modern.Screens.PluginsScreen.PluginsScreen{Content=original};
        if(!CompassScreen.EmbedPanel(new[]{host,overlay}) || !CompassScreen.Showing)
            throw new Exception("Settings did not open over plugin list");
        if(original is Grid grid ? grid.Children.Count!=1 : host.Content==original)
            throw new Exception("Missing settings panel");
        CompassScreen.Toggle();
        if(CompassScreen.Showing || host.Content!=original || (original is Grid g && g.Children.Count!=0))
            throw new Exception("Settings did not restore the plugin list");
    }
    Console.WriteLine("Settings overlay and close checks passed.");
    var panel=CompassScreen.BuildPanel(()=>{});
    panel.Measure(new Size(1600,900));
    panel.Arrange(new Rect(0,0,1600,900));
    foreach(bool ship in new[]{false,true}){
        var r=new Ribbon(ship);
        var flags=BindingFlags.NonPublic|BindingFlags.Instance;
        using(var bmp=new RenderTargetBitmap(new PixelSize(1920,1080)))
        using(var dc=bmp.CreateDrawingContext()){
            foreach(double half in new[]{320d,343,490,612.5,735}){
                foreach(double bearing in new[]{0d,12.4,45,179.8,270,359.9}){
                    f.Ship=bearing;
                    f.View=Navigation.Wrap(bearing+12);
                    f.Pitch=-4;
                    typeof(Ribbon).GetMethod("DrawStrip",flags).Invoke(r,new object[]{dc,f,half});
                    var shell=typeof(Ribbon).GetField("shell",flags).GetValue(r);
                    if((shell!=null)!=ship)throw new Exception("Incorrect ribbon style");
                }
            }
        }
    }
    Console.WriteLine("HUD draw calls completed.");
 }
}
}
