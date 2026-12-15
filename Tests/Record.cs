using System;
using DropIt;

static class RecordProof
{
    static int checks;
    static void Check(bool ok,string reason)
    {
        checks++;
        if(!ok)throw new InvalidOperationException(reason);
    }
    static void Main()
    {
        int store=0,reads=0,writes=0;
        int Read() { reads++; return store; }
        void Save(int mm) { writes++; store=mm; }
        var record=new DepthRecord(false,Read,Save);

        record.Sample(18,true,.02);
        Check(store==0,"a stop without a release");
        record.Begin();
        record.Sample(11,false,.02);
        Check(record.PreviousMm==0 && record.LineAlpha==0 && writes==0,"fake first line");
        record.Sample(12,true,.02);
        Check(store==12000 && writes==1 && !record.Breaking && record.ToastAlpha==0,"first finish");
        record.Sample(18,true,1);
        Check(store==12000 && writes==1,"duplicate finish");

        record.Begin();
        record.Sample(12.000001,true,.02);
        Check(!record.Breaking && writes==1,"millimetre tie");
        record.Begin();
        record.Sample(14,false,.02);
        Check(record.Breaking && record.BestMm==12000 && writes==1,"premature update");
        record.Cancel();
        record.Sample(18,true,.02);
        Check(writes==1 && record.ToastAlpha==0 && record.LineAlpha==0,"aborted run");
        foreach(double bad in new[]{double.NaN,double.NegativeInfinity,double.PositiveInfinity,-1,1e15})
        {
            record.Begin();
            record.Sample(bad,true,1);
            Check(!record.Breaking && store==12000 && writes==1,"invalid finish");
        }

        record.Begin();
        record.Sample(11,false,1);
        Check(record.LineAlpha==1 && record.PreviousMm==12000 && !record.Breaking,"approach");
        record.Sample(12,false,.04);
        Check(!record.Breaking && record.LineAlpha==1,"tie at slab");
        record.Sample(12.01,false,.02);
        Check(record.Breaking && record.ToastAlpha==1 && writes==1,"crossing");
        record.Sample(12.04,false,.07);
        Check(record.LineAlpha>0 && record.LineAlpha<1,"fade");
        record.Sample(13,false,.17);
        Check(record.LineAlpha==0 && record.ToastAlpha==1 && record.PreviousMm==12000,"old line still visible");
        record.Sample(18,true,.8);
        Check(store==18000 && writes==2 && record.PreviousMm==12000,"winning stop");
        record.Sample(18,true,.8);
        Check(record.ToastAlpha==0 && writes==2,"repeated announcement");
        record.Begin();
        Check(record.PreviousMm==18000 && !record.Breaking,"dirty retry");
        record.Sample(12,true,.1);
        Check(!record.Breaking && writes==2,"shorter finish");

        var reopened=new DepthRecord(false,Read,Save);
        reopened.Begin();
        Check(reopened.PreviousMm==18000 && reads==2,"load previous best on next launch");
        reopened.Sample(24,true,8);
        Check(reopened.Breaking && reopened.ToastAlpha==1 && store==24000 && writes==3,"single-frame fall");

        var dev=new DepthRecord(true,Read,Save);
        dev.Begin();
        dev.Sample(30,false,1);
        dev.Sample(42,true,1);
        Check(dev.BestMm==0 && dev.PreviousMm==0 && !dev.Breaking && dev.LineAlpha==0 &&
            dev.ToastAlpha==0 && reads==2 && writes==3,"dev run touched player state");
        var proof=new DepthRecord();
        proof.Begin();
        proof.Sample(12,true,1);
        Check(proof.BestMm==12000 && store==24000 && reads==2 && writes==3,"proof isolation");
        Console.WriteLine($"DROPIT RECORD PASS checks={checks} reads={reads} writes={writes}");
    }
}
