using System;
using System.Globalization;
using System.IO;
using System.Security.Cryptography;
using System.Text;

namespace DropIt
{
    // A native pilot may only be mounted in an explicitly prepared QA root.
    // Never use Application.persistentDataPath for this developer feature.
    internal static class Core51OfflineRoot
    {
        public static ICore51Store Authorized()
            =>Open(Environment.GetEnvironmentVariable("DROPIT_CORE51_DISPOSABLE_ROOT"),
                Environment.GetEnvironmentVariable("DROPIT_CORE51_DISPOSABLE_NONCE"));
        internal static ICore51Store Open(string path,string cookie)
        {
            if(string.IsNullOrEmpty(path)||string.IsNullOrEmpty(cookie)||cookie.Length!=32||!Guid.TryParseExact(cookie,"N",out _))return null;
            try
            {
                string full=Path.GetFullPath(path).TrimEnd(Path.DirectorySeparatorChar);
                var dir=new DirectoryInfo(full);
                string parent=dir.Parent?.FullName.TrimEnd(Path.DirectorySeparatorChar);
                string temp=Path.GetFullPath(Path.GetTempPath()).TrimEnd(Path.DirectorySeparatorChar);
                if(!dir.Name.StartsWith("dropit-core51-disposable-",StringComparison.Ordinal)||
                    (parent!=temp&&parent!="/tmp"&&parent!="/private/tmp")||!dir.Exists||
                    (dir.Attributes&FileAttributes.ReparsePoint)!=0)return null;
                string nonce=Path.Combine(full,"qa.cookie");
                var note=new FileInfo(nonce);
                if(!note.Exists||note.Length>34||(note.Attributes&FileAttributes.ReparsePoint)!=0||
                    !StringComparer.Ordinal.Equals(File.ReadAllText(nonce).TrimEnd('\r','\n'),cookie))return null;
                // Reject existing redirects in either wallet, including the
                // copied test snapshot. Tests never point at the user's v1.
                foreach(var leaf in new[]{(CampaignWalletFile.Namespace,CampaignWalletFile.Filename),
                    (Core51File.Namespace,Core51File.Filename)})
                {
                    string dirPath=Path.Combine(full,leaf.Item1);
                    if(Linked(dirPath)||Linked(Path.Combine(dirPath,leaf.Item2))||Linked(Path.Combine(dirPath,leaf.Item2+".lock")))return null;
                }
                return new Core51File(full);
            }
            catch(Exception e) when(e is IOException||e is UnauthorizedAccessException||e is ArgumentException||e is NotSupportedException)
            {return null;}
        }
        static bool Linked(string path)
        {
            try{return (File.GetAttributes(path)&FileAttributes.ReparsePoint)!=0;}
            catch(FileNotFoundException){return false;}
            catch(DirectoryNotFoundException){return false;}
        }
    }

