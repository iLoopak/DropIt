// Independent conservative BVH/ray audit for exact exported runtime mesh.
// The only exception is the decorative roof plate after the real roof contact;
// it is inactive in the production scene and has been replaced by the cutaway.
#include <algorithm>
#include <array>
#include <cmath>
#include <cstdint>
#include <numeric>
#include <vector>
using V=std::array<double,3>;
V add(V a,V b){return {a[0]+b[0],a[1]+b[1],a[2]+b[2]};}
V sub(V a,V b){return {a[0]-b[0],a[1]-b[1],a[2]-b[2]};}
V mul(V a,double s){return {a[0]*s,a[1]*s,a[2]*s};}
double dot(V a,V b){return a[0]*b[0]+a[1]*b[1]+a[2]*b[2];}
V cross(V a,V b){return {a[1]*b[2]-a[2]*b[1],a[2]*b[0]-a[0]*b[2],a[0]*b[1]-a[1]*b[0]};}
struct Tri{V a,b,c,lo,hi,mid;int group;bool roof;};
struct Node{V lo,hi;int start,end,left=-1,right=-1;};
struct BVH{
 std::vector<Tri> t;std::vector<int> id;std::vector<Node> nodes;
 int build(int from,int to){
  int ix=(int)nodes.size();nodes.push_back({{1e300,1e300,1e300},{-1e300,-1e300,-1e300},from,to});
  V lo=nodes[ix].lo,hi=nodes[ix].hi;for(int i=from;i<to;i++)for(int k=0;k<3;k++){lo[k]=std::min(lo[k],t[id[i]].lo[k]);hi[k]=std::max(hi[k],t[id[i]].hi[k]);}
  nodes[ix].lo=lo;nodes[ix].hi=hi;if(to-from<=10)return ix;
  int k=0;for(int j=1;j<3;j++)if(hi[j]-lo[j]>hi[k]-lo[k])k=j;
  int m=(to+from)/2;std::nth_element(id.begin()+from,id.begin()+m,id.begin()+to,[&](int a,int b){return t[a].mid[k]<t[b].mid[k];});
  int l=build(from,m),r=build(m,to);nodes[ix].left=l;nodes[ix].right=r;return ix;
 }
 bool box(const Node &n,V o,V d,double cap){
  double a=.2,b=cap;for(int k=0;k<3;k++){
   if(std::abs(d[k])<1e-12){if(o[k]<n.lo[k]||o[k]>n.hi[k])return false;continue;}
   double p=(n.lo[k]-o[k])/d[k],q=(n.hi[k]-o[k])/d[k];if(p>q)std::swap(p,q);
   a=std::max(a,p);b=std::min(b,q);if(a>b)return false;
  }return true;
 }
 void trace(int i,V o,V d,bool roof,double &limit,int &hit){
  const Node& n=nodes[i];if(!box(n,o,d,limit))return;
  if(n.left>=0){trace(n.left,o,d,roof,limit,hit);trace(n.right,o,d,roof,limit,hit);return;}
  for(int j=n.start;j<n.end;j++){
   const Tri &a=t[id[j]];if(a.roof&&!roof)continue;
   V e1=sub(a.b,a.a),e2=sub(a.c,a.a),h=cross(d,e2);double det=dot(e1,h);
   if(std::abs(det)<1e-10)continue;
   double inv=1/det;V s=sub(o,a.a);double u=inv*dot(s,h);if(u<0||u>1)continue;
   V q=cross(s,e1);double v=inv*dot(d,q);if(v<0||u+v>1)continue;
   double dist=inv*dot(e2,q);if(dist>.2&&dist<limit){limit=dist;hit=a.group;}
  }
 }
};
extern "C" void excursion_rays(const double *verts,const int *groups,const uint8_t *roofs,int nt,const double *starts,const double *ends,const uint8_t *allowRoof,int nr,int *hits,double *distance){
 BVH tree;tree.t.reserve(nt);tree.id.resize(nt);std::iota(tree.id.begin(),tree.id.end(),0);
 for(int i=0;i<nt;i++){const double *p=verts+9*i;Tri a{{p[0],p[1],p[2]},{p[3],p[4],p[5]},{p[6],p[7],p[8]},{},{},{},groups[i],roofs[i]!=0};
  for(int k=0;k<3;k++){a.lo[k]=std::min({a.a[k],a.b[k],a.c[k]});a.hi[k]=std::max({a.a[k],a.b[k],a.c[k]});a.mid[k]=(a.a[k]+a.b[k]+a.c[k])/3;}
  tree.t.push_back(a);
 }tree.build(0,nt);
 for(int i=0;i<nr;i++){
  const double *a=starts+3*i,*b=ends+3*i;V o={a[0],a[1],a[2]},d=sub({b[0],b[1],b[2]},o);double L=std::sqrt(dot(d,d));int hit=-1;
  double limit=L-.30;if(L>.5)tree.trace(0,o,mul(d,1/L),allowRoof[i]!=0,limit,hit);hits[i]=hit;distance[i]=limit;
 }
}
