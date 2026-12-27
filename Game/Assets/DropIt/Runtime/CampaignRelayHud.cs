using UnityEngine;
using UnityEngine.UI;

namespace DropIt
{
    internal sealed partial class Hud
    {
        const float RelayWidth=504,RelayHeight=113;
        RectTransform relayPanel,relayBar,relayChevron;
        InkHudGraphic relayTab,relayFill;
        Text relayTitle,relayInstruction,relayCount,relayUnit;
        int shownCount=int.MinValue;

        // Bottom centre stays between the original aim/receipt controls.
        // Match their ink, paper stock and letterforms; never add a second
        // canvas over the Workshop, the intro, or a revealed ending.
        void BuildRelay()
        {
            relayPanel=Panel((RectTransform)canvas.transform,new Vector2(.5f,0),0,26,RelayWidth,RelayHeight);
            Tag(relayPanel,0,0,RelayWidth,RelayHeight,InkDark,InkRust,"Štafeta / výzva");
            var tab=Tag(relayPanel,9,16,79,87,InkOrange,InkDark,"Impulsy");
            relayTab=tab.GetComponent<InkHudGraphic>();
            relayTitle=Label(relayPanel,"",102,46,381,60,46,InkPaper,TextAnchor.MiddleCenter);
            Display(relayTitle,46,InkPaper);
            relayInstruction=Label(relayPanel,"",99,13,388,36,24,InkPaper,TextAnchor.MiddleCenter);
            relayInstruction.font=ReceiptTypography.Bold();relayInstruction.fontStyle=FontStyle.Normal;
            relayCount=Label(tab,"",4,22,70,62,47,InkDark,TextAnchor.MiddleCenter);
            Display(relayCount,47,InkDark);
            relayUnit=Label(tab,"IMPULS",3,6,67,22,15,InkDark,TextAnchor.MiddleCenter);
            relayUnit.font=ReceiptTypography.Bold();relayUnit.fontStyle=FontStyle.Normal;
            relayChevron=Panel(tab,new Vector2(.5f,.5f),0,1,1,1);
            // Solid chevron, no dependency on an arrow glyph in the font.
            for(int i=-1;i<=1;i+=2)
            {
                var stroke=Panel(relayChevron,new Vector2(.5f,.5f),0,i*10,41,12);
                stroke.localRotation=Quaternion.Euler(0,0,-i*41);
                PaintInk(stroke,InkShapeKind.Flat,InkDark);
            }
            relayBar=Panel(relayPanel,BL,12,5,RelayWidth-28,7);
            relayFill=PaintInk(relayBar,InkShapeKind.Flat,InkOrange);
        }

        static void RelayLine(Text text,string line,int target)
        {
            if(text.text==line)return;
            text.text=line;text.fontSize=target;
            if(text.preferredWidth>text.rectTransform.rect.width)
                text.fontSize=Mathf.Max(15,Mathf.FloorToInt(target*(text.rectTransform.rect.width-3)/text.preferredWidth));
        }
        internal bool OverRelay(Vector2 p)=>relayPanel&&Over(relayPanel,p);

        internal void ShowRelay(CampaignRelayAccount mode,Fall sim,bool visible,bool unpaid)
        {
            if(!visible){if(relayPanel)relayPanel.gameObject.SetActive(false);return;}
            if(!relayPanel)BuildRelay();
            if(!relayPanel.gameObject.activeSelf)relayPanel.gameObject.SetActive(true);
            float width=((RectTransform)canvas.transform).rect.width;
            bool narrow=width<1120;
            float room=narrow?width-50:width-786;
            float size=Mathf.Clamp(room/RelayWidth,.56f,1.26f);
            relayPanel.localScale=new Vector3(size,size,1);
            relayPanel.anchoredPosition=new Vector2(0,narrow&&sim.State!=Fall.Phase.Falling?276:26);
            var card=CampaignRelayCard.Project(mode,sim,unpaid);
            var colour=card.Tone switch
            {
                CampaignRelayCard.Style.Reward or CampaignRelayCard.Style.Repeat=>InkCyan,
                CampaignRelayCard.Style.Warning or CampaignRelayCard.Style.Fork=>InkPink,
                CampaignRelayCard.Style.Direction=>InkOrange,
                _=>InkPeach
            };
            relayTitle.color=relayTab.color=relayFill.color=colour;
            RelayLine(relayTitle,card.Heading,inkDisplay?46:32);
            RelayLine(relayInstruction,card.Detail,24);
            bool arrow=card.Direction!=0;
            relayChevron.gameObject.SetActive(arrow);
            if(arrow)relayChevron.localScale=new Vector3(card.Direction,1,1);
            relayCount.gameObject.SetActive(!arrow);
            relayUnit.gameObject.SetActive(!arrow);
            if(shownCount!=card.Charges)
            {
                shownCount=card.Charges;
                relayCount.text=shownCount<0?"!":shownCount.ToString();
                relayUnit.text=shownCount<0?"TIP":"ZBÝVÁ";
            }
            relayBar.gameObject.SetActive(card.Prompt);
            if(card.Prompt)relayBar.sizeDelta=new Vector2((RelayWidth-28)*(float)card.Meter,7);
        }
    }
}
