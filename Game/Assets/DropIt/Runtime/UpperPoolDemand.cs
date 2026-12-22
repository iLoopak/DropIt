using System;

namespace DropIt
{
    // Headless demand calculation. All expensive instances prewarm before the
    // release; a cache miss during a swept contact is a broken layout contract.
    internal static class UpperPoolDemand
    {
        public const int Kinds=(int)RoomShell.Apartment+1, Fixtures=(int)FloorFixture.RootShelf+1;
        public const int ShellBudget=23, FixtureBudget=10;
        public static void Read(TowerStack tower,int[] shells,int[] fixtures)
        {
            // Recognize only the private three-storey constructors, not
            // arbitrary truncated layouts. Service is OfficeLed and has no fork.
            bool practice=tower?.FloorCount==3&&
                (tower.Fork.IsShort&&tower.Recipe==TowerRecipe.MixedResidential||
                 tower.IsServiceShortPractice&&tower.Recipe==TowerRecipe.OfficeLed);
            var campaign=tower?.Campaign;
            if((!UpperTower.IsMixed(tower)&&!practice&&campaign==null)||shells.Length!=Kinds||fixtures.Length!=Fixtures)
                throw new ArgumentException("Only an authored mixed recipe or isolated practice can prewarm this cutaway.");
            Array.Clear(shells,0,shells.Length);
            Array.Clear(fixtures,0,fixtures.Length);
            var activeShells=new int[Kinds];
            var activeFixtures=new int[Fixtures];
            int a=0,b=-1;
            for(int i=0;i<tower.FloorCount;i++)
            {
                var (first,last)=UpperWindow.StreamRange(i,tower.FloorCount,tower);
                while(a<first)
                {
                    var hide=tower[a];
                    if(campaign==null||campaign.IsUpper(a))activeShells[(int)hide.Shell]--;
                    a++;
                    if(hide.Fixture!=FloorFixture.None)activeFixtures[(int)hide.Fixture]--;
                }
                while(b<last)
                {
                    var show=tower[++b];
                    int shell=(int)show.Shell, fixture=(int)show.Fixture;
                    if(campaign==null||campaign.IsUpper(b))shells[shell]=Math.Max(shells[shell],++activeShells[shell]);
                    if(fixture!=0)fixtures[fixture]=Math.Max(fixtures[fixture],++activeFixtures[fixture]);
                }
            }
        }
        public static void Validate(int[] shells,int[] fixtures)
        {
            int a=0,b=0;
            foreach(int n in shells)a+=n;
            foreach(int n in fixtures)b+=n;
            // Exactly two root shelves can coexist; do not relax any furniture pool limit.
            int roots=fixtures[(int)FloorFixture.RootShelf];
            if(a>ShellBudget||b-roots>FixtureBudget||roots>2)
                throw new InvalidOperationException($"Mixed cutaway exceeded its pool cap ({a} shell, {b} fixture).");
        }
    }
}
