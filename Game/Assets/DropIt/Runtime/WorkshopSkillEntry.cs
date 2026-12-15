using UnityEngine;
using UnityEngine.UI;
using Object=UnityEngine.Object;

namespace DropIt
{
    public sealed partial class DropGame
    {
        // Call after the actual campaign composition succeeded, not because a
        // command-line flag was seen. The stand-alone viewing pilot calls the
        // same method, without manufacturing a ledger or any milestones.
        internal void EnableWorkshopTree()
        {
            Workshop??=new WorkshopView(lens);
            Workshop.EnableSkillTree(Economy==null);
            Workshop.ShowTreeEntry(Sim.State!=Fall.Phase.Falling);
        }
        internal void PresentWorkshopMilestones(WorkshopReached milestones)=>Workshop?.SetReached(milestones);
    }

    internal sealed partial class WorkshopView
    {
        RectTransform treeEntry;
        internal void EnableSkillTree(bool readOnly)
        {
            if(!IsFullTree)
            {
                BuildSkillTree();
                curtain.GetComponent<Image>().color=WorkshopComicStock.Ink;
                // The new page lives inside the same modal/canvas so Esc,
                // practice, and camera entry animation use the existing fence.
                foreach(Transform layer in sheet)
                    if(layer!=treeFrame)layer.gameObject.SetActive(false);
            }
            if(readOnly&&!treeEntry)CreateTreeEntry();
        }
        void CreateTreeEntry()
        {
            var go=new GameObject("Dílna · vstup bez účtu",typeof(RectTransform),typeof(Canvas),typeof(CanvasScaler));
            var surface=go.GetComponent<Canvas>();
            surface.renderMode=RenderMode.ScreenSpaceCamera;surface.worldCamera=lens;surface.planeDistance=1.9f;
            surface.sortingOrder=3;surface.pixelPerfect=true;
            var scale=go.GetComponent<CanvasScaler>();scale.uiScaleMode=CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scale.referenceResolution=new Vector2(1440,900);scale.matchWidthOrHeight=.4f;
            treeEntry=Panel((RectTransform)go.transform,-104,-84,208,51,"Dílna · klávesa P");
            treeEntry.anchorMin=treeEntry.anchorMax=new Vector2(.5f,0);
            ComicAt(treeEntry,WorkshopComicStock.Form.Roll);
            labels.Remove(TextAt(treeEntry,37,1,125,44,23,"DÍLNA  ·  P",bold,WorkshopComicStock.Ink,TextAnchor.MiddleCenter));
            go.SetActive(false);
        }
        internal void ShowTreeEntry(bool inGame)
        {
            if(!treeEntry)return;
            var obj=treeEntry.parent.gameObject;
            bool on=inGame&&!Visible;
            if(obj.activeSelf!=on)obj.SetActive(on);
        }
        internal Vector2 TreeEntryCentre=>treeEntry
            ?RectTransformUtility.WorldToScreenPoint(lens,treeEntry.TransformPoint(treeEntry.rect.center)):Vector2.zero;
        internal bool TreeEntryVisible=>treeEntry&&treeEntry.gameObject.activeInHierarchy;
        internal bool HitTreeEntry(Vector2 p)=>treeEntry&&treeEntry.gameObject.activeInHierarchy&&
            RectTransformUtility.RectangleContainsScreenPoint(treeEntry,p,lens);
        void DestroyTreeEntry(){if(treeEntry)Object.Destroy(treeEntry.parent.gameObject);}
    }
}
