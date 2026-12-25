using System;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Text.Json;
using DropIt;
using View=DropIt.InfernalRoomPreviewPlan;

internal static class CampaignInfernalRoomAudit
{
    const ulong Shells=3839;
    static int checks,casts,events,credits,cores;
    static void Check(bool yes,string s){checks++;if(!yes)throw new InvalidOperationException(s);}

    static void Art(string dir,string folder)
    {
        using var mounts=JsonDocument.Parse(File.ReadAllText(Path.Combine(dir,"Mounts.json")));
        using var raw=JsonDocument.Parse(File.ReadAllText(Path.Combine(dir,"InfernalRoomPreview-audit.json")));
        using var proof=JsonDocument.Parse(File.ReadAllText(Path.Combine(dir,"InfernalRoomPreviewCheck.json")));
        using var paint=JsonDocument.Parse(File.ReadAllText(Path.Combine(folder,"palette.json")));
        var spec=View.Models.ToArray();
        var byName=raw.RootElement.EnumerateArray().ToDictionary(p=>p.GetProperty("name").GetString());
        var proofByName=proof.RootElement.GetProperty("parts");
        var names=new System.Collections.Generic.HashSet<string>(StringComparer.Ordinal);
        Check(spec.Length==5&&spec.Sum(x=>x.Triangles)<=26000&&spec.Count(x=>x.Name.StartsWith("IF_",StringComparison.Ordinal))==2&&
            !spec.Any(x=>x.Name=="IF_Clerk")&&spec.Select(p=>p.Name).Distinct().Count()==5,"slot budget and actual dispatcher tags");
        string hash=Convert.ToHexString(SHA256.HashData(File.ReadAllBytes(Path.Combine(folder,"InfernalRoomPreview.fbx"))));
        Check(hash.Equals(proof.RootElement.GetProperty("sha256").GetString(),StringComparison.OrdinalIgnoreCase),
            "candidate FBX changed since Blender audit");
        var i=0;
        foreach(var p in mounts.RootElement.GetProperty("mounts").EnumerateArray())
        {
            var s=spec[i++];
            var n=p.GetProperty("mesh").GetString();var b=s.Bounds;
            var at=p.GetProperty("xyz").EnumerateArray().Select(v=>v.GetSingle()).ToArray();
            var mesh=byName[n];
            var lo=mesh.GetProperty("min").EnumerateArray().Select(v=>v.GetSingle()).ToArray();
            var hi=mesh.GetProperty("max").EnumerateArray().Select(v=>v.GetSingle()).ToArray();
            var assertBox=new View.Box(at[0]+lo[0],at[1]+lo[1],at[2]+lo[2],at[0]+hi[0],at[1]+hi[1],at[2]+hi[2]);
            Check(n==s.Name&&at.Length==3&&at[0]==s.X&&at[1]==s.Y&&at[2]==s.Z&&
                p.GetProperty("scale").EnumerateArray().All(v=>v.GetSingle()==1)&&
                b.InRear&&assertBox.InRear&&b.Matches(assertBox)&&
                Math.Abs(b.MinX-assertBox.MinX)<.000003&&Math.Abs(b.MinY-assertBox.MinY)<.000003&&
                Math.Abs(b.MinZ-assertBox.MinZ)<.000003&&Math.Abs(b.MaxX-assertBox.MaxX)<.000003&&
                Math.Abs(b.MaxY-assertBox.MaxY)<.000003&&Math.Abs(b.MaxZ-assertBox.MaxZ)<.000003&&
                proofByName.GetProperty(n).GetProperty("tris").GetInt32()==s.Triangles&&
                mesh.GetProperty("slots").GetArrayLength()==s.Slots,"pivot, bounds or mesh topology drifted");
            foreach(var a in mesh.GetProperty("slots").EnumerateArray())names.Add(a.GetString());
        }
        Check(i==spec.Length,"missing or extra manifest parts");
        Check(names.SetEquals(paint.RootElement.GetProperty("materials").EnumerateArray().Select(v=>v.GetProperty("name").GetString())),
            "unexpected art material");
        Check(!new View.Box(-6,0,1.3f,1,1,2).InRear&&!new View.Box(float.NaN,0,1.3f,1,1,2).InRear&&
            !new View.Box(-1,0,1,1,1,2).InRear&&!new View.Box(1,0,1.3f,1,1,2).InRear,"fenced envelope rejected");
    }

