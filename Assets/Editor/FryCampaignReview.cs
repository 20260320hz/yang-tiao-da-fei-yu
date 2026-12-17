using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using Luma;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.InputSystem.EnhancedTouch;
using Object=UnityEngine.Object;
using Step=Luma.FirstLight.Chapter;

// Batch: -executeMethod FryCampaignReview.Run -campaignSeeds 8246,8565 -campaignCycles 2
// -campaign72 samples at 72 Hz. -campaignRealtime also paces those samples to wall time.
// -campaignShots needs a graphics device. No build, player data or scene writes.
public static class FryCampaignReview {
    const BindingFlags Flags=BindingFlags.Instance|BindingFlags.NonPublic|BindingFlags.Public;
    const string Scene="Assets/Scenes/FirstLight.unity";
    const string Portal="ReefTrial/Portal",Prize="QuestGifts/Prize";
    static readonly int[] PrizeIds={8,7,9};
    static void Need(bool condition,string why){
        if(!condition)throw new InvalidOperationException("FryCampaign "+why);
    }
    public static void Run(){
        Need(Application.isBatchMode,"batch only");
        var args=Environment.GetCommandLineArgs();
        bool Has(string key)=>Array.IndexOf(args,key)>=0;
        string Param(string key,string fallback)=>Has(key)?args[Array.IndexOf(args,key)+1]:fallback;
        int cycles=int.Parse(Param("-campaignCycles","2"));
        var seeds=Array.ConvertAll(Param("-campaignSeeds","8246").Split(','),int.Parse);
        bool pace=Has("-campaignRealtime"),shots=Has("-campaignShots");
        int hz=pace || Has("-campaign72")?72:24;
        Need(!shots || SystemInfo.graphicsDeviceType!=UnityEngine.Rendering.GraphicsDeviceType.Null,"remove -nographics to capture keyframes");
        Need(seeds.Length>0 && cycles>0 && cycles<=100,"invalid seeds or cycles");
        string path="Logs/FryCampaign/"+DateTime.UtcNow.ToString("yyyyMMdd-HHmmss-fff")+"/";
        Directory.CreateDirectory(path);
        using var log=new StreamWriter(path+"matches.tsv"){AutoFlush=true};
        log.WriteLine("seed\tgene\tcycle\tstage\tattempt\tseconds\tresult\tcasts0\tcasts1\tskills0\tskills1\tforms\tmeleeCasts\tmeleePct\tcontacts\tblocks\tprize\tbagExpected\tbagActual\tprimary\taction\tsnack\tlearned\tparries");
        Debug.Log($"FryCampaign {path} hz={hz} realtime={pace}");
        int failed=0;
        bool paired=Has("-pairMeals");
        int samples=seeds.Length*(paired?6:1);
        if(paired)Debug.Log("FryCampaign paired meals");
        EnhancedTouchSupport.Enable();
        try{
            foreach(int seed in seeds)
            for(int meal=0;meal<(paired?6:1);meal++){
                int food=paired?meal:Has("-allMeals")?(seed&int.MaxValue)%6:2;
                int before=EditorSceneManager.previewSceneCount;
                try{
                    Play(seed,cycles,hz,pace,shots,path,log,food,Has("-visitRetry"));
                    Need(before==EditorSceneManager.previewSceneCount,"physics preview scene leaked");
                }catch(Exception e){
                    failed++;
                    File.AppendAllText(path+"failures.txt",$"seed={seed} meal={food} {e}\n");
                    Debug.LogWarning($"FryCampaign seed={seed} meal={food} {e.Message}");
                }
            }
        }finally{EnhancedTouchSupport.Disable();EditorSceneManager.OpenScene(Scene);}
        Need(failed==0,$"{failed}/{samples} seeds failed, see {path}failures.txt");
        Debug.Log($"FryCampaign PASS seeds={samples} cycles={cycles} hz={hz} {path}");
    }
    static void Play(int seed,int cycles,int hz,bool pace,bool shots,string path,StreamWriter log,int food,bool visitRetry){
        EditorSceneManager.OpenScene(Scene);
        var c=Object.FindFirstObjectByType<FirstLight>();
        c.preview=true;c.Bind();c.SeedPreview(seed);
        var type=typeof(FirstLight);
        object Do(string name,params object[] values)=>type.GetMethod(name,Flags).Invoke(c,values);
        T Get<T>(string name)=>(T)type.GetField(name,Flags).GetValue(c);
        int Cue()=>(int)type.GetProperty("QuestCue",Flags).GetValue(c);
        bool On(string node)=>c.transform.Find(node).gameObject.activeInHierarchy;
        var horizon=c.transform.Find("Horizon").GetComponent<MeshRenderer>();
        var sky=Object.Instantiate(horizon.sharedMaterial);horizon.sharedMaterial=sky;
        type.GetField("sky",Flags).SetValue(c,sky);
        var camera=Camera.main;
        var pose=new Pose(new Vector3(0,1.12f,0),Quaternion.identity);
        var watch=System.Diagnostics.Stopwatch.StartNew();
        bool encourage=Array.IndexOf(Environment.GetCommandLineArgs(),"-comfort")>=0;
        int frame=0,bag=0,fights=0,rank=c.StageRank,comforts=0;
        int late=0;long work=0,peak=0;
        var observed=TideDuel.Habit.Unknown;
        bool boosted=false;
        long rate=System.Diagnostics.Stopwatch.Frequency;
        string prefix=seed+"_food"+food,mark=prefix+"_meal";
        float t=FirstLight.TutorialAt+.5f;
        var guide=(Action<float>)Delegate.CreateDelegate(typeof(Action<float>),c,type.GetMethod("GuideFrame",Flags));
        void Tick(){
            frame++;
            if(pace){
                int ms=(int)(frame*1000d/hz-watch.Elapsed.TotalMilliseconds);
                if(ms>0)System.Threading.Thread.Sleep(ms);
            }
            t=FirstLight.TutorialAt+.5f+frame/(float)hz;
            long begin=System.Diagnostics.Stopwatch.GetTimestamp();
            c.Seek(t);guide(t);
            long ticks=System.Diagnostics.Stopwatch.GetTimestamp()-begin;
            work+=ticks;
            if(ticks>peak)peak=ticks;
            if(ticks*hz>rate)late++;
        }
        void Wait(Func<bool> ready,int seconds,string what){
            int limit=frame+seconds*hz;
            while(!ready() && frame<limit)Tick();
            Need(ready(),$"timeout {what}, {c.Step} at {t:F2}");
        }
        void Tap(string node,int expected){
            Need(On(node),"hidden "+node);
            var target=c.transform.Find(node);
            bool prop=expected>=1024;
            Need((int)Do(prop?"WorldTarget":"Pick",target)==expected,"unreachable "+node);
            if(prop)Do("ReleaseWorld",expected);
            else if(expected>=10)Do("Key",expected-10,t);
            else c.Choose(expected,t);
        }
        void Snap(string label){if(shots)Capture(camera,path+mark+"_"+label+".jpg");}
        void CheckBag()=>Need(Get<int>("prizeBag")==bag,$"reward bag expected={bag} actual={Get<int>("prizeBag")}");
        try{
            camera.transform.SetPositionAndRotation(pose.position,pose.rotation);
            camera.nearClipPlane=.035f;camera.fieldOfView=64;
            // Start at the interactive shell. Use live target resolution with
            // scripted releases; FryFirstPlay owns binocular ray and pinch tests.
            Do("PlaceStage",pose);Do("BeginArrival");Tick();Tap("Seed",0);
            Wait(()=>Get<bool>("orchard"),5,"meal");
            for(int i=0;i<3*hz;i++)Tick();
            // Rotate actual first meals. Go through the physical recogniser
            // rather than assigning the recipe or changing the genome.
            var tray=c.transform.Find("Wilds/Pantry");
            var finger=type.GetField("leftOrchard",Flags);
            int Current()=>(int)type.GetProperty("OrchardSlot",Flags).GetValue(c);
            for(int shift=0;shift<(food+4)%6;shift++){
                int was=Current();
                var point=tray.Find("Snack"+was).position;
                for(int j=0;j<6;j++){
                    var tip=point+tray.right*(-.05f+.025f*j)-tray.forward*.052f;
                    object[] args={finger.GetValue(c),-10,j!=5,tip,.075f,-1,t+.03f*j};
                    Do("OrchardInput",args);finger.SetValue(c,args[0]);
                }
                Need(Current()==(was+1)%6,"failed to change snack");
                for(int i=0;i<hz;i++)Tick();
            }
            Need(Current()==food,"wrong food");
            Snap("food");Tap("Wilds/Pantry/Snack"+food,1300+food);
            Wait(()=>c.Trial==1,5,"first bite");
            Wait(()=>On(Portal),22,"invitation");
            Need(Cue()==0,"first rival");
            var pet=Get<Genome>("friend");
            void Fuse(int id){
                CheckBag();Need((bag&(1<<id))!=0,"fusing an unearned part");
                Tap("TideDesk/Key46",56);Tick();bag&=~(1<<id);CheckBag();
                var bytes=pet.Pack();
                Need(c.Step==Step.Hub && pet.primary==id && pet.HasRelic(id) && bytes.Length<=2048 &&
                    Genome.TryRead(bytes,out var restored) && restored.primary==id && restored.relics==pet.relics,
                    "failed to equip or round-trip "+id);
                for(int i=0;i<hz;i++)Tick();
                Snap("fused"+id);
            }
            for(int cycle=1;cycle<=cycles;cycle++){
                int attempt=0;
                for(int stage=0;stage<3;){
                    mark=$"{prefix}_c{cycle}_s{stage+1}_a{++attempt}";
                    Need(attempt<=12,"retry limit");
                    if(c.Step==Step.Hub){
                        Wait(()=>On(Portal),22,"return portal");Tap(Portal,1188);
                    }else Tap("Voyage/Option1",1);
                    Need(c.Step==Step.Fight && Cue()==stage,"wrong rival");
                    CheckBag();
                    var d=Get<TideDuel>("duel");
                    Need(d.units[0].reading==observed && d.units[1].reading==TideDuel.Habit.Unknown,"carried over opponent reads");
                    Need((attempt>2 || d.units[0].learnedForms==0) && d.units[1].learnedForms==0,"lesson leaked");
                    if(boosted)Need(d.units[0].Charged,"missing encouragement on retry");
                    Need(!Get<bool>("heartReady"),"credit not consumed");
                    boosted=false;
                    int id=PrizeIds[stage],prior=pet.primary,melee=0,seen=0,blocks=0,start=frame;
                    Need(Chronicle.Prize(d.units[1].gene)==id,"rival prize changed");
                    var count=new int[2];
                    var skills=new[]{new HashSet<int>(),new HashSet<int>()};
                    var forms=new HashSet<Form>();
                    bool caught=false;
                    while(c.Step==Step.Fight && frame-start<55*hz){
                        Tick();
                        // Count releases, including misses. Never infer casts from hit events.
                        for(int i=0;i<2;i++){
                            var u=d.units[i];
                            if(u.shots==count[i])continue;
                            count[i]++;
                            Need(u.shots==count[i] && u.last>=0,"missed a cast sample");
                            skills[i].Add(u.last);forms.Add(TideArts.Shape(u.last));
                            if(TideArts.IsMelee(u.last))melee++;
                        }
                        while(seen<d.events.Count)if(d.events[seen++].blocked)blocks++;
                        if(shots && !caught && seen>0 && d.Time-d.events[0].when>=.07f){Snap("strike");caught=true;}
                    }
                    Need(c.Step==Step.Result && d.Finished && seen>0,"no contact or settlement");
                    bool win=d.Victory && !d.Draw,newPart=win && id!=prior;
                    // Alternate immediate fusion with an uninterrupted run. On
                    // repeat runs the currently worn part must not drop twice.
                    bool fuse=newPart && cycle%2==1;
                    if(newPart)bag|=1<<id;
                    string result=d.Draw?"draw":win?"win":"loss";
                    string action=!win?"retry":fuse?"fuse":newPart?"bank":"already-equipped";
                    int total=count[0]+count[1];
                    log.WriteLine(FormattableString.Invariant($"{seed}\t{pet.seed}\t{cycle}\t{stage+1}\t{attempt}\t{d.EndTime:F3}\t{result}\t{count[0]}\t{count[1]}\t{skills[0].Count}\t{skills[1].Count}\t{forms.Count}\t{melee}\t{100d*melee/Math.Max(1,total):F1}\t{seen}\t{blocks}\t{id}\t{bag}\t{Get<int>("prizeBag")}\t{prior}\t{action}\t{food}\t{d.units[0].learnedForms}\t{d.units[0].parries}"));
                    CheckBag();
                    fights++;
                    Need(d.units[0].parries<=(attempt<3?0:attempt==3?2:4) && d.units[1].parries==0,"unexpected parry");
                    Need(Cue()==stage+(win?3:6) && pet.life.played==fights && c.StageRank==rank,"settlement or ladder mismatch");
                    Wait(()=>On("QuestGifts/Pet"),6,"result gifts");
                    for(int i=0;i<hz;i++)Tick();
                    Snap("result");
                    observed=win?TideDuel.Habit.Unknown:TideDuel.Observed(d.units[1]);
                    if(!win && encourage){
                        Wait(()=>On("ReefTrial/Line14"),3,"comfort hint");
                        Tap("QuestGifts/Pet",1190);
                        if(shots){
                            float startHug=t;
                            Wait(()=>t-startHug>=1,2,"cuddle");Snap("cuddle");
                        }
                        Wait(()=>On("ReefTrial/Line15"),4,"charged hint");Snap("hug");
                        Need(Get<bool>("heartReady"),"missing comfort");
                        boosted=true;comforts++;
                        Need((int)Do("VictoryNote",t)<0,"overlapping charged captions");
                        if(visitRetry || shots){
                            Wait(()=>t-Get<float>("greetedAt")>=3.32f,2,"comfort resting face");
                            Snap("relief");Need(On("ReefTrial/Line15"),"lost charge cue");
                        }
                        CheckBag();
                    }
                    Need(On(Prize)==newPart && pet.primary==prior,"lost or unexpected reward");
                    if(win && stage==2 && prior==id){
                        Need(On("ReefTrial/Line9") && !On("ReefTrial/Line5"),"missing repeat clear");
                        if(visitRetry){
                            Tap("QuestGifts/Pet",1190);Tick();
                            Need(!On("ReefTrial/Line9"),"high five covered");
                            Wait(()=>On("ReefTrial/Line9"),5,"repeat clear reply");
                        }
                    }
                    if(!win && boosted && visitRetry && attempt==1){
                        Tap("Voyage/Option0",0);Tick();Wait(()=>On(Portal),22,"retry at home");
                        var door=c.transform.Find(Portal);
                        var ring=door.Find("Orbit");
                        var center=door.position;
                        Wait(()=>ring.localScale.x<.97f,2,"charged orbit");
                        Need(Vector3.Distance(door.position,center)<.007f && Get<bool>("heartReady"),"moved retry or lost charge");
                        Snap("retry");CheckBag();
                    }
                    if(newPart){
                        Need(On(Prize+"/Graft"+id+"L") && On(Prize+"/Graft"+id+"R") &&
                            (int)Do("Contact",c.transform.Find(Prize).position,0f)==1191,"wrong or untouchable reward");
                        if(fuse){
                            string before=Convert.ToBase64String(pet.Pack());
                            Tap(Prize,1191);Tick();CheckBag();
                            Need(!On("QuestGifts") && Convert.ToBase64String(pet.Pack())==before,"preview consumed reward");
                            Fuse(id);
                        }
                    }
                    if(win){stage++;attempt=0;}
                }
                if(c.Step==Step.Result){Tap("Voyage/Option0",0);Tick();}
                Need(c.Step==Step.Hub && Cue()==9,"campaign not cleared");CheckBag();
                if(bag!=0){
                    Wait(()=>On(Portal),22,"home");Tap("TideDesk/Key63",73);Tick();
                    for(int id=1;id<=9;id++)if((bag&(1<<id))!=0){
                        Tap("TideDesk/Key41",51);Tick();Fuse(id);
                    }
                    if(On("TideDesk/Key41")){Tap("TideDesk/Key63",73);Tick();}
                }
                Need(bag==0 && pet.HasRelic(7) && pet.HasRelic(8) && pet.HasRelic(9),"collection incomplete");
                Debug.Log($"FryCampaign seed={seed} cycle={cycle} fights={fights} frames={frame} wall={watch.Elapsed.TotalSeconds:F1}s comforts={comforts} workMS={1000d*work/rate/frame:F3} peakMS={1000d*peak/rate:F1} overBudget={late} managedMB={GC.GetTotalMemory(false)/1048576} bytes={pet.Pack().Length}");
            }
        }catch(Exception e){throw new InvalidOperationException($"{mark} {c.Step} frame={frame} {e.Message}",e);}
        finally{Get<TideDuel>("duel")?.Dispose();Object.DestroyImmediate(sky);}
    }
    static void Capture(Camera camera,string file){
        var old=camera.targetTexture;var active=RenderTexture.active;
        var rt=RenderTexture.GetTemporary(960,720,24);
        var image=new Texture2D(rt.width,rt.height,TextureFormat.RGB24,false);
        try{
            camera.targetTexture=rt;camera.Render();RenderTexture.active=rt;
            image.ReadPixels(new Rect(0,0,rt.width,rt.height),0,0,false);
            File.WriteAllBytes(file,image.EncodeToJPG(92));
        }finally{
            camera.targetTexture=old;RenderTexture.active=active;
            RenderTexture.ReleaseTemporary(rt);Object.DestroyImmediate(image);
        }
    }
}
