using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using UnityEditor.SceneManagement;
using UnityEngine;
using Luma;
using Object=UnityEngine.Object;

public static class DailyLifeReview {
    static void Check(bool ok,string why){if(!ok)throw new InvalidOperationException("DailyLife: "+why);}
    const BindingFlags Fields=BindingFlags.Instance|BindingFlags.NonPublic;
    static void Tick(FryDailyLife s,float dt=.05f,bool allowed=true,bool paused=false,
        float curiosity=.5f,float affection=.5f,float play=.5f,float patience=.5f)=>
        s.Step(dt,allowed,paused,curiosity,affection,play,patience);

    // Pure scheduling checks can run without opening or saving a Unity scene.
    public static void Schedule(){
        int finished=0;
        for(uint seed=1;seed<=32;seed++){
            var s=new FryDailyLife();s.Reset(seed);
            int previous=-1,mask=0,starts=0,engages=0,shares=0,repeats=0;
            float lastEnd=-100;int totalFrames=0;
            for(int frame=0;frame<12000;frame++){
                float now=frame*.05f;
                Tick(s,curiosity:(seed%4)/3f,affection:(seed%3)/2f,play:(seed%5)/4f,patience:(seed%7)/6f);
                if((s.Events&FryDailyLife.Beat.Started)!=0){
                    if((int)s.Action==previous)repeats++;
                    Check(now-lastEnd>=10.4f,"no quiet interval between stories");
                    previous=(int)s.Action;mask|=1<<previous;starts++;engages=shares=0;
                }
                if((s.Events&FryDailyLife.Beat.Engaged)!=0)engages++;
                if((s.Events&FryDailyLife.Beat.Shared)!=0)shares++;
                if(s.Active){Check(s.Elapsed<15,"unbounded autonomous action");totalFrames++;}
                if((s.Events&FryDailyLife.Beat.Finished)!=0){
                    Check(engages==1 && shares==1,"missing action or sharing pause");
                    Check(s.Elapsed>8 && s.Elapsed<15,"implausible story duration");
                    lastEnd=now;finished++;
                }
            }
            Check(starts>=20 && s.Completions>=19 && totalFrames>2000,"autonomy stalled");
            Check((mask&(mask-1))!=0 && repeats<starts/3,"needs did not diversify goals");
        }
        foreach(FryDailyLife.Phase phase in new[]{FryDailyLife.Phase.Notice,FryDailyLife.Phase.Approach,
            FryDailyLife.Phase.Engage,FryDailyLife.Phase.Share,FryDailyLife.Phase.Return}){
            var s=new FryDailyLife();s.Reset(1543);
            for(int i=0;i<400 && s.Stage!=phase;i++)Tick(s);
            Check(s.Stage==phase,"phase unreachable");
            float elapsed=s.Elapsed,phaseTime=s.PhaseTime,energy=s.Energy,playNeed=s.PlayNeed,hunger=s.Hunger;int count=s.Completions;
            for(int i=0;i<300;i++)Tick(s,1,allowed:false,paused:true);
            Check(s.Stage==phase && s.Elapsed==elapsed && s.PhaseTime==phaseTime &&
                  s.Completions==count && s.Events==FryDailyLife.Beat.None && s.Energy==energy &&
                  s.PlayNeed==playNeed && s.Hunger==hunger,"pause advanced behavior or needs");
            Tick(s,allowed:false);
            Check(!s.Active && s.Completions==count && s.Events==FryDailyLife.Beat.Interrupted,
                "player interruption was delayed or rewarded");
            for(int i=0;i<100;i++)Tick(s);
            Check(!s.Active,"interrupted story immediately resumed");
            s.Reset(1543);
            Check(!s.Active && s.Sequence==0 && s.Completions==0,"new fish retained a story");
        }
        var invalid=new FryDailyLife();invalid.Reset(1);
        Tick(invalid,float.NaN);Tick(invalid,float.PositiveInfinity);Tick(invalid,-1);
        Check(invalid.Sequence==0 && !invalid.Active,"invalid time advanced scheduler");
        int exploratory=0,playful=0;
        for(uint seed=0;seed<256;seed++){
            var a=new FryDailyLife();var b=new FryDailyLife();a.Reset(seed);b.Reset(seed);
            for(int frame=0;frame<200 && !a.Active;frame++)Tick(a,curiosity:1,affection:0,play:0,patience:0);
            for(int frame=0;frame<200 && !b.Active;frame++)Tick(b,curiosity:0,affection:1,play:1,patience:0);
            if(a.Action==FryDailyLife.Activity.Explore)exploratory++;
            if(b.Action==FryDailyLife.Activity.Explore)playful++;
        }
        Check(exploratory>playful+35,"personality did not affect goal selection");
        var needs=new FryDailyLife();needs.Reset(129);
        bool rested=false,played=false,explored=false;
        for(int i=0;i<12000;i++){
            float energy=needs.Energy,play=needs.PlayNeed,curiosity=needs.CuriosityNeed;
            Tick(needs);
            Check(needs.Energy>=0 && needs.Energy<=1 && needs.PlayNeed>=0 && needs.PlayNeed<=1 &&
                needs.CuriosityNeed>=0 && needs.CuriosityNeed<=1,"need escaped normalized bounds");
            if((needs.Events&FryDailyLife.Beat.Finished)==0)continue;
            if(needs.Action==FryDailyLife.Activity.Rest){Check(needs.Energy>energy,"rest did not restore energy");rested=true;}
            if(needs.Action==FryDailyLife.Activity.Play){Check(needs.PlayNeed<play,"play did not meet play need");played=true;}
            if(needs.Action==FryDailyLife.Activity.Explore){Check(needs.CuriosityNeed<curiosity,"exploration did not satisfy curiosity");explored=true;}
        }
        Check(rested && played && explored,"need-driven life stalled");
        var invite=new FryDailyLife();invite.Reset(69);
        for(int i=0;i<600;i++){
            Tick(invite,curiosity:0,affection:1,play:1,patience:0);
            if(invite.Action==FryDailyLife.Activity.Play && invite.Stage==FryDailyLife.Phase.Share)break;
        }
        Check(invite.Action==FryDailyLife.Activity.Play && invite.Stage==FryDailyLife.Phase.Share,"invitation missing");
        float social=invite.SocialNeed,satisfaction=invite.Satisfaction;
        invite.Interrupt(); // Pointer-down yields before the actual target click.
        Tick(invite,allowed:false);
        Check(invite.RespondToPlayer() && invite.SocialNeed<social && invite.Satisfaction>satisfaction &&
            invite.Responses==1,"real response was not remembered");
        Check(!invite.RespondToPlayer() && invite.Responses==1,"same response counted twice");
        var hungry=new FryDailyLife();hungry.Reset(17);
        float initialHunger=hungry.Hunger;
        for(int i=0;i<200;i++)Tick(hungry,allowed:false);
        Check(hungry.Hunger>initialHunger,"quiet awake time did not increase hunger");
        float beforeNoTime=hungry.Hunger;
        for(int i=0;i<100;i++){Tick(hungry,0);Tick(hungry,paused:true);}
        Tick(hungry,float.NaN);Tick(hungry,float.PositiveInfinity);Tick(hungry,-1);
        Check(hungry.Hunger==beforeNoTime,"duplicate-time frame, pause or invalid time increased hunger");
        hungry.Fed();Check(hungry.Hunger<beforeNoTime && hungry.Hunger>=0,"real food did not satisfy hunger");
        Debug.Log($"DailyLife scheduler PASS stories={finished} seeds=32 pausePhases=5 curiosity={exploratory}/{playful}");
    }