    static TowerStack Tower(uint seed,bool full)=>full?CampaignFull.Build(seed,Shells,true,true,true,true):
        CampaignComposer.Build(seed,Shells,true,true,true,true);
    static void Scope(TowerStack tower)
    {
        var c=tower.Campaign;int sum=0;
        int bay=c.At(CampaignPhase.Deep).Last;
        ulong route=tower.RouteKey;
        for(int i=-1;i<=c.Count;i++)
        {
            bool yes=View.UsesPreview(c,i,true);
            Check(!View.UsesPreview(c,i,false)&&yes==(i==bay),"visual choice bled outside the original single Deep bay");
            if(yes)sum++;
        }
        Check(sum==1&&route==tower.RouteKey&&c.PhaseAt(bay)==CampaignPhase.Deep&&c.PhaseAt(bay+1)==CampaignPhase.Mantle,
            "infernal route boundary changed");
    }
    static void Pair(uint seed,bool full,double x,int hz,bool dev)
    {
        var tower=Tower(seed,full);var echoed=Tower(seed,full);
        var a=new Fall();var b=new Fall();
        Check(a.SetStack(tower,developerMass:dev)&&b.SetStack(echoed,developerMass:dev)&&
            tower.RouteKey==echoed.RouteKey,"authored route not repeatable");
        a.Aim(x);b.Aim(x);
        Check(a.Release()&&b.Release(),"expected real release");
        var pa=new CampaignRun();var pb=new CampaignRun();
        pa.Begin(a,false);pb.Begin(b,false);
        int checkAt=0,max=(int)Math.Ceiling((40+a.MaxDepth*.35)*hz);
        for(int q=0;q<max&&a.State==Fall.Phase.Falling;q++)
        {
            a.Tick(1d/hz);pa.Observe(a);
            // Presentation selects a mesh at the actual rank on the unchanged stack.
            int rank=Math.Clamp((int)Math.Ceiling(-b.Bottom/Fall.Spacing),0,echoed.Campaign.Count-1);
            Check(View.UsesPreview(echoed.Campaign,rank,true)==(rank==echoed.Campaign.At(CampaignPhase.Deep).Last)&&
                !View.UsesPreview(tower.Campaign,rank,false),"visual gate incorrectly timed");
            b.Tick(1d/hz);pb.Observe(b);
            Check(a.State==b.State&&a.X==b.X&&a.Bottom==b.Bottom&&a.Depth==b.Depth&&a.Velocity==b.Velocity&&
                a.StopFloor==b.StopFloor&&a.NextSurface==b.NextSurface&&a.Count==b.Count,"flag altered the route or fall");
            while(checkAt<a.Count)
            {
                var m=a.Events[checkAt];var n=b.Events[checkAt++];
                Check(m.Floor==n.Floor&&m.Storey==n.Storey&&m.Speed==n.Speed&&m.Left==n.Left&&
                    m.Open==n.Open&&m.Time==n.Time&&m.IsCoreTarget==n.IsCoreTarget&&m.IsFixture==n.IsFixture&&
                    m.Resistance==n.Resistance&&m.X==n.X&&m.Energy==n.Energy,"flag altered a real event");
                events++;
            }
        }
        Check(a.State==Fall.Phase.Stopped&&a.Count>0&&checkAt==a.Count&&
            CampaignDecor.Signature(a)==CampaignDecor.Signature(b),"bounded solver witness did not terminate identically");
        bool core=pa.TakeCore(out var hit);
        Check(core==pb.TakeCore(out var other)&&hit.Seed==other.Seed&&hit.X==other.X&&
            hit.DepthMetres==other.DepthMetres&&hit.Storey==other.Storey,"core altered");
        if(core)cores++;
        bool paid=CampaignCredits.Evidence(a,out int count,out ulong roster);
        Check(paid==CampaignCredits.Evidence(b,out int n2,out ulong r2)&&count==n2&&roster==r2,"settlement input changed");
        if(paid)
        {
            var aa=CampaignCredits.Settle(default,1,count,roster);var bb=CampaignCredits.Settle(default,1,n2,r2);
            Check(aa.Valid&&aa.Same(bb)&&CampaignCredits.Settle(aa,2,count,roster).Same(CampaignCredits.Settle(bb,2,n2,r2)),
                "art changed balance or duplicate settlement");
            credits++;
        }
        casts++;
    }
    static void Main(string[] args)
    {
        Check(args.Length==2,"pass ArtSource candidate + Unity source art paths");
        Art(args[0],args[1]);
        Check(!View.Requested(null)&&!View.Requested(Array.Empty<string>())&&!View.Requested(new[]{
          "-campaignProof","-campaignInfernalBackdropPreview","-campaignInfernalRoomPreview=0",
          "-campaignINFernalRoomPreview"})&&View.Requested(new[]{"-campaignSlice",View.Switch}),"explicit switch not independent");
        Check(!View.OriginalBay(null,0),"ordinary wave got a campaign chamber");
        for(int i=0;i<8;i++)Check(View.Enabled((i&1)!=0,(i&2)!=0,(i&4)!=0)==(i==7),"missing/partial art failed open");
        for(uint i=0;i<128;i++){Scope(Tower(i,true));Scope(Tower(i,false));}
        foreach(bool full in new[]{true,false})
        for(uint i=41;i<45;i++)
        {
            var cert=Tower(i,full).CertifiedX;
            Pair(i,full,cert,60,false);Pair(i,full,-2.4,20,false);
        }
        Pair(41,true,0,60,true);
        Check(credits>0&&cores>0&&events>400,"did not test physical full-depth falls and real settlements");
        Console.WriteLine($"PASS {checks} exact assertions; 256 maps one eligible bay each; {casts} real A/B falls, {events} unchanged contacts, {credits} identical Cr receipts and {cores} unchanged core reaches. Offline, no Unity/persistence.");
    }
}
