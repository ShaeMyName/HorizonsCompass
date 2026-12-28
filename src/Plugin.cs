using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using System.IO;
using System.Linq;
using System.Numerics;
using Avalonia.Controls;
using HarmonyLib;
using Keen.VRage.Core.Plugins;
using Keen.VRage.Core;
using Keen.VRage.Library.Utils;
using Keen.VRage.Core.Game.Data;
using Keen.VRage.Core.Game.GameSystems.Gravity;
using Keen.VRage.DCS.Components;
using Keen.Game2.Client.GameSystems.GPS;
using Keen.Game2.Client.GameSystems.PlayerControl;
using Keen.Game2.Simulation.GameSystems.GPS;
using Keen.Game2.Simulation.GameSystems.Player;
using Keen.Game2.Client.UI.HUD.Character;
using Keen.Game2.Client.UI.HUD.Cockpit;
using Flight=Keen.Game2.Client.UI.HUD.Flight.FlightHUDViewModel;
using Movement=Keen.Game2.Client.UI.HUD.Movement.MovementHUDScreenViewModel;
using V=Keen.VRage.Library.Mathematics.Vector3;
using D=Keen.VRage.Library.Mathematics.Vector3D;


[assembly: System.Reflection.AssemblyVersion("1.0.1.0")]
[assembly: System.Reflection.AssemblyProduct("Horizons Compass")]
[assembly: System.Reflection.AssemblyCompany("ShaeMyName")]

