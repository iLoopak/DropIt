using UnityEngine;
using UnityEngine.SceneManagement;

namespace DropIt
{
    public sealed partial class DropGame
    {
        static DropItModeMenu.Mode menuChoice,unavailableMode;
        bool modeMenuAvailable,modeReloading,modePointerHeld;
        bool PlayerModeVisible=>modeMenuAvailable&&!modeReloading&&!PresentationBlocks&&
            Workshop?.Visible!=true&&Sim.State!=Fall.Phase.Falling&&Scene!=null&&
            gameObject.scene.IsValid()&&gameObject.scene.buildIndex>=0;

        Rect ModeRect(bool campaign)
        {
            var b=DropItModeMenu.Slot(Screen.width,Screen.height,Controls?.UiScale??1,campaign);
            return new Rect(b.X,b.Y,b.W,b.H);
        }
        GUIStyle modeButton;
        bool ModeButton(bool campaign)
        {
            var rect=ModeRect(campaign);
            var target=campaign?DropItModeMenu.Mode.Campaign:DropItModeMenu.Mode.Relay;
            string name=menuChoice==target?"Běžná hra":campaign?"Kampaň":rect.width>=122?"Hrát Štafetu":"Štafeta";
            string text=rect.width<96?name:name+(campaign?" · K":" · M");
            modeButton??=new GUIStyle(GUI.skin.button);
            modeButton.fontSize=rect.width<86?11:13;
            if(!GUI.Button(rect,text,modeButton))return false;
            SelectPlayerMode(target);return true;
        }
        void DrawPlayerModeEntry()
        {
            if(!PlayerModeVisible)return;
            if(unavailableMode!=DropItModeMenu.Mode.Short)
            {
                string message=unavailableMode==DropItModeMenu.Mode.Relay?"Štafetu se nepodařilo otevřít.":
                    "Kampaň se nepodařilo otevřít.";
                var area=ModeRect(false);
                GUI.Label(new Rect(12,Mathf.Max(0,area.y-24),Screen.width-24,22),message+" Uložený postup se nezměnil.");
            }
            if(ModeButton(false))return;
            ModeButton(true);
        }
        bool ConsumePlayerModeInput()
        {
            // Game input runs in Update; button events run later in
            // OnGUI. Consume the entire pointer gesture, including a drag back
            // outside the mode strip; releasing it must not start a fall.
            if(!PlayerModeVisible){modePointerHeld=false;return false;}
            if(Input.GetKeyDown(KeyCode.M)){SelectPlayerMode(DropItModeMenu.Mode.Relay);return true;}
            if(Input.GetKeyDown(KeyCode.K)){SelectPlayerMode(DropItModeMenu.Mode.Campaign);return true;}
            var p=new Vector2(Input.mousePosition.x,Screen.height-Input.mousePosition.y);
            bool over=ModeRect(false).Contains(p)||ModeRect(true).Contains(p);
            if(over&&Input.GetMouseButtonDown(0))modePointerHeld=true;
            bool consume=modePointerHeld||over&&(Input.GetMouseButton(0)||Input.GetMouseButtonUp(0));
            if(!Input.GetMouseButton(0))modePointerHeld=false;
            if(consume)dragging=false;
            return consume;
        }
        void SelectPlayerMode(DropItModeMenu.Mode target)
        {
            if(modeReloading||!PlayerModeVisible)return;
            unavailableMode=DropItModeMenu.Mode.Short;
            menuChoice=DropItModeMenu.Next(menuChoice,target);
            ReloadPlayerScene();
        }
        void ReturnFromUnavailable(DropItModeMenu.Mode mode)
        {
            unavailableMode=mode;menuChoice=DropItModeMenu.Mode.Short;
            ReloadPlayerScene();
        }
        void ReloadPlayerScene()
        {
            if(modeReloading)return;
            modeReloading=true;
            dragging=false;
            CancelEconomy();
            SceneManager.LoadSceneAsync(gameObject.scene.buildIndex,LoadSceneMode.Single);
        }
    }
}
