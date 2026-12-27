using System;
using System.Globalization;

namespace DropIt
{
    // Published, inspectable price data for an expressly optional playtest.
    // Neither the private QA asset nor command-line values quote this offer.
    internal enum Core51PublicStatus { Off, NeedsCopy, PriceUnavailable, AccountUnavailable, Ready, CopiedExisting, StartedEmpty }
    internal readonly struct Core51PublicResult
    {
        public readonly Core51PublicStatus Status;
        public readonly Core51Pilot Pilot;
        public Core51PublicResult(Core51PublicStatus status,Core51Pilot pilot=null)
        {
            Status=status;
            // An explicitly requested but rejected pilot is isolated read-only;
            // it must not silently play the alternate old finale or write V1.
            Pilot=pilot??(status==Core51PublicStatus.Off?null:new Core51Pilot(null,0));
        }
    }
    internal static class Core51PublicEntry
    {
        public const string Flag="-campaignCore51Pilot", CopyFlag="-campaignCore51CopyV1";
        internal const string Resource="DropIt/Core51/PublicPlaytest-v1";
        internal const string Namespace="dropit-campaign-core51-pilot-v2";
        internal const string StoreSchema="DROPIT-CORE51-PLAYTEST-2.V1";
        const string QuoteHeader="DROPIT-CORE51-QUOTE-1|playtest-1|campaign-full-v2|";
        static int Count(string[] args,string flag)
        {
            int n=0;if(args!=null)foreach(string arg in args)if(arg==flag)n++;return n;
        }
        internal static bool ReadPrice(string value,out int price)
        {
            price=0;
            if(string.IsNullOrEmpty(value)||value.Length>80)return false;
            var text=value.TrimEnd('\r','\n');
            if(!text.StartsWith(QuoteHeader,StringComparison.Ordinal))return false;
            string n=text.Substring(QuoteHeader.Length);
            return int.TryParse(n,NumberStyles.None,CultureInfo.InvariantCulture,out price)&&price>0&&price<=500&&
                n==price.ToString(CultureInfo.InvariantCulture);
        }
        internal static Core51PublicResult Open(string[] args,bool desktop,bool campaign,bool diagnostic,Fall sim,
            Func<string> quote,Func<string> dataRoot)
        {
            int requested=Count(args,Flag), copy=Count(args,CopyFlag);
            if(requested==0||!CampaignWalletEntry.Allows(args,desktop,campaign,diagnostic,sim))return default;
            if(requested!=1||copy>1||Count(args,Core51Policy.Flag)>0||Count(args,"-rewind")>0||Count(args,"-replay")>0)
                return new Core51PublicResult(Core51PublicStatus.AccountUnavailable);
            if(!ReadPrice(quote?.Invoke(),out var price))return new Core51PublicResult(Core51PublicStatus.PriceUnavailable);
            if(!Core51File.TryPublic(dataRoot?.Invoke(),copy==1,out var store,out var existing))
                return new Core51PublicResult(Core51PublicStatus.AccountUnavailable);
            if(!existing&&copy==0)return new Core51PublicResult(Core51PublicStatus.NeedsCopy);
            var pilot=new Core51Pilot(store,price);
            if(!pilot.Available)return new Core51PublicResult(Core51PublicStatus.AccountUnavailable);
            return new Core51PublicResult(store.Loaded switch
            {
                Core51DiskStart.Copied=>Core51PublicStatus.CopiedExisting,
                Core51DiskStart.Empty=>Core51PublicStatus.StartedEmpty,
                _=>Core51PublicStatus.Ready
            },pilot);
        }
    }
}
