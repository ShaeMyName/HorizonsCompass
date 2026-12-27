using Avalonia;
using Avalonia.Headless;
using Avalonia.Media;
using Avalonia.Media.Imaging;
using System;
using System.Reflection;
namespace HorizonsCompass {
public class HudTests {
 public static void Run(){
    AppBuilder.Configure<Application>().UseHeadless(new AvaloniaHeadlessPlatformOptions {UseHeadlessDrawing=true}).SetupWithoutStarting();
    ShortcutTests.Run();
    var f=new Plugin.Frame{Ship=359.8,View=83,Pitch=-12,Visible=true,HasNorth=true,Basis=new Navigation(-System.Numerics.Vector3.UnitZ),Points=new[]{new Keen.VRage.Library.Mathematics.Vector3D(0,100,0)}};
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
