using UnityEngine;

namespace DropIt
{
    // One diegetic voice, only present after a valid approved clip. The
    // normal player does not run frames in the background, so cancel at
    // the actual focus event rather than depending only on the next tick.
    internal sealed class WorkshopGuideSpeechPlayer : MonoBehaviour
    {
        AudioSource source;
        internal void Speak(AudioClip clip)
        {
            if(!clip||!Application.isFocused)return;
            if(!source)
            {
                source=gameObject.AddComponent<AudioSource>();
                source.playOnAwake=false;
                source.spatialBlend=0;
                source.volume=.72f;
                source.loop=false;
            }
            Silence();
            source.clip=clip;
            source.Play();
        }
        internal void Silence()
        {
            if(!source||!source.clip)return;
            source.Stop();
            source.clip=null;
        }
        void OnApplicationFocus(bool focused){if(!focused)Silence();}
        void OnApplicationPause(bool paused){if(paused)Silence();}
        void OnDisable()=>Silence();
    }
}
