// Minimal, deterministic layout/input adapter for the **actual** WorkshopTryoutView.
// This does not run UnityEngine, use a camera, take screenshots or claim native feel.
using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;
namespace UnityEngine
{
    public struct Vector2{public float x,y;public Vector2(float x,float y){this.x=x;this.y=y;}public static Vector2 zero=>new();}
    public struct Rect{public float xMin,yMin,width,height;public float yMax=>yMin+height;public Rect(float x,float y,float w,float h){xMin=x;yMin=y;width=w;height=h;}public bool Contains(Vector2 v)=>v.x>=xMin&&v.y>=yMin&&v.x<xMin+width&&v.y<yMax;}
    public struct Color32{public byte r,g,b,a;public Color32(byte r,byte g,byte b,byte a){this.r=r;this.g=g;this.b=b;this.a=a;}public string Hex()=>$"#{r:X2}{g:X2}{b:X2}{a:X2}";}
    public static class Mathf{public const float PI=(float)Math.PI;public static float Cos(float t)=>MathF.Cos(t);public static float Sin(float t)=>MathF.Sin(t);public static float Clamp(float v,float a,float b)=>Math.Clamp(v,a,b);public static float Max(float a,float b)=>Math.Max(a,b);}
    public static class Application{public static bool isFocused=true;}
    public enum TextAnchor{MiddleLeft,MiddleCenter,UpperLeft}
    public class Font{public string Kind;public Font(string s){Kind=s;}}
    public class RectTransform{
        public string Name;public Vector2 anchoredPosition,sizeDelta;public RectTransform Parent;public List<RectTransform> Children=new(); public GameObject gameObject;
        public Rect rect=>new(0,-sizeDelta.y,sizeDelta.x,sizeDelta.y);
        public static implicit operator bool(RectTransform r)=>r!=null;
        public void SetAsLastSibling(){Parent?.Children.Remove(this);Parent?.Children.Add(this);}}
    public class GameObject{public RectTransform R;public bool activeSelf=true;public bool activeInHierarchy=>activeSelf&&(R.Parent?.gameObject.activeInHierarchy??true);
        public List<Graphic> Art=new();public void SetActive(bool a)=>activeSelf=a;
        public T AddComponent<T>() where T:Graphic,new(){var v=new T{rectTransform=R};Art.Add(v);return v;}}
}
namespace UnityEngine.UI
{
    public class Graphic{public Color32 color;public RectTransform rectTransform;public bool raycastTarget;}
    public class Image:Graphic{}
    public class Text:Graphic{public Font font;public string text="";public int fontSize;public TextAnchor align;public bool wrap;}
    public class VertexHelper{public List<(Vector2 v,Color32 c)> points=new();public List<int[]> triangles=new();public int currentVertCount=>points.Count;
        public void Clear(){points.Clear();triangles.Clear();}public void AddVert(Vector2 v,Color32 c,Vector2 uv)=>points.Add((v,c));public void AddTriangle(int a,int b,int c)=>triangles.Add(new[]{a,b,c});}
    public class MaskableGraphic:Graphic{protected virtual void OnPopulateMesh(VertexHelper v){}public VertexHelper Mesh(){var v=new VertexHelper();OnPopulateMesh(v);return v;}}
}
namespace DropIt
{
    internal class WorkshopComicStock:Graphic{public enum Form{Ledger}public static Color32 Ink=new(29,25,76,255);public void Emphasis(bool x,bool y){}}
    internal sealed partial class WorkshopView
    {
        const float W=1200,H=800;RectTransform sheet,treeFrame;readonly WorkshopDagFocus fullTree=new();readonly CampaignBench ordinaryBench;
        Font mono=new("mono"),bold=new("bold"),body=new("body");Text treeInstruction=new();public int RefreshCount;int px,py;
        static readonly Color32 Navy=new(18,14,57,255),Cream=new(255,244,220,255),Linen=new(255,235,204,255),Note=new(213,218,245,255),Orange=new(255,156,84,255),Amber=new(255,207,129,255),Mint=new(156,241,199,255);
        internal WorkshopView(CampaignBench b,int x,int y){ordinaryBench=b;px=x;py=y;sheet=Panel(null,0,0,W,H,"sheet");treeFrame=Panel(sheet,0,0,W,H,"tree");}
        public static RectTransform Panel(RectTransform par,float x,float y,float w,float h,string n){var r=new RectTransform{Name=n,Parent=par,anchoredPosition=new(x,-y),sizeDelta=new(w,h)};r.gameObject=new GameObject{R=r};par?.Children.Add(r);return r;}
        static Image Ink(RectTransform r,Color32 c){var i=r.gameObject.AddComponent<Image>();i.color=c;return i;}
        static Text TextAt(RectTransform r,float x,float y,float w,float h,int px,string text,Font f,Color32 c,TextAnchor a=TextAnchor.MiddleLeft,bool wrap=false){var v=Panel(r,x,y,w,h,"label").gameObject.AddComponent<Text>();v.text=text;v.font=f;v.fontSize=px;v.color=c;v.align=a;v.wrap=wrap;return v;}
        static WorkshopComicStock ComicAt(RectTransform r,WorkshopComicStock.Form f)=>r.gameObject.AddComponent<WorkshopComicStock>();
        static void SetSized(Text t,string s,int max,int min){t.text=s;t.fontSize=max;}
        static void TogglePractice(RectTransform r,bool on){if(r)r.gameObject.SetActive(on);}
        public void Refresh(EconomyFlow f){RefreshCount++;UpdateTryoutEntry(f,fullTree.ItemId,fullTree.Pinned);}
        Rect Pixels(RectTransform item){float scale=Math.Min(px/W,py/H);if(item==sheet)return new((px-W*scale)/2,(py-H*scale)/2,W*scale,H*scale);
            var p=Pixels(item.Parent);return new(p.xMin+item.anchoredPosition.x*scale,p.yMax+(item.anchoredPosition.y-item.sizeDelta.y)*scale,item.sizeDelta.x*scale,item.sizeDelta.y*scale);}
        internal bool Pin(EconomyFlow f,BenchPart p){string id=p==BenchPart.Timed?CampaignBench.TimedId:p==BenchPart.Pad?CampaignBench.PadId:CampaignBench.ScannerId;bool b=fullTree.Inspect(id);UpdateTryoutEntry(f,id,true);return b;}
        internal bool Open(EconomyFlow f,WorkshopCommand c,Vector2 point,bool press)=>OpenTryoutIfChosen(f,c,point,press);
        internal bool Entry=>tryEntry&&tryEntry.gameObject.activeInHierarchy;internal bool IsShortcut(EconomyFlow f,WorkshopCommand c)=>ShortcutTryout(f,c);
        internal SkillTryout Trial=>run;internal string Card=>fullTree.ItemId;
        internal Vector2 Button(string name){var r=name switch{"pickpad"=>tryPickPad,"picktimed"=>tryPickTimed,"open"=>tryEntry,"back"=>tryBack,"start"=>tryGo,"a"=>tryA,"b"=>tryB,"speed"=>trySpeed,"lane"=>tryLane,_=>null};if(!r)throw new ArgumentOutOfRangeException();var p=Pixels(r);return new(p.xMin+.5f*p.width,p.yMin+.5f*p.height);}
        internal object Dump(){var art=new List<object>();
            void Draw(RectTransform r,float left,float top){if(!r.gameObject.activeInHierarchy)return;float x=left+r.anchoredPosition.x,y=top-r.anchoredPosition.y,w=r.sizeDelta.x,h=r.sizeDelta.y;
                foreach(var a in r.gameObject.Art){if(a is Image i)art.Add(new{kind="box",x,y,w,h,color=i.color.Hex()});
                    else if(a is Text t)art.Add(new{kind="text",x,y,w,h,text=t.text,font=t.font.Kind,px=t.fontSize,align=t.align.ToString(),wrap=t.wrap,color=t.color.Hex()});
                    else if(a is WorkshopWasher)art.Add(new{kind="washer",x,y,w,h});}
                foreach(var c in r.Children)Draw(c,x,y);}
            Draw(trySheet,0,0);return art;}
        internal object WasherTriangles(){var mesh=((WorkshopWasher)tryCase.gameObject.Art.Single()).Mesh();return mesh.triangles.Select(t=>new{c=mesh.points[t[0]].c.Hex(),v=t.Select(i=>new[]{mesh.points[i].v.x,-mesh.points[i].v.y}).ToArray()}).ToArray();}
    }
}
