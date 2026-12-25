using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using DropIt;
using UnityEngine;

internal static partial class StrataAudit
{
    static void TransitionAudit(string path,int n,bool momentum=false)
    {
        uint seed=41;int normal=0,quietFrames=0,post=0,postSeveral=0,restored=0,allContacts=0,rebases=0;float maxJump=0,minMargin=1,minBodyMargin=1,maxScreenDelta=0;int roofInFrame=0;
        Directory.CreateDirectory(path);
        for(int k=0;k<n;k++,seed=unchecked(seed*1664525u+1013904223u))
        {
            var t=Tower(seed);var funds=TravelFunds(t);
            foreach(int direction in new[]{-1,1})
            {
                var a=TravelBody(t,funds);var view=new ExcursionView(new Material(null));bool launched=false,exported=false,locked=false;int traceFrames=0,postContacts=0;
                string key=seed+"-"+(direction<0?"west":"east");var frames=new List<string>{"t\tage\tpost\trank\taspect\tquiet\tactive\tpx\tpy\tpz\tcx\tcy\tcz\tfx\tfy\tfz\tperspective\tblend\tmargin\tfov\tyaw\tpitch\tstock"};
                // The exact same physical body and actual renderer are used in
                // both variants. Sample every 1/60 s; use all aspect ratios.
                ExcursionView.Shot[] previous=new ExcursionView.Shot[ExteriorAspects.Length];
                bool previousAir=false,havePrevious=false;var lastX=new float[ExteriorAspects.Length];var lastY=new float[ExteriorAspects.Length];
                void Record(Fall z,double rest)
                {
                    var v=z.OutsideFlight;if(v==null)return;
                    double age=z.Time-v.Start,after=z.InExcursion?0:z.Time+rest-v.Start-v.Duration;
                    // Keep the entire transfer, and follow up to the third actual
                    // deck below the roof (or the true stop if blocked earlier).
                    if(!z.InExcursion&&z.SurveyRank>v.Rank+4&&after>1.55)return;
                    if(after>18)return;
                    var body=z.InExcursion?ExcursionView.PositionOf(v,age,false):new ExcursionView.BodyArt((float)z.X,(float)z.Bottom+Fall.BodyHalfHeight,0,0,17);
                    float shift=z.ExcursionGap>0?(float)v.Offset:0;

                    if(!exported&&z.InExcursion&&age>.14)
                    {
                        view.Present(z,rest);
                        var world=GameObject.All.Where(g=>g.activeInHierarchy&&g.GetComponent<MeshFilter>()!=null).Select(g=>
                        {var m=g.GetComponent<MeshFilter>().sharedMesh;return new {name=g.name,group=g.transform.parent?.gameObject.name??"",vertices=m.Vertices.Select(p=>(p+g.transform.World).Array).ToArray(),triangles=m.Triangles.ToArray()};}).ToArray();
                        File.WriteAllText(Path.Combine(path,key+".world.json"),JsonSerializer.Serialize(world));exported=true;
                    }
                    for(int i=0;i<ExteriorAspects.Length;i++)
                    {
                        float ar=ExteriorAspects[i];
                        // Exact stock falling focus/size inputs, without the
                        // optional positional stock shake and stopped survey pan.
                        float stockSize=Math.Clamp(Math.Max(7.44f,7.4f/Math.Max(.85f,ar)),6.5f,10.72f);
                        if(z.State==Fall.Phase.Stopped)stockSize-=.79f*(float)Math.Clamp(rest/.46,0,1);
                        var focus=new Vector3(0,(float)z.Bottom-.70f,0);
                        foreach(bool quiet in new[]{false,true})
                        {
                            var sh=view.Camera(z,rest,ar,quiet,focus,stockSize);
                            var qbody=quiet&&z.InExcursion?ExcursionView.PositionOf(v,age,true):body;
                            var proj=sh.Project(new Vector3(qbody.X,qbody.Y,qbody.Z),ar);
                            float margin=1-Math.Max(Math.Abs(proj.x),Math.Abs(proj.y));
                            Check(float.IsFinite(margin)&&margin>.015f&&proj.depth>0,"transition clipped body");minMargin=Math.Min(minMargin,margin);
                            foreach(int dx in new[]{-1,1})foreach(int dy in new[]{-1,1})foreach(int dz in new[]{-1,1})
                            {
                                var p=sh.Project(new Vector3(qbody.X+dx*1.12f,qbody.Y+dy*1.18f,qbody.Z+dz*1.08f),ar);
                                float m=1-Math.Max(Math.Abs(p.x),Math.Abs(p.y));minBodyMargin=Math.Min(minBodyMargin,m);
                                Check(m>.005f&&p.depth>0,"conservative body bounding box clipped");
                            }
                            if((z.InExcursion&&age>=v.Duration-1.10||!z.InExcursion&&after<=.42)&&sh.Blend>.2)
                            {
                                var roof=sh.Project(new Vector3((float)v.Offset-shift,(float)v.EndY+.5f,-1.80f),ar);
                                Check(roof.depth>0&&Math.Abs(roof.x)<.99f&&Math.Abs(roof.y)<.99f,"roof target left frame during docking");roofInFrame++;
                            }
                            if(!quiet)
                            {
                                normal++;if(!z.InExcursion)post++;
                                if(havePrevious)
                                {float jump=Math.Max(Math.Abs(proj.x-lastX[i]),Math.Abs(proj.y-lastY[i]));maxScreenDelta=Math.Max(maxScreenDelta,jump);Check(jump<.19f,"screen motion abrupt at 60Hz");}
                                lastX[i]=proj.x;lastY[i]=proj.y;
                                if(havePrevious&&previousAir!=z.InExcursion)
                                {
                                    var prior=previous[i];var old=prior.Project(new Vector3(qbody.X+shift,qbody.Y,qbody.Z),ar);
                                    float jump=Math.Max(Math.Abs(old.x-proj.x),Math.Abs(old.y-proj.y));
                                    Check(jump<.12,"rebase jumped");maxJump=Math.Max(maxJump,jump);rebases++;
                                }
                                previous[i]=sh;
                                if(!z.InExcursion&&sh.Blend==0)restored++;
                            }
                            else quietFrames++;
                            // Present is driven by actual camera blend. For 05
                            // quiet mode kept exterior geometry until normal
                            // blend ended; 06 may restore it immediately.
#if BASELINE05
                            view.Present(z,rest);
#else
                            view.Present(z,rest,quiet);
#endif
                            bool active=GameObject.All.Any(g=>g.activeInHierarchy&&g.GetComponent<MeshFilter>()!=null);
                            bool stock=!active;
                            var position=sh.Position+new Vector3(shift,0,0);
                            frames.Add(FormattableString.Invariant($"{z.Time+rest:R}\t{age:R}\t{after:R}\t{z.SurveyRank}\t{ar:R}\t{(quiet?1:0)}\t{(active?1:0)}\t{qbody.X+shift:R}\t{qbody.Y:R}\t{qbody.Z:R}\t{position.x:R}\t{position.y:R}\t{position.z:R}\t{sh.Forward.x:R}\t{sh.Forward.y:R}\t{sh.Forward.z:R}\t{(sh.Perspective?1:0)}\t{sh.Blend:R}\t{margin:R}\t{sh.Fov:R}\t{sh.Yaw:R}\t{sh.Pitch:R}\t{(stock?1:0)}"));
                        }
                    }
                    previousAir=z.InExcursion;havePrevious=true;traceFrames++;
                    if(!z.InExcursion)postContacts=Math.Max(postContacts,z.Events.Take(z.Count).Count(h=>!h.IsFixture&&h.Storey>=v.Rank));
                }
                Drop(a.f,a.b,a.s,t.CertifiedX,false,60,false,sample:z=>
                {
                    if(z.State!=Fall.Phase.Falling&&z.OutsideFlight==null)return;
                    if(!launched&&z.CanExcursion(direction)){Check(a.b.UseExcursion(z,direction,true),"manual launch");launched=true;}
                    if(z.OutsideFlight!=null)
                    {
                        if(momentum&&!locked&&z.CanExcursionMomentum&&z.OutsideFlight.MomentumQualityAt(z.Time-z.OutsideFlight.Start)>.995)
                        {Check(a.b.UseExcursionMomentum(z,true),"momentum transition actual lock");locked=true;}
                        Record(z,0);
                    }
                });
                if(a.f.OutsideFlight==null)throw new Exception("no real landing");
                if(a.f.Time-a.f.OutsideFlight.Start-a.f.OutsideFlight.Duration<1.55)
                    for(int j=1;j<=96;j++)Record(a.f,j/60.0);
                Check(launched&&exported&&a.f.ProvesExcursion()&&postContacts>=1,"whole flight witness");
                if(momentum&&direction<0)Check(locked,"actual west transition lock was missed");
                allContacts+=postContacts;if(postContacts>=4)postSeveral++;
                File.WriteAllLines(Path.Combine(path,key+".frames.tsv"),frames);
                Console.WriteLine($"{key}: {traceFrames} measured frames, {postContacts} real receiving contacts within watched transition.");
                view.Dispose();GameObject.All.Clear();
            }
        }
        Console.WriteLine($"TRANSITION {(momentum?"MOMENTUM":"BASELINE")}: {2*n} real flights; {normal} moving/landed projections, {quietFrames} reduced; {post} real post-impact camera samples, {restored} original-cutaway samples; {rebases} origin rebase comparisons max {maxJump:F4}, min normalized centre margin {minMargin:F3}, conservative body margin {minBodyMargin:F3}; max consecutive 60Hz screen delta {maxScreenDelta:F3}, {roofInFrame} framed roof targets. {postSeveral}/{2*n} routes with >=4 genuine receiving Contacts during follow-through, {allContacts} monitored roof/next deck contacts; shallower stops retained.");
    }
}
