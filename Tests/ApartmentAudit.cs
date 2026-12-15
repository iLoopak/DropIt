using System;
using System.Collections.Generic;
using System.IO;
using System.Globalization;
using System.Linq;
using System.Security.Cryptography;
using System.Text.Json;
using DropIt;
using UnityEngine;

// A portable contract test for the *actual* FBX audit and the compiled
// placement table. This is not a miniature physics or a Unity render test.
static class ApartmentAudit
{
    readonly record struct Pivot(double X,double Y,double Z)
    {
        public static Pivot operator +(Pivot a,Pivot b)=>new(a.X+b.X,a.Y+b.Y,a.Z+b.Z);
        public static Pivot operator -(Pivot a,Pivot b)=>new(a.X-b.X,a.Y-b.Y,a.Z-b.Z);
        public bool Near(Pivot w,double t=.000015)
            => Math.Abs(X-w.X)<=t&&Math.Abs(Y-w.Y)<=t&&Math.Abs(Z-w.Z)<=t;
    }
    readonly record struct Box(Pivot Low,Pivot High)
    {
        public Box At(Pivot offset)=>new(Low+offset,High+offset);
        public bool Intersects(Box b)=>Low.X<=b.High.X&&High.X>=b.Low.X&&Low.Y<=b.High.Y&&
            High.Y>=b.Low.Y&&Low.Z<=b.High.Z&&High.Z>=b.Low.Z;
    }

    static void Check(bool success,string reason)
    {
        if(!success)throw new InvalidOperationException(reason);
    }
    static Pivot Read(JsonElement triple)=>new(triple[0].GetDouble(),triple[1].GetDouble(),triple[2].GetDouble());
    static Pivot[] Propose(int layout)
        =>Enumerable.Range(0,ApartmentSockets.PartCount).Select(part=>
        {
            var (x,y,z)=ApartmentSockets.Position(layout,part);
            return new Pivot(x,y,z);
        }).ToArray();

