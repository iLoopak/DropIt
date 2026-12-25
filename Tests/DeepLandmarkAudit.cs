using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using DropIt;

internal static partial class StrataAudit
{
    static bool Near(float a,float b)=>Math.Abs(a-b)<.00015f;
    static void Landmarks(string[] args)
    {
        int seeds=args.Length>1?int.Parse(args[1]):48;string dir=args.Length>2?args[2]:null;
        if(dir!=null)Directory.CreateDirectory(dir);
        uint seed=41;long pairs=0,contacts=0;var hits=new int[3];var photos=new int[3];
        int[] counts=new int[3];var styles=new HashSet<string>();
        for(int n=0;n<seeds;n++,seed=unchecked(seed*1664525u+1013904223u))
        {
            var tower=Tower(seed);var plan=new StrataMap(tower);Check(plan.Complete,"incomplete course");
            for(int i=0;i<3;i++)
            {
                var place=new DeepLandmarkRoom(plan,(LandmarkKind)i);var mesh=DeepLandmarkMesh.Build(place);
                if(n==0){counts[i]=mesh.Faces.Count;if(dir!=null)ExportLandmark(dir,place,mesh);}
                if(n<12)InspectLandmark(place,mesh);
                styles.Add(i+":"+place.Sign+":"+place.Spice.ToString("R",CultureInfo.InvariantCulture));
            }
            PlayLandmarks(tower,ref pairs,ref contacts,hits,photos);
        }
        Check(hits.All(x=>x>=seeds)&&photos.All(x=>x>=seeds),"a deep phase was invisible");
        Console.WriteLine($"Actual K campaigns {seeds}, {pairs} paired falls, {contacts} identical ordered contacts and identical receipts. Genuine load releases: karst {hits[0]}, shell {hits[1]}, terminal {hits[2]}. Actual streaming window observations {string.Join("/",photos)}; artwork {string.Join("/",counts)} triangles in four materials, {styles.Count} seed/kind design signatures. Core replays +0.");
    }
    static void ExportLandmark(string dir,DeepLandmarkRoom place,DeepLandmarkMesh mesh)
    {
        int id=(int)place.Kind;foreach(bool broken in new[]{false,true})
        {
            string target=Path.Combine(dir,"mesh-"+id+(broken?"-broken":"")+".tsv");
            using var w=new StreamWriter(target,false,new System.Text.UTF8Encoding(false));
            // A legal pose: karst left support removed; shell left+centre;
            // terminal real post-ceiling / post-contact configuration.
            int mask=broken?(id==0?1:id==1?3:7):0;
            foreach(var face in mesh.Faces)
            {
                string v(V3 p){V3 q=DeepLandmarkMotion.Pose(place,face.Part,p,mesh.Pivots[face.Part],face.Part>0&&(mask&1<<(face.Part-1))!=0?1:0);
                    return string.Join("\t",new[]{q.x,q.y,q.z}.Select(x=>x.ToString("R",CultureInfo.InvariantCulture)));}
                w.WriteLine(face.Part+"\t"+face.Mat+"\t"+v(face.A)+"\t"+v(face.B)+"\t"+v(face.C));
            }
        }
        File.WriteAllText(Path.Combine(dir,"rank-"+id+".txt"),(place.Rank+1)+" "+place.Sign+" "+place.Spice.ToString(CultureInfo.InvariantCulture));
    }
    static void InspectLandmark(DeepLandmarkRoom room,DeepLandmarkMesh mesh)
    {
        var facets=mesh.Faces;Check(facets.Count>=300&&facets.Count<=4000,"triangle budget "+room.Kind+" "+facets.Count);
        for(int i=0;i<4;i++){Check(facets.Count(x=>x.Part==i)>=16,"non-substantial breakable group "+room.Kind+"/"+i);
            Check(facets.Count(x=>x.Mat==i)>=6,"unused material "+room.Kind+"/"+i);}
        float minY=100,maxY=-100,minX=100,maxX=-100,minZ=100,maxZ=-100;
        foreach(float phase in new[]{0f,.5f,1f})foreach(var face in facets)
        {
            V3 place(V3 p)=>DeepLandmarkMotion.Pose(room,face.Part,p,mesh.Pivots[face.Part],phase);
            var a=place(face.A);var b=place(face.B);var c=place(face.C);var p0=V3.Cross(b-a,c-a);
            Check(p0.Dot(p0)>1e-12f,"degenerate triangle");
            void Bound(V3 v){minX=Math.Min(v.x,minX);maxX=Math.Max(v.x,maxX);minY=Math.Min(v.y,minY);maxY=Math.Max(v.y,maxY);minZ=Math.Min(v.z,minZ);maxZ=Math.Max(v.z,maxZ);}
            Bound(a);Bound(b);Bound(c);
            void Clearance(V3 v){if(Math.Abs(v.x)<=4.031f)Check(v.z>=1.545f,"art entered real washer path "+room.Kind+"/"+face.Part+"/"+v.x+"/"+v.z);}
            void Edge(V3 u,V3 v){Clearance(u);if(Math.Abs(v.x-u.x)<1e-7f)return;foreach(float x in new[]{-4.03f,4.03f}){float k=(x-u.x)/(v.x-u.x);if(k>0&&k<1)Clearance(u+(v-u)*k);}}
            Edge(a,b);Edge(b,c);Edge(c,a);
        }
        Check(maxX-minX>=7.4&&maxY-minY>=5.6&&maxZ-minZ>=.38&&maxX<8.5&&minX> -8.5&&maxY<12&&minY> -2.0,"unbounded/flat landmark "+room.Kind+" "+minX+".."+maxX+" "+minY+".."+maxY+" "+minZ+".."+maxZ);
    }
    static void PlayLandmarks(TowerStack tower,ref long pairs,ref long contacts,int[] counts,int[] visible,Action<Fall> sample=null)
    {
        var f=Body(tower);var g=Body(tower);var b=Ordinary(f,new Funds(),new Equipment(),new Pieces());var twin=Ordinary(g,new Funds(),new Equipment(),new Pieces());
        var survey=new CampaignSurvey();survey.Layout(tower);var plain=new CampaignSurvey();plain.Layout(tower);
        var motion=new DeepLandmarkMotion();var stream=new UpperWindow(true);stream.Begin(tower);
        int archived=0;bool verifyArchive=false;
        var places=new[]{new DeepLandmarkRoom(b.Layers.Map,LandmarkKind.Karst),new DeepLandmarkRoom(b.Layers.Map,LandmarkKind.Nautilus),new DeepLandmarkRoom(b.Layers.Map,LandmarkKind.Furnace)};
        Check(!DeepLandmarkRoom.Select(f,0,3,out _),"deep scene leaked into first fall");
        Check(!DeepLandmarkRoom.Select(f,tower.Campaign.Core-1,tower.Campaign.Core,out _),"terminal visible before roof opened");
        f.Contact+=h=>
        {
            if(verifyArchive)
            {
                foreach(var room in places)
                {
                    if(room.Kind==LandmarkKind.Furnace)continue; // ceiling is physical anew on each release
                    int old=(archived>>(room.Gate.Id*3))&7;
                    Check((room.Mask(f)&old)==old,"recorded support vanished on next release");
                    for(int i=1;i<=3;i++)if((old&(1<<(i-1)))!=0)
                        Check(motion.Stroke(room,i,old,h.Time,false)==1,"old break animated twice");
                }
                verifyArchive=false;
            }
            stream.Sync(f);
            if(DeepLandmarkRoom.Select(f,stream.First,stream.Last,out var live))visible[(int)live.Kind]++;
            motion.Hit(f,h);
            foreach(var place in places)
            {
                int bit=0;
                if(place.Kind==LandmarkKind.Furnace)
                {
                    if(h.Open&&!h.IsFixture&&h.Storey==tower.Campaign.CoreCeiling)bit=1;
                    if(h.IsCoreTarget&&!h.Open&&h.Storey==tower.Campaign.Core)bit=2;
                }
                else if(h.Storey==place.Rank&&h.IsFixture&&h.Open&&h.StrataBit!=0)
                {int v=(h.StrataBit>>(place.Gate.Id*3))&7;bit=v==1?1:v==2?2:v==4?3:0;}
                if(bit==0)
                {
                    int unchanged=place.Mask(f);
                    for(int p=1;p<=3;p++)if((unchanged&(1<<(p-1)))==0)
                        Check(motion.Stroke(place,p,unchanged,h.Time,true)==0,"unstruck load moved");
                    continue;
                }
                int mask=place.Mask(f);
                Check((mask&(1<<(bit-1)))!=0,"unverified visual key");
                Check(Near(motion.Stroke(place,bit,mask,h.Time-.005,false),0)&&Near(motion.Stroke(place,bit,mask,h.Time,false),0)&&Near(motion.Stroke(place,bit,mask,h.Time+.38,false),.5f)&&
                    Near(motion.Stroke(place,bit,mask,h.Time+.80,false),1)&&Near(motion.Stroke(place,bit,mask,h.Time,true),1),
                    "transition not tied to real hit, rest or reduced motion");
                counts[(int)place.Kind]++;
            }
        };
        bool won=false;double lastX=0;
        for(int r=0;r<55;r++)
        {
            if(r>0&&b.GarageReady&&f.LaunchRank==0)Check(b.ChangeStation()&&twin.ChangeStation(),"paired garage");
            double x=b.SawFormation?Follow(b,f,f.AimX,true):(r==0?0:tower.CertifiedX);lastX=x;
            archived=b.Layers.Initial;verifyArchive=true;motion.Reset();stream.Begin(tower);var a=Drop(f,b,survey,x,sample:sample);var d=Drop(g,twin,plain,x);
            Check(a.Rank==d.Rank&&a.Won==d.Won&&a.Credits==d.Credits&&a.New==d.New&&Math.Abs(a.Seconds-d.Seconds)<1e-9&&b.Profile.Balance==twin.Profile.Balance&&f.Count==g.Count,"art changed account or trajectory");
            for(int j=0;j<f.Count;j++)
            {var u=f.Events[j];var v=g.Events[j];Check(u.Storey==v.Storey&&u.Open==v.Open&&u.StrataBit==v.StrataBit&&u.Time==v.Time&&u.X==v.X&&u.Speed==v.Speed&&u.Resistance==v.Resistance,"contact moved for display");}
            pairs++;contacts+=f.Count;
            if(a.Won){won=true;break;}
            if(b.CanBuy)Check(b.BuyInsight()==twin.BuyInsight(),"Twin lens");
            if(b.CanOrder(BenchPart.Scanner)){Check(b.Order(BenchPart.Scanner)==twin.Order(BenchPart.Scanner),"twin order");b.Fit(BenchPart.Scanner);twin.Fit(BenchPart.Scanner);}
        }
        Check(won&&b.AllSettled,"no physical core after landmark run");
        motion.Reset();stream.Begin(tower);var again=Drop(f,b,survey,lastX,active:false);
        Check(again.Won&&again.New==0&&again.Credits==0,"terminal presentation granted income");
    }
}
