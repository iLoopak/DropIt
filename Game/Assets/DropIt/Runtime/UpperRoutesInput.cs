using System;

namespace DropIt
{
    internal static class UpperRoutesLaunch
    {
        internal const string Flag="-campaignUpperRoutesPreview",TransferFlag="-campaignUpperTransferPreview",
            SpringFlag="-campaignUpperSpringPreview",RehearsalFlag="-campaignUpperRehearsalPreview";
        internal const uint Seed=FirstMilestoneLaunch.Seed;
        static bool Requests(string arg,string flag)=>arg==flag||arg?.StartsWith(flag+"=",StringComparison.Ordinal)==true;
        internal static bool WantsTransfer(string[] args)=>args!=null&&args.Length>1&&Array.IndexOf(args,TransferFlag,1)>=1;
        internal static bool WantsSpring(string[] args)=>args!=null&&args.Length>1&&Array.IndexOf(args,SpringFlag,1)>=1;
        internal static bool WantsRehearsal(string[] args)=>args!=null&&args.Length>1&&Array.IndexOf(args,RehearsalFlag,1)>=1;
        internal static FirstMilestoneLaunch.Intent Select(string[] args,bool releaseDesktop)
        {
            if(args==null)return FirstMilestoneLaunch.Intent.Off;
            bool requested=false;
            for(int i=1;i<args.Length;i++)requested|=Requests(args[i],Flag)||Requests(args[i],TransferFlag)||Requests(args[i],SpringFlag)||Requests(args[i],RehearsalFlag);
            if(!requested)return FirstMilestoneLaunch.Intent.Off;
            var narrow=(string[])args.Clone();
            for(int i=1;i<narrow.Length;i++)
            {
                var arg=narrow[i];
                // The old lesson and this course are never allowed to stack.
                if(Requests(arg,FirstMilestoneLaunch.Flag))return FirstMilestoneLaunch.Intent.Refuse;
                if(arg==Flag||arg==TransferFlag||arg==SpringFlag||arg==RehearsalFlag)narrow[i]=FirstMilestoneLaunch.Flag;
                else if(Requests(arg,Flag)||Requests(arg,TransferFlag)||Requests(arg,SpringFlag)||Requests(arg,RehearsalFlag))
                    return FirstMilestoneLaunch.Intent.Refuse;
            }
            // Borrow only the unchanged desktop/window-argument policy.
            return FirstMilestoneLaunch.Select(narrow,releaseDesktop);
        }
    }

    internal sealed class UpperRoutesInput
    {
        internal enum Change { None,Aim,Drop,Exit }
        internal readonly UpperMilestoneRoutes.Session Session;
        bool needNeutral=true;
        internal UpperRoutesInput(UpperMilestoneRoutes course)=>Session=course.NewSession();
        internal Change Step(double dt,bool focused,bool intro,in FirstMilestoneKeys keys,bool springKey=false,bool rehearse=false)
        {
            if(!focused){needNeutral=true;Session.FreezeInput();return Change.None;}
            if(keys.Exit){Session.Abort();return Change.Exit;}
            if(intro){needNeutral=true;return Change.None;}
            if(!double.IsFinite(dt)||dt<=0)return Change.None;
            dt=Math.Min(.25,dt);
            if(Session.Body.State==Fall.Phase.Falling)
            {
                if(!keys.Held&&!keys.Drop&&!keys.Retry&&!keys.Align)needNeutral=false;
                Session.Frame(dt,keys.Arrow is -1 or 1 or 2?keys.Arrow:0,springKey:springKey);
                return Change.None;
            }
            if(needNeutral)
            {
                if(!keys.Held&&!keys.Drop&&!keys.Retry&&!keys.Align)needNeutral=false;
                return Change.None;
            }
            if(keys.Align&&Session.Align())return Change.Aim;
            if(keys.Retry&&Session.Retry())return Change.Drop;
            if(rehearse&&Session.ReplayLearned())return Change.Drop;
            if(keys.AimAxis is -1 or 1)
            {Session.Aim(Session.Body.AimX+keys.AimAxis*4.3*dt);return Change.Aim;}
            if(!keys.Drop)return Change.None;
            if(Session.Body.State==Fall.Phase.Stopped)
            {Session.Aim(Session.Body.AimX);return Change.Aim;}
            return Session.Release()?Change.Drop:Change.None;
        }
    }
}
