using System;
using System.Collections.Generic;
using System.Globalization;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Media;
using Avalonia.Threading;
using Keen.Game2.Client.UI.HUD.Character;
using Keen.Game2.Client.UI.HUD.Cockpit;

namespace HorizonsCompass {
internal sealed class Ribbon : Control {
    readonly bool cockpit;
    readonly DispatcherTimer clock=new DispatcherTimer{Interval=TimeSpan.FromMilliseconds(16)};
    readonly Dictionary<(string,int,IBrush),FormattedText> labels=new Dictionary<(string,int,IBrush),FormattedText>();
    static readonly string[] Ways={"N","NE","E","SE","S","SW","W","NW"};
    static readonly IBrush[] Ink={B("#22E5FF"),B("#A7DDFF"),B("#FFD35E"),B("#FF9940"),B("#69FFCE"),B("#FF91B6"),Brushes.White};
    static IBrush B(string value)=>new SolidColorBrush(Color.Parse(value));
    static readonly IBrush PanelInk=B("#F20B2036"), Back=B("#DC0A233D"), Highlight=B("#344CA1C4"), Muted=B("#BDD6E7");
    static readonly Pen Fine=new Pen(Muted,1.3), Major=new Pen(Brushes.White,2);
    static readonly Typeface Face=new Typeface(FontFamily.Default,FontStyle.Normal,FontWeight.SemiBold);
    static readonly IBrush Fade=new LinearGradientBrush{
        StartPoint=new RelativePoint(0,0.5,RelativeUnit.Relative),EndPoint=new RelativePoint(1,0.5,RelativeUnit.Relative),
        GradientStops=new GradientStops{
            new GradientStop(Color.Parse("#000C2139"),0),new GradientStop(Color.Parse("#DB0C2139"),0.21),
            new GradientStop(Color.Parse("#DB0C2139"),0.79),new GradientStop(Color.Parse("#000C2139"),1)}
    };
    static readonly Geometry Pointer=Geometry.Parse("M -9,0 L 9,0 L 0,13 Z");
    static readonly Geometry DoubleBadge=Geometry.Parse("M -86,0 L 86,0 95,9 95,26 86,35 -86,35 -95,26 -95,9 Z");
    static readonly Geometry SingleBadge=Geometry.Parse("M -39,0 L 39,0 48,9 48,26 39,35 -39,35 -48,26 -48,9 Z");
    static readonly Geometry Diamond=Geometry.Parse("M 0,0 L 6,7 0,14 -6,7 Z");
    static IBrush Accent=>Options.At(12)==0?Ink[Options.At(10)]:Options.At(12)==1?Ink[1]:Ink[6];
    static IBrush North=>Options.At(11)>0?Ink[Options.At(11)-1]:Options.At(12)==1?Ink[2]:Options.At(12)==2?Ink[1]:Accent;
    public Ribbon(bool ship){
        cockpit=ship;
        IsHitTestVisible=false;
        ZIndex=10000;
        clock.Tick+=(s,e)=>{
            if(!Plugin.Running)clock.Stop();
            var frame=DisplayFrame();
            bool visible=false;
            if(frame!=null)lock(frame)visible=IsFresh(frame);
            // Clear the last drawn frame once when the ribbon becomes hidden.
            if(visible || drawn)InvalidateVisual();
        };
        AttachedToVisualTree+=(s,e)=>clock.Start();
        DetachedFromVisualTree+=(s,e)=>{clock.Stop();labels.Clear();};
    }
    void Text(DrawingContext dc,string value,double x,double y,int size,IBrush ink,int align=0){
        var k=(value,size,ink);
        if(!labels.TryGetValue(k,out var t)){
            if(labels.Count>1100)labels.Clear();
            labels[k]=t=new FormattedText(value,CultureInfo.InvariantCulture,FlowDirection.LeftToRight,Face,size,ink);
        }
        dc.DrawText(t,new Point(x-t.Width*(align+1)/2,y-t.Height/2));
    }
    bool drawn;
    static bool IsFresh(Plugin.Frame f)=>f.Visible && Environment.TickCount64-f.Updated<750;
    Plugin.Frame DisplayFrame(){
        if(!Plugin.Running || !Options.On(0) || !Options.On(cockpit?3:2) || Options.At(9)==0)return null;
        var vm=cockpit?(DataContext as CockpitHUDScreenViewModel)?.MovementHUDScreenViewModel:
            (DataContext as CharacterHUDScreenViewModel)?.MovementHUDScreenViewModel;
        return Plugin.GetFrame(vm);
    }
    public override void Render(DrawingContext dc){
        drawn=false;
        if(!Plugin.Running || Bounds.Width<100 || Bounds.Height<100)return;
        try{
            double s=Math.Min(Bounds.Height/1080,Bounds.Width/1600);
            double mid=Bounds.Width/2;
            var f=DisplayFrame();
            if(f!=null){
                lock(f){
                    if(IsFresh(f)){
                        drawn=true;
                        double scale=s*(.70+.05*Options.At(6));
                        double top=Math.Max(2,Bounds.Height*Options.At(8)/100-16*scale);
                        using(dc.PushTransform(Matrix.CreateScale(scale,scale)*Matrix.CreateTranslation(mid,top)))
                        using(dc.PushOpacity(Options.At(9)*.1))
                            DrawStrip(dc,f,Math.Min((mid-12)/scale,490*(.70+.05*Options.At(7))));
                    }
                }
            }

        }catch(Exception e){Plugin.Error("render",e);}
    }
    void DrawStrip(DrawingContext dc,Plugin.Frame f,double half){
        if(cockpit){DrawCockpit(dc,f,half);return;}
        double heading=f.View;
        bool contrast=Options.At(12)==3;
        dc.FillRectangle(contrast?PanelInk:Fade,new Rect(-half,16,half*2,60));
        double px=half/65;
        if(f.HasNorth){
            int start=(int)Math.Floor(heading/3)*3;
            for(int i=start-66;i<=start+66;i+=3){
                double x=(i-heading)*px;
                if(Math.Abs(x)>=half)continue;
                int a=(i+360)%360;
                bool cardinal=a%45==0, major=a%15==0;
                using(dc.PushOpacity(Math.Clamp((half-Math.Abs(x))/(half*.22),0,1))){
                    dc.DrawLine(major?Major:Fine,new Point(x,74-(cardinal?17:major?13:7)),new Point(x,74));
                    if(major)Text(dc,cardinal?Ways[a/45]:a.ToString(),x,38,cardinal?30:21,a==0?North:Brushes.White);
                }
            }
            if(Options.Gps)foreach(var point in f.Points){
                double x=Navigation.Delta(f.Bearing(point,cockpit),heading)*px;
                if(!double.IsFinite(x)||Math.Abs(x)>half-10)continue;
                using(dc.PushTransform(Matrix.CreateTranslation(x,53)))
                    dc.DrawGeometry(Options.At(12)==2?Brushes.White:Ink[2],new Pen(PanelInk,1.5),Diamond);
            }
        }
        dc.DrawGeometry(Accent,null,Pointer);
        bool h=Options.On(4),p=Options.On(5),both=h&&p;
        if(!h&&!p)return;
        using(dc.PushTransform(Matrix.CreateTranslation(0,80))){
            dc.DrawGeometry(contrast?PanelInk:Back,null,both?DoubleBadge:SingleBadge);
            if(both)dc.FillRectangle(Accent,new Rect(-1,7,2,21));
            if(h)Text(dc,f.HasNorth?Navigation.Whole(f.View).ToString("D3")+"°":"—",both?-46:0,17,21,Brushes.White);
            if(p)Text(dc,Navigation.Signed(f.Pitch),both?46:0,17,21,Brushes.White);
        }
    }
    static readonly Geometry Gate=Geometry.Parse("M -45,95 L -45,32 -32,16 -15,16 M 15,16 L 32,16 45,32 45,95");
    static readonly Geometry Chevron=Geometry.Parse("M -15,1 L 15,1 0,21 Z");
    static readonly Geometry Stripes=Geometry.Parse("M 0,0 L 26,0 29,5 3,5 Z M 6,10 L 35,10 38,15 9,15 Z");
    static readonly Geometry Pin=Geometry.Parse("M 0,-9 L 9,0 0,9 -9,0 Z");
    static readonly Pen Edge=new Pen(B("#A589CDEB"),1.45);
    static readonly Pen Minor=new Pen(B("#C6B7D2E7"),1.15);
    static readonly Pen DarkOutline=new Pen(PanelInk,1.5);
    static readonly IBrush Housing=B("#E5092039"), Slot=B("#7A04172C");
    double previousHalf;
    Geometry shell;
    IBrush previousAccent;
    Pen luminous;
    void DrawCockpit(DrawingContext dc,Plugin.Frame f,double half){
        if(half<140)return;
        if(half!=previousHalf){
            shell=Geometry.Parse(FormattableString.Invariant($"M {-half},52 L {30-half},52 {65-half},16 {half-65},16 {half-30},52 {half},52 {half-26},101 {26-half},101 Z"));
            previousHalf=half;
        }
        var accent=Accent;
        if(previousAccent!=accent){luminous=new Pen(accent,2);previousAccent=accent;}
        bool contrast=Options.At(12)==3;
        var back=contrast?PanelInk:Housing;
        bool h=Options.On(4), p=Options.On(5), both=h&&p;
        if(h||p)using(dc.PushTransform(Matrix.CreateScale(1.14,1.14)*Matrix.CreateTranslation(0,101))){
            dc.DrawGeometry(PanelInk,Edge,both?DoubleBadge:SingleBadge);
            if(both)dc.FillRectangle(accent,new Rect(-1,7,2,21));
            if(h)Text(dc,f.HasNorth?Navigation.Whole(f.View).ToString("D3")+"°":"—",both?-46:0,17,23,Brushes.White);
            if(p)Text(dc,Navigation.Signed(f.Pitch),both?46:0,17,23,Brushes.White);
        }
        dc.DrawGeometry(back,Edge,shell);
        foreach(int side in new[]{-1,1}){
            using(dc.PushTransform(Matrix.CreateScale(-side,1)*Matrix.CreateTranslation(side*(half-10),64)))
                dc.DrawGeometry(accent,null,Stripes);
            dc.DrawLine(luminous,new Point(side*(half-65),16),new Point(side*(half-30),52));
            dc.DrawLine(luminous,new Point(side*(half-30),52),new Point(side*half,52));
        }
        dc.FillRectangle(Slot,new Rect(-44,19,88,76));
        dc.DrawGeometry(null,luminous,Gate);
        dc.DrawGeometry(accent,DarkOutline,Chevron);
        double span=half-74, px=span/51;
        if(!f.HasNorth)return;
        int center=(int)Math.Floor(f.Ship);
        for(int i=center-51;i<=center+51;i++){
            double x=(i-f.Ship)*px;
            if(Math.Abs(x)>span)continue;
            int a=(i+360)%360;
            bool major=a%15==0, cardinal=a%45==0;
            double fade=Math.Clamp((span-Math.Abs(x))/(px*5),0,1);
            using(dc.PushOpacity(fade)){
                int len=major?26:a%5==0?16:8;
                dc.DrawLine(major?Major:a%5==0?Fine:Minor,new Point(x,90-len),new Point(x,90));
                if(major)Text(dc,cardinal?Ways[a/45]:a.ToString(),x,44,cardinal?34:24,a==0?North:Brushes.White);
            }
        }
        dc.FillRectangle(accent,new Rect(-1.5,65,3,28));
        if(Options.Gps)foreach(var point in f.Points){
            double x=Navigation.Delta(f.Bearing(point,cockpit),f.Ship)*px;
            if(!double.IsFinite(x)||Math.Abs(x)>span)continue;
            using(dc.PushTransform(Matrix.CreateTranslation(x,16))){
                dc.DrawGeometry(Options.At(12)==2?Brushes.White:Ink[2],DarkOutline,Pin);
                dc.FillRectangle(PanelInk,new Rect(-2,-2,4,4));
            }
        }
    }
}
}