    // The existing build keeps its v1 account. This explicit private pilot
    // snapshots it once. There is deliberately no two-way synchronization.
    internal sealed class Core51File : ICore51Store
    {
        public const string Namespace="dropit-core51-offline-pilot-v2", Filename="ledger.dat";
        const string Schema="DROPIT-CORE51-OFFLINE-2";
        const int ShortLimit=1536;
        readonly CampaignWalletFile legacy;
        readonly string file;
        public Core51File(string root)
        {
            legacy=new CampaignWalletFile(root);
            file=Path.Combine(root,Namespace,Filename);
        }
        public bool TryReadOrImport(out Core51State state)
        {
            state=default;
            try
            {
                using var held=Lock();
                if(!Read(out state,out bool exists))return false;
                if(exists)return true; // never consult v1 again after the snapshot
                if(!legacy.TryLoad(out var current)||!current.Valid)return false;
                state=Core51State.FromV1(current);
                return Write(state,false);
            }
            catch(Exception e) when(Disk(e)){state=default;return false;}
        }
        public bool Commit(in Core51State expected,in Core51State next)
        {
            if(!next.CanFollow(expected))return false;
            try
            {
                using var held=Lock();
                return Read(out var existing,out bool exists)&&exists&&existing.Same(expected)&&Write(next,true);
            }
            catch(Exception e) when(Disk(e)){return false;}
        }
        FileStream Lock()
        {
            Directory.CreateDirectory(Path.GetDirectoryName(file));
            return new FileStream(file+".lock",FileMode.OpenOrCreate,FileAccess.ReadWrite,FileShare.None);
        }
        bool Read(out Core51State state,out bool exists)
        {
            state=default;exists=false;
            try
            {
                using var stream=new FileStream(file,FileMode.Open,FileAccess.Read,FileShare.Read|FileShare.Delete);
                exists=true;
                if(stream.Length==0||stream.Length>ShortLimit)return false;
                using var reader=new StreamReader(stream,Encoding.ASCII,false);
                return Decode(reader.ReadToEnd(),out state);
            }
            catch(FileNotFoundException){return true;}
        }
        bool Write(in Core51State state,bool exists)
        {
            if(!state.Valid)return false;
            string scratch=file+"."+Guid.NewGuid().ToString("N")+".stage";
            try
            {
                var bytes=Encoding.ASCII.GetBytes(Encode(state));
                using(var stream=new FileStream(scratch,FileMode.CreateNew,FileAccess.Write,FileShare.None))
                {stream.Write(bytes,0,bytes.Length);stream.Flush(true);}
                if(exists)File.Replace(scratch,file,null);
                else File.Move(scratch,file);
                return true;
            }
            finally {try {File.Delete(scratch);}catch(Exception e) when(Disk(e)){} }
        }
        static bool Disk(Exception e)=>e is IOException||e is UnauthorizedAccessException||
            e is NotSupportedException||e is System.Security.SecurityException;
        static string Digest(string s)
        {
            using var sha=SHA256.Create();
            return BitConverter.ToString(sha.ComputeHash(Encoding.ASCII.GetBytes(s))).Replace("-","");
        }
        internal static string Encode(in Core51State state)
        {
            string v1=state.Earned.Revision==0?"-":Convert.ToBase64String(Encoding.ASCII.GetBytes(CampaignWalletFile.Encode(state.Earned)));
            string cols=FormattableString.Invariant(
                $"{Schema}|{state.Revision}|{state.LastRun}|{state.ActiveRun}|{state.FirstCoreRun}|{state.WinningRun}|{state.Session:N}|{state.Purchase:N}|{state.Debit}|{(state.Equipped?1:0)}|{v1}");
            return cols+"|"+Digest(cols);
        }
        internal static bool Decode(string data,out Core51State state)
        {
            state=default;
            var a=data?.Split('|');
            if(a==null||a.Length!=12||a[0]!=Schema||a[11].Length!=64||
                !StringComparer.Ordinal.Equals(a[11],Digest(data.Substring(0,data.Length-65))))return false;
            var n=new long[5];
            for(int i=0;i<n.Length;i++)
                if(a[i+1].Length>19||!long.TryParse(a[i+1],NumberStyles.None,CultureInfo.InvariantCulture,out n[i]))return false;
            if(!Guid.TryParseExact(a[6],"N",out var session)||!Guid.TryParseExact(a[7],"N",out var purchase)||
                !int.TryParse(a[8],NumberStyles.None,CultureInfo.InvariantCulture,out int debit)||
                (a[9]!="1"&&a[9]!="0"))return false;
            CampaignWalletState earned=default;
            if(a[10]!="-")
            {
                byte[] bytes;
                try {bytes=Convert.FromBase64String(a[10]);}catch(FormatException){return false;}
                if(!CampaignWalletFile.Decode(Encoding.ASCII.GetString(bytes),out earned))return false;
            }
            var parsed=new Core51State(n[0],earned,n[1],n[2],n[3],n[4],session,purchase,debit,a[9]=="1");
            if(!parsed.Valid||!StringComparer.Ordinal.Equals(data,Encode(parsed)))return false;
            state=parsed;return true;
        }
    }
}
