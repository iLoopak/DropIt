using System;
using System.Collections.Generic;
using System.Linq;
using DropIt;

internal static class BelowDeckShowroomAudit
{
    static int checks;
    static int Mm(float metres)=>(int)Math.Round(metres*1000);
    static void Check(bool yes,string reason){checks++;if(!yes)throw new InvalidOperationException(reason);}
    static int Main(string[] args)
    {
        var specs=BelowDeckCatalog.Modules.ToDictionary(x=>x.Name,StringComparer.Ordinal);
        var paints=BelowDeckCatalog.Paint.ToDictionary(x=>x.Name,StringComparer.Ordinal);
        Check(specs.Count==19&&specs.Values.Sum(n=>n.Tris)==66104,"missing real mesh geometry");
        Check(specs.Values.All(m=>m.Paints.Count>0&&m.Paints.All(p=>paints.ContainsKey(p))),"not the exact Blender palette");
        ulong h=14695981039346656037ul;
        void Hash(string s){foreach(char c in s){Check(c<128,"audit needs ordinal ASCII");h=unchecked((h^(uint)c)*1099511628211ul);}}
        int cards=0,poses=0,rares=0,pairs=0;
        var checkedKeys=new HashSet<string>(StringComparer.Ordinal);
        for(uint seed=0;seed<768;seed++)
        {
            int rareOnThisRun=0;
            for(int set=0;set<2;set++)
            {
                bool archive=set==1;
                string last=null;
                for(int rank=0;rank<(archive?12:8);rank++)
                {
                    var c=BelowDeckCatalog.Compose(seed,archive,rank,12,showFixture:rank%2==0,
                        trueSeamX:rank%3==1?-1.87f:(float?)null);
                    cards++;
                    Check(c.Name!=last,"adjacent repeated layout");last=c.Name;
                    checkedKeys.Add(c.Name);
                    Check(c.Mounts.Length<=10&&c.Mounts.Select(p=>p.Id).Distinct().Count()==c.Mounts.Length,"too many sockets or repeated IDs");
                    Hash($"{seed}|{set}|{rank}|{c.Name}|{(c.Mirror?1:0)};");
                    var bounds=new List<(string id,float x0,float y0,float z0,float x1,float y1,float z1)>();
                    foreach(var p in c.Mounts)
                    {
                        poses++;
                        Hash($"{p.Id}|{p.Mesh}|{p.Role}|{Mm(p.Pose.X)}|{Mm(p.Pose.Y)}|{Mm(p.Pose.Z)};");
                        var s=specs[p.Mesh];
                        if(p.Role=="architecture")continue;
                        if(p.Role=="rareAmbient")rareOnThisRun++;
                        if(p.Role=="trueSeamCue")Check(p.Pose.X==-1.87f&&p.Pose.Z<-1.35f,"mirror moved true marker off slab contact");
                        float x0=s.Min.X+p.Pose.X,y0=s.Min.Y+p.Pose.Y,z0=s.Min.Z+p.Pose.Z;
                        float x1=s.Max.X+p.Pose.X,y1=s.Max.Y+p.Pose.Y,z1=s.Max.Z+p.Pose.Z;
                        if(p.Role!="fixtureCandidate"&&p.Role!="trueSeamCue")Check(z0>=1.15f,"decorative part in fall corridor");
                        foreach(var other in bounds)
                        {
                            Check(x0>=other.x1+.0048f||x1<=other.x0-.0048f||y0>=other.y1+.0048f||y1<=other.y0-.0048f||
                                z0>=other.z1+.0048f||z1<=other.z0-.0048f,$"{c.Name} {p.Id} overlaps {other.id}");
                            pairs++;
                        }
                        bounds.Add((p.Id,x0,y0,z0,x1,y1,z1));
                    }
                }
            }
            Check(rareOnThisRun<=1&&rareOnThisRun==(BelowDeckCatalog.RareRank(seed,12)<0?0:1),"rare asset slot repeated or inconsistent");
            rares+=rareOnThisRun;
        }
        Check(cards==15360&&checkedKeys.Count==8&&pairs==322183&&rares==52,"recipe regression");
        for(int i=0;i<8;i++)
        {
            var card=BelowDeckCatalog.Compose(25,i>=4,i%4,4,true,i==0?-1.52f:null);
            Check(card.Mounts.Any(m=>m.Role=="rareAmbient")== (i==6),"default sample gallery lost promised rare placement");
        }
        Check(BelowDeckCatalog.Compose(25,false,0,4,true,-1.52f).Name=="arrival","first clock page no longer vjezd");
        if(args.Length>0)Check(h.ToString("x16")==args[0],"C# placements drifted from source Python seeds");
        Console.WriteLine($"PASS BelowDeck showroom: {specs.Count} FBX modules / {paints.Count} swatches, {cards} exact plans and {poses} mounting coordinates, {pairs} disjoint pairs, {rares} rare proofs, {checks} checks; signature={h:x16}");
        return 0;
    }
}
