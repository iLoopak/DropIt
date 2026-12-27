using System;
using System.IO;
using System.Security.Cryptography;
using System.Text;

namespace DropIt
{
    internal sealed class CampaignServiceFile : ICampaignServiceStore
    {
        internal const string Namespace="dropit-campaign-service-closed-v1", Filename="credits.dat";
        const string Schema="DROPIT-SERVICE-CLOSED-1", GrossSchema="DROPIT-SERVICE-GROSS-1";
        readonly string file;
        internal CampaignServiceFile(string root)=>file=Path.Combine(root,Namespace,Filename);

        public bool Read(out CampaignServiceState state)
        {
            state=default;
            try
            {
                using var stream=new FileStream(file,FileMode.Open,FileAccess.Read,FileShare.Read|FileShare.Delete);
                if(stream.Length==0||stream.Length>512)return false;
                using var read=new StreamReader(stream,Encoding.ASCII,false);
                return Decode(read.ReadToEnd(),out state);
            }
            catch(FileNotFoundException){return true;}
            catch(DirectoryNotFoundException){return true;}
            catch(Exception e) when(Disk(e)){return false;}
        }
        public bool Commit(in CampaignServiceState expected,in CampaignServiceState next)
        {
            if(!next.Follows(expected))return false;
            string stage=null;
            try
            {
                Directory.CreateDirectory(Path.GetDirectoryName(file));
                using var gate=new FileStream(file+".lock",FileMode.OpenOrCreate,FileAccess.ReadWrite,FileShare.None);
                if(!Read(out var current)||!current.Same(expected))return false;
                stage=file+"."+Guid.NewGuid().ToString("N")+".stage";
                byte[] bytes=Encoding.ASCII.GetBytes(Encode(next));
                using(var stream=new FileStream(stage,FileMode.CreateNew,FileAccess.Write,FileShare.None))
                {stream.Write(bytes,0,bytes.Length);stream.Flush(true);}
                if(current.Gross.Revision==0)File.Move(stage,file);
                else File.Replace(stage,file,null);
                return true;
            }
            catch(Exception e) when(Disk(e)){return false;}
            finally
            {
                if(stage!=null)
                {
                    try {File.Delete(stage);}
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
        internal static string Encode(in CampaignServiceState state)
        {
            string core=$"{Schema}|{(state.Owned?1:0)}|{CampaignWalletFile.Encode(state.Gross,GrossSchema)}";
            return core+"|"+Hash(core);
        }
        internal static bool Decode(string data,out CampaignServiceState state)
        {
            state=default;
            if(data==null||data.Length>512||data.Length<66||data[data.Length-65]!='|')return false;
            string sign=data.Substring(data.Length-64),core=data.Substring(0,data.Length-65);
            if(!StringComparer.Ordinal.Equals(sign,Hash(core)))return false;
            var parts=core.Split(new[]{'|'},3);
            if(parts.Length!=3||parts[0]!=Schema||parts[1] is not ("0" or "1")||
                !CampaignWalletFile.Decode(parts[2],out var gross,GrossSchema))return false;
            var copy=new CampaignServiceState(gross,parts[1]=="1");
            if(!copy.Valid||!StringComparer.Ordinal.Equals(data,Encode(copy)))return false;
            state=copy;
            return true;
        }
    }
}
