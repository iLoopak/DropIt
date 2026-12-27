using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;

namespace DropIt
{
    internal enum StrataShape { Bolts, Counterweight, Coupling, Roots, Arch, Wedge, Fossil, Switch, Basalt, Crown }

    // Actual arresting structures. Each replaces one otherwise bare
    // plaster bay; it does not change the seed's stock rooms or path to Core.
    internal sealed class StrataMap
    {
        internal const int Zones=10,AllBits=(1<<(3*Zones))-1;
        internal const double Half=.115;
        internal readonly struct Gate
        {
            internal readonly int Rank,Id;
            internal readonly double Left,Centre,Right;
            internal readonly StrataShape Shape;
            internal Gate(int rank,int id,double l,double c,double r)
            {Rank=rank;Id=id;Left=l;Centre=c;Right=r;Shape=(StrataShape)id;}
            internal double Aim(int pin)=>pin==0?Left:pin==1?Centre:Right;
            // Where the bracket actually meets the lower left edge, central
            // drum coupling or lower right edge of a one-metre half-width body.
            internal double PinX(int pin)=>Aim(pin)+pin-1;
            internal string Name=>Shape switch
            {
                StrataShape.Bolts=>"Zvedák",StrataShape.Counterweight=>"Posuvný archiv",
                StrataShape.Coupling=>"Rozvodna",StrataShape.Roots=>"Kořenový vějíř",
                StrataShape.Arch=>"Vápencová klenba",StrataShape.Wedge=>"Kapkový klín",
                StrataShape.Fossil=>"Fosilní závěs",StrataShape.Switch=>"Překlápěcí válec",
                StrataShape.Basalt=>"Čedičová mříž",_=>"Chladicí koruna"
            };
            internal int Remaining(int state)
            {
                int bits=(state>>(Id*3))&7;int edges=bits&5;
                switch(Shape)
                {
                    case StrataShape.Bolts: return 5&~bits;                         // two independent brackets
                    case StrataShape.Counterweight: return edges==0?5:2&~bits;       // one side lowers a middle roller
                    case StrataShape.Coupling: return (bits&2)==0?2:edges==0?5:0;    // pull hub before either side
                    case StrataShape.Roots: return 7&~bits;                         // three independent strands
                    case StrataShape.Arch: return edges!=5?5&~bits:2&~bits;         // both feet release the keystone
                    case StrataShape.Wedge: return (bits&2)!=0?0:7&~bits; // pulse the suspended key, or unload both sides before taking it
                    case StrataShape.Fossil: return edges==0?5:(bits&2)==0?2:5&~bits; // chosen side, middle, other side
                    case StrataShape.Switch: return edges==5?0:edges==0?5:7&~bits; // fold opposite vane with a pulse, or use middle bearing first
                    case StrataShape.Basalt: return (bits&2)==0?2:5&~bits; // centre first, then either cooling rib
                    default:
                        const int fast=4,slow=1; // persistent keys keep the same meaning on every seed
                        return (bits&fast)!=0?0:(bits&slow)==0?5:(7&~bits); // press the cold side hot, or bleed the jacket and open it by gravity
                }
            }
            internal bool RequiresPulse(int state,int pin)
            {
                int bits=(state>>(Id*3))&7;
                if(Shape==StrataShape.Wedge)return pin==1&&(bits&5)!=5;
                if(Shape==StrataShape.Switch)return (bits&5)!=0&&pin!=1&&(bits&2)==0;
                if(Shape==StrataShape.Crown)return pin==2&&(bits&2)==0;
                return false;
            }
            internal string Piece(int pin)=>Shape switch
            {
                StrataShape.Roots=>pin==1?"Středový kořen":pin==0?"Levý kořen":"Pravý kořen",
                StrataShape.Arch=>pin==1?"Vrcholový kámen":pin==0?"Levá opěra":"Pravá opěra",
                StrataShape.Fossil=>pin==1?"Střed schránky":pin==0?"Levý kloub":"Pravý kloub",
                _=>pin==1?"Střed bubnu":pin==0?"Levý čep":"Pravý čep"
            };
            internal int Guide(int state,double x,out int direction,bool pulse=true)
            {
                int allowed=Remaining(state),near=-1;double distance=double.MaxValue;
                for(int k=0;k<3;k++)if((allowed&(1<<k))!=0&&(pulse||!RequiresPulse(state,k)))
                {double d=Math.Abs(x-Aim(k));if(d<distance){distance=d;near=k;}}
                direction=near<0||distance<=.045?0:x<Aim(near)?1:-1;return near;
            }
            internal double Cost(int pin)=>Shape switch{
                StrataShape.Roots=>5+pin,StrataShape.Arch=>pin==1?11:7,
                StrataShape.Basalt=>8+pin,_=>6+((Id+2*pin)%4)};
            internal bool Select(double x,int mask,out int pin)
            {
                int offered=Remaining(mask);pin=-1;double nearest=Half+1e-10;
                for(int k=0;k<3;k++)if((offered&(1<<k))!=0)
                {double dist=Math.Abs(x-Aim(k));if(dist<nearest){nearest=dist;pin=k;}}
                return pin>=0;
            }
        }
        internal readonly TowerStack Tower;
        internal readonly Gate[] Gates=new Gate[Zones];
        readonly int[] byRank;
        internal bool Complete {get;private set;}
        internal StrataMap(TowerStack tower)
        {
            Tower=tower;byRank=new int[tower?.FloorCount??0];Array.Fill(byRank,-1);
            if(Fall.GarageBerth(tower)==0)return;
            var stages=new[]{CampaignPhase.Garage,CampaignPhase.Archive,CampaignPhase.Plant,CampaignPhase.Shallow,CampaignPhase.Cavern,CampaignPhase.Cavern,CampaignPhase.Deep,CampaignPhase.Deep,CampaignPhase.Mantle,CampaignPhase.Mantle};
            for(int id=0;id<Zones;id++)
            {
                var band=tower.Campaign.At(stages[id]);
                int first=id==0?Math.Max(Fall.GarageBerth(tower)+1,band.Last-5):band.First+3;
                int last=id==0?band.Last:band.Last-2;
                if(id>=4){int middle=(band.First+band.Last)/2;if((id&1)==0)last=middle-2;else first=middle+2;}
                int best=-1;uint score=0;
                for(int i=first;i<=last;i++)
                {
                    var f=tower[i];if(f.Material!=FloorMaterial.Plaster||f.Fixture!=FloorFixture.None||f.Supported||f.LiftQuarters!=0)continue;
                    uint h=Mix(unchecked(tower.Seed^((uint)(i+11)*0x9e3779b9u)));
                    if(best<0||h>score){best=i;score=h;}
                }
                if(best<0)return;
                var usable=new List<double>(5);
                for(int l=0;l<TowerStack.Lanes;l++)
                {
                    double x=TowerStack.LaneX(l);
                    if(Good(x-.14)&&Good(x)&&Good(x+.14))usable.Add(x);
                }
                bool Good(double x)=>tower.PredictThrough(x,best)>=best&&GarageReach(tower,best,x);
                if(usable.Count==0)return;
                double left=usable[0],right=usable[usable.Count-1],centre=usable[(usable.Count-1)/2];
                // When only a single lane survives, left/right contact is still
                // physically distinct: two pins are >2 metres apart but the
                // corresponding edges of the washer can reach either bracket.
                double sign=(Mix(score)&1)!=0?1:-1;
                if(left==right){left-=.135;right+=.135;}
                else if(centre==left)centre+=.135;else if(centre==right)centre-=.135;
                if(sign<0&&usable.Count>2)centre=usable[usable.Count/2];
                // The whole green aiming window must survive every earlier bed, not
                // merely its invisible midpoint. Stay inside the physically tested
                // corridor at the edge of a narrow shifted seam.
                double SafeCentre(double proposed)
                {
                    bool Window(double x)=>Good(x-.045)&&Good(x-.023)&&Good(x)&&Good(x+.023)&&Good(x+.045);
                    if(Window(proposed))return proposed;
                    double lane=Math.Round(proposed/1.2)*1.2;
                    double compact=lane+Math.Sign(proposed-lane)*.094;
                    return Window(compact)?compact:double.NaN;
                }
                left=SafeCentre(left);centre=SafeCentre(centre);right=SafeCentre(right);
                if(double.IsNaN(left)||double.IsNaN(centre)||double.IsNaN(right))return;
                Gates[id]=new Gate(best,id,left,centre,right);byRank[best]=id;
            }
            Complete=true;
        }
        static uint Mix(uint x){unchecked{x=(x^(x>>16))*0x7feb352du;x=(x^(x>>15))*0x846ca68bu;return x^(x>>16);}}
        static bool GarageReach(TowerStack t,int stop,double x)
        {
            int rank=Fall.GarageBerth(t);double energy=.5*Fall.HoistSpeed*Fall.HoistSpeed,from=t.BedY(rank)+Fall.HoistHeight;
            for(int i=rank;i<stop;i++)
            {
                var room=t[i];double y=t.SurfaceY(i,x);
                if(room.TouchesFixture(x))
                {
                    double fy=y+Fall.Desk;energy=Math.Min(32,energy+Fall.G*(from-fy));
                    if(energy+1e-8<room.FixtureResistance)return false;energy-=room.FixtureResistance;from=fy;
                }
                energy=Math.Min(32,energy+Fall.G*(from-y));double cost=room.Resistance(x);
                if(energy+1e-8<cost)return false;energy-=cost;from=y;
            }
            return true;
        }
        internal int IdAt(int rank)=>(uint)rank<(uint)byRank.Length?byRank[rank]:-1;
        internal int First(int bits){for(int i=0;i<Zones;i++)if(Gates[i].Remaining(bits)!=0)return i;return -1;}
        internal bool Consistent(int state)
        {
            if(!Complete||!Valid(state))return false;
            bool stalled=false;
            for(int i=0;i<Zones;i++)
            {
                int local=(state>>(3*i))&7;var gate=Gates[i];
                if(stalled&&local!=0)return false;
                // 7 is also the explicit migration stamp for an already released band.
                if(local!=0&&local!=7)
                {
                    int visited=1; // bitset over the eight states, monotonically increasing
                    for(int s=0;s<8;s++)if((visited&(1<<s))!=0)
                    {
                        int moves=gate.Remaining(s<<(3*i));
                        for(int k=0;k<3;k++)if((moves&(1<<k))!=0)visited|=1<<(s|(1<<k));
                    }
                    if((visited&(1<<local))==0)return false;
                }
                if(gate.Remaining(state)!=0)stalled=true;
            }
            return true;
        }
        internal int PreserveOldDepth(int opened)
        {int bits=0;for(int i=0;i<Zones;i++)if(opened>Gates[i].Rank)bits|=7<<(3*i);return bits;}
        internal static bool Valid(int bits)=>bits>=0&&bits<=AllBits;
    }

