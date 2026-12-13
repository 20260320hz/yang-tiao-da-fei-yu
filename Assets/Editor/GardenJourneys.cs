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
        int index=Array.IndexOf(args,"-pilot");
        int first=index<0?0:int.Parse(args[index+1]);
        int count=realtime || index>=0?1:5;
        for(int i=first;i<first+count;i++)TryGarden(i,realtime);
    }
    static void TryGarden(int pilot,bool realtime){
        string path="Assets/Scenes/FirstLight.unity";
        EditorSceneManager.OpenScene(path);
        var game=Object.FindFirstObjectByType<FirstLight>();game.preview=true;game.Bind();
        var type=game.GetType();game.SeedPreview(732+pilot);
        var random=new System.Random(384+pilot);
        object Read(string key)=>type.GetField(key,Flags).GetValue(game);
        object Do(string key,params object[] args)=>type.GetMethod(key,Flags).Invoke(game,args);
        var dome=game.transform.Find("Horizon").GetComponent<MeshRenderer>();
        var sky=Object.Instantiate(dome.sharedMaterial);dome.sharedMaterial=sky;type.GetField("sky",Flags).SetValue(game,sky);
        var view=Camera.main;
        RenderTexture output=null;Texture2D photo=null;
        var before=RenderTexture.active;
        if(realtime){
            output=RenderTexture.GetTemporary(960,600,24,RenderTextureFormat.ARGB32,RenderTextureReadWrite.Default,2);
            photo=new Texture2D(960,600,TextureFormat.RGB24,false);
            view.targetTexture=output;
        }
        string folder="Logs/Journey"+pilot;
        Directory.CreateDirectory(folder);
        using var log=new StreamWriter(folder+"/trace.csv",false);
        log.AutoFlush=true;
        log.WriteLine("elapsed,stage,place,calls,bites,armor,wing,pulse,memory,secondsIdle,event,completed,gifts");
        float now=15.2f;
        void Key(int code)=>Do("Key",code,now);
        var stars=(Transform[])Read("fruit");
        int calls=0,hits=0,numDuels=0,checkpoint=0,images=0;
        float wait=0,run=0,stop=0,gap=0,peak=0,report=0,block=0,gameStart=0;
        float frame=0,last=0;
        var timer=new Clock();
        try{
            game.Seek(now);game.Choose(0,now);now+=2;game.Seek(now);game.Choose(1,now);now+=.8f;game.Seek(now);
            object habitat=Read("habitat");
            FieldInfo bites=habitat.GetType().GetField("bites");
            int Bites()=>(int)bites.GetValue(habitat);
            int Field(string name)=>(int)habitat.GetType().GetField(name).GetValue(habitat);
            int encounter=0;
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
                    if(game.Trial>checkpoint && game.Trial%2==1 && !((stop>0))){
                        checkpoint=game.Trial;Key(10);numDuels++;gameStart=run;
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
                bool entering=visit!=encounter;encounter=visit;
                if(report<=0 || grew || entering || section!=game.Step){
                    var g=(Genome)Read("friend");
                    log.WriteLine(FormattableString.Invariant($"{run:F2},{phase},{game.Step},{calls},{hits},{g.shell},{g.lift},{g.pulse},{g.memory},{gap:F2},{visit},{Field("rescues")},{g.gifts}"));
                    if(realtime && (grew || entering || block<=run || section!=game.Step)){
                        RenderTexture.active=output;photo.ReadPixels(new Rect(0,0,960,600),0,0,false);
                        File.WriteAllBytes($"{folder}/scene-{images++:D3}.jpg",photo.EncodeToJPG(89));
                        block=run+(entering && visit!=0?3:15);
                    }
                    report=5;
                }
            }
            var subject=(Genome)Read("friend");
            var bytes=subject.Pack();
            Debug.Log($"Journey pilot={pilot} real={realtime} seconds={run:F1} molts={game.Trial} calls={calls} bites={hits} dry={peak:F1} spar={numDuels} armor={subject.shell} wing={subject.lift} pulse={subject.pulse} visits={Field("arrivals")} learned={Field("rescues")} bytes={bytes.Length}");
            if(bytes.Length>2048 || (game.Trial!=6 || numDuels!=3 || Field("arrivals")<6) && !Array.Exists(Environment.GetCommandLineArgs(),arg=>arg=="-survey"))throw new Exception("Journey unfinished");
        }finally{
            if(realtime){view.targetTexture=null;RenderTexture.active=before;RenderTexture.ReleaseTemporary(output);Object.DestroyImmediate(photo);}
            Object.DestroyImmediate(sky);EditorSceneManager.OpenScene(path);
        }
    }
}
