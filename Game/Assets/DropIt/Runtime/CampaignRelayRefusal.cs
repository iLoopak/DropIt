using UnityEngine;

namespace DropIt
{
    // Refused combinations must not silently open another pilot or wallet.
    internal sealed class CampaignRelayRefusal : MonoBehaviour
    {
        internal string Reason;
        void Update()
        {
            if(Input.GetKeyDown(KeyCode.Escape))Close();
        }
        void OnGUI()
        {
            float w=Mathf.Min(Screen.width-20,550);
            var box=new Rect((Screen.width-w)*.5f,(Screen.height-138)*.5f,w,138);
            GUI.Box(box,"Štafetu nejde spustit");
            GUI.Label(new Rect(box.x+14,box.y+32,w-28,54),Reason);
            if(GUI.Button(new Rect(box.center.x-60,box.y+94,120,31),"Zavřít"))Close();
        }
        void Close()
        {
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying=false;
#else
            Application.Quit(2);
#endif
        }
    }
}
