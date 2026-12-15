using System;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Text.Json;
using DropIt;

static class TowerSkyAudit
{
    static void Check(bool success,string reason)
    {
        if(!success)throw new InvalidOperationException(reason);
    }
    static void Near(double a,double b,string reason)=>Check(Math.Abs(a-b)<.00001,reason);

    public static void Main(string[] args)
    {
        if(args.Length!=1)throw new ArgumentException("Pass the repo root after --.");
        var art=Path.Combine(args[0],"ArtSource","TowerSky");
        var pack=Path.Combine(args[0],"Game","Assets","DropIt","Resources","DropItTowerSky");
        using var config=JsonDocument.Parse(File.ReadAllText(Path.Combine(art,"Backdrop.json")));
        using var proof=JsonDocument.Parse(File.ReadAllText(Path.Combine(art,"BackdropCheck.json")));
        var settings=config.RootElement;
        var expected=new[]{"DaySky","FarHighrise","NearHighrise"};
        Check(settings.GetProperty("passOrder").EnumerateArray().Select(p=>p.GetString()).SequenceEqual(expected),
              "baked layer set differs; no ground layer allowed");
        var dims=settings.GetProperty("atlasUnits");
        Near(dims[0].GetDouble(),TowerSkyMotion.AtlasWidth,"atlas width");
        Near(dims[1].GetDouble(),TowerSkyMotion.AtlasHeight,"atlas height");
        foreach(var label in expected)
        {
            using var png=File.OpenRead(Path.Combine(pack,label+".png"));
            var sha=Convert.ToHexString(SHA256.HashData(png));
            Check(sha.Equals(proof.RootElement.GetProperty("layers").GetProperty(label).GetProperty("sha256").GetString(),
                  StringComparison.OrdinalIgnoreCase),label+" does not match the Blender bake");
        }

        Check(!TowerSkyMotion.Fits(1.25f,8.76f,.1f,65),"unsupported tall frame must retain cobalt");
        Check(!TowerSkyMotion.Fits(2.41f,8.76f,.1f,65),"unsupported wide frame must retain cobalt");
        Check(!TowerSkyMotion.Fits(1.6f,8.76f,.1f,49),"distant quad was accepted outside the far clip plane");
        Check(!TowerSkyMotion.Fits(float.NaN,8.76f,.1f,65),"invalid aspect accepted");
        Check(!TowerSkyMotion.Fits(1.6f,0,.1f,65),"invalid camera is supported");
        Near(TowerSkyMotion.Phase(-.62f,144),0,"the first focus has moved the skyline");
        Near(TowerSkyMotion.Phase(-72.62f,72),.5,"short profile should stay high");
        Near(TowerSkyMotion.Phase(-144.62f,144),1,"longer proof phase");
        Near(TowerSkyMotion.Phase(15,144),0,"settled above start wraps");
        Near(TowerSkyMotion.Phase(float.NaN,144),0,"invalid focus contaminated the material");
        Near(TowerSkyMotion.Phase(-1800,144),1,"camera fell outside profile limits");

        int tested=0;
        var ranges=settings.GetProperty("phaseOffsetY");
        for(int p=0;p<=100;p++)
        {
            float t=p/100f;
            foreach(float aspect in new[]{4f/3,1.6f,16f/9,2.4f})
            {
                Check(TowerSkyMotion.Fits(aspect,10.72f,.1f,65),"supported framing fell back");
                foreach(float pan in new[]{-.86f,-.1f,0,.1f,.86f})
                {
                    var (fx,fy,nx,ny)=TowerSkyMotion.Shifts(t,pan);
                    Near(fy,Lerp(ranges.GetProperty("FarHighrise"),t),"far drift differs from look-dev");
                    Near(ny,Lerp(ranges.GetProperty("NearHighrise"),t),"near drift differs from look-dev");
                    foreach(var (dx,dy) in new[]{(0f,0f),(fx,fy),(nx,ny)})
                    foreach(float sx in new[]{-1f,1f})
                    foreach(float sy in new[]{-1f,1f})
                    {
                        var (u,v)=TowerSkyMotion.Uv(sx,sy,aspect,dx,dy);
                        Check(u>.005f&&u<.995f&&v>.005f&&v<.995f,"plate border visible inside intended range");
                        tested++;
                    }
                }
            }
        }
        foreach(float background in new[]{.02f,.2f,.45f,.68f,.9f,1f})
        {
            foreach(float x in new[]{.02f,.20f,.277f,.73f,.80f,.99f})
                Check(background*TowerSkyMotion.SideShade(x,background)<=TowerSkyMotion.HudCeiling+.00001f,
                    "HUD margin is too bright");
            Near(TowerSkyMotion.SideShade(.5f,background),1,"the hero's center was tinted");
        }

        Console.WriteLine($"PASS TowerSky: baked PNG digests, real art offsets, {tested} safe UV corner samples; "+
            "cobalt fallback and unchanged center. No native renderer run.");
    }
    static double Lerp(JsonElement values,float t)=>values[0].GetDouble()+
        (values[1].GetDouble()-values[0].GetDouble())*t;
}
