using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace DropIt
{
    // Shared editor/native check against named meshes and the authored Blender contract.
    public static class BelowDeckPrefabCheck
    {
        public const string ResourceDirectory="DropItBelowDeck/";
        static Vector3 Vec(BelowDeckCatalog.Point p)=>new Vector3(p.X,p.Y,p.Z);
        static void Check(bool success,string reason)
        {
            if(!success)throw new InvalidOperationException("BelowDeck prefab: "+reason);
        }
        public static int Inventory(GameObject root,bool checkImportedBounds)
        {
            Check(root,"not bound (make a fresh build from the full art source)");
            Check(root.GetComponentsInChildren<Collider>(true).Length==0&&
                root.GetComponentsInChildren<Rigidbody>(true).Length==0,"art rig gained physics");
            var byName=root.GetComponentsInChildren<MeshRenderer>(true).ToDictionary(m=>m.name,StringComparer.Ordinal);
            Check(byName.Count==BelowDeckCatalog.Modules.Count,"mesh list differs from authored export");
            var palette=BelowDeckCatalog.Paint.ToDictionary(p=>p.Name,StringComparer.Ordinal);
            var seen=new HashSet<string>(StringComparer.Ordinal);
            foreach(var spec in BelowDeckCatalog.Modules)
            {
                Check(byName.TryGetValue(spec.Name,out var render),"missing "+spec.Name);
                var f=render.GetComponent<MeshFilter>();
                Check(f&&f.sharedMesh&&f.sharedMesh.vertexCount>0,"empty "+spec.Name);
                var mesh=f.sharedMesh;
                uint indices=0;
                for(int s=0;s<mesh.subMeshCount;s++)indices+=mesh.GetIndexCount(s);
                Check(indices==(uint)spec.Tris*3,$"mesh count {spec.Name}: {indices/3} != {spec.Tris}");
                var materials=render.sharedMaterials;
                var slots=materials.Select(m=>m?m.name:"");
                // The exact FBX slot mapping is kept by Bind. Unity is free to
                // sort submeshes on import; requiring the same used IDs is stable.
                Check(new HashSet<string>(slots,StringComparer.Ordinal).SetEquals(spec.Paints),"paint slots "+spec.Name);
                foreach(var m in materials)
                {
                    var data=palette[m.name];
                    Check(m.shader&&m.shader.name=="Universal Render Pipeline/Lit"&&m.HasColor("_BaseColor")&&
                        !m.name.EndsWith("(Instance)",StringComparison.Ordinal),"non-authored material "+m.name);
                    Check(ColorUtility.TryParseHtmlString(data.Hex,out Color expected),"bad palette hex "+m.name);
                    var shade=m.GetColor("_BaseColor");
                    Check(Mathf.Abs(shade.r-expected.r)<.006f&&Mathf.Abs(shade.g-expected.g)<.006f&&
                        Mathf.Abs(shade.b-expected.b)<.006f&&Mathf.Abs(m.GetFloat("_Metallic")-data.Metallic)<.002f&&
                        Mathf.Abs(m.GetFloat("_Smoothness")-data.Smoothness)<.002f,"changed swatch "+m.name);
                    seen.Add(m.name);
                }
                if(!checkImportedBounds)continue;
                var pivot=root.transform.InverseTransformPoint(render.transform.position);
                Check(pivot.sqrMagnitude<.0004f,"nonzero imported pivot "+spec.Name);
                var low=root.transform.InverseTransformPoint(render.bounds.min);
                var high=root.transform.InverseTransformPoint(render.bounds.max);
                Check((Vec(spec.Min)-low).magnitude<.024f&&(Vec(spec.Max)-high).magnitude<.024f,
                    $"units or axis mismatch {spec.Name}: {low:F4}..{high:F4} vs {Vec(spec.Min):F4}..{Vec(spec.Max):F4}");
            }
            Check(seen.Count==palette.Count,"unused or missing exported paint");
            return seen.Count;
        }
    }
}
