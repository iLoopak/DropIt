using System;
using DropIt;
using View=DropIt.WorkshopGuideInset;

internal static class WorkshopGuideInsetAudit
{
    static int checks;
    static void Check(bool yes,string s){checks++;if(!yes)throw new InvalidOperationException(s);}
    static bool Overlap(in View.Plate a,in View.Plate b)=>
        a.X<b.Right&&a.Right>b.X&&a.Y<b.Bottom&&a.Bottom>b.Y;
    static bool Contains(in View.Plate outer,in View.Plate inner)=>
        inner.X>=outer.X&&inner.Y>=outer.Y&&inner.Right<=outer.Right&&inner.Bottom<=outer.Bottom;
    static View.Plate Offset(in View.Plate r,float x,float y)=>new(x+r.X,y+r.Y,r.W,r.H);

    static void WholeSheet(bool narrow)
    {
        float portraitAspect=512f/416,paperY=647,paperX=43,bound=View.LastTargetBottom();
        var inset=View.Place(1124,142,paperY,bound,415,portraitAspect,narrow);
        Check(inset.Valid,"actual sheet lacks a large inset");
        Check(inset.Card.Y<0&&inset.Card.Bottom<=136,"intentional rail overlap or bottom margin lost");
        var global=Offset(inset.Card,paperX,paperY);
        Check(global.Y>=bound+11&&Contains(new View.Plate(0,0,1200,800),global),
            "paper covers node brackets or leaves page");
        Check(inset.Metadata.X>=inset.Card.Right+13&&inset.Metadata.Right<=415-12,
            "metadata bleeds onto card or speech");
        var placeholder=new View.Plate(0,0,inset.Card.W,inset.Card.H*.887f);
        Check(Contains(placeholder,inset.Portrait),"approved art leaves cream paper");
        Check(Math.Abs(inset.Portrait.W/inset.Portrait.H-portraitAspect)<.00001,"art stretched/cropped");
        float oldHeight=56,oldArea=oldHeight*oldHeight*portraitAspect;
        Check(inset.Portrait.W*inset.Portrait.H/oldArea>=2,"visible artwork area did not grow");
        var controls=new[]{
            new View.Plate(780,74,288,45),new View.Plate(415,83,345,31),new View.Plate(646,83,420,31),
            new View.Plate(415,12,644,60)};
        foreach(var c in controls)
        {
            Check(!Overlap(inset.Card,c),"inset overlays live CTA or detail");
            Check(!Overlap(inset.Metadata,c),"shifted labels encroach on live controls");
        }
        for(int i=0;i<WorkshopDagChart.Count;i++)
        {
            var node=WorkshopDagChart.Node(i);
            float h=WorkshopDagChart.Hit;
            Check(!Overlap(global,new View.Plate(node.X-h/2,node.Y-h/2,h,h)),"inset overlaps a live target");
        }
        foreach(var p in new[]{(497,350),(497,365),(640,480),(1280,720),(1440,900),(1920,1080),(3440,1440)})
        {
            float s=Math.Min(p.Item1/1200f,p.Item2/800f);
            var view=new View.Plate(0,0,p.Item1,p.Item2);
            var pixel=new View.Plate((p.Item1-s*1200)*.5f+s*global.X,
                (p.Item2-s*800)*.5f+s*global.Y,s*global.W,s*global.H);
            float visibleH=inset.Portrait.H*(381f/416)*s;
            var oldVisibleH=oldHeight*(381f/416)*s;
            Check(Contains(view,pixel)&&pixel.Bottom<=p.Item2-5,"portrait margin at "+p);
            Check(visibleH>=oldVisibleH*1.6f&&visibleH>=39,"portrait not recognizable at "+p);
        }
    }

    static void Main()
    {
        WholeSheet(false);WholeSheet(true);
        var bottom=View.LastTargetBottom();
        Check(!View.Place(1124,92,647,bottom,415,512f/416,false).Valid,"tiny paper should fall back");
        Check(!View.Place(1124,142,590,bottom,415,512f/416,false).Valid,"tight tree should fall back");
        Check(!View.Place(1124,142,647,bottom,350,512f/416,false).Valid,"no title space should fall back");
        Check(View.Place(1124,142,647,bottom,380,512f/416,true).Valid,"narrow inset has a useful fallback");
        Check(!View.Place(1124,142,647,600,415,0,false).Valid&&
              !View.Place(1124,142,647,float.NaN,415,512f/416,false).Valid,"invalid data should fall back");
        Console.WriteLine($"PASS {checks} live-map-derived bounds/portrait/controls checks at 497x350, 497x365, 640x480 and four larger viewports; no Unity.");
    }
}
