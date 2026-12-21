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
        internal const double PreviewReach=6.4;

        internal readonly struct Notice
        {
            internal readonly int Next,Direction,Bonus;
            internal Notice(int next,int direction,int bonus){Next=next;Direction=direction;Bonus=bonus;}
        }

        static Notice ReadTurn(Fall.RelayFlight f,int i)=>
            new Notice(i,f.Course[i].Hint(f.Body.X),!f.Refilled&&i+1==f.Capacity?f.Course[i].BonusSide:0);

        // A description of a real upcoming pickup, not an offer. All
        // learned keys must already have been played and the body still
        // must line up. No forecast on an unowned or final turn.
        internal static bool TryNotice(CampaignRelayAccount mode,Fall sim,out Notice notice)
        {
            notice=default;
            var f=mode?.Flight;
            if(mode?.CuePreview!=true||!mode.Ledger.Available||!mode.Ledger.Profile.Insight||
                f==null||f.Body!=sim||f.Course!=mode.Course||!f.HandoffSoon||f.Fast||
                !f.SettledDirection||f.Offer>=0&&!f.Borrowing)return false;
            int i=f.Upcoming;
            if(i<0||i!=mode.Notes.Learned||i!=f.AutoMoves||i>=f.Course.Count-1)return false;
            var t=f.Course[i];
            double d=sim.Bottom-t.Plane;
            if(d<=0||d>PreviewReach||!t.LinesUp(sim.X))return false;
            notice=ReadTurn(f,i);
            return true;
        }

        static CampaignRelayCard Describe(in Notice n,int left)
        {
            if(n.Direction!=0)return new CampaignRelayCard(Style.Tip,n.Direction<0?"PŘÍŠTÍ: VLEVO":"PŘÍŠTÍ: VPRAVO",
                "Stiskni až u kroužku.",left);
            return new CampaignRelayCard(Style.Tip,"PŘÍŠTÍ: ROZCESTÍ",
                n.Bonus<0?"U kroužku: vlevo +1, vpravo volno":n.Bonus>0?"U kroužku: vlevo volno, vpravo +1":
                "U kroužku zvol stranu.",left);
        }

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
                if(cap==0)return new CampaignRelayCard(Style.Tip,mode.CuePreview?"NÁHLED BEZ ULOŽENÍ":"PRVNÍ PÁD",
                    "Mezerník · proraz dva stropy");
                if(!lined)return new CampaignRelayCard(Style.Tip,"NAJEĎ NAD KROUŽEK",Align,cap);
                return new CampaignRelayCard(Style.Reward,"MEZERNÍK · PUSŤ!","Šipku až po sebrání.",cap);
            }
            if(sim.State==Fall.Phase.Stopped)
            {
                if(book.Won&&sim.StopFloor==course.Deck.Campaign.Core)
                    return mode.CuePreview
                        ?new CampaignRelayCard(Style.Reward,"NÁHLED DOKONČEN","Výhra se v náhledu neukládá.")
                        :new CampaignRelayCard(Style.Reward,"VÝHRA ULOŽENA","Další pády už jsou jen tak.");
                if(book.Equipped&&!book.Won)
                    return new CampaignRelayCard(Style.Reward,"DÍL JE NASAZENÝ",mode.CanRepeat?Repeat:Align,cap);
                if(book.Seen&&!book.Owned)
                    return new CampaignRelayCard(Style.Reward,"V DÍLNĚ JE NOVINKA","P · dílna, pak K · nový díl",cap);
                if(mode.PlayerMode&&mode.Gained&&cap==2&&sim.StopFloor==8&&book.DeepestOpen==8)
                    return new CampaignRelayCard(Style.Reward,"DRUHÝ IMPULS","Odteď máš 2 impulsy na pád.",cap);
                if(mode.FirstMiss==CampaignRelayAccount.OpeningMiss.Ring)
                    return new CampaignRelayCard(Style.Tip,"KROUŽEK MINUT","S · zarovnat, pak mezerník.",cap);
                if(mode.FirstMiss==CampaignRelayAccount.OpeningMiss.Arrow)
                    return new CampaignRelayCard(Style.Tip,"CHYBĚLA ŠIPKA","R · znovu, pak šipka na výzvu.",cap);
                if(mode.SecondForkResult==CampaignRelayAccount.ConferenceResult.SpentRefill)
                    return new CampaignRelayCard(Style.Reward,"STŮL ROZBITÝ","Dobitý impuls tě pustil dál. T · zopakovat",cap);
                if(mode.SecondForkResult==CampaignRelayAccount.ConferenceResult.Refilled)
                    return new CampaignRelayCard(Style.Reward,"STŮL DOBIL IMPULS","Příště ho použij u dalšího kroužku.",cap);
                if(mode.SecondForkResult==CampaignRelayAccount.ConferenceResult.Clear)
                    return new CampaignRelayCard(Style.Reward,"ČISTÝ PRŮLET","Bez dobití. T · známá trasa",cap);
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
                return TryNotice(mode,sim,out var upcoming)?Describe(upcoming,left):
                    new CampaignRelayCard(Style.Reward,"PŘIPRAV SE!","Šipku až po sebrání.",left);
            if(run.Fast)
                return new CampaignRelayCard(Style.Repeat,"RYCHLÝ NÁVRAT","2× tempo · pusť T pro 1×",left);
            if(run.Repeating)
                return new CampaignRelayCard(Style.Repeat,"ZNÁMÁ TRASA","Drž T · 2×    Šipka · ručně",left);
            int i=run.Offer;
            if(i>=0)
            {
                var t=course[i];
                var truth=ReadTurn(run,i);
                int dir=truth.Direction,bonus=truth.Bonus;
                if(mode.PlayerMode&&i==3&&(run.Capacity!=4||run.Refilled))bonus=0;
                double meter=run.Remaining/CampaignRelayCourse.Window;
                if(t.Split)return new CampaignRelayCard(Style.Fork,"VYBER ŠIPKU!",
                    mode.PlayerMode&&i==5
                    ?(course.Deck[26].FixtureX<0?"Vlevo: bufet · vpravo: volná šachta":"Vlevo: volná šachta · vpravo: bufet")
                    :mode.PlayerMode&&i==3&&bonus!=0
                    ?(bonus<0?"Vlevo: konferenční stůl +1 · vpravo: průlet":"Vlevo: průlet · vpravo: konferenční stůl +1")
                    :mode.PlayerMode&&i==1&&bonus!=0
                    ?(bonus<0?"Vlevo: stůl +1 · vpravo: volno":"Vlevo: volno · vpravo: stůl +1")
                    :bonus<0?"Vlevo: dobití   ·   vpravo: průlet":bonus>0?"Vlevo: průlet   ·   vpravo: dobití":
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
            if(run.Refilled&&run.Spent==cap)return mode.PlayerMode&&cap==4&&course[3].BonusRank==19
                    ?new CampaignRelayCard(Style.Reward,"STŮL DOBIL IMPULS","Použij ho u dalšího kroužku.",left)
                    :new CampaignRelayCard(Style.Reward,"DOBITO!","Počkej na další kroužek.",left);
            if(book.Profile.Insight&&(!mode.CuePreview||run.Upcoming<course.Count-1))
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
