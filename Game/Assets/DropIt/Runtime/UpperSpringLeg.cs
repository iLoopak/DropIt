using System;

namespace DropIt
{
    // One choice, after the actual 126m contact. Stock, 90m and 126m
    // courses never have these floor changes or instantiate an attempt.
    internal static class UpperSpringLeg
    {
        internal const int Entry=UpperTransferLeg.Stop,Fork=24,Shelf=25,Rail=27,Stop=28;
        internal const double Window=2.65,LoadTime=.78,Short=.40,Full=.88;
        internal static double SweepY=>Fall.SlabY(Entry)-.30;
        internal const int Central=1<<2;
        internal static void Author(FloorModule[] floors,double centre,int mirror)
        {
            // Fixed shell, fixtures and vertical energy. Only the available
            // swept seams and their resistance change in this fenced mode.
            floors[Entry]=UpperTransferLeg.Brace(floors[Entry],44,UpperTransferLeg.Outboard,centre);
            floors[Fork]=UpperTransferLeg.Brace(floors[Fork],36,UpperTransferLeg.Outboard|Central,centre);
            floors[Shelf]=Dense(floors[Shelf],24,centre+mirror*.12);
            floors[Rail]=Dense(floors[Rail],18,centre-mirror*.16);
            floors[Stop]=UpperTransferLeg.Brace(floors[Stop],44,0,0);
        }
        static FloorModule Dense(FloorModule f,double weak,double x)=>new(f.Shell,f.Role,FloorMaterial.Braced,
            f.Fixture,f.FixtureX,f.FixtureResistance,36,weak,Central,-1,f.Section,f.Style,x);

        internal enum Power { None, Short, Full }
        internal sealed class Attempt
        {
            bool held,drawing;
            double elapsed,load;
            internal bool Granted {get; private set;}
            internal Power Spent {get; private set;}
            internal double CueTime {get; private set;}=-1;
            internal double CueX {get; private set;}
            internal double TriggerAge {get; private set;}=-1;
            internal bool Available=>Granted&&Spent==Power.None&&elapsed<Window-1e-10;
            internal bool Loading=>Available&&drawing;
            internal bool Loaded=>Loading&&load+1e-10>=LoadTime;
            internal double Remaining=>Available?Math.Max(0,Window-elapsed):0;
            internal double Ratio=>Loading?Math.Min(1,load/LoadTime):0;
            internal void Open(double time,double x)
            {if(!Granted){Granted=true;CueTime=time;CueX=x;}}
            internal void Freeze()
            {
                // A window can pause on focus loss; neither releasing E
                // outside it nor returning with a held E launches anything.
                held=true;drawing=false;load=0;
            }
            internal Power Sample(double dt,bool key)
            {
                bool down=key&&!held,up=held&&!key;held=key;
                if(!Available)return Power.None;
                if(up&&drawing)
                {
                    bool full=Loaded;
                    drawing=false;load=0;
                    return full?Power.Full:Power.Short;
                }
                if(down){drawing=true;load=0;}
                if(drawing&&key)load=Math.Min(LoadTime,load+dt);
                elapsed=Math.Min(Window,elapsed+dt);
                if(!Available){drawing=false;load=0;} // held past the limit: coast, never an auto launch
                return Power.None;
            }
            internal void Resolve(Power power,bool moved)
            {
                if(!Available||power==Power.None)return;
                if(moved){Spent=power;TriggerAge=elapsed;}
                else elapsed=Window;
            }
            internal void Reset()
            {
                held=drawing=Granted=false;Spent=Power.None;elapsed=load=CueX=0;CueTime=TriggerAge=-1;
            }
        }
    }

    // Display projection: readiness is saturated until release or expiry.
    // Labeling a motor impulse never claims the later structural result.
    internal readonly struct UpperSpringCard
    {
        internal enum Stage { None, Choice, Loading, Loaded, Full, Short, Coast }
        internal readonly Stage Current;
        internal readonly double Load,Time;
        internal bool Visible=>Current!=Stage.None;
        internal bool Active=>Current is Stage.Choice or Stage.Loading or Stage.Loaded;
        internal string Title=>Current switch
        {
            Stage.Choice=>"SERVISNÍ PŘESKOK",
            Stage.Loading=>"NATAHUJI PRUŽINU",
            Stage.Loaded=>"NABITO! PUSŤ E",
            Stage.Full=>"PRUŽINA UVOLNĚNA",
            Stage.Short=>"PUŠTĚNO PŘÍLIŠ BRZY",
            Stage.Coast=>"VOLNÝ PÁD",
            _=>null
        };
        internal string Instruction=>Current switch
        {
            Stage.Choice=>"Drž E do NABITO, pak pusť; nebo jen padni.",
            Stage.Loading=>"Ještě drž E. Pusť ho až po NABITO.",
            Stage.Loaded=>"Pusť E pro přeskok do užší šachty.",
            Stage.Full=>"Přeskok do servisní šachty.",
            Stage.Short=>"Slabý přeskok míří mezi spáry.",
            Stage.Coast=>"Bez přeskoku pokračuješ širší šachtou.",
            _=>null
        };
        internal const string Choices="Volný: 156 m  |  Nabitý: 174 m  |  Krátký: 150 m";
        UpperSpringCard(Stage current,double load,double time){Current=current;Load=load;Time=time;}
        internal static UpperSpringCard Read(UpperMilestoneRoutes.Session run)
        {
            var a=run?.Spring;
            if(a?.Granted!=true||run.Body.State!=Fall.Phase.Falling)return default;
            var stage=a.Available?a.Loaded?Stage.Loaded:a.Loading?Stage.Loading:Stage.Choice:
                a.Spent==UpperSpringLeg.Power.Full?Stage.Full:a.Spent==UpperSpringLeg.Power.Short?Stage.Short:Stage.Coast;
            return new UpperSpringCard(stage,a.Ratio,a.Remaining/UpperSpringLeg.Window);
        }
    }
}
