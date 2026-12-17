using System;
using System.Globalization;
using System.IO;
using System.Security.Cryptography;
using System.Text;

namespace DropIt
{
    internal sealed class CampaignWalletFile : ICampaignWalletStore
    {
        public const string Namespace="dropit-campaign-new-work-pilot-v1";
        public const string RazNamespace="dropit-campaign-raz-pilot-v1";
        public const string Filename="credits.dat";
        const string Schema="DROPIT-CAMPAIGN-NEW-1";
        const string RazSchema="DROPIT-CAMPAIGN-RAZ-TRIAL-1";
        const int ShortLimit=512;
        readonly string file, schema;
        public CampaignWalletFile(string directory,bool razPilot=false)
        {
            file=Path.Combine(directory,razPilot?RazNamespace:Namespace,Filename);
            schema=razPilot?RazSchema:Schema;
        }

        public bool TryLoad(out CampaignWalletState state)=>TryReadForCopy(out state,out _);
        internal bool TryReadForCopy(out CampaignWalletState state,out bool present)
        {
            state=default;present=false;
            try
            {
                try
                {
                    using var stream=new FileStream(file,FileMode.Open,FileAccess.Read,FileShare.Read|FileShare.Delete);
                    present=true;
                    if(stream.Length==0||stream.Length>ShortLimit)return false;
                    using var read=new StreamReader(stream,Encoding.ASCII,false);
                    return Decode(read.ReadToEnd(),out state,schema);
                }
                catch(FileNotFoundException){return true;}
                catch(DirectoryNotFoundException){return true;}
            }
            catch(Exception e) when(Disk(e)){return false;}
        }

        public bool TryCommit(in CampaignWalletState expected,in CampaignWalletState next)
        {
            if(!expected.Valid||!next.Valid||next.Revision!=expected.Revision+1)return false;
            string temporary=null;
            try
            {
                Directory.CreateDirectory(Path.GetDirectoryName(file));
                // Separate lock from the replaceable payload. Compare and
                // commit a complete immutable profile, not separate prefs.
                using var gate=new FileStream(file+".lock",FileMode.OpenOrCreate,FileAccess.ReadWrite,FileShare.None);
                if(!TryLoad(out var current)||!current.Same(expected))return false;
                temporary=file+"."+Guid.NewGuid().ToString("N")+".stage";
                byte[] bytes=Encoding.ASCII.GetBytes(Encode(next,schema));
                using(var stream=new FileStream(temporary,FileMode.CreateNew,FileAccess.Write,FileShare.None))
                {
                    stream.Write(bytes,0,bytes.Length);
                    stream.Flush(true);
                }
                if(current.Revision==0)File.Move(temporary,file);
                else File.Replace(temporary,file,null);
                return true;
            }
            catch(Exception e) when(Disk(e)){return false;}
            finally
            {
                if(temporary!=null)
                {
                    try {File.Delete(temporary);}
                    catch(Exception e) when(Disk(e)){}
                }
            }
        }
        static bool Disk(Exception e)=>e is IOException||e is UnauthorizedAccessException||
            e is NotSupportedException||e is System.Security.SecurityException;

        static string Hash(string core)
        {
            using var sha=SHA256.Create();
            return BitConverter.ToString(sha.ComputeHash(Encoding.ASCII.GetBytes(core))).Replace("-","");
        }
        internal static string Encode(in CampaignWalletState state,string schema=Schema)
        {
            var r=state.Receipt;
            string core=FormattableString.Invariant(
                $"{schema}|{state.Revision}|{state.Balance}|{state.DeepestOpen}|{state.Cabinets}|{(state.Insight?1:0)}|{r.Attempt}|{r.Slabs}|{r.Fixtures}|{r.Warmup}|{r.Risk}|{r.Catch}|{r.Credited}");
            return core+"|"+Hash(core);
        }
        internal static bool Decode(string data,out CampaignWalletState state,string schema=Schema)
        {
            state=default;
            var cells=data.Split('|');
            if(cells.Length!=14||cells[0]!=schema||cells[13].Length!=64||
               !StringComparer.Ordinal.Equals(cells[13],Hash(data.Substring(0,data.Length-65))))return false;
            var n=new long[12];
            for(int i=0;i<n.Length;i++)
                if(cells[i+1].Length>19||!long.TryParse(cells[i+1],NumberStyles.None,CultureInfo.InvariantCulture,out n[i]))return false;
            if(n[0]<=0||n[1]>int.MaxValue||n[2]>CampaignCredits.Terminal||n[3]>(long)CampaignCredits.CabinetMask||
                n[4]>1||n[6]>CampaignCredits.Blocks(CampaignCredits.Terminal)||n[7]>CampaignCredits.CabinetCount||
                n[8]>CampaignCredits.Warmup||n[9]>CampaignCredits.Brace||n[10]>CampaignCredits.Grade||n[11]>int.MaxValue)return false;
            var receipt=new EconomyReceipt(n[5],(int)n[6],(int)n[7],(int)n[8],(int)n[9],(int)n[10],(int)n[11]);
            var decoded=new CampaignWalletState(n[0],(int)n[1],(int)n[2],(ulong)n[3],n[4]!=0,receipt);
            if(!decoded.Valid||!StringComparer.Ordinal.Equals(data,Encode(decoded,schema)))return false;
            state=decoded;return true;
        }
    }
}
