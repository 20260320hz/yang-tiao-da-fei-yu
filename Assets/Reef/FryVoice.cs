using System;
using UnityEngine;

namespace Luma {
    // Offline, authored voice only. The owner supplies game time and the fish's
    // world position; this component never makes dialogue or network requests.
    [DisallowMultipleComponent]
    public sealed class FryVoice:MonoBehaviour {
        public enum Cue { Curious, Hello, Happy, Protest, Hungry, Sleepy, Invite, Startled, Comfort, Victory, Defeat, Think }
        [Serializable]
        public sealed class CueBank {
            public Cue cue;
            public AudioClip[] clips;
        }
        public CueBank[] banks=Array.Empty<CueBank>();
        [Range(0,1)] public float volume=.8f;
        [Range(0,1)] public float spatialMix=.85f;
        // Optional companion to previewSound: terminate its current voice lane.
        // The recorder already knows its current frame/time. Music is separate.
        public Action previewStopped;

        AudioSource output;
        readonly Scheduler schedule=new Scheduler();
        readonly int[] nextVariant=new int[12];
        bool manualPaused,focusLost,appPaused,previewActive;
        Vector3 position;
        public bool Paused=>manualPaused || focusLost || appPaused || !isActiveAndEnabled;

        public void Follow(Vector3 point){
            if(!Finite(point.x) || !Finite(point.y) || !Finite(point.z))return;
            position=point;
            if(output)output.transform.position=point;
        }
        public void SetPaused(bool paused){
            manualPaused=paused;
            if(Paused)Stop();
        }
        void OnApplicationFocus(bool focused){focusLost=!focused;if(Paused)Stop();}
        void OnApplicationPause(bool paused){appPaused=paused;if(Paused)Stop();}
        void OnDisable()=>Stop();
        void OnDestroy(){
            if(!output)return;
            if(Application.isPlaying)Destroy(output.gameObject);
            else DestroyImmediate(output.gameObject);
        }
        public void Stop(){
            if(output)output.Stop();
            if(previewActive){previewActive=false;previewStopped?.Invoke();}
            // Keep repetition cooldowns. Resuming never replays the old line.
            schedule.Stop();
        }
        public void ResetSession(){
            Stop();schedule.Reset();Array.Clear(nextVariant,0,nextVariant.Length);
        }
        // previewSound has Passage's existing (clip, volume, loop) signature.
        // A true return means a line started; false never queues a later line.
        public bool TryPlay(Cue cue,float now,Vector3 point,bool preview=false,
                            Action<AudioClip,float,bool> previewSound=null){
            if(Paused || !Valid(cue) || !Finite(now))return false;
            if(preview && previewSound==null)return false;
            var clips=Clips(cue);
            if(clips==null || clips.Length==0)return false;
            int key=(int)cue,chosen=-1;
            for(int n=0;n<clips.Length;n++){
                int i=(nextVariant[key]+n)%clips.Length;
                if(clips[i]){chosen=i;break;}
            }
            if(chosen<0)return false;
            var clip=clips[chosen];
            // Assets should import as preload/decompress-on-load. If loading is
            // asynchronous, skip this event rather than deliver a late reply.
            if(!preview && clip.loadState!=AudioDataLoadState.Loaded){
                if(clip.loadState==AudioDataLoadState.Unloaded)clip.LoadAudioData();
                if(clip.loadState!=AudioDataLoadState.Loaded)return false;
            }
            if(!schedule.TryStart(cue,now,clip.length,out bool interrupt))return false;
            if(interrupt || (previewActive && !preview)){
                if(output)output.Stop();
                if(previewActive){previewActive=false;previewStopped?.Invoke();}
            }
            nextVariant[key]=(chosen+1)%clips.Length;
            Follow(point);
            float loudness=Mathf.Clamp01(volume);
            if(preview){
                if(output)output.Stop();
                previewActive=true;previewSound(clip,loudness,false);
            }else{
                EnsureOutput();
                output.Stop();output.clip=clip;output.volume=loudness;output.Play();
            }
            return true;
        }
        AudioClip[] Clips(Cue cue){
            if(banks!=null)foreach(var bank in banks)
                if(bank!=null && bank.cue==cue)return bank.clips;
            return null;
        }
        void EnsureOutput(){
            if(!output){
                var child=new GameObject("FryVoiceOutput");
                child.transform.SetParent(transform,false);
                output=child.AddComponent<AudioSource>();
                output.playOnAwake=false;output.loop=false;
                output.dopplerLevel=0;output.pitch=1;output.priority=48;
                output.minDistance=.7f;output.maxDistance=8;
                output.rolloffMode=AudioRolloffMode.Logarithmic;
            }
            output.spatialBlend=Mathf.Clamp01(spatialMix);
            output.transform.position=position;
        }
        static bool Finite(float x)=>!float.IsNaN(x) && !float.IsInfinity(x);
        static bool Valid(Cue cue)=>(int)cue>=0 && (int)cue<12;

        // No Unity/audio clock dependency: use the same scheduling in live play,
        // deterministic Seek previews and editor checks. There is no queue.
        public sealed class Scheduler {
            readonly float[] lastCue=new float[12];
            float observed=float.NegativeInfinity,busyUntil=float.NegativeInfinity;
            float restUntil=float.NegativeInfinity;
            int priority=-1;
            public Scheduler()=>Reset();
            public void Reset(){
                for(int i=0;i<lastCue.Length;i++)lastCue[i]=float.NegativeInfinity;
                observed=float.NegativeInfinity;Stop();
            }
            public void Stop(){busyUntil=restUntil=float.NegativeInfinity;priority=-1;}
            public bool TryStart(Cue cue,float now,float duration,out bool interrupt){
                interrupt=false;
                if(!Valid(cue) || !Finite(now) || !Finite(duration) || duration<=0)return false;
                // Editor Seek or a new story can rewind the supplied clock.
                bool rewind=now<observed;
                if(rewind)Reset();
                observed=now;
                if(now-lastCue[(int)cue]<Cooldown(cue))return false;
                int next=Priority(cue);
                bool busy=now<busyUntil;
                if(busy && next<=priority)return false;
                if(!busy && now<restUntil)return false;
                interrupt=busy || rewind;
                lastCue[(int)cue]=now;priority=next;
                busyUntil=now+duration;restUntil=busyUntil+.22f;
                return true;
            }
            public static int Priority(Cue cue){
                switch(cue){
                    case Cue.Victory:case Cue.Defeat:return 2;
                    case Cue.Hello:case Cue.Happy:case Cue.Protest:
                    case Cue.Startled:case Cue.Comfort:return 1;
                    default:return 0;
                }
            }
            public static float Cooldown(Cue cue){
                switch(cue){
                    case Cue.Sleepy:return 15;
                    case Cue.Invite:return 12;
                    case Cue.Hungry:return 10;
                    case Cue.Curious:case Cue.Think:return 8;
                    case Cue.Victory:case Cue.Defeat:return 3;
                    case Cue.Protest:case Cue.Startled:return 1.1f;
                    default:return 1.6f;
                }
            }
        }
    }
}
