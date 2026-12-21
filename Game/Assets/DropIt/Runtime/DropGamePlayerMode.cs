using UnityEngine;
using UnityEngine.SceneManagement;

namespace DropIt
{
    public sealed partial class DropGame
    {
        static bool relaySelected,relayModeError;
        bool modeMenuAvailable,modeReloading;
        bool PlayerModeVisible=>modeMenuAvailable&&!modeReloading&&!PresentationBlocks&&
            Workshop?.Visible!=true&&Sim.State!=Fall.Phase.Falling&&Scene!=null&&
            gameObject.scene.IsValid()&&gameObject.scene.buildIndex>=0;
        Rect PlayerModeRect=>new Rect(12,Screen.height-47,Mathf.Min(156,Screen.width*.44f),34);

        void DrawPlayerModeEntry()
        {
            if(!PlayerModeVisible)return;
            var rect=PlayerModeRect;
            if(relayModeError)
                GUI.Label(new Rect(rect.x,rect.y-23,Screen.width-24,22),"Štafetu se nepodařilo otevřít. Účet nebyl přepnut.");
            if(!GUI.Button(rect,relay?.PlayerMode==true?"Běžná hra · M":"Hrát Štafetu · M"))return;
            SelectPlayerMode();
        }

        void SelectPlayerMode()
        {
            relayModeError=false;
            relaySelected=relay?.PlayerMode!=true;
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
