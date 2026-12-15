using System;
using System.Globalization;
using System.IO;
using System.Text;

namespace DropIt
{
    internal sealed class EconomyFile : IEconomyStore
    {
        public const string Filename="dropit-economy-pilot-v1.dat";
        public const string Trial12BandsFilename="dropit-economy-bands-pilot-v2.dat";
        const string Schema="DROPIT-ECO-1",Trial12BandsSchema="DROPIT-ECO-BANDS-2";
        readonly string file;
        readonly EconomyPricing pricing;
        string ActiveSchema=>pricing==EconomyPricing.Trial12BandsV2?Trial12BandsSchema:Schema;
        public EconomyFile(string directory,EconomyPricing pricing=EconomyPricing.FlatV1)
        {
            this.pricing=pricing;
            file=Path.Combine(directory,pricing==EconomyPricing.Trial12BandsV2?Trial12BandsFilename:Filename);
        }
        public static EconomyFlow OpenBandedTrial(string directory)
            =>new EconomyFlow(new EconomyFile(directory,EconomyPricing.Trial12BandsV2),EconomyPricing.Trial12BandsV2);

        public bool TryLoad(out EconomyProfile profile)
        {
            try
            {
                try
                {
                    using var stream=new FileStream(file,FileMode.Open,FileAccess.Read,FileShare.Read|FileShare.Delete);
                    if(stream.Length>256){profile=default;return false;}
                    using var reader=new StreamReader(stream,Encoding.ASCII,false);
                    return TryDecode(reader.ReadToEnd(),out profile);
                }
                catch(FileNotFoundException){profile=default;return true;}
                catch(DirectoryNotFoundException){profile=default;return true;}
            }
            catch(Exception e) when(IsDiskError(e)){profile=default;return false;}
        }
        public bool TryCommit(EconomyProfile expected,EconomyProfile replacement)
        {
            string pending=null;
            try
            {
                Directory.CreateDirectory(Path.GetDirectoryName(file));
                using var gate=new FileStream(file+".lock",FileMode.OpenOrCreate,FileAccess.ReadWrite,FileShare.None);
                if(!TryLoad(out var found)||Encode(found)!=Encode(expected)||
                    replacement.Revision!=expected.Revision+1)return false;
                string encoded=Encode(replacement);
                if(pricing==EconomyPricing.Trial12BandsV2&&!TryDecode(encoded,out _))return false;
                pending=file+"."+Guid.NewGuid().ToString("N")+".tmp";
                using(var stream=new FileStream(pending,FileMode.CreateNew,FileAccess.Write,FileShare.None))
                {
                    var bytes=Encoding.ASCII.GetBytes(encoded);
                    stream.Write(bytes,0,bytes.Length);
                    stream.Flush(true);
                }
                if(found.Revision==0&&!File.Exists(file))File.Move(pending,file);
                else File.Replace(pending,file,null);
                return true;
            }
            catch(Exception e) when(IsDiskError(e)){return false;}
            finally
            {
                if(pending!=null)
                {
                    try {File.Delete(pending);}
                    catch(Exception e) when(IsDiskError(e)){}
                }
            }
        }
        static bool IsDiskError(Exception e)=>e is IOException||e is UnauthorizedAccessException||
            e is NotSupportedException||e is System.Security.SecurityException;
        string Encode(EconomyProfile p)
        {
            var r=p.Receipt;
            int flags=(p.Warmup?1:0)|(p.Risk?2:0)|(p.Catch?4:0)|(p.Insight?8:0);
            return FormattableString.Invariant(
                $"{ActiveSchema}|{p.Revision}|{p.Balance}|{flags}|{r.Attempt}|{r.Slabs}|{r.Fixtures}|{r.Warmup}|{r.Risk}|{r.Catch}|{r.Credited}");
        }
        bool TryDecode(string data,out EconomyProfile profile)
        {
            profile=default;
            var cells=data.Split('|');
            if(cells.Length!=11||cells[0]!=ActiveSchema)return false;
            var n=new long[10];
            for(int i=0;i<n.Length;i++)
                if(!long.TryParse(cells[i+1],NumberStyles.None,CultureInfo.InvariantCulture,out n[i]))return false;
            if(n[0]<=0||n[0]>=long.MaxValue-1||n[1]>RunEconomy.BalanceLimit||n[2]>15||
                n[3]<=0||n[3]>=long.MaxValue-1||
                !ValidTotals(n[4],n[5])||
                (n[6]!=0&&n[6]!=RunEconomy.WarmupReward)||(n[7]!=0&&n[7]!=RunEconomy.RiskReward)||
                (n[8]!=0&&n[8]!=RunEconomy.CatchReward)||n[9]>n[4]+n[5]+n[6]+n[7]+n[8])return false;
            int flags=(int)n[2];
            if((n[6]!=0&&(flags&1)==0)||(n[7]!=0&&(flags&2)==0)||(n[8]!=0&&(flags&4)==0))return false;
            var r=new EconomyReceipt(n[3],(int)n[4],(int)n[5],(int)n[6],(int)n[7],(int)n[8],(int)n[9]);
            profile=new EconomyProfile(n[0],(int)n[1],(flags&1)!=0,(flags&2)!=0,(flags&4)!=0,(flags&8)!=0,r);
            return true;
        }
        bool ValidTotals(long slabs,long fixtures)
        {
            if(pricing==EconomyPricing.Trial12BandsV2)return Trial12Bands.AllowsTotals(slabs,fixtures);
            return slabs<=RunEconomy.MaxRank*RunEconomy.SlabReward&&slabs%RunEconomy.SlabReward==0&&
                   fixtures<=RunEconomy.MaxRank*RunEconomy.FixtureReward&&fixtures%RunEconomy.FixtureReward==0;
        }
    }
}
