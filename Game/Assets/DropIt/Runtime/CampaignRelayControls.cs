namespace DropIt
{
    // One projection of the live course for the native HUD and keyboard
    // tests. It cannot grant an impulse, a slot, a transfer or a win.
    internal static class CampaignRelayControls
    {
        internal enum Intent { None, Align, Repeat }
        internal static Intent Select(CampaignRelayAccount mode,Fall body,bool focused,bool blocked,bool align,bool repeat)
        {
            if(!focused||blocked||align==repeat||mode==null||!mode.Ledger.Available||
                mode.Course==null||body?.Stack!=mode.Course.Deck||body.State==Fall.Phase.Falling||body.DeveloperMass)
                return Intent.None;
            if(align&&mode.Capacity>0)return Intent.Align;
            return repeat&&mode.CanRepeat?Intent.Repeat:Intent.None;
        }
        // The second seam is deliberately disjoint. Průsvit must not
        // suggest that the aligned start is wrong: a turn makes it right.
        internal static string Lens(CampaignRelayAccount mode,Fall sim)
        {
            if(mode?.Ledger.Available!=true||!mode.Ledger.Profile.Insight||mode.Course==null||
                sim?.Stack!=mode.Course.Deck||sim.State!=Fall.Phase.Aiming||
                !mode.Course[0].LinesUp(sim.AimX))return null;
            return mode.Course[0].Hint(sim.AimX)<0?"Impuls vlevo":"Impuls vpravo";
        }
        internal static int Arrows(bool left,bool right)=>left?(right?2:-1):right?1:0;
    }

    internal readonly struct CampaignRelayCard
    {
        internal enum Style { Tip, Reward, Warning, Direction, Fork, Repeat }
        internal readonly Style Tone;
        internal readonly string Heading,Detail;
        internal readonly int Charges,Direction,Bonus;
        internal readonly double Meter;
        internal bool Prompt=>Tone==Style.Direction||Tone==Style.Fork;
        CampaignRelayCard(Style tone,string heading,string detail,int charges=-1,double meter=0,int direction=0,int bonus=0)
        {Tone=tone;Heading=heading;Detail=detail;Charges=charges;Meter=meter;Direction=direction;Bonus=bonus;}

        const string Align="S · zarovnat na kroužek";
        const string Repeat="T · známá trasa    R · ručně";

        internal static CampaignRelayCard Project(CampaignRelayAccount mode,Fall sim,bool unpaid=false)
        {
            if(mode==null||!mode.Ledger.Available||mode.Course==null||sim?.Stack!=mode.Course.Deck||unpaid)
                return new CampaignRelayCard(Style.Warning,"PÁD BEZ ZÁPISU","Zavři hru a otevři ji znovu.");
            var book=mode.Ledger;
            var course=mode.Course;
            int cap=mode.Capacity;
            bool lined=course[0].LinesUp(sim.AimX);
            if(sim.State==Fall.Phase.Aiming)
            {
                if(cap==0)return new CampaignRelayCard(Style.Tip,"PRVNÍ PÁD","Mezerník · proraz dva stropy");
                if(!lined)return new CampaignRelayCard(Style.Tip,"NAJEĎ NAD KROUŽEK",Align,cap);
                return new CampaignRelayCard(Style.Reward,"MEZERNÍK · PUSŤ!","Šipku až po sebrání.",cap);
            }
            if(sim.State==Fall.Phase.Stopped)
            {
                if(book.Won&&sim.StopFloor==course.Deck.Campaign.Core)
                    return new CampaignRelayCard(Style.Reward,"VÝHRA ULOŽENA","Další pády už jsou jen tak.");
                if(book.Equipped&&!book.Won)
                    return new CampaignRelayCard(Style.Reward,"DÍL JE NASAZENÝ",mode.CanRepeat?Repeat:Align,cap);
                if(book.Seen&&!book.Owned)
                    return new CampaignRelayCard(Style.Reward,"V DÍLNĚ JE NOVINKA","P · dílna, pak K · nový díl",cap);
                if(mode.Gained&&mode.CanRepeat)
                    return new CampaignRelayCard(Style.Reward,mode.LastRefill?"DOBITO ZA ZÁSAH!":"VÍC IMPULSŮ!",Repeat,cap);
                if(mode.CanRepeat)
                    return new CampaignRelayCard(Style.Tip,"ZKUS DALŠÍ SPÁRU",Repeat,cap);
                if(!lined)return new CampaignRelayCard(Style.Tip,mode.Gained?"MÁŠ IMPULS!":"KROUŽEK JE JINDE",Align,cap);
                return new CampaignRelayCard(Style.Tip,"ZKUS TO ZNOVU","R · znovu, pak šipka na výzvu",cap);
            }

            var run=mode.Flight;
            if(run==null)return new CampaignRelayCard(Style.Warning,"PÁD BEZ ZÁPISU","Zavři hru a otevři ji znovu.");
            if(cap==0)return new CampaignRelayCard(Style.Tip,"PRVNÍ PÁD","Dva stropy a máš impuls.");
            int left=run.Available-run.Spent;
            if(run.HandoffSoon)
                return new CampaignRelayCard(Style.Reward,"PŘIPRAV SE!","Šipku až po sebrání.",left);
            if(run.Fast)
                return new CampaignRelayCard(Style.Repeat,"RYCHLÝ NÁVRAT","2× tempo · pusť T pro 1×",left);
            if(run.Repeating)
                return new CampaignRelayCard(Style.Repeat,"ZNÁMÁ TRASA","Drž T · 2×    Šipka · ručně",left);
            int i=run.Offer;
            if(i>=0)
            {
                var t=course[i];
                int dir=t.Hint(sim.X);
                double meter=run.Remaining/CampaignRelayCourse.Window;
                int bonus=!run.Refilled&&i+1==cap?t.BonusSide:0;
                if(t.Split)return new CampaignRelayCard(Style.Fork,"VYBER ŠIPKU!",
                    bonus<0?"Vlevo: dobití   ·   vpravo: průlet":bonus>0?"Vlevo: průlet   ·   vpravo: dobití":
                    "Stiskni šipku vlevo nebo vpravo.",left,meter,bonus:bonus);
                return new CampaignRelayCard(Style.Direction,dir<0?"TEĎ DOLEVA!":"TEĎ DOPRAVA!",
                    dir<0?"Stiskni šipku vlevo.":"Stiskni šipku vpravo.",left,meter,dir);
            }
            if(left==0)
            {
                if(run.Spent==course.Count)return new CampaignRelayCard(Style.Reward,"VOLNÝ PÁD!","Teď už jen dolů.");
                if(run.WaitingForRefill)return new CampaignRelayCard(Style.Tip,"NA KURZU","Zásahem dobiješ impuls.",left);
                return new CampaignRelayCard(Style.Tip,"POSLEDNÍ IMPULS","Další získáš průrazem.",left);
            }
            if(!lined)return new CampaignRelayCard(Style.Warning,"MIMO KROUŽEK","Příště se zarovnej klávesou S.",left);
            if(run.Upcoming<0)return new CampaignRelayCard(Style.Warning,"POZDĚ!","Příště stiskni šipku hned.",left);
            if(run.Refilled&&run.Spent==cap)return new CampaignRelayCard(Style.Reward,"DOBITO!","Počkej na další kroužek.",left);
            if(book.Profile.Insight)
            {
                var next=course[run.Upcoming];
                if(next.LinesUp(sim.X))
                {
                    int dir=next.Hint(sim.X);
                    return new CampaignRelayCard(Style.Tip,dir==0?"BLÍŽÍ SE ROZCESTÍ":dir<0?"ZA CHVÍLI VLEVO":"ZA CHVÍLI VPRAVO",
                        "Šipku až po sebrání.",left);
                }
            }
            return new CampaignRelayCard(Style.Tip,"POČKEJ NA KROUŽEK","Šipku až po sebrání.",left);
        }
    }
}