    internal sealed class StrataSnapshot:IStrataCourse
    {
        internal readonly StrataMap Map;
        public int Initial{get;}
        internal StrataSnapshot(StrataMap map,int bits){Map=map;Initial=bits;}
        public bool Lip(int rank,double x,int bits,out int bit,out double cost)
        {
            bit=0;cost=0;int id=Map.IdAt(rank);
            if(id<0||!Map.Gates[id].Select(x,bits,out int pin))return false;
            bit=1<<(3*id+pin);cost=Map.Gates[id].Cost(pin);return true;
        }
        public bool NeedsPulse(int rank,int bits,int bit)
        {
            int id=Map.IdAt(rank);if(id<0||bit==0)return false;
            int k=(bit>>(3*id))&7;return Map.Gates[id].RequiresPulse(bits,k==1?0:k==2?1:2);
        }
        public double Slab(int rank,int bits,double original)
        {
            int id=Map.IdAt(rank);
            // The fan/arch leaves the original geological bed underneath. Its
            // last real breaking contact can open that bed in this very fall.
            return id<0||Map.Gates[id].Remaining(bits)==0?original:52;
        }
    }

    internal interface IStrataStore
    {
        // -1 means no previous edition of this sidecar has been created.
        bool Read(out int bits);
        bool Save(int previous,int next);
    }

