using System;

namespace DropIt
{
    // One foreground practice window. No forces, extra impacts, or solver precision changes.
    // Use real swept collection, draw that frame, then feed the existing 120 Hz clock more slowly.
    internal sealed class ForkPracticeClock
    {
        internal const double Rate=.255, MaxWindow=1.5, ShortWindow=1.26;
        double used;
        internal void Reset()=>used=0;
        internal void Tick(Fall sim,double wall)
        {
            if(!double.IsFinite(wall)||wall<=0||sim.State!=Fall.Phase.Falling||!sim.ForkRisk)return;
            // Spend precisely one stock solver step at a time until we see the
            // socket crossing. Even a hitch cannot cross the pickup and spend
            // the entire new reaction window before that cue has been drawn.
            while(wall>1e-12&&!sim.ForkPassed&&sim.State==Fall.Phase.Falling)
            {
                double spend=Math.Min(wall,sim.BudgetToStep);
                if(spend<=0)throw new InvalidOperationException("Invalid fixed-step carry in practice.");
                sim.Tick(spend);
                wall-=spend;
                if(sim.ForkStock)return;
            }
            double budget=sim.Stack.Fork.IsShort?ShortWindow:MaxWindow;
            if(sim.SideLoan==Fall.SideLoanPhase.Ready&&used<budget)
            {
                double slowWall=Math.Min(wall,budget-used);
                used+=slowWall;
                sim.Tick(slowWall*Rate);
                wall-=slowWall;
            }
            if(wall>1e-12)sim.Tick(wall);
        }
    }

    internal enum ForkPracticeResult { None, Straight, Cleared, WrongSide, TooEarly, TooLate, NoPress, NoLoan }

    // Only observed input edges count. This type cannot queue a key or move the washer.
    internal sealed class ForkPracticeFeedback
    {
        bool early, late;
        int taken;
        internal void Reset(){early=late=false;taken=0;}

        internal static int SeamArrow(Fall sim)
        {
            var p=sim.Stack?.Fork??default;
            if(!p.Enabled||sim.SideLoan!=Fall.SideLoanPhase.Ready||sim.OpenedCount!=p.Gate)return 0;
            var gate=sim.Stack[p.Gate];
            bool left=sim.CanPushSide(-1)&&gate.AtSeam(sim.SideDestination(-1));
            bool right=sim.CanPushSide(1)&&gate.AtSeam(sim.SideDestination(1));
            return left==right?0:left?-1:1;
        }

        internal void Press(Fall sim,int direction,bool accepted)
        {
            if(!sim.ForkRisk||direction is not (-1 or 1))return;
            if(accepted)taken=direction;
            else if(sim.State==Fall.Phase.Falling&&!sim.ForkPassed)early=true;
            else if(sim.State==Fall.Phase.Stopped&&sim.ForkStock&&sim.StopFloor==sim.Stack.Fork.Gate)late=true;
        }

        internal ForkPracticeResult Result(Fall sim)
        {
            if(sim.Stack?.Fork.Enabled!=true||sim.State!=Fall.Phase.Stopped)return ForkPracticeResult.None;
            var p=sim.Stack.Fork;
            if(!sim.ForkRisk)return ForkPracticeResult.Straight;
            if(sim.StopFloor>p.Gate)return ForkPracticeResult.Cleared;
            if(!sim.ForkStock)return ForkPracticeResult.NoLoan;
            if(taken!=0&&taken!=p.Direction)return ForkPracticeResult.WrongSide;
            if(late||taken==p.Direction)return ForkPracticeResult.TooLate;
            if(early)return ForkPracticeResult.TooEarly;
            return ForkPracticeResult.NoPress;
        }

        internal static (string Outcome,string Next) Copy(ForkPracticeResult result)=>result switch
        {
            ForkPracticeResult.Straight=>("Bezpečná dráha hotová.","Na dráze 2 zkus šipku."),
            ForkPracticeResult.Cleared=>("Spára projetá.","R zopakuje stejnou dráhu."),
            ForkPracticeResult.WrongSide=>("Posun vedl mimo spáru.","Stiskni šipku označenou TEĎ."),
            ForkPracticeResult.TooEarly=>("Šipka přišla před nabitím.","Počkej na šipku s TEĎ."),
            ForkPracticeResult.TooLate=>("Posun výztuhu nestihl.","Stiskni šipku hned při TEĎ."),
            ForkPracticeResult.NoPress=>("Impuls zůstal nevyužitý.","Stiskni šipku hned při TEĎ."),
            ForkPracticeResult.NoLoan=>("Kroužek se nenabil.","Zvol dráhu 2 a pusť ji znovu."),
            _=>("","")
        };
    }
}
