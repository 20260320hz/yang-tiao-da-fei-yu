using System;
using System.IO;
using System.Reflection;
using UnityEditor.SceneManagement;
using UnityEngine;
using Luma;
using Object=UnityEngine.Object;
using V=UnityEngine.Vector3;
using Watch=System.Diagnostics.Stopwatch;

// PhysX contact and remote selection share the live controller. The fixture chooses a
// family, never a point, a ball velocity or a winner. No hardware recordings are read.
public static class SunReview {
    const BindingFlags Flags=BindingFlags.Instance|BindingFlags.NonPublic;
    const string root="Logs/Solar/";
    const string scene="Assets/Scenes/FirstLight.unity";
    static void Check(bool ok,string why){if(!ok)throw new InvalidOperationException(why);}
    public static void Remake(){ReefMaker.BakePlaymates();Run();}
    public static void Run(){
        Check(Application.isBatchMode,"Batch only");
        var args=Environment.GetCommandLineArgs();
        bool movie=Array.IndexOf(args,"-playBall")>=0;
        bool realtime=Array.IndexOf(args,"-sunSoak")>=0;
        int runs=1;
        if(realtime)runs=3;
        Directory.CreateDirectory(root);
        using var table=new StreamWriter(root+(realtime?"catch.csv":"catch-fast.csv"),false);
        table.WriteLine("habitat,participant,returns,contacts,presses,waiting,companions,seconds,ticks,closest");
        for(int lap=0;lap<runs;lap++){
            for(int i=0;i<11;i++){
                Try(lap,(i+lap)%3,i,realtime,movie && i==3,table);
                table.Flush();
            }
        }
        Debug.Log($"RangeTest Catch PASS rounds={runs*11} returns={runs*99} real={realtime}");
    }
    static void Try(int lap,int biome,int form,bool live,bool film,StreamWriter table){
        EditorSceneManager.OpenScene(scene);
        var c=Object.FindFirstObjectByType<FirstLight>();
        c.preview=true;c.Bind();c.SeedPreview(2273+form);
        var type=c.GetType();
        object Read(string k)=>type.GetField(k,Flags).GetValue(c);
        void Set(string k,object v)=>type.GetField(k,Flags).SetValue(c,v);
        object Do(string k,params object[] a)=>type.GetMethod(k,Flags).Invoke(c,a);
        var dome=c.transform.Find("Horizon").GetComponent<MeshRenderer>();
        var sky=Object.Instantiate(dome.sharedMaterial);dome.sharedMaterial=sky;Set("sky",sky);
        var cam=Camera.main;V eyes=cam.transform.position;
        int w=live?864:1280,h=live?540:800;
        var rt=RenderTexture.GetTemporary(w,h,24,RenderTextureFormat.ARGB32,RenderTextureReadWrite.Default,live?1:2);
        var old=RenderTexture.active;cam.targetTexture=rt;
        var tex=new Texture2D(w,h,TextureFormat.RGB24,false);
        float now=15.2f,elapsed=0,near=100,idle=0;
        int taps=0,catches=0,frames=0,video=0;
        bool rolling=false;
        Transform Find(string path)=>c.transform.Find(path);
        bool On(string path)=>Find(path).gameObject.activeInHierarchy;
        var ball=Find("Wilds/PocketSun");
        void Shot(string name){
            cam.Render();RenderTexture.active=rt;
            tex.ReadPixels(new Rect(0,0,w,h),0,0,false);
            File.WriteAllBytes(root+name+".jpg",tex.EncodeToJPG(92));
        }
        void Tick(float dt=1f/24){
            now+=dt;c.Seek(now);
            if(!rolling)return;
            if(live)cam.Render();
            if(film)Shot($"sun-{video++:D4}");
            Check(eyes==cam.transform.position,"Head moved");
            if(!ball.gameObject.activeInHierarchy)return;
            var p=ball.localPosition;
            near=Mathf.Min(near,p.z);
            Check(p.z>.37f && p.z<3.5f && Mathf.Abs(p.x)<1.1f && float.IsFinite(p.y) && p.y>.31f && p.y<2.55f,"Bad trajectory "+p);
        }
        void Click(int n){
            var b=Find("TideDesk/Key"+n);
            Check(b.gameObject.activeInHierarchy && (int)Do("Pick",b)==n+10 && (int)Do("Contact",b.position,0f)==n+10,"Key "+n+" missing");
            Do("Key",n,now);Tick();
        }
        void Press(){
            Physics.SyncTransforms();
            var ray=new Ray(eyes,ball.position-eyes);
            Check(Physics.Raycast(ray,out var hit,6) && hit.transform==ball,"Sun behind "+(hit.transform?hit.transform.name:"nothing"));
            int id=(int)Do("WorldTarget",ball);
            Check(id>1024 && (int)Do("ReleaseWorld",id)==-2,"No tap");
        }
        try{
            c.Seek(now);c.Choose(0,now);Tick(2);c.Choose(1,now);Tick(.58f);
            if(form>0){
                Click(30);
                var g=LifeReview.Exemplar((form-1)%9,lap);
                if(form==10)g.keepsake=7;
                Set("friend",g);Set("pupil",null);Set("challenge",6);Tick();
            }
            for(int i=0;i<biome;i++)Click(24+i);
            if(form==0){
                Check((bool)Do("Greet",Find("Wilds/Nuzzle")),"No greeting");
                for(int f=0;f<29;f++)Tick();
            }
            var habitat=Read("habitat");
            float Clock()=>(float)habitat.GetType().GetField("time").GetValue(habitat);
            string Signature()=>Convert.ToBase64String(((Genome)Read("friend")).Pack());
            float growth=Clock();
            string dna=Signature();
            int Count()=>(int)Read("returns");
            Click(37);rolling=true;
            Check(!On("Wilds/Nuzzle") && !On("Garden/Fruit2"),"Targets leaked");
            var pace=Watch.StartNew();
            double previous=0;
            int accepted=-1,latest=0;
            bool paused=false,seen=false,close=false;
            var rng=new System.Random(241+form+lap);
            while(elapsed<70){
                string state=Read("leg").ToString();
                int count=Count();
                if(count>latest){
                    Check(count==latest+1,"Duplicate point");
                    latest=count;
                    if(count==1 || count==3 || count==9)Shot("return"+form+"-"+count);
                }
                if(count==9 && (float)Read("starAge")>1.27f)break;
                if(count==3 && !seen && state=="Dance" && (float)Read("starAge")>1.02f){
                    Check(On("Wilds/Circus"),"No celebration");Shot("celebrate"+form);seen=true;
                }
                if(count==1 && !paused && state=="Serve"){
                    Click(1);V p=ball.position;
                    Check(!On("Wilds/PocketSun") && !On("Wilds/FireTrail") && !(bool)Do("Redirect",ball),"Pause leakage");
                    Tick(1.3f);now-=1.3f;Check(ball.position==p,"Clock advanced");
                    Click(3);paused=true;
                }
                if(state=="Wait"){
                    if(!close){Shot("wait"+form);close=true;}
                }
                int route=(count+lap)%3;
                bool hand=false,left=(count+form)%2==0;
                if(accepted!=count){
                    if(route==0 && state=="Wait" && (float)Read("starAge")>(live?1.2f:.23f)){
                        Press();accepted=count;taps++;
                    }else if(route==1 && (state=="Wait" || state=="Serve" && ball.localPosition.z<.968f)){
                        hand=true;
                    }else if(route==2 && state=="Wait" && (float)Read("starAge")>(live?.97f:.11f)){
                        hand=true;
                    }
                }
                var tip=c.transform.InverseTransformPoint(ball.position)+new V(.05f,0,-.043f);
                Do("HandBall",hand && left,tip,hand && !left,tip);
                if(hand && Read("leg").ToString()=="Return")throw new Exception("Hand changed before PhysX step");
                double stamp=pace.Elapsed.TotalSeconds;
                float dt=live?Mathf.Clamp((float)(stamp-previous),.0001f,.10f):
                    film?1f/24:form%2==0?1f/90:(float)(.01+rng.NextDouble()*.085);
                previous=stamp;
                Tick(dt);if(state=="Wait")idle+=dt;elapsed+=dt;frames++;
                if(hand && Read("leg").ToString()=="Return"){accepted=count;catches++;}
                if(state=="Wait" && (float)Read("starAge")>4)throw new Exception("No return "+form+" volley="+count);
            }
            Check(Count()==9 && (int)Read("suns")==3 && taps==3 && catches==6,"Rally "+form+" count="+Count()+" taps="+taps+" hand="+catches);
            Click(form%2==1?36:0);
            for(int f=0;f<9;f++)Tick();
            Check(!On("Wilds/PocketSun") && On("Wilds/ThirdWheel/Sun2") && Read("gameBall")==null,"Reward or cleanup");
            Check(Signature()==dna && (form==0?Clock()>growth && Clock()-growth<1:Clock()==growth),"Changed DNA or failed to resume");
            Shot("escort"+form);
            table.WriteLine(FormattableString.Invariant($"{biome},{form},{Count()},{catches},{taps},{idle:F2},{Read("suns")},{elapsed:F2},{frames},{near:F3}"));
            Debug.Log($"Catch run={form} biome={biome} elapsed={elapsed:F1} nearest={near:F2} hand={catches} remote={taps} frame={video}");
        }finally{
            if(Read("gameBall")!=null)Do("EndBall");
            cam.targetTexture=null;RenderTexture.active=old;RenderTexture.ReleaseTemporary(rt);
            Object.DestroyImmediate(tex);Object.DestroyImmediate(sky);
            EditorSceneManager.OpenScene(scene);
        }
    }
}
