using System;
using UnityEngine;

namespace DropIt
{
    // Short mono foley made once on launch. No streamed content, no audio thread DSP.
    internal sealed class Foley
    {
        readonly AudioSource source;
        readonly AudioClip wood, china, felt, release, spring;
        readonly System.Random random=new System.Random(1982);
        public Foley(GameObject parent)
        {
            source=parent.AddComponent<AudioSource>();
            source.playOnAwake=false;
            source.spatialBlend=0;
            source.volume=.67f;
            wood=Make("Hinges",.33f,0);
            china=Make("Stoneware",.55f,1);
            felt=Make("Heavy stop",.42f,2);
            release=Make("Latch",.11f,3);
            spring=Make("Spring kick",.29f,4);
        }
        public void Clear() => source.Stop();
        public void ChargeFound() => source.PlayOneShot(release,.5f);
        public void ChargeArmed() => source.PlayOneShot(release,.31f);
        public void Drop() => source.PlayOneShot(release,.36f);
        public void Rebound() => source.PlayOneShot(spring,.73f);
        public void Hit(Fall.Impact i) => source.PlayOneShot(i.Floor<0?wood:i.Open?china:felt);

        static double Pulse(double t,double f,double decay)
            => t<0 ? 0 : Math.Sin(2*Math.PI*f*t)*Math.Exp(-decay*t);
        AudioClip Make(string name,float length,int kind)
        {
            const int hz=44100;
            var wave=new float[(int)(hz*length)];
            double last=0,slow=0;
            for(int i=0;i<wave.Length;i++)
            {
                double t=(double)i/hz;
                double n=random.NextDouble()*2-1;
                last+=(n-last)*.33;
                slow+=(last-slow)*.065;
                double v;
                if(kind==0)
                {
                    v=.5*Pulse(t,189,34)+.24*Pulse(t,331,38)+
                      .54*Pulse(t-.057,133,30)+.28*Pulse(t-.058,393,47)+
                      .35*Pulse(t-.098,270,33)+.45*last*Math.Exp(-24*t);
                }
                else if(kind==1)
                {
                    v=.65*Pulse(t,96,23)+.55*last*Math.Exp(-26*t)+.18*Pulse(t,1597,18)+
                      .14*Pulse(t,2580,27)+.12*Pulse(t,3706,33);
                    for(int j=0;j<7;j++)
                    {
                        double u=t-.012-j*j*.0063;
                        if(u>0)v+=.22/(1+.18*j)*(Pulse(u,711+((j*971)%2350),24+j)+
                                           .38*Pulse(u,2174+j*177,21)+1.2*last*Math.Exp(-50*u));
                    }
                }
                else if(kind==2)
                {
                    v=.86*Pulse(t,80-42*t,14)+.35*Pulse(t,136,18)+1.2*slow*Math.Exp(-18*t)
                      +.2*Pulse(t-.105,96,27);
                }
                else if(kind==4)
                    v=.46*Pulse(t,98,19)+.32*Pulse(t,770,34)+.18*last*Math.Exp(-43*t)
                      +.37*Math.Sin(2*Math.PI*(232*t-258*t*t))*Math.Exp(-14.2*t);
                else v=.35*Pulse(t,461,68)+.66*Pulse(t-.033,315,79)+.27*last*Math.Exp(-40*t);
                wave[i]=(float)(Math.Tanh(v)*Math.Min(1,t*2800)*Math.Min(1,(length-t)*170));
            }
            var clip=AudioClip.Create(name,wave.Length,1,hz,false);
            clip.SetData(wave,0);
            return clip;
        }
    }
}
