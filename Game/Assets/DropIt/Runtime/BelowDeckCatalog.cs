using System;
using System.Collections.Generic;

namespace DropIt
{
    // Art-only cookbook. No RoomShell registration, physics plan, unlock or reward.
    public static partial class BelowDeckCatalog
    {
        public readonly struct Point
        {
            public readonly float X,Y,Z;
            public Point(float x,float y,float z){X=x;Y=y;Z=z;}
            public Point Mirrored()=>new Point(-X,Y,Z);
        }
        public readonly struct Module
        {
            public readonly string Name;
            public readonly Point Min,Max;
            public readonly int Tris;
            public readonly IReadOnlyList<string> Paints;
            internal Module(string name,Point min,Point max,int tris,string[] paints)
            {Name=name;Min=min;Max=max;Tris=tris;Paints=Array.AsReadOnly(paints);}
        }
        public readonly struct Swatch
        {
            public readonly string Name,Hex;
            public readonly float Metallic,Smoothness;
            internal Swatch(string n,string h,float m,float s){Name=n;Hex=h;Metallic=m;Smoothness=s;}
        }
        internal readonly struct Mount
        {
            public readonly string Id,Mesh,Role;
            public readonly Point Pose;
            public Mount(string id,string mesh,string role,Point pose){Id=id;Mesh=mesh;Role=role;Pose=pose;}
            public Mount Mirrored()=>new Mount(Id,Mesh,Role,Pose.Mirrored());
        }
        internal sealed class Template
        {
            public readonly string Name,Label;
            public readonly Mount[] Slots;
            public readonly Mount Fixture;
            public readonly Point? Rare;
            public Template(string name,string label,Mount[] slots,Mount fixture,Point? rare)
            {Name=name;Label=label;Slots=slots;Fixture=fixture;Rare=rare;}
        }
        internal sealed class Card
        {
            public readonly bool Archive,Mirror;
            public readonly string Name,Label;
            public readonly Mount[] Mounts;
            public Card(bool archive,bool mirror,Template template,Mount[] slots)
            {Archive=archive;Mirror=mirror;Name=template.Name;Label=template.Label;Mounts=slots;}
        }
        public static IReadOnlyList<Module> Modules {get;}
        public static IReadOnlyList<Swatch> Paint {get;}
        static BelowDeckCatalog()
        {
            Modules=Array.AsReadOnly(ModuleData);
            Paint=Array.AsReadOnly(PaintData);
        }
        internal static int RareRank(uint seed,int count)
        {
            return count<=0||Hash(seed^0xb4a710c3u)%16!=0?-1:(int)(Hash(seed^0x40b4040bu)%(uint)count);
        }
        static uint Hash(uint x)
        {
            unchecked{x=(x^(x>>16))*0x7feb352du;x=(x^(x>>15))*0x846ca68bu;return x^(x>>16);}
        }
        static uint NameSum(string s)
        {
            uint sum=0;
            for(int i=0;i<s.Length;i++)sum+=unchecked((uint)((i+89)*s[i]));
            return sum;
        }
        static Template Pick(Template[] row,uint seed,uint salt,int ordinal)
        {
            var copy=(Template[])row.Clone();
            Array.Sort(copy,(a,b)=>{
                int stable=Hash(seed^salt^NameSum(a.Name)).CompareTo(Hash(seed^salt^NameSum(b.Name)));
                return stable==0?string.CompareOrdinal(a.Name,b.Name):stable;
            });
            return copy[ordinal%copy.Length];
        }
        internal static Card Compose(uint seed,bool archive,int ordinal,int archiveCount,
            bool showFixture=false,float? trueSeamX=null)
        {
            if(ordinal<0||(archive&&ordinal>=archiveCount))throw new ArgumentOutOfRangeException(nameof(ordinal));
            if(trueSeamX.HasValue&&(!float.IsFinite(trueSeamX.Value)||Math.Abs(trueSeamX.Value)>3))
                throw new ArgumentOutOfRangeException(nameof(trueSeamX));
            uint salt=archive?0xa2cc4c15u:0x5bb1a11du;
            var tier=Pick(archive?Archive:Garage,seed,salt,ordinal);
            bool mirror=(Hash(seed^salt^unchecked((uint)(ordinal+1)*0xf13671b3u))&1u)!=0;
            var list=new List<Mount>(10){new Mount("shell",archive?"UG_ArchiveShell":"UG_GarageShell","architecture",default)};
            void Add(Mount item)=>list.Add(mirror?item.Mirrored():item);
            foreach(var item in tier.Slots)Add(item);
            if(showFixture&&tier.Fixture.Mesh!=null)Add(tier.Fixture);
            if(archive&&ordinal==RareRank(seed,archiveCount)&&tier.Rare.HasValue)
                Add(new Mount("joke","UG_Rare404","rareAmbient",tier.Rare.Value));
            // Same physical-input contract as the source grammar. The showroom
            // injects an explicitly labelled demo cue, never tells the game it is a slab.
            if(trueSeamX.HasValue)list.Add(new Mount("slabSeam","UG_WeakSeam","trueSeamCue",new Point(trueSeamX.Value,0,-1.374f)));
            return new Card(archive,mirror,tier,list.ToArray());
        }
    }
}
