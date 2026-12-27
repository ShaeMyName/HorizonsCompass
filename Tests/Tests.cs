using System;
using System.Numerics;
using HorizonsCompass;
class Tests {
 static int n;
 static void Check(bool ok,string name){if(!ok)throw new Exception(name); n++;}
 static void Main(){
 var f=new Navigation(-Vector3.UnitZ);
 Check(f.Valid&&f.HasNorth,"equator");
 Check(!new Navigation(Vector3.Zero).Valid,"space");
 Check(!new Navigation(Vector3.UnitY).HasNorth,"pole");
 Check(double.IsNaN(f.Bearing(Vector3.UnitZ)),"vertical");
 Check(double.IsNaN(f.Bearing(Vector3.Zero)),"overhead GPS");
 Check(f.Pitch(Vector3.UnitZ)==90 && f.Pitch(-Vector3.UnitZ)==-90,"vertical pitch");
 Check(f.Pitch(Vector3.UnitY)==0,"level");
 Check(f.Bearing(Vector3.UnitY)==0 && f.Bearing(Vector3.UnitX)==90,"ship north, view east");
 Check(f.Pitch(new Vector3(1,0,-1))==-45,"down");
 Check(Navigation.Delta(1,359)==2 && Navigation.Delta(359,1)==-2,"seam");
 Check(Navigation.Whole(359.6)==0,"round");
 Check(Navigation.Signed(-2)=="-2°"&&Navigation.Signed(0)=="0°"&&Navigation.Signed(5)=="+5°","format");
 for(int i=0;i<360;i++){double a=i*Math.PI/180;Check(Navigation.Whole(f.Bearing(new Vector3((float)Math.Sin(a),(float)Math.Cos(a),0)))==i,"heading "+i);}
 Console.WriteLine(n+" navigation checks passed");
 }
}
