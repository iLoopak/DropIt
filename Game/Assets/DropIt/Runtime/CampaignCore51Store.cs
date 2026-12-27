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
    internal enum Core51DiskStart { Existing, Empty, Copied }
    internal sealed class Core51File : ICore51Store,IRelayLedger
    {
        public const string Namespace="dropit-core51-offline-pilot-v2", Filename="ledger.dat";
        const string Schema="DROPIT-CORE51-OFFLINE-2";
        internal const string RelayNamespace="dropit-campaign-relay-v1",RelaySchema="DROPIT-RELAY-1";
        public bool RelayOnly {get;}
        const int ShortLimit=1536;
        readonly CampaignWalletFile legacy;
        readonly string root,file,schema;
        readonly bool publicAccount,allowImport;
        internal Core51DiskStart Loaded {get; private set;}
        public Core51File(string root):this(root,false,true){}
        Core51File(string root,bool publicAccount,bool allowImport,bool relay=false)
        {
            this.root=root;this.publicAccount=publicAccount;this.allowImport=allowImport;RelayOnly=relay;
            schema=relay?RelaySchema:publicAccount?Core51PublicEntry.StoreSchema:Schema;
            if(!relay)legacy=new CampaignWalletFile(root);
            file=Path.Combine(root,relay?RelayNamespace:publicAccount?Core51PublicEntry.Namespace:Namespace,Filename);
        }
        internal static bool TryPublic(string raw,bool authorized,out Core51File opened,out bool existing)=>
            TryOpen(raw,authorized,false,out opened,out existing);
        internal static bool TryRelay(string raw,out Core51File opened)=>TryOpen(raw,true,true,out opened,out _);
        static bool TryOpen(string raw,bool authorized,bool relay,out Core51File opened,out bool existing)
        {
            opened=null;existing=false;
            if(string.IsNullOrWhiteSpace(raw)||!Path.IsPathRooted(raw))return false;
            try
            {
                string full=Path.GetFullPath(raw).TrimEnd(Path.DirectorySeparatorChar);
                if(string.IsNullOrEmpty(full)||full==Path.GetPathRoot(full)||!Regular(full,true,out _))return false;
                string folder=Path.Combine(full,relay?RelayNamespace:Core51PublicEntry.Namespace);
                string target=Path.Combine(folder,Filename);
                if(!Regular(folder,true,out _)||!Regular(target,false,out existing)||!Regular(target+".lock",false,out _))return false;
                opened=new Core51File(full,true,authorized,relay);
                return true;
            }
            catch(Exception e) when(Disk(e)||e is ArgumentException){return false;}
        }
        static bool Regular(string path,bool folder,out bool exists)
        {
            exists=false;
            try
            {
                var attributes=File.GetAttributes(path);
                exists=true;
                return (attributes&FileAttributes.ReparsePoint)==0&&((attributes&FileAttributes.Directory)!=0)==folder;
            }
            catch(FileNotFoundException){return true;}
            catch(DirectoryNotFoundException){return true;}
        }
        bool Import(out CampaignWalletState state,out bool present)
        {
            state=default;present=false;
            if(RelayOnly)return true; // deliberately empty: never inspect V1
            if(!publicAccount)return legacy.TryReadForCopy(out state,out present);
            string folder=Path.Combine(root,CampaignWalletFile.Namespace);
            string source=Path.Combine(folder,CampaignWalletFile.Filename);
            // Reading an existing file is already atomic under V1's own
            // replace protocol. Do not write to, lock, or repair V1 for this.
            if(!Regular(folder,true,out _)||!Regular(source,false,out var tracked)||!Regular(source+".lock",false,out _)||
                !legacy.TryReadForCopy(out state,out present))return false;
            return present||!tracked;
        }
        public bool TryReadOrImport(out Core51State state)
        {
            state=default;
            try
            {
                if(!allowImport&&(!Regular(file,false,out bool present)||!present))return false;
                using var held=Lock();
                if(!Read(out state,out bool exists))return false;
                if(exists){Loaded=Core51DiskStart.Existing;return true;} // never consult v1 again after the snapshot
                if(!allowImport||!Import(out var current,out var hadV1)||!current.Valid)return false;
                state=Core51State.FromV1(current);
                if(!Write(state,false))return false;
                Loaded=hadV1?Core51DiskStart.Copied:Core51DiskStart.Empty;
                return true;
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
                return Decode(reader.ReadToEnd(),out state,schema);
            }
            catch(FileNotFoundException){return true;}
        }
        bool Write(in Core51State state,bool exists)
        {
            if(!state.Valid)return false;
            string scratch=file+"."+Guid.NewGuid().ToString("N")+".stage";
            try
            {
                var bytes=Encoding.ASCII.GetBytes(Encode(state,schema));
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
        internal static string Encode(in Core51State state,string format=Schema)
        {
            string v1=state.Earned.Revision==0?"-":Convert.ToBase64String(Encoding.ASCII.GetBytes(CampaignWalletFile.Encode(state.Earned)));
            string cols=FormattableString.Invariant(
                $"{format}|{state.Revision}|{state.LastRun}|{state.ActiveRun}|{state.FirstCoreRun}|{state.WinningRun}|{state.Session:N}|{state.Purchase:N}|{state.Debit}|{(state.Equipped?1:0)}|{v1}");
            return cols+"|"+Digest(cols);
        }
        internal static bool Decode(string data,out Core51State state,string format=Schema)
        {
            state=default;
            var a=data?.Split('|');
            if(a==null||a.Length!=12||a[0]!=format||a[11].Length!=64||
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
            if(!parsed.Valid||!StringComparer.Ordinal.Equals(data,Encode(parsed,format)))return false;
            state=parsed;return true;
        }
    }
}