namespace HorizonsCompass {
public sealed class Plugin : IPlugin, IDisposable {
    readonly Harmony harmony = new Harmony("horizons.compass.se2");
    internal static bool Running;
    internal static string Folder {
        get {
            if(!ManualSingleton<VRageCore>.HasValue)return null;
            var root=Singleton<VRageCore>.Instance.AppDataPath;
            return string.IsNullOrWhiteSpace(root)?null:Path.Combine(root,"HorizonsCompass");
        }
    }
    static readonly HashSet<string> errors=new HashSet<string>();
    internal static void Error(string area,Exception ex){
        if(Folder==null)return;
        lock(errors) if(errors.Add(area)) try {
            Directory.CreateDirectory(Folder);
            File.AppendAllText(Path.Combine(Folder,"diagnostics.log"),DateTime.Now+" "+area+" "+ex+Environment.NewLine);
        }catch(IOException){}catch(UnauthorizedAccessException){}
    }
    public Plugin(){
        Options.Load();
        try{
            Hook(typeof(Flight),"Update",nameof(Update));
            Hook(typeof(CharacterHUDScreen),"InitializeComponent",nameof(Attach));
            Hook(typeof(CockpitHUDScreen),"InitializeComponent",nameof(Attach));
            Hook(AccessTools.TypeByName("Keen.VRage.UI.Screens.ScreenManager"),"Update",nameof(ScreenTick));
            try { Hook(typeof(Keen.VRage.Input.InputDeviceManager),"ProcessInput",nameof(ReadInput)); }
            catch(Exception e){ Error("keyboard",e); }
            try { Hook(typeof(GPSMarkerRenderSessionComponent),"DrawHUDMarkers",nameof(Gps)); }
            catch(Exception e){Error("GPS integration",e);}
            Running=true;
        }catch(Exception e){ Error("startup",e); Dispose(); throw; }
    }
    void Hook(Type type,string method,string handler){
        var target=AccessTools.DeclaredMethod(type,method)??throw new MissingMethodException(type.Name,method);
        harmony.Patch(target,postfix:new HarmonyMethod(typeof(Plugin),handler));
    }
    public void Dispose(){Running=false; harmony.UnpatchAll(harmony.Id); gps=Array.Empty<D>();}
    static void Attach(ContentControl __instance){
        try{

            bool ship=__instance is CockpitHUDScreen;
            if(!(__instance.Content is Control content))return;
            var strip=new Ribbon(ship);
            if(content is Grid g){
                Grid.SetColumnSpan(strip,Math.Max(1,g.ColumnDefinitions.Count));
                Grid.SetRowSpan(strip,Math.Max(1,g.RowDefinitions.Count));
                g.Children.Add(strip);
            }else{
                var host=new Grid();
                __instance.Content=null;
                host.Children.Add(content);
                host.Children.Add(strip);
                __instance.Content=host;
            }
        }catch(Exception e){Error("HUD mount",e);}
    }
    static void ReadInput(Keen.VRage.Input.InputDeviceManager __instance){
        if(Running)Shortcuts.Poll(__instance);
    }
    static void ScreenTick(){
        if(!Running)return;
        if(System.Threading.Interlocked.Exchange(ref settingsRequested,0)!=0)CompassScreen.OpenSettings();
        else Shortcuts.Apply();
    }
    static int settingsRequested;
    public void OpenConfigDialog(){System.Threading.Interlocked.Exchange(ref settingsRequested,1);}
    static volatile D[] gps=Array.Empty<D>();
    static long gpsTime;
    static void Gps(GPSMarkerRenderSessionComponent __instance,IPerPlayerDataClient ____playerData,ClientPlayersSessionComponent ____players){
        try{
            long now=Environment.TickCount64;
            if(!Running || !Options.Gps || now-gpsTime<150)return;
            gpsTime=now;
            if(!__instance.Enabled || ____playerData==null || !____playerData.IsReplicated || ____players==null){
                gps=Array.Empty<D>();
                return;
            }
            var data=____playerData.GetPerPlayerData<GPSMarkersData>(____players.LocalPlayerIdentity);
            var points=new List<D>();
            if(data!=null && __instance.Enabled)
                foreach(var m in data.GPSMarkers) if(!m.Hidden)points.Add(m.Position);
            gps=points.ToArray();
        }catch(Exception e){gps=Array.Empty<D>();Error("GPS read",e);}
    }
    internal sealed class Frame {
        internal long Updated;
        internal double Ship,View;
        internal int Pitch;
        internal bool Visible,HasNorth;
        internal Navigation Basis;
        internal D Position,VehiclePosition;
        internal D[] Points=Array.Empty<D>();
        internal double Bearing(D point,bool cockpit) {
            var origin=cockpit?VehiclePosition:Position;
            return Basis.Bearing(new Vector3((float)(point.X-origin.X),(float)(point.Y-origin.Y),(float)(point.Z-origin.Z)));
        }
    }
    static readonly ConditionalWeakTable<Movement,Frame> frames=new ConditionalWeakTable<Movement,Frame>();
    internal static Frame GetFrame(Movement vm) => vm!=null && frames.TryGetValue(vm,out var f)?f:null;
    static class Read {
        internal static readonly Func<Movement,Entity> Camera=AccessTools.PropertyGetter(typeof(Movement),"CameraEntity").CreateDelegate<Func<Movement,Entity>>();
        internal static readonly Func<Movement,Entity> Probe=AccessTools.PropertyGetter(typeof(Movement),"NaturalGravityProbe").CreateDelegate<Func<Movement,Entity>>();
        internal static readonly Func<Flight,Entity> Target=AccessTools.PropertyGetter(typeof(Flight),"Target").CreateDelegate<Func<Flight,Entity>>();
    }
    static Vector3 Forward(Keen.VRage.Core.WorldTransform transform) {
        V v=V.Transform(new V(0,0,-1),transform.Orientation);
        return new Vector3(v.X,v.Y,v.Z);
    }
    static void Update(Flight __instance){
        if(!Running)return;
        try{
            var vm=__instance.MovementHUDScreenViewModel;
            if(vm==null)return;
            var f=frames.GetValue(vm,_=>new Frame());
            lock(f){
                f.Visible=false;
                var probe=Read.Probe(vm);
                var camera=Read.Camera(vm);
                if(probe==null || camera==null || !probe.Data.TryGet<GravityEffectData>(out var effect))return;
                var g=effect.GravitySum;
                var basis=new Navigation(new Vector3(g.X,g.Y,g.Z));
                if(!basis.Valid)return;
                var cam=EntityTransformFunctions.GetWorldTransform(camera.Data);
                var target=Read.Target(__instance);
                var view=Forward(cam);
                var vehicle=target==null?cam:EntityTransformFunctions.GetWorldTransform(target.Data);
                f.VehiclePosition=vehicle.Position;
                var ship=Forward(vehicle);
                var a=basis.Bearing(ship);
                var b=basis.Bearing(view);
                if(double.IsFinite(a)) f.Ship=a;
                if(double.IsFinite(b)) f.View=b;
                f.Pitch=basis.Pitch(view);
                f.HasNorth=basis.HasNorth;
                f.Position=cam.Position;
                f.Basis=basis;
                f.Updated=Environment.TickCount64;
                f.Points=Options.Gps && f.Updated-gpsTime<1000?gps:Array.Empty<D>();
                f.Visible=true;
            }
        }catch(Exception e){Error("navigation",e);}
    }
}
}
