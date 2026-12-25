using System;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Text.Json;
using DropIt;
using K=DropIt.CampaignOffice.Kind;

internal static partial class CampaignDecorAudit
{
    static readonly K[] OfficeKinds={K.BoardLink,K.MediaEdit};

    // Emit the actual runtime policy for Blender. Include the rejected poses,
    // not just a list of the expected good cases, so acceptance can't drift.
    static void EmitOfficePoses(string file)
    {
        var all=from k in OfficeKinds from a in Enumerable.Range(0,5) from b in Enumerable.Range(0,5)
            let d=new FloorDressing(a,b)
            select new {name=k.ToString(),a,b,advance=CampaignOffice.ChairAdvance(k),
                d.OffsetA,d.OffsetB,allowed=CampaignOffice.Fits(k,d)};
        File.WriteAllText(file,JsonSerializer.Serialize(new{limit=Fall.AimLimit,poses=all},
            new JsonSerializerOptions{WriteIndented=true}));
    }

    static void CheckOfficeKit(string path)
    {
        var docs=Path.GetFullPath(Path.Combine(Path.GetDirectoryName(path),"../MediaOffice"));
        var art=Path.Combine(docs,"../../Game/Assets/DropIt/Art/MediaOffice");
        using var report=JsonDocument.Parse(File.ReadAllText(Path.Combine(docs,"MediaOfficeCheck.json")));
        var reference=report.RootElement;
        void Verify(string name,string digest)
        {
            string sha=Convert.ToHexString(SHA256.HashData(File.ReadAllBytes(Path.Combine(art,name))));
            Check(string.Equals(sha,digest,StringComparison.OrdinalIgnoreCase),name+" changed since the mesh audit");
        }
        Verify("palette.json",reference.GetProperty("paletteSha256").GetString());
        using var paint=JsonDocument.Parse(File.ReadAllText(Path.Combine(art,"palette.json")));
        var palette=paint.RootElement.GetProperty("materials").EnumerateArray()
            .Select(m=>m.GetProperty("name").GetString()).ToHashSet(StringComparer.Ordinal);
        foreach(var k in OfficeKinds)
        {
            var export=reference.GetProperty("exports").GetProperty(k.ToString());
            Verify(k+".fbx",export.GetProperty("sha256").GetString());
            var meshes=export.GetProperty("meshes");
            bool board=k==K.BoardLink;
            var expected=new[]{"Office_Back","Office_Chair","Office_Plant","Office_Cabinet",
                board?"Media_Screen":"Media_Console",board?"Media_Camera":"Media_Rack"};
            using var audit=JsonDocument.Parse(File.ReadAllText(Path.Combine(docs,k+"-audit.json")));
            Check(expected.ToHashSet().SetEquals(audit.RootElement.EnumerateArray().Select(p=>p.GetProperty("name").GetString()))
                &&meshes.EnumerateObject().Count()==6&&export.GetProperty("stableReexport").GetBoolean(),
                "unexpected office inventory");
            int tris=0,materials=0;
            foreach(var p in audit.RootElement.EnumerateArray())
            {
                string name=p.GetProperty("name").GetString();
                var recorded=meshes.GetProperty(name);
                var slots=p.GetProperty("slots").EnumerateArray().Select(s=>s.GetString()).ToArray();
                var pivot=p.GetProperty("pivot").EnumerateArray().Select(v=>v.GetDouble()).ToArray();
                int count=p.GetProperty("tris").GetInt32();
                Check(count==recorded.GetProperty("triangles").GetInt32()&&slots.All(palette.Contains)&&
                    slots.SequenceEqual(recorded.GetProperty("slots").EnumerateArray().Select(s=>s.GetString()))&&
                    pivot.SequenceEqual(recorded.GetProperty("pivot").EnumerateArray().Select(v=>v.GetDouble())),
                    "pivot, paint or topology drift for "+k+"/"+name);
                tris+=count;materials+=slots.Length;
            }
            Check((tris,materials)==(board?(23308,43):(28444,42)),"room budget drift");
            for(int i=-1;i<=5;i++)
                for(int j=-1;j<=5;j++)
                    Check(CampaignOffice.Fits(k,new FloorDressing(i,j))==
                        (board?(uint)i<=3&&(uint)j<=3:(uint)i<=2&&j>=1&&j<=4),"nudge whitelist drift");
        }
        Console.WriteLine("PASS 2 office FBX hashes + palette, 12 sockets, geometry and nudge whitelist");
    }