    internal sealed class StrataFile:IStrataStore
    {
        readonly string file;
        const string Header="DROPIT-FORMATIONS-1:";
        internal StrataFile(string root)=>file=Path.Combine(root,CampaignWalletFile.Namespace,"formations-v1.txt");
        static bool Io(Exception e)=>e is IOException||e is UnauthorizedAccessException||e is NotSupportedException||e is System.Security.SecurityException;
        public bool Read(out int bits)
        {
            bits=-1;
            try
            {
                using var f=new FileStream(file,FileMode.Open,FileAccess.Read,FileShare.Read|FileShare.Delete);
                if(f.Length!=Header.Length+8)return false;
                using var reader=new StreamReader(f,Encoding.ASCII,false);string s=reader.ReadToEnd();
                if(!s.StartsWith(Header,StringComparison.Ordinal)||
                    !int.TryParse(s.Substring(Header.Length),NumberStyles.AllowHexSpecifier,CultureInfo.InvariantCulture,out bits)||
                    !StrataMap.Valid(bits)||s!=Header+bits.ToString("X8",CultureInfo.InvariantCulture))return false;
                return true;
            }
            catch(FileNotFoundException){return true;}catch(DirectoryNotFoundException){return true;}
            catch(Exception e)when(Io(e)){return false;}
        }
        public bool Save(int before,int next)
        {
            if(before< -1||before>StrataMap.AllBits||!StrataMap.Valid(next)||before>=0&&(next&before)!=before)return false;
            string temp=null;
            try
            {
                Directory.CreateDirectory(Path.GetDirectoryName(file));
                using var held=new FileStream(file+".lock",FileMode.OpenOrCreate,FileAccess.ReadWrite,FileShare.None);
                if(!Read(out int live)||live!=before)return false;
                temp=file+"."+Guid.NewGuid().ToString("N")+".stage";
                using(var f=new FileStream(temp,FileMode.CreateNew,FileAccess.Write,FileShare.None))
                {var b=Encoding.ASCII.GetBytes(Header+next.ToString("X8",CultureInfo.InvariantCulture));f.Write(b,0,b.Length);f.Flush(true);}
                if(before<0)File.Move(temp,file);else File.Replace(temp,file,null);
                return true;
            }
            catch(Exception e)when(Io(e)){return false;}
            finally{if(temp!=null)try{File.Delete(temp);}catch(Exception e)when(Io(e)){}}
        }
    }
}
