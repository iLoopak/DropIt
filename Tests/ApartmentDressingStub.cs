// Minimal pose sink for the portable audit. The build inventories real
// Unity transforms, normals and renderer bounds separately.
using System;
using System.Collections.Generic;

namespace UnityEngine
{
    internal readonly record struct Vector3(float x,float y,float z)
    {
        public static Vector3 zero=>default;
        public static Vector3 operator +(Vector3 a,Vector3 b)=>new(a.x+b.x,a.y+b.y,a.z+b.z);
        public static Vector3 operator -(Vector3 a,Vector3 b)=>new(a.x-b.x,a.y-b.y,a.z-b.z);
    }
    internal sealed class Transform
    {
        public readonly Dictionary<string,Vector3> Pivots=new();
    }
}

namespace DropIt
{
    using UnityEngine;

    internal readonly struct Part
    {
        readonly Transform frame;
        readonly string key;
        public readonly Vector3 p;
        public Part(Transform room,string label)
        {
            frame=room;
            key=label;
            p=room.Pivots[key];
        }
        public void Pose(Vector3 offset,Vector3 tilt)
        {
            if(tilt!=Vector3.zero)throw new InvalidOperationException("Apartment room dressing changed rotation.");
            frame.Pivots[key]=p+offset;
        }
    }
}
