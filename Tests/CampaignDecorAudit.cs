using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Text.Json;
using DropIt;
using S=DropIt.CampaignDecor;

internal static partial class CampaignDecorAudit
{
    const ulong Rooms=3839;
    static int checks,casts,contacts,receipts,moves,validatedCore,mostBays,mostSwaps,hotTris,hotSlots;
    static Dictionary<string,(int tris,int slots)> inventory;
    static void Check(bool yes,string issue){checks++;if(!yes)throw new InvalidOperationException(issue);}
    static TowerStack Forge(uint seed)=>CampaignFull.Build(seed,Rooms,true,true,true,true);
    static TowerStack Micro(uint seed)=>CampaignComposer.Build(seed,Rooms,true,true,true,true);
    static uint Seed(int i)=>i==0?CampaignComposer.StarterSeed:unchecked(0x129faf3du+2654435761u*(uint)i);
    static object Row(S.Swap a,int pose,int side)=>new { name=a.Mesh,original=a.OriginalUpper,pose,side,x=a.X,y=a.Y,z=a.Z,xy=a.XY,depth=a.Depth,yaw=a.Yaw };
    static void EmitPoses(string file)
    {
        var all=S.Poses().Select(p=>Row(p.Move,p.Layout,p.Side));
        var apt=Enumerable.Range(0,ApartmentSockets.LayoutCount).Select(n=>Enumerable.Range(0,ApartmentSockets.PartCount)
            .Select(i=>{var p=ApartmentSockets.Position(n,i);return new {name=ApartmentSockets.PartName(i),x=p.x,y=p.y,z=p.z};}));
        File.WriteAllText(file,JsonSerializer.Serialize(new{poses=all,apartment=apt},new JsonSerializerOptions{WriteIndented=true}));
    }
    static void ReadArt(string path)
    {
        using var doc=JsonDocument.Parse(File.ReadAllText(path));
        inventory=doc.RootElement.EnumerateArray().ToDictionary(x=>x.GetProperty("name").GetString(),
            x=>(x.GetProperty("tris").GetInt32(),x.GetProperty("slots").GetArrayLength()),StringComparer.Ordinal);
        var source=Path.GetDirectoryName(Path.GetFullPath(path));
        var art=Path.Combine(source,"../../Game/Assets/DropIt/Art/JourneyDominants");
        using var proof=JsonDocument.Parse(File.ReadAllText(Path.Combine(source,"JourneyDominantsCheck.json")));
        using var paint=JsonDocument.Parse(File.ReadAllText(Path.Combine(art,"palette.json")));
        var reference=proof.RootElement;
        var models=reference.GetProperty("originalExportNames");
        var palette=paint.RootElement.GetProperty("materials").EnumerateArray()
            .Select(m=>m.GetProperty("name").GetString()).ToHashSet(StringComparer.Ordinal);
        var bytes=File.ReadAllBytes(Path.Combine(art,"JourneyDominants.fbx"));
        Check(Convert.ToHexString(SHA256.HashData(bytes)).Equals(reference.GetProperty("sha256").GetString(),
              StringComparison.OrdinalIgnoreCase),"FBX changed since Blender audit");
        Check(inventory.Count==S.Count&&inventory.Count==9&&inventory.Keys.All(S.IsKnown)&&
            inventory.Values.Sum(a=>a.tris)==reference.GetProperty("triangles").GetInt32(),
            "art list does not match the selector");
        foreach(var m in doc.RootElement.EnumerateArray())
        {
            string key=m.GetProperty("name").GetString();
            var mesh=models.GetProperty(key);
            var slots=m.GetProperty("slots").EnumerateArray().Select(i=>i.GetString()).ToArray();
            Check(m.GetProperty("pivot").EnumerateArray().All(v=>v.GetDouble()==0)&&
                inventory[key].tris==mesh.GetProperty("tris").GetInt32()&&
                slots.SequenceEqual(mesh.GetProperty("paints").EnumerateArray().Select(i=>i.GetString()))&&
                slots.All(palette.Contains),"art pivot, material or triangle drifted "+key);
        }
        var moves=S.Poses().ToArray();
        Check(moves.Length==24&&moves.All(p=>p.Move.Active&&inventory.ContainsKey(p.Move.Mesh))&&
            moves.Select(p=>p.Move.Mesh).Distinct().Count()==inventory.Count,
            "verified poses are not exhaustive");
        Console.WriteLine($"PASS FBX SHA-256, named inventories, palette and {moves.Length} managed poses");
    }
    static void Compare(Fall a,Fall b)
    {
        Check(a.State==b.State&&a.AimX==b.AimX&&a.X==b.X&&a.Bottom==b.Bottom&&a.Depth==b.Depth&&a.Time==b.Time&&
            a.Held==b.Held&&a.Velocity==b.Velocity&&a.NextSurface==b.NextSurface&&a.StopFloor==b.StopFloor&&
            a.Bounced==b.Bounced&&a.OpenedCount==b.OpenedCount&&a.Count==b.Count&&
            a.Charge==b.Charge&&a.SideLoan==b.SideLoan,"visual flag changed physical state");
    }
    static void SameContact(in Fall.Impact a,in Fall.Impact b)
    {
        Check(a.Floor==b.Floor&&a.Storey==b.Storey&&a.IsFixture==b.IsFixture&&a.Time==b.Time&&a.Speed==b.Speed&&
            a.X==b.X&&a.Energy==b.Energy&&a.Resistance==b.Resistance&&a.NominalResistance==b.NominalResistance&&
            a.Left==b.Left&&a.Open==b.Open&&a.Bypassed==b.Bypassed&&a.Boosted==b.Boosted&&a.IsCoreTarget==b.IsCoreTarget,"visual flag changed a swept contact");
    }
    static void Run(TowerStack tower,double x,int hz,bool developer=false,int side=0)
    {
        var a=new Fall();var b=new Fall();var pathA=new CampaignRun();var pathB=new CampaignRun();
        var w=new UpperWindow(true);
        bool shipped=tower.Campaign==null;
        var trial=shipped?UpperTower.Compose(tower.Seed,tower.FloorCount==24?UpperProfile.Mixed24:UpperProfile.Trial12,Rooms,true,true,true,true):
            tower.Campaign.DetachedCore?Forge(tower.Seed):Micro(tower.Seed);
        Check(a.SetStack(tower,developerMass:developer,allowPickup:shipped,allowSideLoan:side!=0)&&
            b.SetStack(trial,developerMass:developer,allowPickup:shipped,allowSideLoan:side!=0)&&
            a.Stack.RouteKey==b.Stack.RouteKey,"invalid compiled tower");
        var offices=CampaignOffice.Plan(trial);
        if(shipped)Check(offices.Length==0,"ordinary profile inherited the media offices");
        a.Aim(x);b.Aim(x);w.Begin(trial);
        for(int attempt=0;attempt<(side==0?1:2);attempt++)
        {
            Check(attempt==0?a.Release()&&b.Release():a.Retry()&&b.Retry(),"could not dispatch equivalent release");
            pathA.Begin(a,false);pathB.Begin(b,false);
            w.Begin(trial);
            int marks=0,steps=0,max=(int)Math.Ceiling((40+a.MaxDepth*.35)*hz);
            bool used=false;
            while(a.State==Fall.Phase.Falling&&steps++<max)
            {
                // Invoke actual visual choice between the two identical game
                // updates; it receives only the immutable recipe, not Fall.
                a.Tick(1d/hz);pathA.Observe(a);
                for(int p=w.First;p<=w.Last;p++)
                {
                    var from=S.Choose(tower,p,false);var to=S.Choose(trial,p,true);
                    if(p<offices.Length&&offices[p]!=CampaignOffice.Kind.None&&
                        (to.Active||trial[p].Fixture!=FloorFixture.None))
                        throw new InvalidOperationException("office visual conflicts with another replacement or table");
                    if(from.Active||shipped&&to.Active)throw new InvalidOperationException("disabled art/fallback is not inert");
                }
                b.Tick(1d/hz);pathB.Observe(b);w.Sync(b);
                if(side!=0&&!used&&a.OpenedCount>=2)
                {
                    used=true;
                    bool moved=a.TryPushSide(side);
                    Check(moved==b.TryPushSide(side),"visual overlay changed lateral availability");
                    if(moved)moves++;
                }
                Compare(a,b);
                Check(w.Active<=7,"physics/reused visual window grew");
                while(marks<a.Count){SameContact(a.Events[marks],b.Events[marks]);contacts++;marks++;}
            }
            Check(a.State==Fall.Phase.Stopped&&b.State==Fall.Phase.Stopped&&marks==b.Count,"actual route did not terminate");
            bool arrived=pathA.TakeCore(out var hitA);
            Check(arrived==pathB.TakeCore(out var hitB)&&hitA.Seed==hitB.Seed&&hitA.X==hitB.X&&
                hitA.Storey==hitB.Storey&&hitA.DepthMetres==hitB.DepthMetres&&
                hitA.DebugOrProof==hitB.DebugOrProof,"art changed the real terminal");
            bool valid=Core51Evidence.Matches(a,tower,hitA);
            Check(valid==Core51Evidence.Matches(b,trial,hitB)&&
                valid==(arrived&&!developer&&tower.Campaign?.DetachedCore==true),
                "decor changed #51 evidence or certified a debug/flat/stopped run");
            if(valid)validatedCore++;
            for(int i=0;i<tower.FloorCount;i++)Check(a.IsOpen(i)==b.IsOpen(i),"opened slab diverged");
            Check(S.Signature(a)==S.Signature(b),"actual proof signature drifted");
            Check(pathA.Milestones.Completed==pathB.Milestones.Completed&&
                pathA.Milestones.PreCore==pathB.Milestones.PreCore,"cap/target milestone drifted");
            bool earned=CampaignCredits.Evidence(a,out int n,out ulong cabinets);
            Check(earned==CampaignCredits.Evidence(b,out int m,out ulong other)&&n==m&&cabinets==other&&
                earned==(!shipped&&!developer&&tower.Campaign.DetachedCore),"receipt eligibility or inputs changed");
            if(earned)
            {
                var old=CampaignCredits.Settle(default,1,n,cabinets);
                var decorated=CampaignCredits.Settle(default,1,m,other);
                Check(old.Valid&&decorated.Valid&&old.Same(decorated),"first run receipt changed");
                old=CampaignCredits.Settle(old,2,n,cabinets);
                decorated=CampaignCredits.Settle(decorated,2,m,other);
                Check(old.Valid&&decorated.Valid&&old.Same(decorated)&&decorated.Receipt.Credited==0,"repeat paid");
                receipts+=2;
            }
            casts++;
        }
    }
    static void GradePlans(bool micro)
    {
        var count=new int[S.Count+1];var poseMask=new HashSet<S.Swap>();
        int highest=0,lowest=int.MaxValue,eligible=0;
        var starter=new SortedDictionary<int,string>();
        var catalog=new HashSet<ulong>();
        for(int i=0;i<512;i++)
        {
            var t=micro?Micro(Seed(i)):Forge(Seed(i));var map=t.Campaign;
            Check(!S.Choose(t,-1,true).Active&&!S.Choose(t,map.Count,true).Active&&
                !S.Choose(t,map.Core,true).Active&&!S.Choose(t,map.CoreCeiling,true).Active,
                "an edge or Core socket was occupied");
            Check(micro?map.Count==38&&!map.DetachedCore:map.Count==382&&map.DetachedCore&&
                S.ExistingDeepShell(t,map.CoreCeiling)==4&&S.ExistingDeepShell(t,map.Core)==5,
                "detached cap/terminal changed");
            var plan=Enumerable.Range(0,map.Count).Select(j=>S.Choose(t,j,true)).ToArray();
            var repeat=micro?Micro(t.Seed):Forge(t.Seed);
            ulong recipe=14695981039346656037;
            for(int j=0;j<plan.Length;j++)
            {
                var d=plan[j];
                Check(!S.Choose(t,j,false).Active,"deactivated art selected a mount");
                var p=S.Choose(repeat,j,true);
                Check(d.Type==p.Type&&d.X==p.X&&d.Y==p.Y&&d.Z==p.Z&&d.XY==p.XY&&d.Depth==p.Depth&&d.Yaw==p.Yaw,
                    "same seed/Retry changed the art");
                recipe=unchecked((recipe^(uint)((int)p.Type*137+((int)(p.X*1000)&127)))*1099511628211);
                if(!d.Active)continue;
                if(i==0&&!starter.ContainsValue(d.Mesh))starter.Add(j,d.Mesh);
                var ph=map.PhaseAt(j);
                Check(!map.Preview(j,t)&&j!=map.At(ph).First&&j!=map.At(ph).Last&&d.XY>0&&d.Depth>0&&
                    (map.IsUpper(j)==(d.OriginalUpper!=null)),"art in a sacred storey or wrong phase");
                int key=(int)d.Type;count[key]++;poseMask.Add(d);
                if(map.IsUpper(j))
                    Check(t[j].Shell==RoomShell.Office&&d.Type==S.Kind.Office||t[j].Shell==RoomShell.HotelRoom&&d.Type==S.Kind.Hotel||
                        t[j].Shell==RoomShell.Apartment&&d.Type==S.Kind.Home,"lost original competing upper prop");
                else
                {
                    int part=S.ExistingDeepShell(t,j);
                    Check(part==1&&d.Type==S.Kind.Roots||part==2&&d.Type==S.Kind.Geode||part==3&&d.Type==S.Kind.Fossil||
                          part==4&&d.Type>=S.Kind.Basalt,"lost original matching geology prop");
                }
            }
            catalog.Add(recipe);
            int n=plan.Count(x=>x.Active);highest=Math.Max(highest,n);lowest=Math.Min(lowest,n);eligible+=n;
            for(int j=0;j<plan.Length;j++)
            {
                var (lo,hi)=UpperWindow.StreamRange(j,plan.Length);int visible=hi-lo+1,swaps=0,tris=0,slots=0;
                for(int k=lo;k<=hi;k++)
                {
                    var d=plan[k];if(!d.Active)continue;
                    var src=inventory[d.Mesh];swaps++;tris+=src.tris;slots+=src.slots;
                }
                Check(visible<=7&&swaps<=visible,"more than one replacement per bay or more than seven active");
                mostBays=Math.Max(mostBays,visible);mostSwaps=Math.Max(mostSwaps,swaps);
                hotTris=Math.Max(hotTris,tris);hotSlots=Math.Max(hotSlots,slots);
            }
        }
        if(!micro)Check(count.Skip(1).All(x=>x>200)&&catalog.Count==512&&starter.Count==S.Count&&poseMask.SetEquals(S.Poses().Select(q=>q.Move)),
            "lost a genuine prefab or diverse seed or starter test witness");
        Console.WriteLine($"PASS {(micro?"micro":"full")} decor plans 512 seeds {catalog.Count} distinct; replacements {lowest}..{highest} / mean {eligible/512d:F2}, "+
            $"counts [{string.Join(",",count.Skip(1))}] sampled managed poses={poseMask.Count}");
        if(!micro)Console.WriteLine("Starter mount witnesses (0-based): "+string.Join(", ",starter.Select(x=>$"{x.Key}:{x.Value}")));
    }
    static void IsolatedProfiles()
    {
        string Fail()=>throw new InvalidOperationException("visual-only switch contacted a quote or profile");
        var sim=new Fall();
        Check(sim.SetStack(Forge(41)),"could not load current campaign");
        foreach(var flags in new[]{new[]{S.Flag},new[]{"-campaignSlice",S.Flag},
            new[]{"-campaignSlice",S.Flag,Core51PublicEntry.Flag},new[]{"-campaignSlice",S.Flag,Core51Policy.Flag}})
        {
            Check(!CampaignWalletEntry.Allows(flags,true,true,false,sim)&&
                Core51PublicEntry.Open(flags,true,true,false,sim,Fail,Fail).Status==Core51PublicStatus.Off&&
                Core51Policy.Open(flags,true,true,false,sim,Fail,null)==null,
                "visual pilot granted wallet or #51 permission");
        }
        var allowed=new[]{"-campaignSlice",CampaignWalletEntry.Flag,S.Flag};
        Check(CampaignWalletEntry.Allows(allowed,true,true,false,sim)&&
            !CampaignWalletEntry.Allows(allowed,true,true,true,sim)&&
            Core51PublicEntry.Open(allowed,true,true,false,sim,Fail,Fail).Status==Core51PublicStatus.Off,
            "visual pilot altered explicit wallet / diagnosis policy");
        foreach(var shortView in new[]{TowerStack.ComposeRazShortPractice(),ForkLessonProfile.ThreeFloors(
            UpperTower.Compose(41,UpperProfile.Mixed24,Rooms,true,true,true,true))})
            Check(shortView.Campaign==null&&shortView.FloorCount==3&&CampaignOffice.Plan(shortView).Length==0&&
                Enumerable.Range(0,shortView.FloorCount).All(i=>!S.Choose(shortView,i,true).Active),
                "practice was not isolated from campaign art");
        Console.WriteLine("PASS both three-storey practice layouts, wallet and Core51 pilot opt-in boundaries");
    }
    static void Main(string[] args)
    {
        if(args.Length==2&&args[0]=="--poses"){EmitPoses(args[1]);return;}
        if(args.Length==2&&args[0]=="--media-poses"){EmitOfficePoses(args[1]);return;}
        CultureInfo.CurrentCulture=CultureInfo.InvariantCulture;
        ReadArt(args[0]);CheckOfficeKit(args[0]);IsolatedProfiles();GradeOffices();
        GradePlans(false);GradePlans(true);
        for(int i=0;i<64;i++)
        {
            var full=Forge(Seed(i));var micro=Micro(Seed(i));
            foreach(var t in new[]{full,micro})
            {
                for(int lane=0;lane<TowerStack.Lanes;lane++)Run(t,TowerStack.LaneX(lane),20);
                Run(t,t.CertifiedX-.13,20,side:1);Run(t,t.CertifiedX+.13,30,side:-1);
                Run(t,0,20,developer:true);
            }
            var mixed=UpperTower.Compose(Seed(i),UpperProfile.Mixed24,Rooms,true,true,true,true);
            Run(mixed,2.4,60);
            Run(mixed,0,60,side:i%2==0?1:-1);
            Run(UpperTower.Compose(Seed(i),UpperProfile.Trial12,Rooms,true,true,true,true),0,60);
        }
        Check(validatedCore>0&&moves>0&&receipts>0,"did not exercise a real lateral move or receipt");
        Console.WriteLine($"PASS {moves} successful stock lateral moves, {validatedCore} paired #51 terminal witnesses, {receipts} matched in-memory first/repeat CR receipts");
        Console.WriteLine($"PASS {casts} matched physical A/B pairs at 20/30/60Hz including lateral, Retry, closed and true Core, "+
            $"{contacts} exact swept contacts, {checks} checks; active bays {mostBays}/7, observed replacements peak={mostSwaps}, "+
            $"replacement-only peak={hotTris} raw tris/{hotSlots} raw material slots. Counts are not measured GPU time.");
    }
}
