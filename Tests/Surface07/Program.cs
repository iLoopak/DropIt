using System.Diagnostics;
using System.Security.Cryptography;
using DropIt;

const int Size=512;
const float x0=-153,x1=-4,z0=-76,z1=76;
static void Check(bool yes,string s){if(!yes)throw new Exception(s);}
static float Smooth(float a,float b,float x){float u=Math.Clamp((x-a)/(b-a),0,1);return u*u*(3-2*u);}
static float Court(float x,float z)=>(1-Smooth(9,31,MathF.Abs(x+100)))*Smooth(2.1f,4.35f,-z);
// An approximate outdoor landscape, not DropIt's actual physics. Separate
// audit probes below supply a known flat and sloped plane to isolate controls.
static float Height(float x,float z)
{
    float a=35*Math.Clamp((x+115)/100,0,1),v=38*MathF.Exp(-MathF.Pow(z/27,2));
    float y=(a+v)*Math.Clamp((149-MathF.Abs(x+4))/100,0,1)+2.8f*MathF.Sin(x*.13f+z*.08f);
    float court=Court(x,z);return y+(MathF.Min(y,1.1f*MathF.Sin((x+100)*.11f))-y)*court;
}
byte[] Timed(uint seed,Func<float,float,float> h,Func<float,float,float> c,string label)
{
    int hc=0,cc=0;var timer=Stopwatch.StartNew();
    var rgb=ExcursionSurface07.Bake(seed,Size,x0,x1,z0,z1,(x,z)=>{hc++;return h(x,z);},(x,z)=>{cc++;return c(x,z);});
    timer.Stop();Check(rgb.Length==Size*Size*3,"RGB layout");Check(hc==129*129&&cc==hc,"one macro height/court sample per grid vertex");
    Console.WriteLine($"{label}: {timer.Elapsed.TotalMilliseconds:F1} ms, RGB8 {rgb.Length:N0} B, macro callbacks {hc}, SHA256 {Convert.ToHexString(SHA256.HashData(rgb))}");
    return rgb;
}
static (double r,double g,double b,double meanDiff,double p95,int max,int colors) Stats(byte[] x,int s)
{
    long r=0,g=0,b=0,total=0;int max=0;var ds=new int[256];var colors=new HashSet<int>();
    for(int j=0;j<s;j++)for(int i=0;i<s;i++)
    {
        int k=(j*s+i)*3;r+=x[k];g+=x[k+1];b+=x[k+2];colors.Add(x[k]<<16|x[k+1]<<8|x[k+2]);
        if(i>0)Diff(k,k-3);if(j>0)Diff(k,k-3*s);
        void Diff(int a,int c){int d=Math.Max(Math.Abs(x[a]-x[c]),Math.Max(Math.Abs(x[a+1]-x[c+1]),Math.Abs(x[a+2]-x[c+2])));ds[d]++;max=Math.Max(max,d);total+=d;}
    }
    long n=s*s,edges=2L*s*(s-1),acc=0;int q=0;
    for(;q<ds.Length;q++){acc+=ds[q];if(acc>=edges*.95)break;}
    return ((double)r/n,(double)g/n,(double)b/n,(double)total/edges,q,max,colors.Count);
}
void Show(string label,(double r,double g,double b,double meanDiff,double p95,int max,int colors) st)
{
    Console.WriteLine($"{label}: mean RGB ({st.r:F2},{st.g:F2},{st.b:F2}), neighbour max-channel Δ mean {st.meanDiff:F2}, p95 {st.p95}, max {st.max}, unique RGB {st.colors:N0}");
    Check(st.colors>(label=="court"?200:1000)&&st.meanDiff<12&&st.p95<=24&&st.max<=100,"texture must be rich but adjacent colours continuous");
}
byte[] a=Timed(41,Height,Court,"landscape 41"),b=Timed(41,Height,Court,"repeat 41"),c1=Timed(42,Height,Court,"landscape 42");
Check(a.SequenceEqual(b),"same seed is not deterministic");Check(!a.SequenceEqual(c1),"different seed does not vary pigments");
int changed=a.Zip(c1,(x,y)=>x!=y?1:0).Sum();Check(changed>a.Length*.60,"seed should alter organic patterns");
Console.WriteLine($"seed change byte fraction {100.0*changed/a.Length:F2}%");
var sa=Stats(a,Size);Show("landscape",sa);
byte[] flat=Timed(41,(x,z)=>0,(x,z)=>0,"flat meadow"),steep=Timed(41,(x,z)=>2.7f*x+.6f*z,(x,z)=>0,"steep shale"),court=Timed(41,(x,z)=>0,(x,z)=>1,"forecourt");
var f=Stats(flat,Size);var l=Stats(steep,Size);var q=Stats(court,Size);Show("meadow",f);Show("shale",l);Show("court",q);
Check(f.g>f.r+14,"flat meadow expected green-dominant");Check(l.g-l.r<f.g-f.r-12,"steep slope should expose muted rock rather than uniform grass");
Check(q.r>q.g+8&&q.g>q.b+20,"courtyard packed earth expected warm stone");
if(args.Length>0)
{
    using var file=File.Create(args[0]);file.Write(System.Text.Encoding.ASCII.GetBytes($"P6\n{Size} {Size}\n255\n"));
    // PPM starts at the top; bake row zero corresponds to UV v=0 (bottom).
    for(int j=Size-1;j>=0;j--)file.Write(a,j*Size*3,Size*3);
    Console.WriteLine("Portable surface sample "+args[0]);
}
Console.WriteLine("PASS deterministic unique surface, physically slope-aware, continuous, bounded macro sampling.");
