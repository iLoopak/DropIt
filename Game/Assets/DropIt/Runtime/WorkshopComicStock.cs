using UnityEngine;
using UnityEngine.UI;

namespace DropIt
{
    // Hand-ruled comic print used only by the full 50-node shop. Shapes have
    // generous hitboxes in the host; this layer never handles pointer input.
    internal sealed class WorkshopComicStock : MaskableGraphic
    {
        internal enum Form { Map, Socket, Lane, Stamp, Roll, Ledger, Inspector, Symbol, GuideInset }
        internal static readonly Color32 Ink=new(29,25,76,255), Blue=new(45,47,160,255),
            BlueLight=new(66,63,171,255), Cream=new(255,241,211,255), Paper=new(238,212,171,255),
            Ochre=new(228,162,80,255), Gold=new(255,208,119,255), Rust=new(145,62,54,255),
            Coral=new(223,125,72,255), Tint=new(124,82,80,255), Pale=new(212,217,252,255),
            Mint=new(169,230,208,255), LightFade=new(241,203,157,255);
        static readonly Color32 Draft=new(94,71,107,255), DraftEdge=new(120,92,126,255),
            Verdigris=new(108,210,171,255);
        WorkshopMark mark;
        internal void Mark(WorkshopMark next)
        {
            if(mark==next)return;
            mark=next;SetVerticesDirty();
        }
        Form form;
        int glyph;
        bool focus,hover;
        internal void Kind(Form kind,int icon=0){form=kind;glyph=icon;SetVerticesDirty();}
        internal void Emphasis(bool selected,bool pointed)
        {
            if(selected==focus&&pointed==hover)return;
            focus=selected;hover=pointed;SetVerticesDirty();
        }
        protected override void OnPopulateMesh(VertexHelper v)
        {
            v.Clear();
            var r=rectTransform.rect;
            if(r.width<=0||r.height<=0)return;
            Vector2 P(float x,float y)=>new(r.xMin+x*r.width,r.yMax-y*r.height);
            void Triangle(Vector2 a,Vector2 b,Vector2 c,Color tint)
            {
                int i=v.currentVertCount;
                v.AddVert(a,tint,Vector2.zero);v.AddVert(b,tint,Vector2.zero);v.AddVert(c,tint,Vector2.zero);
                v.AddTriangle(i,i+1,i+2);
            }
            void Quad(Vector2 a,Vector2 b,Vector2 c,Vector2 d,Color tint)
            {Triangle(a,b,c,tint);Triangle(a,c,d,tint);}
            void Shape(Color tint,params float[] xs)
            {
                var a=P(xs[0],xs[1]);
                for(int i=2;i+3<xs.Length;i+=2)Triangle(a,P(xs[i],xs[i+1]),P(xs[i+2],xs[i+3]),tint);
            }
            void Line(float width,Color tint,params float[] xs)
            {
                for(int i=0;i+3<xs.Length;i+=2)
                {
                    var a=P(xs[i],xs[i+1]);var b=P(xs[i+2],xs[i+3]);
                    var d=(b-a).normalized;var n=new Vector2(-d.y,d.x)*(.5f*width);
                    Quad(a+n,b+n,b-n,a-n,tint);
                }
            }
            void Disc(float x,float y,float a,float b,Color tint,int count=48)
            {
                Vector2 O(float t)=>P(x+a*Mathf.Cos(t),y+b*Mathf.Sin(t));
                for(int i=0;i<count;i++)Triangle(P(x,y),O(i*Mathf.PI*2/count),O((i+1)*Mathf.PI*2/count),tint);
            }
            void Halftone(float x,float y,Color32 tint,bool ascending=false)
            {
                for(int j=0;j<12;j++)for(int i=0;i<15;i++)
                {
                    if(i+1.52f*j>=20||(i+j)%13==0)continue;
                    float a=x+(ascending?-1:1)*i*.008f,b=y+j*.012f;
                    float radius=.0009f+(1-(i+j)/24f)*.00165f;
                    Quad(P(a-radius,b),P(a,b-radius*1.52f),P(a+radius,b),P(a,b+radius*1.52f),tint);
                }
            }
            switch(form)
            {
                case Form.Map:
                    Shape(Paper,0,0,1,0,1,1,0,1);
                    Shape(Ochre,0,.196f,1,.141f,1,.767f,0,.828f);
                    Shape(Paper,0,.220f,1,.184f,1,.745f,0,.793f);
                    Shape(Ink,0,0,1,0,1,.145f,0,.184f);
                    Shape(Blue,0,0,.597f,0,.546f,.137f,0,.170f);
                    Shape(Rust,0,.170f,.546f,.137f,.552f,.149f,0,.184f);
                    Shape(Ink,0,.797f,1,.755f,1,1,0,1);
                    Shape(Blue,.770f,.763f,1,.755f,1,1,.720f,1);
                    Shape(Coral,.915f,.167f,1,.116f,1,.182f,.947f,.211f);
                    Halftone(.017f,.631f,new Color32(167,97,76,106));
                    for(int i=0;i<4;i++)
                        Line(2.4f,LightFade,.004f+i*.009f,.714f-i*.013f,.072f+i*.014f,.668f-i*.017f);
                    break;
                case Form.Socket:
                {
                    bool trial=mark==WorkshopMark.Trial,paid=mark==WorkshopMark.Buy,owned=mark==WorkshopMark.Fitted;
                    Color32 plate=trial?Mint:paid?Gold:owned?Ink:focus?Gold:hover?DraftEdge:Draft;
                    Color32 strip=trial?Verdigris:owned?Draft:paid||focus?Coral:DraftEdge;
                    Shape(Ink,.045f,.055f,1,.055f,.943f,1,0,1);
                    Shape(plate,.110f,0,.985f,0,.891f,.901f,0,.901f);
                    if(glyph==0)Shape(strip,.098f,.033f,.256f,.033f,.195f,.871f,.031f,.871f);
                    if(glyph==1)Shape(strip,.108f,.015f,.971f,.015f,.956f,.179f,.091f,.147f);
                    if(glyph==2)Shape(strip,.017f,.679f,.915f,.878f,.891f,.901f,.004f,.901f);
                    if(glyph==3)Shape(strip,.950f,.052f,.946f,.214f,.661f,.007f);
                    // The silhouette of each punched corner reads even without
                    // colour. Keep entirely inside the node's 84x84 hit box.
                    if(trial||paid||owned||mark==WorkshopMark.Locked)
                    {
                        Disc(.93f,.10f,.214f,.214f,Ink,24);
                        if(trial)Shape(Mint,.862f,-.020f,1.060f,.097f,.862f,.218f);
                        else if(paid)
                        {
                            Line(3.6f,Gold,.805f,.10f,1.055f,.10f);
                            Line(3.6f,Gold,.93f,-.025f,.93f,.225f);
                        }
                        else if(owned)Line(3.8f,Mint,.802f,.087f,.895f,.185f,1.052f,.015f);
                        else
                        {
                            Line(2.5f,Cream,.855f,.105f,.855f,.010f,.93f,-.025f,1.005f,.010f,1.005f,.105f);
                            Shape(Cream,.812f,.079f,1.048f,.079f,1.048f,.211f,.812f,.211f);
                        }
                    }
                    if(focus)
                    {
                        Shape(Ink,.966f,.335f,1.154f,.458f,.935f,.592f);
                        Line(4f,Ink,-.111f,.368f,-.058f,-.115f,.412f,-.115f);
                        Line(4f,Ink,1.076f,.631f,1.021f,1.115f,.546f,1.115f);
                    }
                    else if(hover)Line(3.1f,Gold,.152f,.025f,.712f,.025f);
                    break;
                }
                case Form.Lane:
                    Shape(Ink,.066f,.047f,1,.047f,.930f,1,0,1);
                    Shape(focus?Gold:Ochre,.087f,0,.993f,0,.897f,.883f,.015f,.883f);
                    Shape(Coral,.068f,.090f,.270f,.090f,.258f,.793f,.026f,.793f);
                    break;
                case Form.Stamp:
                    Disc(.5f,.5f,.488f,.488f,Ochre);
                    Disc(.5f,.5f,.438f,.438f,Ink);
                    Disc(.5f,.5f,.415f,.415f,Paper);
                    for(int i=0;i<24;i++)
                    {
                        float a=i*Mathf.PI*2/24f;
                        Line(i%3==0?2.45f:1.55f,Rust,.5f+Mathf.Cos(a)*.450f,.5f+Mathf.Sin(a)*.450f,
                            .5f+Mathf.Cos(a)*.482f,.5f+Mathf.Sin(a)*.482f);
                    }
                    Line(1.4f,Tint,.500f,.044f,.500f,.134f);
                    Line(1.4f,Tint,.085f,.5f,.182f,.5f);
                    Line(1.4f,Tint,.827f,.5f,.913f,.5f);
                    break;
                case Form.Roll:
                    Shape(Ink,.020f,.24f,.910f,.12f,1,.29f,1,.844f,.936f,1,.026f,.911f,0,.63f);
                    Shape(Cream,.045f,.22f,.895f,.11f,.975f,.28f,.975f,.787f,.926f,.896f,.044f,.810f,.022f,.59f);
                    Shape(Ochre,.884f,.108f,.970f,.246f,.960f,.786f,.906f,.922f,.877f,.811f);
                    Line(1.65f,Ink,.891f,.262f,.919f,.203f,.944f,.290f,.935f,.781f,.920f,.841f,.895f,.804f);
                    Line(1.6f,Rust,.092f,.318f,.218f,.307f);
                    Line(1.25f,Rust,.088f,.659f,.194f,.673f);
                    break;
                case Form.GuideInset:
                    // Separate angled panel, not a cropped or repainted portrait.
                    Shape(Rust,.048f,.103f,.125f,.033f,.999f,.040f,.956f,.946f,.018f,.956f);
                    Shape(Ink,.006f,.080f,.105f,.006f,1,.018f,.967f,.935f,.010f,.935f);
                    Shape(Cream,.031f,.090f,.119f,.035f,.971f,.045f,.943f,.887f,.038f,.887f);
                    Shape(Ochre,.120f,.035f,.329f,.039f,.283f,.087f,.055f,.087f);
                    Shape(Paper,.040f,.825f,.944f,.788f,.943f,.887f,.038f,.887f);
                    Halftone(.079f,.160f,new Color32(167,97,76,105));
                    break;
                case Form.Inspector:
                    // A long ticket must not magnify the bevel across all
                    // 1124 units and pass under its title at 1440 or 640.
                    Shape(Rust,.022f,.033f,.999f,.033f,.986f,.928f,0,.928f);
                    Shape(Ink,.018f,.012f,1,.012f,.980f,.933f,0,.933f);
                    Shape(Cream,.018f,0,.991f,0,.973f,.887f,.003f,.887f);
                    Shape(Coral,.970f,.070f,.986f,.070f,.975f,.823f,.958f,.823f);
                    break;
                case Form.Ledger:
                    Shape(Ink,.045f,.049f,1,.049f,.964f,1,0,1);
                    Shape(mark==WorkshopMark.Trial?(hover?Verdigris:Mint):focus?Gold:hover?Ochre:Cream,.058f,0,.991f,0,.948f,.882f,.007f,.882f);
                    Shape(Coral,.921f,.052f,.967f,.052f,.926f,.821f,.889f,.821f);
                    break;
                case Form.Symbol:
                {
                    Color32 c=mark==WorkshopMark.Fitted?Mint:
                        focus||mark==WorkshopMark.Trial||mark==WorkshopMark.Buy?Ink:Cream;
                    float w=Mathf.Max(3.15f,Mathf.Min(r.width,r.height)*.062f);
                    // Each lane has its own entry mark and three motifs for
                    // genuine catalog subsections. Motifs do not advertise
                    // owned/active/passive behavior or prices.
                    if(glyph>=5)
                    {
                        switch(glyph)
                        {
                            case 5: // support plates
                                Line(w,c,.11f,.26f,.89f,.26f,.89f,.43f,.12f,.43f,.11f,.26f);
                                Line(w,c,.25f,.45f,.25f,.80f,.76f,.80f,.76f,.45f);
                                Line(w*.72f,c,.39f,.48f,.61f,.48f,.54f,.65f,.45f,.65f);
                                break;
                            case 10: // room scan
                                Line(w,c,.16f,.48f,.47f,.29f,.83f,.48f,.83f,.82f,.16f,.82f,.16f,.48f);
                                Line(w,c,.47f,.29f,.47f,.65f,.82f,.82f);
                                Line(w*.73f,c,.14f,.22f,.31f,.22f,.31f,.11f);
                                break;
                            case 15: // strata / geophone
                                Line(w,c,.12f,.76f,.32f,.76f,.39f,.32f,.55f,.81f,.71f,.49f,.87f,.49f);
                                Line(w*.72f,c,.11f,.87f,.87f,.87f);
                                break;
                            case 6: // precise movement
                                Line(w,c,.09f,.64f,.30f,.64f,.51f,.35f,.86f,.35f);
                                Line(w,c,.70f,.20f,.86f,.35f,.70f,.49f);
                                Line(w*.69f,c,.24f,.20f,.24f,.45f,.38f,.46f);
                                break;
                            case 11: // timing
                                Line(w,c,.18f,.18f,.83f,.18f,.66f,.32f,.49f,.51f,.67f,.71f,.83f,.85f,.18f,.85f,.34f,.70f,.49f,.51f,.33f,.32f,.18f,.18f);
                                Line(w*.68f,c,.33f,.68f,.65f,.68f);
                                break;
                            case 16: // guided underground track
                                Line(w,c,.13f,.22f,.13f,.74f,.60f,.74f,.86f,.50f);
                                Line(w,c,.13f,.49f,.52f,.49f,.75f,.25f);
                                Line(w*.72f,c,.67f,.25f,.75f,.25f,.75f,.36f);
                                break;
                            case 7: // timed slab strike
                                Line(w,c,.13f,.24f,.87f,.24f,.87f,.40f,.13f,.40f,.13f,.24f);
                                Shape(c,.42f,.48f,.63f,.48f,.55f,.64f,.75f,.64f,.36f,.91f,.41f,.70f,.27f,.70f);
                                break;
                            case 12: // permanent mass
                                Line(w,c,.18f,.86f,.28f,.47f,.72f,.47f,.83f,.86f,.18f,.86f);
                                Line(w,c,.35f,.45f,.35f,.24f,.47f,.15f,.60f,.17f,.68f,.27f,.68f,.45f);
                                Line(w*.74f,c,.32f,.71f,.67f,.71f);
                                break;
                            case 17: // pressure and heat
                                Line(w,c,.11f,.82f,.85f,.82f);
                                Line(w,c,.30f,.72f,.20f,.55f,.48f,.37f,.54f,.17f,.73f,.39f,.68f,.64f,.57f,.72f);
                                break;
                            case 8: // arcuate launch rail
                                Line(w,c,.12f,.82f,.29f,.64f,.43f,.46f,.58f,.33f,.86f,.20f);
                                Line(w,c,.68f,.18f,.86f,.20f,.79f,.38f);
                                Line(w*.72f,c,.15f,.89f,.39f,.89f);
                                break;
                            case 13: // outlet timing and gate
                                Line(w,c,.18f,.22f,.80f,.22f,.80f,.71f,.18f,.71f,.18f,.22f);
                                Line(w,c,.34f,.46f,.69f,.46f,.58f,.35f);
                                Line(w*.68f,c,.28f,.84f,.72f,.84f);
                                break;
                            case 18: // ventilation and lower chutes
                                Line(w,c,.10f,.24f,.89f,.24f,.61f,.57f,.60f,.87f,.40f,.87f,.39f,.57f,.10f,.24f);
                                break;
                            case 9: // rebound pad
                                Line(w,c,.16f,.84f,.84f,.84f);
                                Line(w,c,.14f,.40f,.47f,.70f,.80f,.28f);
                                Line(w,c,.66f,.30f,.80f,.28f,.82f,.46f);
                                break;
                            case 14: // crossing between towers
                                Line(w,c,.12f,.84f,.12f,.26f,.34f,.26f,.34f,.84f);
                                Line(w,c,.66f,.84f,.66f,.41f,.88f,.41f,.88f,.84f);
                                Line(w,c,.25f,.14f,.75f,.24f);
                                break;
                            case 19: // bridge over a trench
                                Line(w,c,.08f,.75f,.33f,.75f,.42f,.89f,.60f,.89f,.68f,.75f,.91f,.75f);
                                Line(w,c,.14f,.52f,.31f,.36f,.68f,.36f,.85f,.52f);
                                Line(w*.71f,c,.45f,.37f,.45f,.53f,.55f,.53f,.55f,.37f);
                                break;
                        }
                    }
                    else if(glyph==0)
                    {
                        Line(w,c,.11f,.52f,.29f,.30f,.50f,.254f,.70f,.326f,.89f,.52f,.662f,.72f,.478f,.756f,.28f,.69f,.11f,.52f);
                        Disc(.49f,.516f,.10f,.10f,c,22);
                        Line(w*.75f,c,.67f,.223f,.80f,.092f,.93f,.080f);
                    }
                    else if(glyph==1)
                    {
                        Line(w,c,.09f,.76f,.47f,.76f,.47f,.255f,.90f,.255f);
                        Line(w,c,.748f,.143f,.90f,.255f,.748f,.374f);
                        Line(w,c,.218f,.641f,.09f,.76f,.218f,.876f);
                    }
                    else if(glyph==2)
                    {
                        Shape(c,.456f,.087f,.743f,.087f,.585f,.36f,.817f,.36f,.260f,.918f,.372f,.583f,.184f,.583f);
                        Line(w*.69f,c,.249f,.277f,.115f,.135f);
                    }
                    else if(glyph==3)
                    {
                        Line(w,c,.15f,.805f,.84f,.805f,.84f,.337f);
                        Line(w,c,.248f,.642f,.657f,.218f,.929f,.217f);
                        Line(w,c,.808f,.100f,.929f,.217f,.808f,.331f);
                    }
                    else
                    {
                        Line(w,c,.098f,.783f,.280f,.783f,.28f,.556f);
                        Line(w,c,.630f,.742f,.857f,.742f,.857f,.89f);
                        Line(w,c,.265f,.458f,.41f,.252f,.59f,.151f,.789f,.289f);
                        Line(w,c,.671f,.30f,.789f,.289f,.793f,.156f);
                    }
                    break;
                }
            }
        }
    }
}
