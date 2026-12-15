using System;

namespace DropIt
{
    // Five authored weak bays × three desk sockets. Variation is in actual
    // swept contacts, not in fake difficulty numbers or dressing.
    public readonly struct TowerLayout
    {
        public const int SeamCount=5, DeskCount=3, LayoutCount=SeamCount*DeskCount;
        public const double WeakWidth=.48, RegularResistance=26, WeakResistance=18;
        public readonly uint Seed;
        public readonly bool Procedural;
        public int Signature=>(int)(Seed%LayoutCount);
        public int SeamSlot=>Signature%SeamCount;
        public int DeskSlot=>Signature/SeamCount;
        public double SeamX=>SeamSlot switch {0=>-2.55,1=>-1.30,2=>0,3=>1.30,_=>2.55};
        public double DeskX=>Procedural?(DeskSlot-1)*.52:0;
        TowerLayout(uint seed) {Seed=seed;Procedural=true;}
        public static TowerLayout FromSeed(uint seed)=>new TowerLayout(seed);
        public bool TouchesDesk(double x)=>Math.Abs(x-DeskX)<Fall.Edge;
        public bool AtSeam(double x)=>Procedural&&Math.Abs(x-SeamX)<=WeakWidth;
    }

    // Sample all templates from a deterministic rotating start; this has a
    // hard bound and cannot hang if a seed hash collides. The exclusion of
    // the most recent seam guarantees a changed route on every new layout.
    public sealed class TowerDeck
    {
        readonly int[] recent={-1,-1,-1};
        int head, previousSeam=-1;
        uint state;
        public TowerDeck(uint entropy) { state=entropy; }
        public TowerLayout First(uint seed)
        {
            if(previousSeam!=-1)throw new InvalidOperationException("The deck already has a first layout.");
            return Remember(TowerLayout.FromSeed(seed));
        }
        public TowerLayout Next()
        {
            uint sample=unchecked(state+=0x9E3779B9u);
            sample=unchecked((sample^(sample>>16))*0x21f0aaadu);
            sample=unchecked((sample^(sample>>15))*0x735a2d97u);
            sample^=sample>>15;
            int first=(int)(sample%TowerLayout.LayoutCount);
            uint block=(sample%(uint.MaxValue/TowerLayout.LayoutCount))*TowerLayout.LayoutCount;
            for(int i=0;i<TowerLayout.LayoutCount;i++)
            {
                int candidate=(first+i)%TowerLayout.LayoutCount;
                if(candidate%TowerLayout.SeamCount==previousSeam || Array.IndexOf(recent,candidate)>=0)continue;
                return Remember(TowerLayout.FromSeed(block+(uint)candidate));
            }
            throw new InvalidOperationException("No valid tower template.");
        }
        TowerLayout Remember(TowerLayout layout)
        {
            recent[head]=layout.Signature;
            head=(head+1)%recent.Length;
            previousSeam=layout.SeamSlot;
            return layout;
        }
    }
}
