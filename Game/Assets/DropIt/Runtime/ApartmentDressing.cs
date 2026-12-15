using System;
using UnityEngine;

namespace DropIt
{
    // One imported shell and six interchangeable placements, not a model per
    // floor style. A reused view never takes its new offset from its old pose.
    internal sealed class ApartmentDressing
    {
        public const int LayoutCount=ApartmentSockets.LayoutCount;
        readonly Part[] pieces=new Part[ApartmentSockets.PartCount];
        internal int ActiveLayout { get; private set; }=-1;

        public ApartmentDressing(Transform room)
        {
            for(int i=0;i<pieces.Length;i++)
                pieces[i]=new Part(room,ApartmentSockets.PartName(i));
        }

        public void Apply(int layout)
        {
            if((uint)layout>=LayoutCount)throw new ArgumentOutOfRangeException(nameof(layout));
            for(int i=0;i<pieces.Length;i++)
            {
                var (x,y,z)=ApartmentSockets.Position(layout,i);
                pieces[i].Pose(new Vector3(x,y,z)-pieces[i].p,Vector3.zero);
            }
            ActiveLayout=layout;
        }
    }
}
