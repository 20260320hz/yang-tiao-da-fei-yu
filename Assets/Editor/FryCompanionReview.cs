using System;
using System.Collections.Generic;
using System.Reflection;
using Luma;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.InputSystem.EnhancedTouch;
using Object=UnityEngine.Object;
using V=UnityEngine.Vector3;

// Uses the saved FirstLight scene and its real interaction handlers. No bake,
// save, installation or synthetic replacement for the voice banks occurs here.
public static class FryCompanionReview {
    const string Scene="Assets/Scenes/FirstLight.unity";
    const BindingFlags Hidden=BindingFlags.Instance|BindingFlags.NonPublic;
    static int checks;
    static void Need(bool ok,string why){checks++;if(!ok)throw new InvalidOperationException("FryCompanionReview "+why);}
    static bool Same(FryPersonality.Profile a,FryPersonality.Profile b){
        for(int i=0;i<6;i++)if(Math.Abs(a[(FryTrait)i]-b[(FryTrait)i])>.00001f)return false;
        return true;
    }
    public static void Run(){
        int count=Verify();
        Debug.Log("FryCompanionReview PASS "+count+" checks: real hunt/stroke/cheek/remoteTease, personality clock, pause/focus voice stop, state change and new egg");
    }
    public static int Verify(){
        if(!Application.isBatchMode)throw new InvalidOperationException("Batch only; preserve unsaved Editor work.");
        checks=0;EnhancedTouchSupport.Enable();
        FirstLight game=null;Material sky=null;
        try{
            EditorSceneManager.OpenScene(Scene);
            game=Object.FindFirstObjectByType<FirstLight>();Need(game,"FirstLight missing");
            game.preview=true;game.Bind();game.SeedPreview(737);
            var type=typeof(FirstLight);
            object Read(string name){
                var field=type.GetField(name,Hidden);Need(field!=null,"missing field "+name);return field.GetValue(game);
            }
            object Act(string name,params object[] args){
                var method=type.GetMethod(name,Hidden);Need(method!=null,"missing method "+name);return method.Invoke(game,args);
            }
            var voice=game.GetComponent<FryVoice>();
            Need(voice,"saved scene has no FryVoice; run FryVoiceMaker.Bake before the integration review");
            Need(ReferenceEquals(Read("fryVoice"),voice),"BindCompanion did not bind the scene voice");
            var voiceClips=new HashSet<AudioClip>();
            foreach(FryVoice.Cue cue in Enum.GetValues(typeof(FryVoice.Cue))){
                int valid=0;
                if(voice.banks!=null)foreach(var bank in voice.banks)if(bank!=null && bank.cue==cue && bank.clips!=null)
                    foreach(var clip in bank.clips)if(clip && clip.length>0){voiceClips.Add(clip);valid++;}
                Need(valid>0,"missing authored voice cue "+cue);
            }
            int spoken=0,stopped=0;
            game.previewSound=(clip,gain,loop)=>{
                if(!voiceClips.Contains(clip))return; // Old effects/music are a separate lane.
                Need(!loop && gain>0 && gain<=1,"invalid companion voice lane");spoken++;
            };
            voice.previewStopped=()=>stopped++;
            var music=game.GetComponent<AudioSource>();Need(music,"music source missing");
            var dome=game.transform.Find("Horizon").GetComponent<MeshRenderer>();
            sky=Object.Instantiate(dome.sharedMaterial);dome.sharedMaterial=sky;
            type.GetField("sky",Hidden).SetValue(game,sky);
            float clock=15.2f;
            void Tick(float seconds){
                int frames=Math.Max(1,Mathf.CeilToInt(seconds*60));
                float dt=seconds/frames;
                for(int i=0;i<frames;i++){clock+=dt;game.Seek(clock);}
            }
            // The established GreetingReview route enters the real nursery with
            // the same seeded NewEgg path, avoiding a fake Genome or habitat.
            game.Seek(clock);game.Choose(0,clock);Tick(2);game.Choose(1,clock);Tick(.58f);
            Need(game.Step==FirstLight.Chapter.Hub,"new egg did not reach nursery");
            var fish=(Genome)Read("friend");Need(fish!=null && fish.origin!=0,"missing live individual");
            var mind=FryPersonality.For(fish);
            Need(mind.Observations==0,"fresh egg inherited another session's experiences");
            var home=Read("habitat");
            int Bites()=>(int)home.GetType().GetField("bites").GetValue(home);
            float initialFood=mind.Traits.FoodInterest;
            int observations=mind.Observations,bites=Bites();
            Act("LearnFromHunt",2);
            Need(Bites()==bites+1,"real hunt did not complete a bite");
            Need(mind.Observations==observations+1,"hunt did not record Feed");
            Tick(3);
            Need(mind.Traits.FoodInterest>initialFood+.002f,"hunt did not gradually change food interest through Seek");
            Need(mind.ActiveSeconds>2,"Seek never advances the personality clock");

            var nuzzle=(Transform)Read("nuzzle");
            Need(nuzzle && nuzzle.gameObject.activeInHierarchy,"greeting target missing");
            Need((bool)Act("Greet",nuzzle),"real greeting rejected");
            float hello=0;
            foreach(var bank in voice.banks)if(bank!=null && bank.cue==FryVoice.Cue.Hello && bank.clips!=null)
                foreach(var clip in bank.clips)if(clip)hello=Mathf.Max(hello,clip.length);
            Tick(Mathf.Max(1.35f,hello+.30f));
            Need((bool)Read("greeting") && (float)Read("approach")>.87f,"fish did not approach for a stroke");
            float affection=mind.Traits.Affection;
            int pats=fish.life.pats;observations=mind.Observations;
            Act("Stroke",1f);
            Need(fish.life.pats==pats+1,"real stroke did not register contact");
            Need(mind.Observations==observations+1,"real stroke did not record Pet");
            for(int i=0;i<25;i++)Act("Stroke",1f);
            Need(mind.Observations==observations+1 && fish.life.pats==pats+1,"duplicate stroke callbacks learned repeatedly");
            Tick(3.2f);
            Need(mind.Traits.Affection>affection+.002f,"stroke did not change affection through Seek");

            // Pass the same stage-space fingertip samples as the hand path.
            // PetByHand reaches ProbeCheek; do not inject the resulting phase.
            int beforePlay=mind.Observations;
            float playful=mind.Traits.Playfulness;
            float eye=(float)Read("eyeY");
            V start=new V(.03f,eye-.13f,.22f),end=new V(.03f,eye-.13f,.34f);
            void Finger(V tip){Act("PetByHand",true,tip);Tick(1/60f);}
            for(int i=0;i<3;i++)Finger(start);
            for(int i=1;i<=10;i++)Finger(V.Lerp(start,end,i/10f));
            Need((int)Read("pokePhase")==1,"forward fingertip samples did not reach ProbeCheek");
            Need(mind.Observations==beforePlay+1,"real cheek poke did not record Play");
            for(int i=0;i<12;i++)Finger(end);
            Need(mind.Observations==beforePlay+1,"held fingertip repeatedly learned Play");
            Tick(1.5f);
            Need(mind.Traits.Playfulness>playful+.002f,"poke did not change playfulness through Seek");
            // A short remote pinch uses a distinct successful handler. Let the
            // shared Play cooldown expire using the real active-game clock.
            Tick(8.2f);
            Act("ResetPoke");
            if(!(bool)Read("greeting") || (bool)Read("depart")){
                Act("ClearGreeting");Act("BeginGreeting");Tick(1.35f);
            }
            int beforeRemote=mind.Observations;
            Act("TeaseFromAfar");
            Need((int)Read("pokePhase")==4,"remote tease did not start AirJab");
            Need(mind.Observations==beforeRemote+1,"successful remote tease did not record Play");
            Tick(.1f);
            for(int i=0;i<25;i++)Act("TeaseFromAfar");
            Need(mind.Observations==beforeRemote+1,"duplicate remote pinch callbacks repeatedly learned Play");
            Need((int)Read("pokePhase")==4 && !(bool)Read("giftQueued"),"duplicate remote pinch queued a second gesture");
            Tick(1.6f); // Finish the real remote reply before the pause checks.
            Need(spoken>0,"real interactions never reached the scene's authored voice bank");
            Debug.Log("FryCompanionReview interactions PASS hunt=Feed stroke=Pet forwardCheek=Play remoteTease=Play observations="+mind.Observations);

            var menu=type.GetNestedType("Desk",BindingFlags.NonPublic);Need(menu!=null,"menu type missing");
            void Menu(string name)=>Act("SetMenu",Enum.Parse(menu,name),clock);
            // Stop a previous line only to establish a known lane, preserving
            // cooldowns. This distinct priority cue must pass through FirstLight.
            void StartLine(){
                voice.Stop();int before=spoken;var track=music.clip;
                Act("Voice",FryVoice.Cue.Victory);
                Need(spoken==before+1,"owner Voice did not start the available victory cue");
                Need(music.clip==track,"voice replaced the music source clip");
            }
            void FrozenEvidence(string label,Action block){
                var traits=mind.Traits;double at=mind.ActiveSeconds;int memories=mind.Observations,lines=spoken;
                block();
                Need(voice.Paused,label+" did not pause voice immediately");
                Need(!(bool)typeof(FryVoice).GetField("previewActive",Hidden).GetValue(voice),label+" did not stop the preview lane immediately");
                Tick(2);
                Act("Stroke",-1f);Act("RememberCare",FryExperience.Play);Act("Voice",FryVoice.Cue.Happy);
                Need(mind.ActiveSeconds==at && Same(traits,mind.Traits),label+" advanced personality");
                Need(mind.Observations==memories,label+" accepted a care event");
                Need(voice.Paused && spoken==lines,label+" spoke or queued a new voice");
            }
            StartLine();int wasStopped=stopped;
            FrozenEvidence("menu pause",()=>Menu("Pause"));
            Need(stopped>wasStopped,"menu did not stop the active voice immediately");
            int afterPause=spoken;double heldClock=mind.ActiveSeconds;
            Menu("Play");Tick(.25f);
            Need(!voice.Paused && mind.ActiveSeconds>heldClock && mind.ActiveSeconds-heldClock<.4,"resume clock caught up paused wall time");
            Need(spoken==afterPause,"resume replayed an old voice");

            Tick(3.2f);StartLine();wasStopped=stopped;
            FrozenEvidence("focus loss",()=>Act("OnApplicationFocus",false));
            Need(stopped>wasStopped,"focus loss did not stop the active voice immediately");
            Act("OnApplicationPause",true);Act("OnApplicationFocus",true);
            FrozenEvidence("focus restored while app paused",()=>{});
            int afterFocus=spoken;heldClock=mind.ActiveSeconds;
            Act("OnApplicationPause",false);Tick(.25f);
            Need(!voice.Paused && mind.ActiveSeconds>heldClock && mind.ActiveSeconds-heldClock<.4,"app resume clock or voice remained paused");
            Need(spoken==afterFocus,"focus restore replayed an old voice");
            Debug.Log("FryCompanionReview suspension PASS menu focus nestedAppPause activeClock voiceStopped noReplay");

            Tick(3.2f);StartLine();wasStopped=stopped;
            Act("State",FirstLight.Chapter.Hub,clock);
            Need(stopped>wasStopped,"chapter transition did not stop the old voice");
            Act("NewEgg",clock);
            var next=(Genome)Read("friend");
            Need(next!=null && !ReferenceEquals(fish,next),"new egg kept the previous individual");
            Need(FryPersonality.For(next).Observations==0,"new egg inherited learned personality");
            var daily=(FryDailyLife)Read("dailyLife");
            Need(!daily.Active && daily.Completions==0 && daily.Responses==0,"new egg retained the previous daily intention");
            return checks;
        }finally{
            if(game){game.previewSound=null;var voice=game.GetComponent<FryVoice>();if(voice){voice.previewStopped=null;voice.Stop();}}
            if(sky)Object.DestroyImmediate(sky);
            EnhancedTouchSupport.Disable();
            EditorSceneManager.OpenScene(Scene);
        }
    }
}
