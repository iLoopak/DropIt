using System;
using DropIt;
using V=DropIt.PowerCordShape.V;
using Slab=DropIt.PowerCordShape.Slab;
using Path=DropIt.PowerCordShape;

internal static class PowerCordAudit
{
    static int checks, shown, stoppedSafe, clipped, stacked, legacy, moved, peak, clippedDeepOld, movedOld, nearAngle, hiddenWhole;
    static float minRearGap=float.PositiveInfinity;
    static readonly Slab[] bands=new Slab[123];
    static readonly V[] rope=new V[Path.RouteCapacity], complete=new V[2048], partial=new V[Path.RouteCapacity];
    static string context;
    static void Check(bool success,string error)
    {
        checks++;
        if(!success)throw new InvalidOperationException($"{error} [{context}]");
    }
    static bool Near(V a,V b)=>(a-b).Size<.0002f;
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
            if(!old.Open)bands[hit.Floor]=new Slab(old.Low,old.High,(float)hit.X,old.Half,true);
        }
        return n;
    }
    static void Validate(Path.Path shot,V[] view,Slab[] slabs,int count,float lo,float hi)
    {
        Check(shot.Metres>0&&shot.Rings!=1,"partial path could not describe visible prefix");
        for(int i=0;i<shot.Rings;i++)
        {
            var p=view[i];
            Check(p.Finite&&p.Y>=lo-1e-4f&&p.Y<=hi+1e-4f,"tube outside visible upload band");
            if(i>0)Check(Path.Clear(view[i-1],p,slabs,count,.075f),"closed/shifted slab or rear wall clipped");
        }
    }
    static void ForcedLateral()
    {
        context="roof prefix through multiple independent offset holes";
        var a=Path.SocketTail(.1f);
        var b=new V(.15f,-8.25f,-.21f);
        var cases=new[]{new Slab(-.65f,0,-1.47f,.83f,true),new Slab(-6.65f,-6,1.64f,.81f,true)};
        Check(!Path.Clear(a,b,cases,2,.07f),"synthetic line would already be clear");
        var p=Path.Build(a,b,new V(1,0,0),0,true,cases,2,-20,20,rope);
        Check(p.Attached&&p.OpenPasses==2&&Near(a,rope[0])&&Near(b,p.Tip),"roof and washer not attached through both real gaps");
        Validate(p,rope,cases,2,-20,20);
        int first=0,second=0;
        for(int i=0;i<p.Rings;i++)
        {
            if(rope[i].Y>.08f&&rope[i].Y<.11f||rope[i].Y<-.70f&&rope[i].Y>-.76f)
                if(rope[i].X<-1.46f)first++;
            if(rope[i].Y>-5.92f&&rope[i].Y<-5.88f||rope[i].Y<-6.70f&&rope[i].Y>-6.76f)
                if(rope[i].X>1.63f)second++;
        }
        Check(first>=2&&second>=2,"did not pin both padded faces to actual two distinct X values");
        cases[1]=new Slab(-6.65f,-6,1.64f,.81f,false);
        p=Path.Build(a,b,new V(1,0,0),0,true,cases,2,-20,20,rope);
        Validate(p,rope,cases,2,-20,20);
        Check(!p.Attached&&p.OpenPasses==1&&p.BlockedBy==1&&p.Tip.Y>-6&&Near(rope[0],a),
            "lost valid upper line or crossed a missing lower aperture");
        var below=Path.Build(a,b,new V(1,0,0),0,true,cases,2,-10,-6.1f,rope);
        Check(!below.Attached&&below.Rings==0,"ordinary fallback pretends a downstream disconnected cable exists");
        var outside=Path.Build(a,new V(6.7f,-3,-.4f),new V(1,0,0),0,true,cases,2,-20,20,rope);
        Check(!outside.Attached&&outside.Rings>2&&outside.OpenPasses==1,
            "out-of-bounds port caused entire top prefix to vanish or clipped wall");
    }
    static void LongWindow()
    {
        context="121 synthetic 6m floors alternating real aperture centres (no more game floors claimed)";
        for(int i=0;i<121;i++)bands[i]=new Slab(-6*i-.69f,-6*i,(i%3-1)*1.77f,1.2f,true);
        V top=Path.SocketTail(-.41f),port=new V(1.11f,-726.4f,.18f);
        var all=Path.Build(top,port,new V(1,0,0),71,false,bands,121,port.Y-5,top.Y+5,complete);
        Check(all.Attached&&all.OpenPasses==121&&all.Metres>735&&Near(top,complete[0])&&Near(port,all.Tip),"virtual spool lost its long roof-to-port path");
        Validate(all,complete,bands,121,port.Y-5,top.Y+5);
        for(int j=0;j<=121;j++)
        {
            float low=j*-6-11.34f, high=j*-6+10.3f;
            var shown=Path.Build(top,port,new V(1,0,0),71,false,bands,121,low,high,partial);
            Check(shown.Attached&&shown.Metres==all.Metres&&shown.OpenPasses==all.OpenPasses&&
                shown.Rings>1&&shown.Rings<=60,"camera position changed underlying path or uploaded distant geometry");
            Validate(shown,partial,bands,121,low,high);
            int idx=1;
            for(int i=0;i<shown.Rings;i++)
            {
                while(idx<all.Rings-1&&complete[idx].Y>partial[i].Y+1e-4f)idx++;
                V a=complete[idx-1], b=complete[idx];
                float d=b.Y-a.Y;
                V expected=Math.Abs(d)<1e-5f?b:a+(b-a)*Math.Clamp((partial[i].Y-a.Y)/d,0,1);
                Check(Near(expected,partial[i]),"camera window teleported or reshaped prior cable");
            }
        }
    }
    static Path.Path Sample(Fall f,float rest,bool still,bool strict=false,WasherSpinTiming spin=null)
    {
        bool aiming=f.State==Fall.Phase.Aiming,landed=f.State==Fall.Phase.Stopped;
        var last=f.Count>0?f.Events[f.Count-1]:default;
        float age=f.Count>0?(float)(f.Time+rest-last.Time):8;
        float jolt=age<.34f?MathF.Exp(-age*12):0;
        float flex=landed?.058f*(age<.032f?Math.Min(1,age/.032f):MathF.Exp(-20*(age-.032f))):0;
        float bounce=landed?.16f*MathF.Abs(MathF.Sin(age*23))*MathF.Exp(-age*9):0;
        float tilt=(aiming?0:MathF.Sin(((float)f.Time+rest)*3.1f)*(float)f.Velocity*1.25f)+
            jolt*9*MathF.Sin(age*30);
        var spinPose=spin?.Read(f.Time,still,landed,f.Bottom-f.NextSurface)??default;
        V WorldDirection(V v)
        {
            float roll=spinPose.Roll*MathF.PI/180,pitch=spinPose.Pitch*MathF.PI/180;
            float c=MathF.Cos(roll),s=MathF.Sin(roll);
            float y=s*v.X+c*v.Y;
            return Rot(new V(c*v.X-s*v.Y,MathF.Cos(pitch)*y-MathF.Sin(pitch)*v.Z,
                MathF.Sin(pitch)*y+MathF.Cos(pitch)*v.Z),tilt);
        }
        V centre=new V((float)f.X,(float)f.Bottom+Fall.BodyHalfHeight+bounce-flex,0);
        var rear=new Path.Rear(centre,WorldDirection(new V(1,0,0)),WorldDirection(new V(0,1,0)),WorldDirection(new V(0,0,1)));
        V port=rear.Terminal,top=Path.SocketTail((float)f.AimX),back=WorldDirection(new V(0,0,1));
        int n=Bands(f,f.Time+rest);
        float lo=port.Y-13.72f,hi=port.Y+13.72f;
        var p=Path.Build(top,port,back,(float)f.Time+rest,aiming||still,bands,n,lo,hi,rope,rear);
        if(strict||aiming)Check(p.Rings>1&&p.Attached&&Near(p.Tip,port),"normal pose lacks seated continuous cord");
        for(int i=1;i<p.Rings;i++)Check(rear.Clears(rope[i-1],rope[i]),"tube envelope hit live-art casing");
        if(p.Attached)
        {
            Check(rear.Clears(rear.Guide,rear.Elbow)&&rear.Clears(rear.Elbow,rear.Tuck)&&rear.Clears(rear.Tuck,port),
                "guide/connector segment crossed rotated casing");
            float clear=rear.Local(port).Z-Path.Rear.BoxBack-Path.TubeRadius;
            minRearGap=MathF.Min(minRearGap,clear);
            Check(clear>.115f,"terminal too close to rear shell, except the dedicated seating collar");
        }
        if(Math.Abs(spinPose.Roll)>1f||Math.Abs(spinPose.Pitch)>1f)nearAngle++;
        if((f.Depth>=84&&f.Depth<89)||f.SideLoan==Fall.SideLoanPhase.Moving)
        {
            // A: exact bbbee56 endpoint and route; B above uses same simulator,
            // per-frame casing transform, position/camera/surface contacts.
            var oldPort=centre+Rot(new V(1.026f,.32f,.11f),tilt);
            var former=Path.Build(top,oldPort,Rot(new V(1,0,0),tilt),(float)f.Time+rest,
                aiming||still,bands,n,lo,hi,partial);
            bool beforeClip=false;
            for(int i=1;i<former.Rings;i++)beforeClip|=!rear.Clears(partial[i-1],partial[i]);
            if(beforeClip&&f.Depth>=84&&f.Depth<89)clippedDeepOld++;
            if(beforeClip&&f.SideLoan==Fall.SideLoanPhase.Moving)movedOld++;
        }
        Validate(p,rope,bands,n,lo,hi);
        if(p.Rings>1&&p.Attached)shown++;else {clipped++;if(p.Rings<2)hiddenWhole++;}
        peak=Math.Max(p.Rings,peak);
        return p;
    }
    static void Run(TowerStack tower,double aim,bool still,bool board=false,int impulse=0,bool motor=false)
    {
        var f=new Fall();
        if(tower!=null)f.SetStack(tower,allowPickup:false,allowSideLoan:impulse!=0);
        else if(board)f.PlaceBoard(Fall.BoardPlacement.Right);
        else f.SetLayout(TowerLayout.FromSeed(13));
        context=$"seed={tower?.Seed} aim={aim} reduced={still} board={board} impulse={impulse}";
        f.HitPause=!still;
        f.Aim(aim);var initial=Sample(f,0,still);
        double initialAim=f.AimX;
        WasherSpinTiming spin=null;
        if(motor){spin=new WasherSpinTiming();spin.Start(tower.Seed);spin.AdvanceAim(.39);spin.Release(0);}
        f.Release();Sample(f,0,still,true,spin);
        int i=0;
        bool pushed=false;
        double ready=-1;
        while(f.State==Fall.Phase.Falling&&i++<5000)
        {
            if(impulse!=0&&f.SideLoan==Fall.SideLoanPhase.Ready&&ready<0)ready=f.Time;
            if(impulse!=0&&!pushed&&ready>=0&&f.Time>=ready+.33&&f.TryPushSide(impulse))pushed=true;
            f.Tick(impulse!=0?Fall.Step:i%41==2?.101:1d/60);
            Sample(f,0,still,false,spin);
        }
        Check(f.State==Fall.Phase.Stopped&&(tower==null||impulse!=0||f.StopFloor==tower.PredictStopFloor(initialAim)),
            "unchanged solver did not reach same stop after viewing cord");
        if(impulse!=0)
        {
            Check(pushed&&f.X==initialAim+impulse*Fall.SideTravel&&f.AimX==initialAim&&
                f.Depth==(impulse==-1?144:24),$"borrowed side impulse never completed documented witness depth={f.Depth}");
            moved++;
        }
        var late=Sample(f,.88f,still,tower!=null);
        Check(late.Metres>initial.Metres+f.Depth-1.6f,"virtual pay-out shorter than real drop");
        if(late.Attached)stoppedSafe++;
        f.Retry();
        Check(f.Count==0&&f.Depth==0,"dirty retry");
        var retry=Sample(f,0,still,true);
        Check(Math.Abs(retry.Metres-initial.Metres)<1e-4f&&retry.OpenPasses==0,"retry inherited long path");
        if(tower==null)legacy++;else stacked++;
    }
    static void Main()
    {
        ForcedLateral();LongWindow();
        for(uint i=0;i<32;i++)
        {
            var t=UpperTower.Compose(unchecked(i*0x9e3779b9u),UpperProfile.Mixed24,3839,true,true,true,true);
            foreach(double x in new[]{-3,TowerStack.LaneX(1),0,TowerStack.LaneX(3),3,t.CertifiedX})Run(t,x,i%2==1);
        }
        var witness=UpperTower.Compose(42,UpperProfile.Mixed24,3839,true,true,true,true);
        for(int dir=-1;dir<=1;dir+=2)for(int mode=0;mode<2;mode++)Run(witness,-2,mode!=0,impulse:dir);
        for(int j=0;j<8;j++)Run(witness,witness.CertifiedX,j%2==1,motor:true);
        for(int j=0;j<20;j++)
        {
            Run(null,-.6+j*.065,j%2==1,board:true);
            Run(null,-3+j*6.0/19,j%2==1);
        }
        Check(clippedDeepOld>100&&movedOld>10&&nearAngle>20,"expected baseline interference or real drum visual rotations were not sampled");
        Check(peak<64&&hiddenWhole==0&&clipped/(double)(shown+clipped)<.02,"bounded visible mesh or safe-prefix frequency is unreasonable");
        Console.WriteLine($"PASS seated cord: {stacked} true Mixed24 drops ({moved} real +/- loan), {legacy} legacy/board; 121 offset synthetic decks; {shown} visible+attached, {clipped} safe visible prefixes, {hiddenWhole} hidden whole, {stoppedSafe} attached rests, peak {peak} rings; rear clearance >= {minRearGap:F3}m; checks={checks}; old padded-shell intersections floor15={clippedDeepOld} side-moving={movedOld}; actual rotating frames={nearAngle}");
    }
}
