using System;
using DropIt;

static class WorkshopEntryProof
{
    static int checks;
    static void Check(bool state,string note)
    {
        checks++;
        if(!state)throw new InvalidOperationException(note);
    }
    static void Main()
    {
        var before=WorkshopEntryTiming.At(-19);
        Check(before.Stage==EntryStage.Approach&&before.Magnification==0&&before.Aperture==0,"negative delta");
        var first=WorkshopEntryTiming.At(0);
        Check(first.Stage==EntryStage.Approach&&first.Magnification==0,"should start with unchanged camera");
        var punch=WorkshopEntryTiming.At(WorkshopEntryTiming.Cut);
        Check(punch.Stage==EntryStage.Tear&&punch.Magnification==1&&punch.Aperture==0,"one cut into the paper");
        var open=WorkshopEntryTiming.At(WorkshopEntryTiming.End);
        Check(open.Stage==EntryStage.Ready&&open.Aperture==1&&open.Magnification==0,"return native camera");
        Check(WorkshopEntryTiming.At(double.NaN).Stage==EntryStage.Ready,"invalid time must not trap input");
        Check(WorkshopEntryTiming.At(double.PositiveInfinity).Stage==EntryStage.Ready,"wake after focus loss");
        const int Samples=20000;
        var last=first;
        for(int i=1;i<=Samples;i++)
        {
            double at=WorkshopEntryTiming.End*i/Samples;
            var frame=WorkshopEntryTiming.At(at);
            Check((int)frame.Stage>=(int)last.Stage,"phase reversed");
            Check(frame.Magnification>=0&&frame.Magnification<=1&&frame.Aperture>=0&&
                  frame.Aperture<=1&&frame.Debris>=0&&frame.Debris<=1,"out of unit bounds");
            Check(frame.Stage==EntryStage.Ready||frame.Magnification>=last.Magnification,"reverse camera movement");
            Check(frame.Aperture>=last.Aperture&&frame.Debris>=last.Debris,"riffling paper re-closes");
            last=frame;
        }
        foreach(int hz in new[]{20,30,60,144,240})
        {
            int steps=0;
            while(WorkshopEntryTiming.At((double)steps/hz).Stage!=EntryStage.Ready&&steps<hz)steps++;
            double ready=(double)steps/hz;
            Check(ready>=WorkshopEntryTiming.End&&ready<WorkshopEntryTiming.End+1d/hz,"finished on a frame-relative timing");
        }
        Console.WriteLine($"PASS {checks} Workshop entry timeline assertions at 20–240 Hz. Unity camera, compositor and manual appearance aren't simulated here.");
    }
}
