using UnityEngine;
using static UnityEngine.Mathf;

namespace Luma {
    public sealed partial class FirstLight {
        FryVoice fryVoice;
        float companionClock,companionPrevious=-1;
#if UNITY_EDITOR
        public System.Action<AudioClip,float,bool> previewVoice;
        public System.Action previewVoiceStopped;
#endif

        void BindCompanion(){
            fryVoice=GetComponent<FryVoice>();
#if UNITY_EDITOR
            if(fryVoice)fryVoice.previewStopped=()=>previewVoiceStopped?.Invoke();
#endif
            companionPrevious=-1;
        }
        void CompanionFrame(float elapsed){
            float dt=companionPrevious<0?0:Clamp(elapsed-companionPrevious,0,.1f);
            companionPrevious=elapsed;companionClock=elapsed;
            if(fryVoice){
                fryVoice.SetPaused(Frozen || Suspended);
                fryVoice.Follow(VoicePosition());
            }
            if(friend!=null)FryPersonality.Step(friend,dt,Frozen || Suspended);
        }
        Vector3 VoicePosition(){
            if((Step==Chapter.Hub || Step==Chapter.Result) && cub && cub.gameObject.activeInHierarchy)
                return cubSockets.display.young?cubSockets.display.FryFace:cub.position;
            if(welcome!=null && welcome.rig.gameObject.activeInHierarchy)return welcome.rig.position;
            if(beast && beast.gameObject.activeInHierarchy)return beast.position;
            return transform.TransformPoint(new Vector3(0,eyeY-.25f,.65f));
        }
        void Voice(FryVoice.Cue cue){
            if(!fryVoice || Frozen || Suspended)return;
#if UNITY_EDITOR
            fryVoice.TryPlay(cue,companionClock,VoicePosition(),preview,previewVoice??previewSound);
#else
            fryVoice.TryPlay(cue,companionClock,VoicePosition());
#endif
        }
        void CompanionPause(){
            if(fryVoice)fryVoice.SetPaused(Frozen || Suspended);
            if(friend!=null)FryPersonality.Step(friend,0,Frozen || Suspended);
        }
        void RememberCare(FryExperience experience){
            if(!Frozen && !Suspended && friend!=null)FryPersonality.Observe(friend,experience);
        }
    }
}