    // Integration deliberately calls the same production frame and interruption
    // methods. No scene bake, saved progress, device connection or package build.
    public static void Run(){
        if(!Application.isBatchMode)throw new InvalidOperationException("Batch only; preserve unsaved Editor work.");
        Schedule();
        EditorSceneManager.OpenScene("Assets/Scenes/FirstLight.unity");
        var c=Object.FindFirstObjectByType<FirstLight>();Check(c,"FirstLight missing");
        c.preview=true;c.Bind();c.SeedPreview(8246);
        var type=typeof(FirstLight);
        object Read(string field)=>type.GetField(field,Fields).GetValue(c);
        void Write(string field,object value)=>type.GetField(field,Fields).SetValue(c,value);
        object Act(string method,params object[] args)=>type.GetMethod(method,Fields).Invoke(c,args);
        var dome=c.transform.Find("Horizon").GetComponent<MeshRenderer>();
        var sky=Object.Instantiate(dome.sharedMaterial);dome.sharedMaterial=sky;Write("sky",sky);
        c.Seek(15.2f);c.Choose(0,15.2f);c.Seek(17.2f);c.Choose(1,17.2f);c.Seek(17.78f);
        var friend=(Genome)Read("friend");
        var habitat=Read("habitat");
        void Habitat(string key,object value)=>habitat.GetType().GetField(key).SetValue(habitat,value);
        void Ready(){
            Act("ClearGreeting");Act("CancelTaste");Act("ResetTrip");Act("EndBall");
            foreach(string name in new[]{"teaching","teachingMeal","completed","toolsOpen","help","shopping","showing"})Write(name,false);
            Write("challenge",1);Write("hatchAge",-1f);Write("visitorLine",-1);
            Write("leadStar",-1);Write("trail",-1);
            foreach(string name in new[]{"interest","practiceWindow","jump","afterGlow","nextMeal","echoTime","crossing"})Write(name,0f);
            Habitat("visitor",0);Habitat("bites",2);
            var prank=Read("prank");prank.GetType().GetField("live").SetValue(prank,false);
            Write("petPos",Vector3.zero);Act("ResetDailyLife");
        }
        Ready();
        var s=(FryDailyLife)Read("dailyLife");
        var keys=(Transform[])Read("keys");var places=new Vector3[keys.Length];
        for(int i=0;i<keys.Length;i++)places[i]=keys[i]?keys[i].position:Vector3.zero;
        byte[] before=friend.Pack();int completed=0,activityMask=0;
        var shots=Array.IndexOf(Environment.GetCommandLineArgs(),"-dailyShots")>=0;
        var cam=Camera.main;RenderTexture rt=null;Texture2D image=null;
        var oldTarget=cam?cam.targetTexture:null;var oldActive=RenderTexture.active;
        if(shots){
            Directory.CreateDirectory("Logs/DailyLife");
            rt=RenderTexture.GetTemporary(1280,800,24,RenderTextureFormat.ARGB32);
            image=new Texture2D(1280,800,TextureFormat.RGB24,false);cam.targetTexture=rt;
        }
        void Frame(){Act("RangeStep",.05f);FryPersonality.Step(friend,.05f);Act("DailyLifeFrame",.05f);}
        void WaitForActive(){for(int i=0;i<220 && !s.Active;i++)Frame();Check(s.Active,"eligible fish never starts");}
        try{
            for(int frame=0;frame<4000 && completed<6;frame++){
                Vector3 was=(Vector3)Read("petPos");Frame();
                Vector3 p=(Vector3)Read("petPos");
                Check(Vector3.Distance(was,p)<.055f,"position snapped between beats");
                Check(Mathf.Abs(p.x)<=.461f && p.z>=-.181f && p.z<=.221f,"left reachable area");
                for(int i=0;i<keys.Length;i++)if(keys[i])Check(keys[i].position==places[i],"moved menu key "+i);
                if((s.Events&FryDailyLife.Beat.Shared)!=0){
                    activityMask|=1<<(int)s.Action;
                    if(shots){
                        cam.Render();RenderTexture.active=rt;image.ReadPixels(new Rect(0,0,1280,800),0,0,false);
                        File.WriteAllBytes("Logs/DailyLife/"+s.Sequence+"-"+s.Action+".jpg",image.EncodeToJPG(92));
                    }
                }
                if((s.Events&FryDailyLife.Beat.Finished)!=0){
                    completed++;Check(((Vector3)Read("petPos")).sqrMagnitude<.000001f,"did not return home");
                }
            }
            Check((activityMask&(activityMask-1))!=0 && completed==6,"need-based goals did not complete");
            Check(Convert.ToBase64String(before)==Convert.ToBase64String(friend.Pack()),"changed saved genome");
            Check((int)habitat.GetType().GetField("bites").GetValue(habitat)==2,"imaginary snack counted as food");
            Ready();WaitForActive();
            var menuField=type.GetField("menu",Fields);var playMenu=menuField.GetValue(c);
            menuField.SetValue(c,Enum.Parse(menuField.FieldType,"Pause"));
            var point=(Vector3)Read("petPos");float age=s.Elapsed;
            for(int i=0;i<80;i++)Act("DailyLifeFrame",.05f);
            Check((Vector3)Read("petPos")==point && s.Elapsed==age,"pause moved pet");
            menuField.SetValue(c,playMenu);
            // A real touch uses the existing greet path, which must own the fish.
            var nuzzle=(Transform)Read("nuzzle");
            Check((bool)Act("Greet",nuzzle),"contact rejected during invitation");
            Check((bool)Read("greeting") && !s.Active,"greeting failed to interrupt daily life");
            foreach(string blocker in new[]{"teachingMeal","toolsOpen","shopping","showing"}){
                Ready();WaitForActive();int earned=s.Completions;Write(blocker,true);Frame();
                Check(!s.Active && s.Completions==earned,"did not yield to "+blocker);Write(blocker,false);
            }
            Ready();WaitForActive();int beforeBall=s.Completions;Act("StartBall");
            Check(Read("gameBall")!=null,"real ball game did not start");Frame();
            Check(!s.Active && s.Completions==beforeBall,"did not yield to real ball game");Act("EndBall");
            Ready();WaitForActive();
            Habitat("visitor",1);Frame();Check(!s.Active,"visitor did not take priority");
            Ready();WaitForActive();Act("ResetDailyLife");
            Check(!s.Active && s.Completions==0,"new-life reset retained an intention");
            Ready();Write("completed",true);WaitForActive();
            Check(s.Active,"kept or grown fish has no life");
            // Exercise the real final-growth path, including its retained glow
            // and shell animation. Directly setting completed misses that lock.
            Ready();Write("challenge",FirstLight.HatchRounds-1);Act("Molt");
            Check((bool)Read("completed") && (int)Read("challenge")==FirstLight.HatchRounds,
                "final molt did not complete growth");
            Check((float)Read("afterGlow")>0 && (float)Read("echoTime")>0 && (float)Read("hatchAge")>=0,
                "final molt did not exercise the live reaction timers");
            var cub=(Transform)Read("cub");
            float gardenTime=Mathf.Max(20,(float)Read("lastGarden"));
            Write("lastGarden",gardenTime);
            bool transitioned=false;
            for(int frame=0;frame<400 && !s.Active;frame++){
                Vector3 displaySize=cub.localScale;
                gardenTime+=.05f;FryPersonality.Step(friend,.05f);Act("GardenFrame",gardenTime);
                if(!s.Active)continue;
                Check((float)Read("afterGlow")==0 && (float)Read("echoTime")==0 &&
                    (float)Read("nextMeal")==0 && (float)Read("hatchAge")<0,
                    "mature fish started before final reaction finished");
                Vector3 size=cub.localScale;
                Check(displaySize.x>0 && Mathf.Abs(size.x/displaySize.x-1)<.025f &&
                    Mathf.Abs(size.y/displaySize.y-1)<.04f && Mathf.Abs(size.z/displaySize.z-1)<.025f,
                    "mature display scale snapped on entering autonomous life");
                transitioned=true;
            }
            Check(transitioned && s.Active,"real final molt permanently blocked autonomous life");
            Debug.Log("DailyLife scene PASS complete=6 needDrivenGoals inputYield pause fixedKeys boundedTravel snapshotUnchanged keptFish finalMoltTimers matureScale");
        }finally{
            if(cam)cam.targetTexture=oldTarget;RenderTexture.active=oldActive;
            if(rt)RenderTexture.ReleaseTemporary(rt);if(image)Object.DestroyImmediate(image);
        }
    }
}
