using System;
using UnityEngine;
using K=DropIt.CampaignOffice.Kind;

namespace DropIt
{
    // Match the four moving/background sockets one-for-one. The two static
    // additions use idle CampaignRoomFrame slots; there is no second shell.
    internal sealed class MediaOfficeSkin
    {
        internal readonly K Kind;
        internal readonly CampaignArt.Piece[] Parts;
        internal readonly CampaignArt.Mounted[] Stills;
        static readonly string[] Names={"Office_Back","Office_Chair","Office_Plant","Office_Cabinet"};
        MediaOfficeSkin(K kind,CampaignArt.Piece[] pieces)
        {
            Kind=kind;Parts=pieces;
            Stills=new[]{new CampaignArt.Mounted(pieces[4],new CampaignArt.Mount("rear-left")),
                         new CampaignArt.Mounted(pieces[5],new CampaignArt.Mount("rear-right"))};
        }

        // Import gate: all six authored pivots, shaders, positive dimensions,
        // render budget and absence of physics. A partial variant never mounts.
        internal static MediaOfficeSkin From(GameObject root,K kind)
        {
            if(!root||root.GetComponentsInChildren<Collider>(true).Length!=0||
               root.GetComponentsInChildren<Rigidbody>(true).Length!=0)return null;
            bool board=kind==K.BoardLink;
            var expected=board?
                new[]{Vector3.zero,new Vector3(-4.363f,0,1.91f),new Vector3(4.48f,0,1.863f),new Vector3(-1.623f,0,1.886f),
                    new Vector3(-2.14f,2.166f,2.256f),new Vector3(2.616f,0,1.932f)}:
                new[]{Vector3.zero,new Vector3(.793f,0,1.866f),new Vector3(-4.647f,0,.617f),new Vector3(5.326f,0,.483f),
                    new Vector3(-2.704f,0,1.939f),new Vector3(3.619f,0,2.006f)};
            var pieces=new CampaignArt.Piece[6];
            long tris=0;int slots=0;
            var skins=root.GetComponentsInChildren<MeshRenderer>(true);
            if(skins.Length!=6||kind==K.None)return null;
            foreach(var r in skins)
            {
                int i=r.name==(board?"Media_Screen":"Media_Console")?4:
                    r.name==(board?"Media_Camera":"Media_Rack")?5:Array.IndexOf(Names,r.name);
                var f=r.GetComponent<MeshFilter>();
                if(i<0||pieces[i].Geometry||!f||!f.sharedMesh||!r.enabled)return null;
                var mesh=f.sharedMesh;
                var paints=r.sharedMaterials;
                if(paints.Length!=mesh.subMeshCount||mesh.vertexCount==0)return null;
                for(int s=0;s<paints.Length;s++)
                {
                    if(!paints[s]||!paints[s].shader||paints[s].shader.name!="Universal Render Pipeline/Lit"||
                        !paints[s].name.StartsWith("AvRoom",StringComparison.Ordinal))return null;
                    tris+=mesh.GetIndexCount(s)/3;
                }
                slots+=paints.Length;
                var t=r.transform;var p=root.transform.InverseTransformPoint(t.position);
                if(!((p-expected[i]).sqrMagnitude<.000001f&&t.lossyScale.x>0&&t.lossyScale.y>0&&t.lossyScale.z>0))return null;
                pieces[i]=new CampaignArt.Piece(mesh,paints,p,Quaternion.Inverse(root.transform.rotation)*t.rotation,t.lossyScale);
            }
            return tris==(board?23308:28444)&&slots==(board?43:42)?new MediaOfficeSkin(kind,pieces):null;
        }

        // One cache per applicable *existing* room at warm-up. No hierarchy
        // searches, component creation, clones or array allocations in a fall.
        internal sealed class Binding
        {
            readonly MeshFilter[] geometry=new MeshFilter[4];
            readonly MeshRenderer[] paint=new MeshRenderer[4];
            readonly CampaignArt.Piece[] original=new CampaignArt.Piece[4];
            readonly MediaOfficeSkin skin;
            internal readonly Vector3 Seat,Pot,Cabinet;
            internal bool Active {get; private set;}
            Binding(MediaOfficeSkin skin,Transform anchor)
            {
                this.skin=skin;
                for(int i=0;i<4;i++)
                {
                    var t=Part.Find(anchor,Names[i],false);
                    if(!t||!t.TryGetComponent(out geometry[i])||!t.TryGetComponent(out paint[i]))return;
                    original[i]=new CampaignArt.Piece(geometry[i].sharedMesh,paint[i].sharedMaterials,
                        anchor.InverseTransformPoint(t.position),Quaternion.Inverse(anchor.rotation)*t.rotation,t.lossyScale);
                }
                Seat=skin.Parts[1].Origin-original[1].Origin-Vector3.forward*CampaignOffice.ChairAdvance(skin.Kind);
                Pot=skin.Parts[2].Origin-original[2].Origin;
                Cabinet=skin.Parts[3].Origin-original[3].Origin;
            }
            internal static Binding Warm(MediaOfficeSkin art,Transform anchor)
            {
                if(art==null)return null;
                var cache=new Binding(art,anchor);
                for(int i=0;i<4;i++)
                    if(!cache.original[i].Geometry||!cache.paint[i].enabled||
                       Quaternion.Angle(cache.original[i].Rotation,art.Parts[i].Rotation)>.1f||
                       (cache.original[i].Scale-art.Parts[i].Scale).sqrMagnitude>1e-6f)return null;
                return cache;
            }
            internal void Show(bool enable)
            {
                if(Active==enable)return;
                var parts=enable?skin.Parts:original;
                for(int i=0;i<4;i++)
                {
                    geometry[i].sharedMesh=parts[i].Geometry;
                    paint[i].sharedMaterials=parts[i].Paint;
                }
                Active=enable;
            }
            internal bool Matches(bool expected)
            {
                if(Active!=expected)return false;
                for(int i=0;i<4;i++)
                    if(!paint[i].enabled||!paint[i].gameObject.activeInHierarchy||
                       geometry[i].sharedMesh!=(expected?skin.Parts[i].Geometry:original[i].Geometry))return false;
                return true;
            }
        }
    }
}
