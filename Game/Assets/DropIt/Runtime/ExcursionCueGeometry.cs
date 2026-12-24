using System;
using System.Collections.Generic;
using UnityEngine;

namespace DropIt
{
    internal static class ExcursionCueGeometry
    {
        internal enum Mark { Portal, Destination, Slipstream, SlopeContact, RoofContact, MomentumLock, SpringContact, TurnoutHop }
        internal readonly struct Stroke
        {
            internal readonly Mark Kind;
            internal readonly bool Hot,Dark;
            internal readonly float Width;
            internal readonly Vector3 A,B;
            internal Stroke(Mark kind,bool hot,float width,Vector3 a,Vector3 b,bool dark=false){Kind=kind;Hot=hot;Dark=dark;Width=width;A=a;B=b;}
        }
        static Vector3 V(double x,double y,double z)=>new((float)x,(float)y,(float)z);
        static double Clamp(double x)=>Math.Max(0,Math.Min(1,x));
        internal static void Read(Fall f,double rest,bool quiet,List<Stroke> outLines)
        {
            outLines.Clear();if(!f.ExcursionFitted)return;
            var c=f.Excursion;var flight=f.OutsideFlight;
            void Line(Mark kind,bool hot,float width,Vector3 a,Vector3 b)
            {
                // Dark enamel outline on the facade signs/roof brackets:
                // cream on cream is not readable from a city-scale vista.
                if(kind is Mark.Portal or Mark.Destination)
                    outLines.Add(new Stroke(kind,hot,width+.085f,V(a.x,a.y,a.z+.027),V(b.x,b.y,b.z+.027),true));
                outLines.Add(new Stroke(kind,hot,width,a,b));
            }
            void Arrow(int side,double x,double y,double z,float width,double scale,bool hot)
            {
                Line(Mark.Portal,hot,width,V(x-side*scale*.50,y+scale*.38,z),V(x+side*scale*.26,y,z));
                Line(Mark.Portal,hot,width,V(x+side*scale*.26,y,z),V(x-side*scale*.50,y-scale*.38,z));
            }
            if(flight==null)
            {
                var reading=ExcursionPilot.Read(f,rest);
                if(reading.Phase!=ExcursionPilot.Stage.Approach&&reading.Phase!=ExcursionPilot.Stage.Choose)return;
                if(c.Door-f.SurveyRank>1)return;
                // Two actual facade openings, not free-floating predicted route.
                foreach(int dir in new[]{-1,1})
                {
                    bool hot=f.CanExcursion(dir);double y=c.DoorY+3.26,z=-2.98;
                    double pulse=hot&&!quiet?.94+.14*Math.Sin((1-reading.Remaining)*Math.PI*2):1;
                    Arrow(dir,dir*5.25,y,z,hot?.14f:.08f,.99*pulse,hot);
                    Arrow(dir,dir*5.98,y,z,hot?.13f:.07f,.80*pulse,hot);
                    // Border on the port itself, leaving the hole empty.
                    Line(Mark.Portal,hot,.065f,V(dir*5.89,y+1.05,z),V(dir*5.89,y+1.72,z));
                    Line(Mark.Portal,hot,.065f,V(dir*5.89,y-1.05,z),V(dir*5.89,y-1.72,z));
                }
                return;
            }
            double age=f.Time-flight.Start,shift=f.ExcursionGap>0?-flight.Offset:0;
            if(f.InExcursion)
            {
                if(!quiet&&age<.34)
                {
                    // The departure marks are fixed to the real aperture.
                    double u=Clamp(age/.34),y=c.DoorY+3.26,z=-2.98;
                    for(int i=-1;i<=1;i++)
                        Arrow(flight.Direction,flight.Direction*(5.75+u*(1.9+Math.Abs(i)*.45)),y+i*.55,z,(float)(.15*(1-u)+.035),1.0+.45*u,true);
                }
                var v=flight.At(age);
                // The destination is physically the selected receiver roof; the
                // two trim alternatives mark the actual possible contact X.
                double bx=flight.Offset+shift,by=flight.EndY,zFront=-2.98;
                double target=bx+flight.LocalArrival;
                // Large painterly frame at city scale, not a homing path.
                for(int sign=-1;sign<=1;sign+=2)
                {
                    double x=bx+sign*5.75;
                    Line(Mark.Destination,true,.20f,V(x,by+.35,zFront),V(x,by+3.0,zFront));
                    Line(Mark.Destination,true,.20f,V(x,by+.35,zFront),V(x-sign*2.15,by+.35,zFront));
                }
                if(f.CanExcursion(-1)||f.CanExcursion(1))
                {
                    for(int side=-1;side<=1;side+=2)
                    {
                        // The west alternative is the physical lip-to-far-lane
                        // witness, not the east trim formula. Right is ordinary.
                        double lane=flight.Direction<0?(side<0?flight.TurnoutLandingX:ExcursionCourse.RoofLane):ExcursionPilot.TrimX(flight,side);
                        double x=bx+lane;
                        bool seam=flight.Course.Tower[flight.Rank].AtSeam(x-bx);
                        Line(Mark.Destination,seam,.105f,V(x-.48,by+2.36,zFront-.08),V(x,by+.84,zFront-.08));
                        Line(Mark.Destination,seam,.105f,V(x,by+.84,zFront-.08),V(x+.48,by+2.36,zFront-.08));
                    }
                }
                else
                {
                    Line(Mark.Destination,true,.13f,V(target-.64,by+2.65,zFront-.08),V(target,by+.72,zFront-.08));
                    Line(Mark.Destination,true,.13f,V(target,by+.72,zFront-.08),V(target+.64,by+2.65,zFront-.08));
                }
                // A fixed enamel signal is bolted to the front curb of the
                // actual deflection lip. Cream means the optional switch is
                // available, amber means it has been selected; no waypoint
                // appears after the cabinet has left that exact lip. This is
                // a graphic mark outside the swept rail, not a collider.
                bool lipArmed=flight.TurnoutSelected&&age<flight.TurnoutLipAge;
                if(f.CanExcursionTurnout||lipArmed)
                {
                    double x=flight.TurnoutLipX,y=c.RampY(x),z=-2.53;
                    Line(Mark.Destination,lipArmed,.14f,V(x+.62,y+.05,z),V(x+.62,y+1.88,z));
                    Line(Mark.Destination,lipArmed,.16f,V(x+1.07,y+1.62,z),V(x,y+1.62,z));
                    Line(Mark.Destination,lipArmed,.16f,V(x+.52,y+2.03,z),V(x,y+1.62,z));
                    Line(Mark.Destination,lipArmed,.16f,V(x+.52,y+1.21,z),V(x,y+1.62,z));
                }
                if(quiet)return;
                bool sliding=flight.Direction<0&&age>=flight.AirSeconds&&!flight.TurnoutAirborne(age);
                // Show only elapsed positions. The speed-dependent length
                // scales with real velocity, never teleports or forecasts.
                if(Math.Abs(v.X)>ExcursionCourse.WallClear+.7&&(!sliding||age-flight.AirSeconds>.13))
                {
                    double horizon=.08+.15*Clamp(ExcursionPilot.Speed(v)/38);
                    double start=Math.Max(sliding?flight.AirSeconds:0,age-horizon);
                    var a=flight.At(start);var b=flight.At(Math.Max(start,age-.025));
                    for(int i=0;i<3;i++)
                    {
                        double h=sliding?.32+i*.32:.45+i*.67,z=sliding?-1.35:-1.55-i*.12;
                        Line(Mark.Slipstream,i==1,.06f+(float)(.07*Clamp(ExcursionPilot.Speed(v)/35)),V(a.X,a.Y+h,z),V(b.X,b.Y+h,z));
                    }
                }
                if(flight.MomentumLocked)
                {
                    double t=age-flight.MomentumAt;
                    if(t>=0&&t<.39)
                    {
                        // A short mechanical ink clasp around the actual
                        // moving chassis. Triggered by the accepted witness,
                        // not prediction of a roof break or invented force.
                        double u=Clamp(t/.39),y=v.Y+Fall.BodyHalfHeight,q=flight.MomentumQuality;
                        for(int side=-1;side<=1;side+=2)
                        {
                            double x=v.X+side*(1.15+.28*u),dy=.56+.25*q;
                            Line(Mark.MomentumLock,true,(float)(.15*(1-u)+.04),V(x,y-dy,-1.7),V(x+side*.41,y,-1.7));
                            Line(Mark.MomentumLock,true,(float)(.15*(1-u)+.04),V(x+side*.41,y,-1.7),V(x,y+dy,-1.7));
                        }
                    }
                }
                // Only an accepted turnout that has reached the real take-off
                // point creates this brief contact accent. It remains at the
                // lip (not a predicted trajectory or an invented roof impact).
                double hopAge=age-flight.TurnoutLipAge;
                if(flight.TurnoutAirborne(age)&&hopAge>=0&&hopAge<.32)
                {
                    double u=Clamp(hopAge/.32),x=flight.TurnoutLipX,y=c.RampY(x);
                    for(int i=0;i<5;i++)
                    {
                        double dx=(i-2)*.34,dy=.73+Math.Abs(i-2)*.11;
                        Line(Mark.TurnoutHop,i%2==0,(float)(.11*(1-u)+.035),V(x+dx*(.4+u),y+.08,-1.62),V(x+dx*(.9+u*1.6),y+dy*(.7+u),-1.62));
                    }
                }
                double touch=age-flight.AirSeconds;
                if(flight.Direction<0&&touch>=0&&touch<.42)
                {
                    double u=Clamp(touch/.42),x=flight.TouchX,y=c.RampY(x);
                    for(int i=0;i<7;i++)
                    {
                        double dx=(i-3)*.52,dy=.72+Math.Abs(i-3)*.11;
                        Line(Mark.SlopeContact,i%2==0,(float)(.105*(1-u)+.025),V(x+dx*(.4+u),y+.15,-1.62),V(x+dx*(.65+u*1.8),y+dy*(.7+u),-1.62));
                    }
                }
                return;
            }
            if(quiet)return;
            if(f.MomentumReserveUsed&&f.MomentumReserveContact<f.Count)
            {
                var spring=f.Events[f.MomentumReserveContact];double t=f.Time+rest-spring.Time;
                if(t>=0&&t<.42&&!spring.IsFixture)
                {
                    // Draw only at the real resisting slab that discharged
                    // the physical spring; normal/reduced modes share solver.
                    double u=Clamp(t/.42),y=f.Stack.BedY(spring.Storey)+.18;
                    for(int i=0;i<8;i++)
                    {
                        double dx=(i-3.5)*.49;
                        Line(Mark.SpringContact,spring.Open,(float)(.14*(1-u)+.035),V(spring.X+dx*.38,y,-2.36),V(spring.X+dx*(.8+u),y+(.71+u)*(.55+Math.Abs(dx)*.32),-2.36));
                    }
                    return;
                }
            }
            if(!ExcursionPilot.Arrival(f,rest,out var hit,out double elapsed)||elapsed>=.58)return;
            // Impact is a real roof Contact; anchor the burst to that point
            // in the REBASED receiving building, not to the moving camera.
            double u2=Clamp(elapsed/.58),radius=.38+(1.35+Math.Min(1,hit.Speed/16)*.8)*u2;
            double roof=flight.EndY+.16,xHit=hit.X;
            for(int i=0;i<12;i++)
            {
                double a=i*Math.PI/6,b=(i+1)*Math.PI/6;
                Line(Mark.RoofContact,hit.Open,(float)(.16*(1-u2)+.025),V(xHit+radius*Math.Cos(a),roof,1.1*radius*Math.Sin(a)),V(xHit+radius*Math.Cos(b),roof,1.1*radius*Math.Sin(b)));
            }
            for(int i=0;i<7;i++)
            {
                double dx=(i-3)*.58;
                Line(Mark.RoofContact,i%2==0,(float)(.12*(1-u2)+.025),V(xHit+dx*.42,roof+.05,-2.36),V(xHit+dx*(.72+u2*.60),roof+(.8+u2)*(.72+Math.Abs(dx)*.24),-2.36));
            }
        }
    }
}
