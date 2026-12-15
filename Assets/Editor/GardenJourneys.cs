using System;
using System.IO;
using System.Reflection;
using UnityEditor.SceneManagement;
using UnityEngine;
using Luma;
using Object=UnityEngine.Object;
using Clock=System.Diagnostics.Stopwatch;

// Play the real lab and 3D arena with synthetic player input. No account or save access.
// The wall-clock run renders actual scene frames. Faster sweeps sample multiple seeds.
public static class GardenJourneys {
    const BindingFlags Flags=BindingFlags.Instance|BindingFlags.NonPublic;
    static float Minimum(float a,float b)=>Mathf.Min(a,b);
    public static void Run(){
        if(!Application.isBatchMode)throw new Exception("Batch only");
        var args=Environment.GetCommandLineArgs();
        bool realtime=Array.IndexOf(args,"-realJourney")>=0;
        bool portraits=Array.IndexOf(args,"-lineage")>=0;
        if(portraits && realtime)throw new ArgumentException("Choose -lineage or -realJourney");
        int index=Array.IndexOf(args,"-pilot");
        int first=index<0?0:int.Parse(args[index+1]);
        int count=realtime || index>=0?1:5;
        int relay=Array.IndexOf(args,"-relay");
        if(relay>=0)count=int.Parse(args[relay+1]);
        if(first<0 || count<1 || count>12)throw new ArgumentOutOfRangeException("pilot or relay");
        for(int i=first;i<first+count;i++){
            TryGarden(i,realtime,portraits);
            Debug.Log($"Pool after {i} objects={Object.FindObjectsByType<Transform>(FindObjectsSortMode.None).Length} allocatedMiB={UnityEngine.Profiling.Profiler.GetTotalAllocatedMemoryLong()/1048576L} managedMiB={GC.GetTotalMemory(false)/1048576L}");
        }
    }
    static void TryGarden(int pilot,bool realtime,bool portraits){
        string path="Assets/Scenes/FirstLight.unity";
        EditorSceneManager.OpenScene(path);
        var game=Object.FindFirstObjectByType<FirstLight>();game.preview=true;game.Bind();
        var type=game.GetType();game.SeedPreview(portraits?737:732+pilot);
        var random=new System.Random(384+pilot);
        object Read(string key)=>type.GetField(key,Flags).GetValue(game);
        object Do(string key,params object[] args)=>type.GetMethod(key,Flags).Invoke(game,args);
        var dome=game.transform.Find("Horizon").GetComponent<MeshRenderer>();
        var sky=Object.Instantiate(dome.sharedMaterial);dome.sharedMaterial=sky;type.GetField("sky",Flags).SetValue(game,sky);
        var view=Camera.main;
        RenderTexture output=null;Texture2D photo=null;
        var before=RenderTexture.active;
        if(realtime || portraits){
            output=RenderTexture.GetTemporary(960,600,24,RenderTextureFormat.ARGB32,RenderTextureReadWrite.Default,2);
            photo=new Texture2D(960,600,TextureFormat.RGB24,false);
            view.targetTexture=output;
        }
        var args=Environment.GetCommandLineArgs();
        bool bond=Array.IndexOf(args,"-bond")>=0;
        bool routes=Array.IndexOf(args,"-habitats")>=0;
        string folder=(portraits?"Logs/Lineage":routes?"Logs/Tideway":bond?"Logs/FastFriends":"Logs/Journey")+pilot;
        Directory.CreateDirectory(folder);
        using var log=new StreamWriter(folder+"/trace.csv",false);
        log.AutoFlush=true;
        log.WriteLine("elapsed,stage,place,calls,bites,armor,wing,pulse,memory,secondsIdle,event,completed,gifts,trail,bursts");
        float now=15.2f;
        void Key(int code)=>Do("Key",code,now);
        var stars=(Transform[])Read("fruit");
        int calls=0,hits=0,numDuels=0,checkpoint=0,images=0;
        float wait=0,run=0,stop=0,gap=0,peak=0,report=0,block=0,gameStart=0;
        float frame=0,last=0;
        var timer=new Clock();
        try{
            game.Seek(now);game.Choose(0,now);now+=2;game.Seek(now);game.Choose(1,now);now+=.8f;game.Seek(now);
            if(portraits)Debug.Log($"Lineage pilot={pilot} start={Convert.ToBase64String(((Genome)Read("friend")).Pack())}");
            object habitat=Read("habitat");
            FieldInfo bites=habitat.GetType().GetField("bites");
            int Bites()=>(int)bites.GetValue(habitat);
            int Field(string name)=>(int)habitat.GetType().GetField(name).GetValue(habitat);
            var keys=(Transform[])Read("keys");
            int encounter=0,signals=0,bursts=0,lastGuest=0;
            bool lit=false;int lastTarget=-1;
            bool adaptive=pilot>=8;
            int greeted=-1,hugs=0,notes=0,settled=-1;
            void Settle(){
                if(!routes || settled==game.Trial || (bool)Read("greeting"))return;
                int start=(int)Read("biome");
                int target=(pilot+game.Trial/(pilot%3+1))%3;
                if(start==target){settled=game.Trial;return;}
                if(!keys[24+start].gameObject.activeInHierarchy)throw new Exception("Invisible biome");
                Key(24+start);
            }
            float close=0;
            game.previewSignal=name=>{if(name=="Trill")notes++;};
            bool Meet(){
                if(!bond)return false;
                if(!(bool)Read("greeting")){
                    if(game.Trial==greeted || run<2 || Field("visitor")!=0 || (bool)Read("roaming"))return false;
                    if(!(bool)Do("Greet",Read("nuzzle")))throw new Exception("Greeting lost");
                    greeted=game.Trial;hugs=0;close=now;report=block=0;
                }
                float age=now-close;
                if((age>1.61f && hugs==0) || (age>2.28f && hugs==1)){
                    Do("Greet",Read("nuzzle"));hugs++;report=block=0;
                }
                if(age>3.04f && hugs==2){report=block=0;hugs++;}
                if(age>4.44f && keys[29].gameObject.activeInHierarchy)Key(29);
                return true;
            }
            float handDelay=0;
            // Follow visible changes after a human-scale reaction delay. The pilot
            // never changes weather, stage, gift flags or encounter timers.
            void Respond(float elapsed){
                int k=Field("visitor");
                if(k!=lastGuest){lastGuest=k;signals=0;handDelay=.48f;}
                handDelay-=elapsed;
                if(handDelay>0)return;
                bool encore=Field("arrivals")>4;
                int d=Field("companionSide");
                float s=(float)habitat.GetType().GetField("visitClock").GetValue(habitat);
                void Tap(int j,float when){
                    if(s<when || (signals&(1<<j))!=0)return;
                    if((int)Do("CallStar",stars[j])<0)return;
                    calls++;signals|=1<<j;handDelay=.46f;
                }
                if(k==0){
                    int target=(int)Read("trail");
                    if(target>=0){
                        if((int)Do("CallStar",stars[target])>=0)calls++;
                        handDelay=1.67f;
                    }else{
                        float y=.21f+.16f*Mathf.Sin(run*.68f);
                        Do("GuideLight",.32f*Mathf.Sin(run*1.42f),y,true);
                    }
                }else if(k==1){
                    if(encore)Tap(2,2.28f);
                    else Do("GuideLight",d*(.34f-.68f*Mathf.Clamp01((s-2)/9)),.123f,true);
                }else if(k==2){
                    if(encore){
                        Tap(d>0?0:4,1.71f);Tap(d>0?4:0,6.33f);
                    }else Do("GuideLight",Mathf.Repeat(s,4.9f)<1.6f?-.33f:.34f,.074f,true);
                }else if(k==3){
                    if(encore){Tap(0,1.93f);Tap(4,5.6f);Tap(2,9.12f);}
                    else Do("GuideLight",s<2.65f?-.315f:s<4.7f?0f:.324f,.068f,true);
                }else if(k==4){
                    Tap(0,1.48f);Tap(encore?2:4,5.02f);Tap(encore?4:2,8.03f);
                }
            }
            int previous=0,phase=0;
            timer.Start();
            while(run<1420 && game.Trial<6){
                if(realtime){
                    var delay=frame-timer.Elapsed.TotalSeconds;
                    if(delay>.002)System.Threading.Thread.Sleep((int)(delay*1000));
                }
                float time=realtime?(float)timer.Elapsed.TotalSeconds:run+.05f;
                float dt=Minimum(.10f,time-last);last=time;frame=time+1f/30;
                run=time;now+=dt;wait-=dt;report-=dt;stop-=dt;
                var section=game.Step;
                if(section==FirstLight.Chapter.Hub){
                    gap+=dt;
                    Settle();
                    if(Meet()){gap=0;}
                    else if(game.Trial>checkpoint && game.Trial%2==1 && !((stop>0))){
                        int button=keys[23].gameObject.activeInHierarchy?23:10;
                        if(!keys[button].gameObject.activeInHierarchy)throw new Exception("Hidden spar");
                        checkpoint=game.Trial;Key(button);numDuels++;gameStart=run;
                    }else if(adaptive){
                        Respond(dt);
                    }else if(pilot%4==0 || pilot%4==3){
                        if(wait<=0){
                            int offset=random.Next(5);
                            for(int j=0;j<stars.Length;j++){
                                var item=stars[(j+offset)%stars.Length];
                                if(!item.gameObject.activeInHierarchy)continue;
                                if((int)Do("CallStar",item)>=0){calls++;break;}
                            }
                            wait=(pilot==4?11.6f:pilot%4==0?2.35f:3.7f)+.96f*(float)random.NextDouble();
                        }
                    }else{
                        if(wait<=0){
                            wait=6.5f+3*(float)random.NextDouble();
                            stop=1.28f;
                        }
                        if(stop<=0){
                            float x=.32f*Mathf.Sin(run*1.07f);
                            float y=pilot%4==1?.10f+.038f*Mathf.Sin(run*1.74f):.33f+.059f*Mathf.Cos(run*.96f);
                            Do("GuideLight",x,y,true);
                        }
                    }
                }else if(section==FirstLight.Chapter.Result){
                    if(stop<=0 && run-gameStart>4){game.Choose(0,now);stop=1;}
                }else if(section!=FirstLight.Chapter.Fight)throw new Exception("Stuck in "+section);
                game.Seek(now);
                int current=Bites();
                bool grew=game.Trial!=phase;
                if(current>previous || grew){
                    if(current>previous)hits+=current-previous;
                    peak=Mathf.Max(peak,gap);gap=0;
                }
                previous=current;phase=game.Trial;
                if(realtime)view.Render();
                int visit=Field("visitor");
                bool shining=(float)Read("radiance")>0;
                bool burst=shining && !lit;
                if(burst)bursts++;
                lit=shining;
                bool entering=visit!=encounter;encounter=visit;
                int targetIndex=(int)Read("trail");
                bool nextStar=targetIndex>=0 && targetIndex!=lastTarget;
                lastTarget=targetIndex;
                if(report<=0 || grew || entering || burst || nextStar || section!=game.Step){
                    var g=(Genome)Read("friend");
                    log.WriteLine(FormattableString.Invariant($"{run:F2},{phase},{game.Step},{calls},{hits},{g.shell},{g.lift},{g.pulse},{g.memory},{gap:F2},{visit},{Field("rescues")},{g.gifts},{targetIndex},{bursts}"));
                    if(realtime && (grew || entering || burst || nextStar || block<=run || section!=game.Step)){
                        RenderTexture.active=output;photo.ReadPixels(new Rect(0,0,960,600),0,0,false);
                        File.WriteAllBytes($"{folder}/scene-{images++:D3}.jpg",photo.EncodeToJPG(89));
                        block=run+(entering && visit!=0?3:15);
                    }
                    report=5;
                }
            }
            var subject=(Genome)Read("friend");
            var bytes=subject.Pack();
            LifePlan phenotype=new LifePlan(subject);
            File.WriteAllBytes(folder+"/last.pt",bytes);
            Debug.Log($"Journey pilot={pilot} real={realtime} seconds={run:F1} molts={game.Trial} calls={calls} bites={hits} dry={peak:F1} spar={numDuels} armor={subject.shell} wing={subject.lift} pulse={subject.pulse} visits={Field("arrivals")} learned={Field("rescues")} bursts={bursts} bytes={bytes.Length} echoes={notes} form={phenotype.frame} head={phenotype.mask} crown={phenotype.crest} tone={ColorUtility.ToHtmlStringRGB(phenotype.body)}");
            if(bond && notes!=6)throw new Exception("Expected one learned beat per stage, got "+notes);
            if(bytes.Length>2048 || (game.Trial!=6 || numDuels!=3 || Field("arrivals")<3) && !Array.Exists(Environment.GetCommandLineArgs(),arg=>arg=="-survey"))throw new Exception("Journey unfinished");
            if(portraits){
                game.transform.Find("TideDesk").gameObject.SetActive(false);
                // Let the last molt settle and turn with the same guide as a finger.
                for(int j=0;j<60;j++){now+=.05f;game.Seek(now);}
                for(int frameId=0;frameId<288;frameId++){
                    float spin=Mathf.SmoothStep(0,1,Mathf.Clamp01((frameId-42)/198f));
                    float angle=spin<.5f?spin*2:spin*2-2;
                    Do("GuideLight",Mathf.Sign(angle)*(.032f+.327f*Mathf.Abs(angle)),.19f,true);
                    now+=1f/24;game.Seek(now);
                    view.Render();RenderTexture.active=output;
                    photo.ReadPixels(new Rect(0,0,960,600),0,0,false);
                    File.WriteAllBytes($"{folder}/turn-{frameId:D3}.jpg",photo.EncodeToJPG(94));
                }
                if(!System.Linq.Enumerable.SequenceEqual(bytes,subject.Pack()))
                    throw new InvalidOperationException("Turn changed creature");
            }
        }finally{
            if(realtime || portraits){view.targetTexture=null;RenderTexture.active=before;RenderTexture.ReleaseTemporary(output);Object.DestroyImmediate(photo);}
            Object.DestroyImmediate(sky);EditorSceneManager.OpenScene(path);
        }
    }
}
