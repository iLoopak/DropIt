using System.Collections.Generic;
using UnityEngine;

namespace DropIt
{
    // Pooled graphics-only marks; these never own colliders, power or coins.
    internal sealed class ExcursionCueView
    {
        readonly Material paper,amber,dark;
        readonly List<ExcursionCueGeometry.Stroke> marks=new(32);
        readonly List<LineRenderer> lines=new(32);
        internal ExcursionCueView(Material paper,Material amber){
            this.paper=paper;this.amber=amber;
            var ink=new Color32(29,38,53,255);
            dark=new Material(paper){name="Výhoz · tmavý obrys",color=ink};
            if(dark.HasProperty("_BaseColor"))dark.SetColor("_BaseColor",ink);
        }
        internal void Present(Fall f,double rest,bool quiet)
        {
            ExcursionCueGeometry.Read(f,rest,quiet,marks);
            for(int i=0;i<marks.Count;i++)
            {
                if(i==lines.Count)lines.Add(PathRibbon.Create("Výhoz · impuls a skutečný kontakt",paper,.10f));
                var line=lines[i];var stroke=marks[i];line.enabled=true;
                line.sharedMaterial=stroke.Dark?dark:stroke.Hot?amber:paper;
                line.startWidth=line.endWidth=stroke.Width;line.positionCount=2;
                line.SetPosition(0,stroke.A);line.SetPosition(1,stroke.B);
            }
            for(int i=marks.Count;i<lines.Count;i++)lines[i].enabled=false;
        }
        internal void Reset(){foreach(var line in lines)line.enabled=false;}
        internal void Dispose(){foreach(var line in lines)if(line)Object.Destroy(line.gameObject);lines.Clear();if(dark)Object.Destroy(dark);}
    }
}
