using System;
using DropIt;
using V=DropIt.PowerCordShape.V;
using Slab=DropIt.PowerCordShape.Slab;
using Path=DropIt.PowerCordShape;

internal static class PowerCordAudit
{
    static int checks, on, off, coiled, stacked, legacy;
    static float highest;
    static readonly Slab[] bands=new Slab[24];
    static readonly V[] raw=new V[Path.Knots], rope=new V[Path.RouteCapacity];
    static string context;
    static void Check(bool success,string error)
    {
        checks++;
        if(!success)throw new InvalidOperationException($"{error} [{context}]");
    }
    static bool Near(V a,V b)=> (a-b).Size<.0002f;
    static V Rot(V p,float z)
    {
        float a=z*MathF.PI/180;
        float cs=MathF.Cos(a),sn=MathF.Sin(a);
        float x=p.X*cs-p.Y*sn,y=p.X*sn+p.Y*cs;
        const float ax=MathF.PI/180,ay=17*MathF.PI/180;
        float v=y*MathF.Cos(ax)-p.Z*MathF.Sin(ax),w=y*MathF.Sin(ax)+p.Z*MathF.Cos(ax);
        return new V(x*MathF.Cos(ay)+w*MathF.Sin(ay),v,-x*MathF.Sin(ay)+w*MathF.Cos(ay));
    }
    static int Bands(Fall f,double now)
    {
        int n=f.LowestAuthoredFloor+1;
        for(int i=0;i<n;i++)
        {
            float y=(float)Fall.SlabY(i);
            bands[i]=new Slab(y-.71f,y+.018f,0,1.20f,false);
        }
        for(int j=0;j<f.Count;j++)
        {
            var hit=f.Events[j];
            if(hit.IsFixture||!hit.Open||!f.IsOpen(hit.Floor)||hit.Time+ImpactChoreography.OpenAt>now)continue;
            var old=bands[hit.Floor];
            bands[hit.Floor]=new Slab(old.Low,old.High,(float)hit.X,old.Half,true);
        }
        return n;
    }
    static void Validate(V start,Path.Pose actual,int n,Slab[] slabs,int count,bool enforceLength=true)
    {
        Check(n>1&&Near(start,rope[0])&&Near(actual.Tail,rope[n-1]),"unattached tube or trailing plug");
        var length=Path.Arc(rope,n);
        if(enforceLength)Check(length<=Path.MaxLength,"unbounded cable");
        Check(Path.Clear(actual.Tail,actual.Tail+actual.Forward*Path.PlugReach,slabs,count,Path.PlugRadius),
            "plug cannot hang clear");
        for(int i=1;i<n;i++)
            Check(rope[i].Finite&&Path.Clear(rope[i-1],rope[i],slabs,count,Path.TubeRadius+.028f),
                "routed tube violates slab or enclosing room");
    }
    static void ForcedLateral()
    {
        context="forced lateral across two independent slabs";
        var a=new V(.1f,1.45f,-.3f);
        var b=new V(.15f,-8.25f,-.44f);
        var cases=new[]{new Slab(-.65f,0,-1.47f,.83f,true),new Slab(-6.65f,-6,1.64f,.81f,true)};
        Check(!Path.Clear(a,b,cases,2,.07f),"bad synthetic setup");
        raw[0]=a;raw[1]=b;
        int n=Path.Route(raw,2,cases,2,rope);
        Check(n==6,"two differently centred apertures did not get four actual pins");
        Validate(a,new Path.Pose(b,new V(0,-1,0)),n,cases,2,enforceLength:false);
        Check(rope[1].X<-.6f&&rope[2].X<-.6f&&rope[3].X>.7f&&rope[4].X>.7f,"pin order or old aperture reused");
        int finite=Path.Build(a,new V(1,0,0),new Path.Pose(b,new V(0,-1,0)),cases,2,raw,rope,out var real,out var reeled);
        Check(finite==0||reeled||(real.Tail-b).Size>3,"held the plug across two whole storeys by stretching");
        if(finite>0)Validate(a,real,finite,cases,2);
        raw[0]=a;raw[1]=b;
        cases[1]=new Slab(-6.65f,-6,1.64f,.81f,false);
        Check(Path.Route(raw,2,cases,2,rope)==0,"a nonexistent lower opening admitted a visible cord");
        raw[0]=new V(-4,-.3f,-.4f);
        raw[1]=new V(-4,1.9f,-.4f);
        Check(Path.Route(raw,2,cases,2,rope)==0,"clamped the actual washer port instead of retracting");
        raw[0]=new V(5.89f,.8f,-.4f);
        raw[1]=new V(6.7f,1.3f,-.4f);
        Check(Path.Route(raw,2,cases,2,rope)==0,"line outside world limits");
    }