    public static void Main(string[] args)
    {
        if(args.Length!=1)throw new ArgumentException("Pass the repo root after --.");
        string source=Path.Combine(args[0],"ArtSource","Wave07Apartment");
        string art=Path.Combine(args[0],"Game","Assets","DropIt","Art","Wave07Apartment");
        using var import=JsonDocument.Parse(File.ReadAllText(Path.Combine(source,"Apartment-audit.json")));
        using var recorded=JsonDocument.Parse(File.ReadAllText(Path.Combine(source,"ApartmentCheck.json")));
        using var authored=JsonDocument.Parse(File.ReadAllText(Path.Combine(source,"Apartment-layouts.json")));
        using var palette=JsonDocument.Parse(File.ReadAllText(Path.Combine(art,"palette.json")));
        var proof=recorded.RootElement.GetProperty("Apartment");
        using var stream=File.OpenRead(Path.Combine(art,"Apartment.fbx"));
        Check(Convert.ToHexString(SHA256.HashData(stream)).Equals(proof.GetProperty("sha256").GetString(),
                    StringComparison.OrdinalIgnoreCase),"actual FBX no longer matches Blender evidence");
        Check(proof.GetProperty("stableFreshReexport").GetBoolean(),"Blender evidence incomplete");
        var a=import.RootElement.EnumerateArray().ToDictionary(p=>p.GetProperty("name").GetString()!);
        var layouts=authored.RootElement.GetProperty("layouts");
        Check(a.Count==7&&ApartmentSockets.PartCount==6&&ApartmentSockets.LayoutCount==3,"wrong module or layout count");
        var declared=palette.RootElement.GetProperty("materials").EnumerateArray()
            .Select(m=>m.GetProperty("name").GetString()!).ToHashSet();
        var referenced=a.Values.SelectMany(p=>p.GetProperty("slots").EnumerateArray())
            .Select(m=>m.GetString()!).ToHashSet();
        Check(referenced.SetEquals(declared)&&declared.Count==15,"FBX material slots and palette drifted");
        var back=a[ApartmentSockets.Back];
        Check(Read(back.GetProperty("min")).Near(new(-6,0,-1.35))&&Read(back.GetProperty("max")).Near(new(6,5.35,2.85)),
            "shell envelope drifted");

        var profiles=new[]{"reader","lookout","quiet"};
        var pivots=profiles.Select((_,layout)=>Propose(layout)).ToArray();
        var boxes=new Box[pivots.Length,ApartmentSockets.PartCount];
        int pairs=0;double rear=double.PositiveInfinity;
        for(int layout=0;layout<pivots.Length;layout++)
        {
            for(int part=0;part<ApartmentSockets.PartCount;part++)
            {
                string name=ApartmentSockets.PartName(part);
                var actual=pivots[layout][part];
                Check(actual.Near(Read(layouts.GetProperty(profiles[layout]).GetProperty(name))),"generated socket drift: "+name);
                var partMesh=a[name];var meshPivot=Read(partMesh.GetProperty("pivot"));
                if(layout==0)Check(actual.Near(meshPivot),"reader is not the imported composition");
                var b=new Box(Read(partMesh.GetProperty("min")),Read(partMesh.GetProperty("max"))).At(actual-meshPivot);
                Check(b.Low.X>=-5.62&&b.High.X<=5.62&&b.Low.Y>=-.00001&&b.High.Y<=5.07&&
                    b.Low.Z>=1.17&&b.High.Z<=2.74,"socket leaves quiet rear zone: "+name);
                if(part<4)Check(Math.Abs(b.Low.Y)<.00001,"furniture foot no longer on the slab: "+name);
                rear=Math.Min(rear,b.Low.Z);
                for(int j=0;j<part;j++)
                {
                    Check(!b.Intersects(boxes[layout,j]),"overlap in "+profiles[layout]+": "+name);
                    pairs++;
                }
                boxes[layout,part]=b;
            }
        }

        // Stress recycled anchors, including return to the first composition.
        // This fixture deliberately doesn't duplicate UpperTower's selection
        // algorithm: it exercises legal style IDs and all style transitions.
        var seen=new HashSet<(int from,int to)>();
        int moves=0;
        var recycled=new Transform();
        for(int part=0;part<ApartmentSockets.PartCount;part++)
        {
            var p=pivots[0][part];
            recycled.Pivots.Add(ApartmentSockets.PartName(part),new Vector3((float)p.X,(float)p.Y,(float)p.Z));
        }
        var runtime=new ApartmentDressing(recycled);
        Check(runtime.ActiveLayout==-1,"unplaced dressing reported an active style");
        foreach(int invalid in new[]{-1,ApartmentSockets.LayoutCount})
        {
            bool refused=false;
            try{runtime.Apply(invalid);}catch(ArgumentOutOfRangeException){refused=true;}
            Check(refused&&runtime.ActiveLayout==-1,"bad style ID mutated the view");
        }
        for(int seed=0;seed<256;seed++)
        {
            var rng=new Random(seed);
            int next=0;
            for(int pass=0;pass<33;pass++)
            {
                int was=next;
                next=pass%8==0?0:rng.Next(ApartmentSockets.LayoutCount);
                runtime.Apply(next);
                Check(runtime.ActiveLayout==next,"room did not identify its applied layout");
                for(int part=0;part<ApartmentSockets.PartCount;part++)
                {
                    var p=recycled.Pivots[ApartmentSockets.PartName(part)];
                    Check(new Pivot(p.x,p.y,p.z).Near(pivots[next][part]),"placement accumulates on a recycled slot");
                    moves++;
                }
                seen.Add((was,next));
            }
        }
        Check(seen.Count==9,"test failed to exercise all layout transitions");
        Check(pivots.Select(p=>p[0].X).Distinct().Count()==3&&
              pivots.Select(p=>p[4].X).Distinct().Count()==3,"all layouts show the same living-room silhouette");
        Console.WriteLine($"PASS Apartment: 3 layouts; 7 original meshes; {pairs} disjoint pairs; rear zone {rear.ToString("0.000000",CultureInfo.InvariantCulture)} m; " +
                          $"256 deterministic stress seeds, {seen.Count} layout transitions, {moves} placements.");
    }
}
