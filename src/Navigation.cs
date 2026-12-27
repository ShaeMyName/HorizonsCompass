using System;
using System.Numerics;

namespace HorizonsCompass {
internal readonly struct Navigation {
    // Project the universe's +Y axis onto the local horizon.
    readonly Vector3 up, north, east;
    public readonly bool Valid, HasNorth;
    public Navigation(Vector3 gravity) {
        Valid = float.IsFinite(gravity.LengthSquared()) && gravity.LengthSquared() > 1e-8f;
        up = Valid ? -Vector3.Normalize(gravity) : Vector3.UnitY;
        var e = Vector3.Cross(Vector3.UnitY, up);
        HasNorth = Valid && e.LengthSquared() > 1e-8f;
        east = HasNorth ? Vector3.Normalize(e) : default;
        north = Vector3.Cross(up,east);
    }
    public static double Wrap(double angle) => (angle%360+360)%360;
    public static double Delta(double to,double from) => Wrap(to-from+180)-180;
    public static int Whole(double degrees) => (int)Wrap(Math.Round(degrees,MidpointRounding.AwayFromZero));
    public double Bearing(Vector3 v) {
        double x=Vector3.Dot(v,east), y=Vector3.Dot(v,north);
        return !HasNorth || x*x+y*y < 1e-8*v.LengthSquared() || x*x+y*y==0
            ? double.NaN : Wrap(Math.Atan2(x,y)*180/Math.PI);
    }
    public int Pitch(Vector3 view) => (int)Math.Round(Math.Asin(Math.Clamp(Vector3.Dot(Vector3.Normalize(view),up),-1f,1f))*180/Math.PI,MidpointRounding.AwayFromZero);
    public static string Signed(int pitch) => pitch.ToString("+0;-0;0",System.Globalization.CultureInfo.InvariantCulture)+"°";
}
}
