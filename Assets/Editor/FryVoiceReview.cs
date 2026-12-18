using System;
using System.Reflection;
using Luma;
using UnityEngine;
using Object=UnityEngine.Object;
using Cue=Luma.FryVoice.Cue;

// Unity batch entry: -executeMethod FryVoiceReview.Run
// No scene opens, asset writes, device access or real voice playback.
public static class FryVoiceReview {
    const BindingFlags Hidden=BindingFlags.Instance|BindingFlags.NonPublic;
    static void Need(bool good,string why){
        if(!good)throw new InvalidOperationException("[FryVoice] "+why);
    }
    public static void Run(){
        Scheduling();Playback();
        Debug.Log("FryVoiceReview PASS priority, no queue, cooldown, rewind, variants, preview, independent audio, pause/focus and position");
    }
    static void Scheduling(){
        var s=new FryVoice.Scheduler();
        Need(s.TryStart(Cue.Invite,0,2,out bool cut) && !cut,"cannot invite");
        Need(s.TryStart(Cue.Happy,.01f,.5f,out cut) && cut,"touch did not interrupt idle immediately");
        Need(!s.TryStart(Cue.Protest,.1f,.5f,out _),"two interaction voices overlap");
        Need(s.TryStart(Cue.Victory,.12f,.6f,out cut) && cut,"result did not take priority");
        Need(!s.TryStart(Cue.Defeat,.2f,.6f,out _),"result voices overlap");
        Need(!s.TryStart(Cue.Hello,.8f,.5f,out _),"missing gap after line");
        Need(s.TryStart(Cue.Hello,1,.5f,out cut) && !cut,"new event blocked after voice ended");
        s.Stop();
        Need(!s.TryStart(Cue.Hello,1.01f,.5f,out _),"stop erased repetition limit");
        Need(s.TryStart(Cue.Happy,4,.5f,out _),"old rejected request was queued");
        Need(s.TryStart(Cue.Happy,0,.5f,out cut) && cut,"rewind retained future cooldown");
        s.Reset();
        Need(!s.TryStart((Cue)(-1),0,.5f,out _) && !s.TryStart((Cue)12,0,.5f,out _),"invalid cue accepted");
        Need(!s.TryStart(Cue.Happy,float.NaN,.5f,out _) &&
             !s.TryStart(Cue.Happy,float.PositiveInfinity,.5f,out _) &&
             !s.TryStart(Cue.Happy,0,float.NaN,out _) &&
             !s.TryStart(Cue.Happy,0,0,out _),"invalid timing accepted");
        int admitted=0;
        for(int i=0;i<=500;i++)if(s.TryStart(Cue.Protest,i*.01f,.4f,out _))admitted++;
        Need(admitted>=4 && admitted<=5,"rapid touches flooded or silenced voice: "+admitted);
        s.Reset();
        Need(s.TryStart(Cue.Sleepy,0,.5f,out _),"sleepy unavailable");
        s.Stop();
        Need(!s.TryStart(Cue.Sleepy,5,.5f,out _) && s.TryStart(Cue.Sleepy,16,.5f,out _),"idle repeats too often");
    }
    static void Playback(){
        var root=new GameObject("FryVoiceReview");
        var a=AudioClip.Create("VoiceTestA",13230,1,22050,false);
        var b=AudioClip.Create("VoiceTestB",13230,1,22050,false);
        try{
            var music=root.AddComponent<AudioSource>();music.playOnAwake=false;music.volume=.34f;
            var voice=root.AddComponent<FryVoice>();
            voice.banks=new[]{
                Bank(Cue.Hello,a,b),Bank(Cue.Happy,a,b),Bank(Cue.Curious,a,b),Bank(Cue.Victory,a,b)
            };
            int starts=0,stops=0;AudioClip last=null;
            voice.previewStopped=()=>stops++;
            void Heard(AudioClip clip,float gain,bool loop){
                Need(clip && gain>0 && gain<=1 && !loop,"invalid preview event");last=clip;starts++;
            }
            bool Play(Cue cue,float time)=>voice.TryPlay(cue,time,Vector3.one,true,Heard);
            void Signal(string name,bool value)=>typeof(FryVoice).GetMethod(name,Hidden).Invoke(voice,new object[]{value});
            Need(Play(Cue.Hello,0) && last==a,"first variant");
            Need(!Play(Cue.Hello,.1f) && starts==1,"duplicate emitted preview");
            Need(Play(Cue.Hello,2) && last==b && Play(Cue.Hello,4) && last==a,"variants did not alternate");
            Need(Play(Cue.Curious,5) && Play(Cue.Happy,5.01f) && stops==1,"preview interruption missing");
            voice.SetPaused(true);
            Need(stops==2 && !Play(Cue.Victory,6),"manual pause did not stop voice");
            Signal("OnApplicationFocus",false);Signal("OnApplicationPause",true);
            voice.SetPaused(false);Signal("OnApplicationFocus",true);
            Need(voice.Paused && !Play(Cue.Victory,7),"focus resumed while app paused");
            int before=starts;Signal("OnApplicationPause",false);
            Need(!voice.Paused && starts==before && Play(Cue.Hello,8),"resume queued stale voice");
            Signal("OnApplicationPause",true);Signal("OnApplicationFocus",false);
            Signal("OnApplicationPause",false);
            Need(voice.Paused && !Play(Cue.Happy,9),"pause resumed while unfocused");
            Signal("OnApplicationFocus",true);
            Need(Play(Cue.Happy,10),"focus recovery blocked");
            root.SetActive(false);
            Need(!Play(Cue.Victory,11),"disabled voice played");
            before=starts;root.SetActive(true);
            Need(starts==before && Play(Cue.Hello,12),"enable replayed stale voice");
            voice.ResetSession();
            voice.banks=new[]{Bank(Cue.Hello,null,a,null,b)};
            Need(Play(Cue.Hello,0) && last==a && Play(Cue.Hello,2) && last==b,"null variants break selection");
            before=starts;
            Need(!Play(Cue.Hungry,4) && !voice.TryPlay(Cue.Hello,4,Vector3.zero,true),"missing voice/callback accepted");
            Need(starts==before && Play(Cue.Hello,4),"missing bank consumed a slot");
            // Inspect dedicated output without starting audio in batch mode.
            typeof(FryVoice).GetMethod("EnsureOutput",Hidden).Invoke(voice,null);
            var output=root.transform.Find("FryVoiceOutput").GetComponent<AudioSource>();
            var point=new Vector3(2,1.3f,-.4f);voice.Follow(point);
            Need(output!=music && output.transform.position==point && !output.loop &&
                 !output.playOnAwake && output.dopplerLevel==0 &&
                 Mathf.Abs(output.spatialBlend-.85f)<.001f,"spatial voice configuration");
            voice.spatialMix=0;
            typeof(FryVoice).GetMethod("EnsureOutput",Hidden).Invoke(voice,null);
            Need(output.spatialBlend==0 && music.volume==.34f && music.clip==null,"voice altered music or ignored mix");
            voice.Follow(new Vector3(float.NaN,0,0));
            Need(output.transform.position==point,"invalid position poisoned output");
        }finally{
            Object.DestroyImmediate(root);Object.DestroyImmediate(a);Object.DestroyImmediate(b);
        }
    }
    static FryVoice.CueBank Bank(Cue cue,params AudioClip[] clips)=>new FryVoice.CueBank{cue=cue,clips=clips};
}
