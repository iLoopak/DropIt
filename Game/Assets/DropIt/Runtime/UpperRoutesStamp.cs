namespace DropIt
{
    // Pure, persistent HUD readout for the isolated upper course. It never
    // starts a clock, grants a pickup, consumes an input, or predicts a hit.
    // Motion and sound are optional: the existing text rows are sufficient.
    internal readonly struct UpperRoutesStamp
    {
        internal readonly int Number,Used,Total;
        internal readonly bool Pending;
        internal bool Visible=>Number!=0;
        internal bool Expired=>Visible&&!Pending&&Used==0;
        internal string Title=>Total==4?TransferTitle:Pending?Number switch
        {
            1=>"IMPULS!  ·  SEBRÁNO 1/3",
            2=>"ROZBOČOVAČ!  ·  SEBRÁNO 2/3",
            3=>"ZPÁTKY DO SPÁRY!  ·  SEBRÁNO 3/3",
            _=>null
        }:Number switch
        {
            1=>"SEBRÁNO 1/3",
            2=>"SEBRÁNO 2/3",
            3=>"SEBRÁNO 3/3",
            _=>null
        };
        string TransferTitle=>Pending?Number switch
        {
            1=>"IMPULS!  ·  SEBRÁNO 1/4",
            2=>"ROZBOČOVAČ!  ·  SEBRÁNO 2/4",
            3=>"ZPÁTKY DO SPÁRY!  ·  SEBRÁNO 3/4",
            4=>"VÝHYBKA!  ·  SEBRÁNO 4/4",
            _=>null
        }:Number switch
        {
            1=>"SEBRÁNO 1/4",
            2=>"SEBRÁNO 2/4",
            3=>"SEBRÁNO 3/4",
            4=>"SEBRÁNO 4/4",
            _=>null
        };
        internal string Outcome=>Used switch
        {
            -1=>"Impuls vyslán vlevo.",
            1=>"Impuls vyslán vpravo.",
            _=>Expired?"Čas vypršel. Impuls se nespustil.":null
        };
        UpperRoutesStamp(int number,int used,bool pending,int total)
        {Number=number;Used=used;Pending=pending;Total=total;}

        internal static UpperRoutesStamp Read(UpperMilestoneRoutes.Session run)
        {
            if(run==null||run.Body.State!=Fall.Phase.Falling)return default;
            int prompt=run.CurrentOffer;
            if(prompt>=0)return new UpperRoutesStamp(prompt+1,0,true,run.CueCount);
            // Even the first possible arrow may dismiss the shrinking ring.
            // Keep the accepted side (or a real expiry) until a new pickup
            // supersedes it or the washer stops. Retry clears the run itself.
            for(int i=run.CueCount-1;i>=0;i--)
                if(run.Collected(i))return new UpperRoutesStamp(i+1,run.Used(i),false,run.CueCount);
            return default;
        }
    }
}