    static void Sample(Fall f,float rest,bool still,bool strict=false)
    {
        bool aiming=f.State==Fall.Phase.Aiming,landed=f.State==Fall.Phase.Stopped;
        var last=f.Count>0?f.Events[f.Count-1]:default;
        float age=f.Count>0?(float)(f.Time+rest-last.Time):8;
        float jolt=age<.34f?MathF.Exp(-age*12):0;
        float flex=landed?.058f*(age<.032f?Math.Min(1,age/.032f):MathF.Exp(-20*(age-.032f))):0;
        float bounce=landed?.16f*MathF.Abs(MathF.Sin(age*23))*MathF.Exp(-age*9):0;
        float tilt=(aiming?0:MathF.Sin(((float)f.Time+rest)*3.1f)*(float)f.Velocity*1.25f)+
            jolt*9*MathF.Sin(age*30);
        V port=new V((float)f.X,(float)f.Bottom+Fall.BodyHalfHeight+bounce-flex,0)+Rot(new V(1.026f,.32f,.11f),tilt);
        var normal=Rot(new V(1,0,0),tilt);
        var asked=Path.Plug(port,normal,(float)f.AimX,(float)f.Time,aiming,landed,rest,
            landed?(float)last.Speed:(float)f.Velocity,still);
        int n=Bands(f,f.Time+rest);
        int used=Path.Build(port,normal,asked,bands,n,raw,rope,out var actual,out var reeled);
        float length=Path.Arc(rope,used);
        if(aiming||strict)
            Check(used>1&&(!aiming||actual.Seated&&Near(actual.Tail,Path.SocketTail((float)f.AimX)))&&
                (!landed||!actual.Seated),"obvious plugged/detached pose missing");
        if(used>1)
        {
            Validate(port,actual,used,bands,n);
            if(reeled)coiled++;
            highest=Math.Max(highest,length);
            if(!aiming&&f.Time>.08)
                Check(!actual.Seated && (!landed||rest<.85f||actual.Tail.Y<port.Y+.40f),
                    "kept the plug latched in flight or final rest");
            on++;
        }
        else off++;
    }

    static void Run(TowerStack tower, double aim,bool still,bool board=false)
    {
        var f=new Fall();
        if(tower!=null)f.SetStack(tower);
        else if(board)f.PlaceBoard(Fall.BoardPlacement.Right);
        else f.SetLayout(TowerLayout.FromSeed(13));
        context=$"seed={tower?.Seed} aim={aim} reduced={still} board={board}";
        f.HitPause=!still;
        f.Aim(aim);Sample(f,0,still);
        double initialAim=f.AimX;
        f.Release();Sample(f,0,still,true);
        int i=0;
        while(f.State==Fall.Phase.Falling&&i++<5000)
        {
            f.Tick(i%41==2?.101:1d/60);
            Sample(f,0,still);
        }
        Check(f.State==Fall.Phase.Stopped&&(tower==null||f.StopFloor==tower.PredictStopFloor(initialAim)),
            "changed solver from input/art");
        Sample(f,.88f,still,tower!=null);
        f.Retry();
        Check(f.Count==0&&f.Depth==0,"dirty retry");
        Sample(f,0,still,true);
        if(tower==null)legacy++;else stacked++;
    }
    static void Main()
    {
        ForcedLateral();
        for(uint i=0;i<32;i++)
        {
            var t=UpperTower.Compose(unchecked(i*0x9e3779b9u),UpperProfile.Mixed24,3839,true,true,true,true);
            foreach(double x in new[]{-3,TowerStack.LaneX(1),0,TowerStack.LaneX(3),3,t.CertifiedX})
                Run(t,x,i%2==1);
        }
        for(int j=0;j<20;j++)
        {
            Run(null,-.6+j*.065,j%2==1,board:true);
            Run(null,-3+j*6.0/19,j%2==1);
        }
        Console.WriteLine($"PASS cord: {stacked} true Mixed24 drops, {legacy} legacy/board drops; 2-slab synthetic route, withheld aperture and wall proofs; {on} safe visible, {coiled} reeled, {off} safely withheld; max {highest:F3}m; checks={checks}");
    }
}
