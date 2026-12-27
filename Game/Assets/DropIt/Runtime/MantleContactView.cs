using UnityEngine;

namespace DropIt
{
    // Up to four draws per visible prototype bay. Rebind the two fixed kits
    // to the normal floor anchors; no CreatePrimitive collider or per-fall allocation.
    internal sealed class MantleContactView
    {
        readonly Transform root;
        readonly Transform[] parts=new Transform[4];
        int rank=-1;
        public MantleContactView(Transform parent,Mesh mesh,Material pale,Material hot)
        {
            root=new GameObject("Mantle · contact preview").transform;
            root.SetParent(parent,false);
            root.gameObject.SetActive(false);
            for(int i=0;i<parts.Length;i++)
            {
                var node=new GameObject(i<2?"Fracture half "+i:"Room framing "+i);
                node.transform.SetParent(root,false);
                node.AddComponent<MeshFilter>().sharedMesh=mesh;
                node.AddComponent<MeshRenderer>().sharedMaterial=i<2?hot:pale;
                parts[i]=node.transform;
            }
        }
        internal static Mesh CreateMesh()
        {
            // Unit box with flat normals and visible front face, owned by this
            // preview. All transforms (including the collision plane) use metres.
            var vertices=new Vector3[24];
            var normals=new Vector3[24];
            var triangles=new int[36];
            Vector3[] face={Vector3.right,Vector3.left,Vector3.up,Vector3.down,Vector3.forward,Vector3.back};
            for(int i=0;i<face.Length;i++)
            {
                var n=face[i];var u=Vector3.Cross(n,i<2||i>=4?Vector3.up:Vector3.forward);
                var v=Vector3.Cross(n,u);
                int o=i*4,t=i*6;
                vertices[o]=(n-u-v)*.5f;vertices[o+1]=(n+u-v)*.5f;
                vertices[o+2]=(n+u+v)*.5f;vertices[o+3]=(n-u+v)*.5f;
                for(int j=0;j<4;j++)normals[o+j]=n;
                triangles[t]=o;triangles[t+1]=o+1;triangles[t+2]=o+2;
                triangles[t+3]=o;triangles[t+4]=o+2;triangles[t+5]=o+3;
            }
            var mesh=new Mesh{name="DropIt mantle contact preview box",vertices=vertices,normals=normals,triangles=triangles};
            mesh.RecalculateBounds();
            return mesh;
        }
        public void Bind(MantleContactPreview.Room room,Transform anchor,double now,double hit)
        {
            rank=room.Rank;
            root.SetParent(anchor,false);
            root.gameObject.SetActive(true);
            Draw(room,now,hit);
        }
        public void Unbind(int row,Transform reserve)
        {
            if(rank!=row)return;
            rank=-1;
            root.gameObject.SetActive(false);
            root.SetParent(reserve,false);
        }
        public void Draw(MantleContactPreview.Room room,double now,double hit)
        {
            if(rank!=room.Rank||rank<0)return;
            double age=hit<0?-1:System.Math.Max(0,now-hit);
            for(int i=0;i<parts.Length;i++)
            {
                var p=room.Pose(i,age,out double roll);
                parts[i].localPosition=new Vector3((float)p.X,(float)p.Y,(float)p.Z);
                parts[i].localScale=new Vector3((float)p.W,(float)p.H,(float)p.D);
                parts[i].localRotation=Quaternion.Euler(0,0,(float)roll);
            }
        }
    }
}
