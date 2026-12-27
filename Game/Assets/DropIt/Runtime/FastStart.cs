using System;

namespace DropIt
{
    // Private pacing pilot. Authorizes a clock transformation, not a bypass,
    // a paid event or a replacement for the tower/physics trace.
    internal static class FastStartEntry
    {
        public static bool Allows(bool pilot,bool proofMode,bool otherProof,bool ordinaryMixed,bool excluded,bool forkLesson=false)
            =>pilot!=proofMode && !otherProof && ordinaryMixed && !excluded && !forkLesson;
    }

    internal sealed class FastStart : Fall.IEarlyClock
    {
        internal const int Required=2, Maximum=4, Minimum=2;
        internal const double Factor=2, MaxFastFrame=1d/15;
        readonly struct Key : IEquatable<Key>
        {
            readonly TowerStack layout;
            readonly long aim;
            readonly bool hitPause;
            readonly int version;
            public Key(Fall sim)
            {
                layout=sim.Stack; aim=Bits(sim.AimX);
                version=UpperTower.Revision; hitPause=sim.HitPause;
            }
            // Exact instance rejects even regenerating the same seed from
            // different available scene modules. No stale recipe/profile token.
            public bool Equals(Key other)=>layout!=null&&ReferenceEquals(layout,other.layout)&&
                aim==other.aim&&hitPause==other.hitPause&&version==other.version;
        }

        Key last,live;
        Fall.Impact[] captured;
        int trained,trainedSlabs;
        bool inFlight, proofCandidate, used, active;
        int through, compared;
        internal int FastSlabs {get; private set;}
        internal double ExitAt {get; private set;}
        internal double ClearDistance {get; private set;}
        internal bool Active=>active;
        internal bool Used=>used;
        internal const string AwaitFirst="Stejný pád dvakrát";
        internal const string AwaitSecond="Ještě jednou stejně";

        internal static long Bits(double n)=>BitConverter.DoubleToInt64Bits(n);
        internal static bool Same(Fall.Impact a,Fall.Impact b)=>a.Floor==b.Floor&&a.Storey==b.Storey&&
            a.Open==b.Open&&a.Bypassed==b.Bypassed&&a.Boosted==b.Boosted&&Bits(a.X)==Bits(b.X)&&
            Bits(a.Time)==Bits(b.Time)&&Bits(a.Speed)==Bits(b.Speed)&&Bits(a.Energy)==Bits(b.Energy)&&
            Bits(a.NominalResistance)==Bits(b.NominalResistance)&&Bits(a.Resistance)==Bits(b.Resistance);
        static bool CleanMode(Fall s)=>s!=null&&UpperTower.IsMixed(s.Stack)&&!s.Stack.Fork.Enabled&&!s.DeveloperMass&&
            s.Board==Fall.BoardPlacement.Off&&!s.Bounced&&s.SideLoan==Fall.SideLoanPhase.Off&&
            s.Charge!=Fall.ChargePhase.Ready&&s.Charge!=Fall.ChargePhase.Armed&&s.Charge!=Fall.ChargePhase.Spent&&
            double.IsFinite(s.AimX)&&Bits(s.AimX)==Bits(s.X);
        internal static bool ClearCourse(Fall s)
        {
            if(!CleanMode(s))return false;
            for(int i=0;i<s.PickupCount;i++)
                if(s.PickupAt(i).LinesUp(s.AimX))return false; // no active stock input anywhere on this lane
            return true;
        }
        internal int Progress(Fall s)=>ClearCourse(s)&&new Key(s).Equals(last)?trained:0;
        internal int Ready(Fall s)=>Progress(s)>=Required?trainedSlabs:0;