    static void GradeOffices()
    {
        int[] totals=new int[3],presence=new int[3];
        int peak=0,peakSlots=0,peakTris=0,peakShells=0,peakFixtures=0;
        var witnessed=new bool[3,5,5];
        for(int i=0;i<512;i++)
        {
            var t=Forge(Seed(i));var map=t.Campaign;
            var route=t.RouteKey;
            var rooms=new int[UpperPoolDemand.Kinds];var tables=new int[UpperPoolDemand.Fixtures];
            UpperPoolDemand.Read(t,rooms,tables);UpperPoolDemand.Validate(rooms,tables);
            var expected=CampaignOffice.Plan(t);
            var repeat=Forge(Seed(i));
            Check(expected.Length==map.Ground&&expected.SequenceEqual(CampaignOffice.Plan(repeat))&&
                t.RouteKey==route&&repeat.RouteKey==route,"office plan changed a route or replay");
            Check(CampaignOffice.Plan(Micro(Seed(i))).Length==0,"micro inherited an office pilot");
            peakShells=Math.Max(peakShells,rooms.Sum());peakFixtures=Math.Max(peakFixtures,tables.Sum());
            int prev=-10;
            foreach(var k in OfficeKinds)if(expected.Contains(k))presence[(int)k]++;
            for(int j=0;j<expected.Length;j++)
            {
                var k=expected[j];var f=t[j];var d=t.Dressing(j);
                if(k==K.None)continue;
                Check(j>0&&j<map.Ground-1&&j-prev>=4&&map.IsUpper(j)&&!map.Preview(j,t)&&
                    f.Section==FloorSection.Business&&f.Material==FloorMaterial.Plaster&&
                    f.Fixture==FloorFixture.None&&!CampaignDecor.Choose(t,j,true).Active&&
                    (k==K.BoardLink?f.Shell==RoomShell.Meeting&&f.Role==FloorRole.Meeting:
                    f.Shell==RoomShell.Workbench&&f.Role==FloorRole.Workplace)&&CampaignOffice.Fits(k,d),
                    "office overlay in a protected, occupied or unsafe bay");
                witnessed[(int)k,d.SlotA,d.SlotB]=true;prev=j;
                totals[(int)k]++;
            }
            for(int j=0;j<=map.Ground+7;j++)
            {
                var (lo,hi)=UpperWindow.StreamRange(j,t.FloorCount);
                int active=0,slots=0,tris=0;
                for(int p=lo;p<=hi&&p<expected.Length;p++)
                {
                    if(expected[p]==K.None)continue;
                    bool board=expected[p]==K.BoardLink;
                    active++;slots+=board?43-28:42-34;tris+=board?23308-14700:28444-19228;
                }
                Check(active<=2&&hi-lo<7,"room art exceeded hot window");
                peak=Math.Max(peak,active);peakSlots=Math.Max(peakSlots,slots);peakTris=Math.Max(peakTris,tris);
            }
            if(i==0)
            {
                foreach(var k in OfficeKinds)Check(expected.Contains(k),"missing starter room sample");
                Console.WriteLine("Starter media (1-based): "+string.Join(", ",Enumerable.Range(0,expected.Length)
                    .Where(p=>expected[p]!=K.None).Select(p=>$"{p+1}:{expected[p]}")));
            }
        }
        foreach(var k in OfficeKinds)
        {
            for(int a=0;a<5;a++)for(int b=0;b<5;b++)
                Check(witnessed[(int)k,a,b]==CampaignOffice.Fits(k,new FloorDressing(a,b)),
                    "a certified pair has no seeded witness");
            Console.WriteLine($"PASS {k} {totals[(int)k]} appearances / 512 full towers, mean {totals[(int)k]/512d:F2} of 150, present on {presence[(int)k]} seeds");
        }
        Check(peak==2&&presence[1]>490&&presence[2]>400,"lost meaningful coverage");
        Console.WriteLine($"PASS office hot peak {peak}/7, net +{peakTris} raw tris, +{peakSlots} material slots; original pools <= {peakShells} shells/{peakFixtures} fixtures");
    }
}