        internal bool Begin(Fall s,bool requested)
        {
            Cancel();
            used=false; FastSlabs=compared=through=0; ExitAt=0; ClearDistance=0;
            if(s==null||s.State!=Fall.Phase.Falling||s.Bottom!=Fall.Start||s.Time!=0||s.Count!=0||s.OpenedCount!=0||
               !ClearCourse(s))return false;
            live=new Key(s);inFlight=true;
            through=requested?Ready(s):0;
            used=active=through>=Minimum;
            proofCandidate=!requested;
            return active;
        }
        internal void Cancel()
        {
            active=proofCandidate=inFlight=false;
        }
        internal void Input()
        {
            // No input queue/consumption. Caller normally dispatches the same
            // event after this, but neither a cancelled nor a powered course
            // can certify a second natural play.
            active=false;proofCandidate=false;
        }
        internal void Invalidate()
        {
            Cancel();captured=null;trained=trainedSlabs=0;last=default;
        }
        double Fall.IEarlyClock.RateAtFrameStart(Fall s,double wall)=>CanTick(s,wall)?Factor:1;
        bool Fall.IEarlyClock.ContinueAfterStep(Fall s)=>AfterStep(s);
        void Fall.IEarlyClock.InvalidElapsed()=>Input();
        internal bool CanTick(Fall s,double wall)
        {
            if(!active)return false;
            if(!double.IsFinite(wall)||wall>MaxFastFrame||!ClearCourse(s)||!new Key(s).Equals(live))
                Input();
            return active;
        }
        internal bool AfterStep(Fall s)
        {
            if(!active)return false;
            // Each already-proven collision remains an actual event, compared
            // bit for bit before another fixed step may accelerate.
            while(compared<s.Count)
            {
                var h=s.Events[compared];
                if(compared>=captured.Length||!Same(captured[compared],h)||
                   h.Bypassed||h.Boosted||!h.Open||h.Storey>=through)
                {
                    // A geometry/trace mismatch revokes the old mastery.
                    // Fading the current replay alone would re-try unsafe
                    // acceleration automatically the next time it is asked.
                    Invalidate();return false;
                }
                compared++;
                if(!h.IsFixture)FastSlabs++;
            }
            if(FastSlabs>=through)
            {
                active=false;
                ExitAt=s.Time;
                ClearDistance=s.Bottom-s.NextSurface;
            }
            else if(s.State!=Fall.Phase.Falling||!ClearCourse(s))Invalidate();
            return active;
        }

        internal bool Finish(Fall s)
        {
            if(!inFlight)return false;
            bool valid=proofCandidate&&!used&&ClearCourse(s)&&new Key(s).Equals(live)&&
                s.State==Fall.Phase.Stopped&&s.Count>0&&s.StopFloor>=Minimum&&
                s.StopFloor<=s.LowestAuthoredFloor;
            Cancel();
            if(!valid)return false;
            var end=s.Events[s.Count-1];
            if(end.Open||end.Storey!=s.StopFloor||
               Bits(s.Bottom)!=Bits(Fall.SlabY(end.Storey)+(end.IsFixture?Fall.Desk:0)))return false;
            // Trust only a contiguous run of otherwise unchanged authentic
            // breaks. The terminal/end is part of the proof but never of the prefix.
            int order=0;
            for(int i=0;i<s.Count;i++)
            {
                var e=s.Events[i];
                if(e.Bypassed||e.Boosted||Bits(e.X)!=Bits(s.AimX)||!double.IsFinite(e.Time)||
                   !double.IsFinite(e.Speed)||e.Speed<0||e.Speed>Fall.Limit+1e-10||
                   e.Storey!=order||e.Open!=(i<s.Count-1))return false;
                if(e.Open&&!e.IsFixture)
                {
                    if(e.Floor!=order||!s.IsOpen(order))return false;
                    order++;
                }
            }
            if(order!=s.OpenedCount||order<Minimum||order>s.LowestAuthoredFloor)return false;
            bool same=live.Equals(last)&&captured?.Length==s.Count;
            if(same)
                for(int i=0;i<s.Count;i++)
                    if(!Same(captured[i],s.Events[i])){same=false;break;}
            if(!same)
            {
                captured=new Fall.Impact[s.Count];
                Array.Copy(s.Events,captured,s.Count);
                last=live;trained=1;trainedSlabs=Math.Min(Maximum,order);
            }
            else trained=Math.Min(Required,trained+1);
            return true;
        }
    }
}
