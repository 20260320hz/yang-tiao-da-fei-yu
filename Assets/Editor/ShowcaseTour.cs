using System;
using System.IO;
using System.Reflection;
using UnityEditor.SceneManagement;
using UnityEngine;
using Luma;
using Object=UnityEngine.Object;
using V=UnityEngine.Vector3;
using Clock=System.Diagnostics.Stopwatch;

// Run player routes from an untouched egg. No genome injection or device state.
// Fast for CI, -liveTour renders continuously and measures actual wall time.
public static class ShowcaseTour {
    const BindingFlags flags=BindingFlags.Instance|BindingFlags.NonPublic;
    const string path="Assets/Scenes/FirstLight.unity",root="Logs/Showcase/";
    static void Need(bool test,string why){if(!test)throw new InvalidOperationException("Tour "+why);}
    public static void Regression(){
        JournalReview.Suite();RangeReview.Run();Run();
        if(Array.IndexOf(Environment.GetCommandLineArgs(),"-tradeCheck")>=0)TradeLab.Run();
        Debug.Log("RangeTest Showcase regression PASS");
    }
    public static void Run(){
        Need(Application.isBatchMode,"batch only");
        string[] args=Environment.GetCommandLineArgs();
        int Number(string arg,int d){
            int i=Array.IndexOf(args,arg);
            return i<0?d:int.Parse(args[i+1]);
        }
        int seed=Number("-tourSeed",0),count=Number("-routes",3);
        bool live=Array.IndexOf(args,"-liveTour")>=0;
        Directory.CreateDirectory(root);
        using var log=new StreamWriter(root+(live?"live":"ci")+seed+".csv",false){AutoFlush=true};
        log.WriteLine("route,age,combo,anomaly,frame,bout,arena,won,tie,played,relics,tickets,bytes,hits,frames,seconds");
        for(int j=seed;j<seed+count;j++)Route(j,live,log);
        Debug.Log($"RangeTest Tour PASS routes={count} real={live}");
    }
    static void Route(int j,bool live,StreamWriter log){
        EditorSceneManager.OpenScene(path);
        var c=Object.FindFirstObjectByType<FirstLight>();c.preview=true;c.Bind();c.SeedPreview(29131+j*317);
        var type=c.GetType();
        object Read(string k)=>type.GetField(k,flags).GetValue(c);
        object Act(string k,params object[] a)=>type.GetMethod(k,flags).Invoke(c,a);
        var dome=c.transform.Find("Horizon").GetComponent<MeshRenderer>();
        var sky=Object.Instantiate(dome.sharedMaterial);dome.sharedMaterial=sky;type.GetField("sky",flags).SetValue(c,sky);
        var cam=Camera.main;
        var eyes=cam.transform.position;
        var rt=RenderTexture.GetTemporary(960,600,24);
        var old=RenderTexture.active;cam.targetTexture=rt;
        var tex=new Texture2D(960,600,TextureFormat.RGB24,false);
        var clock=Clock.StartNew();
        double last=0;
        float time=15.2f;
        int frames=0,hits=0;
        var keys=(Transform[])Read("keys");
        Genome Pet()=>(Genome)Read("friend");
        bool Key(int k)=>keys[k].gameObject.activeInHierarchy;
        string DNA()=>Convert.ToBase64String(Pet().Pack());
        void Shot(string name){
            cam.Render();RenderTexture.active=rt;
            tex.ReadPixels(new Rect(0,0,960,600),0,0,false);
            File.WriteAllBytes($"{root}r{j}-{name}.jpg",tex.EncodeToJPG(87));
        }
        float Tick(){
            double wall=clock.Elapsed.TotalSeconds;
            float dt=live?Mathf.Clamp((float)(wall-last),.0001f,.08f):1f/24;
            last=wall;
            string menu=Read("menu").ToString();
            if(menu=="Play")time+=dt;
            else if(menu=="Replay")Act("DrawReplay",dt);
            c.Seek(time);frames++;
            if(live)cam.Render();
            Need(cam.transform.position==eyes,"viewer moved");
            return dt;
        }
        void Watch(float seconds){
            while(seconds>0)seconds-=Tick();
        }
        void Aim(Transform t,int id){
            Physics.SyncTransforms();
            for(int eye=-1;eye<=1;eye++){
                var start=eyes+V.right*(eye*.032f);
                bool caught=Physics.Raycast(start,t.position-start,out var hit,7);
                Need(caught && hit.transform.IsChildOf(t),$"r{j} {c.Step} {t.name} eye {eye} blocked by {(caught?hit.transform.name:"miss")}");
                int pick=(int)Act(id>=1024?"WorldTarget":"Pick",hit.transform);
                Need(pick==id,"selection "+t.name+" = "+pick);hits++;
            }
        }
        void Click(int k,float wait=.65f){
            Need(Key(k),$"r{j} unavailable key {k}, {c.Step} / {Read("menu")} age {c.Trial}");
            var pad=keys[k];
            Aim(pad,10+k);
            Need((int)Act("Contact",pad.position,.014f)==10+k,"contact "+k);
            Act("Key",k,time);Watch(wait);
        }
        void Choose(int n){
            Aim(((Transform[])Read("options"))[n],n);
            c.Choose(n,time);Watch(.8f);
        }
        try{
            c.Seek(time);c.Choose(0,time);Watch(2.24f);Choose(1);
            int count=j%3;
            for(int bite=0;bite<count;bite++){
                if((j+bite)%2==1)Click(24+(int)Read("biome"));
                Click(48,1.25f);
                if(bite==0){Click(1);Click(3);}
                Shot("tray"+bite);
                int food=(j/3+bite*2)%6;
                for(int n=0;n<6;n++)Aim(c.transform.Find("Wilds/Pantry/Snack"+n),1300+n);
                Act("ReleaseWorld",1300+food);
                Watch(2.76f);Shot("meal"+bite);
                Need(Pet().Age==bite+1,"wrong food age");
            }
            Click(30,1.9f);
            var g=Pet();Need(g.Age==count,"unexpected stage");
            Click(41);Click(49);
            int combo=j/3%3;
            void Buy(int n){
                for(int m=0;m<6 && (int)Read("stock")!=n;m++)Click(52);
                Click(50);
            }
            Buy(new[]{0,2,3}[combo]);Buy(new[]{1,5,4}[combo]);
            Need(g.Combo==combo+1 && g.life.tickets==0,"combination");
            Shot("market");Click(45);Click(43,2);
            Need(g.anomaly>0,"no mutation");
            Shot("body");var code=DNA();
            Click(35,1.7f);Click(56,1);Shot("mini");Click(54,1);
            Act("Toss");Watch(2.7f);Click(53,2.4f);Shot("big");
            Click(54,2.3f);Click(38,2);Click(0,1);
            Need(DNA()==code,"display changed DNA");
            for(int bout=0;bout<4;bout++){
                Click(11,1.4f);
                for(int swap=0;swap<(j+bout)%4;swap++)Choose(1);
                Choose(0);
                var duel=(TideDuel)Read("duel");
                Need(duel.climate==(1+bout)%4,"weather");
                if(bout==0){Click(1);Click(6);Click(7);Click(3);}
                float t=0;bool saved=false;
                while(c.Step==FirstLight.Chapter.Fight && t<51){
                    t+=Tick();
                    if(!saved && t>=3.05f){Shot("duel"+bout);saved=true;}
                }
                Watch(1);
                Need(c.Step==FirstLight.Chapter.Result && g.life.played==bout+1,"not settled");
                var before=DNA();
                Click(55,2.1f);Shot("flip"+bout);Watch(2.9f);
                Click(13,1.8f);Click(15,1.3f);Click(14);
                Need(g.life.played==bout+1 && before==DNA() && g.life.tickets==bout+1,"duplicate reward");
                if(Key(42)){
                    int earned=Chronicle.Prize((Genome)Read("enemy"));
                    Click(42);Click(46,1.66f);
                    Need(g.primary==earned && g.HasRelic(earned),"fusion");
                }else{
                    Click(47);Shot("report"+bout);Click(45);Click(0,1.5f);
                }
                Need(c.Step==FirstLight.Chapter.Hub,"no garden");
                var b=g.Pack();
                Need(b.Length<=2048 && Genome.TryRead(b,out var clone) && Convert.ToBase64String(clone.Pack())==DNA(),"snapshot");
                log.WriteLine(FormattableString.Invariant($"{j},{g.Age},{g.Combo},{g.anomaly},{new LifePlan(g).frame},{bout},{duel.climate},{duel.Victory},{duel.Draw},{g.life.played},{g.RelicCount},{g.life.tickets},{b.Length},{hits},{frames},{clock.Elapsed.TotalSeconds:F2}"));
                if(bout==1){Click(41);Click(44);Click(41);Click(43,1.5f);}
                if(g.primary!=0){
                    string original=DNA();
                    Click(41);Click(57);Click(60,1.61f);Shot("wear"+bout);
                    if(g.RelicCount>1){Click(58);Shot("try"+bout);}
                    Click(45);Need(original==DNA(),"preview mutated DNA");
                    if(g.RelicCount>1){
                        byte current=g.primary;
                        Click(57);Click(58);Click(59,1.34f);
                        Need(current!=g.primary && g.HasRelic(g.primary) && !Key(59),"wear failed");
                    }else Click(45);
                }
                Shot("back"+bout);
            }
            Click(0);Click(3);
            Debug.Log($"RangeTest Tour {j} bouts={g.life.played} eyes={hits} frames={frames} seconds={clock.Elapsed.TotalSeconds:F1}");
        }finally{
            cam.targetTexture=null;RenderTexture.active=old;RenderTexture.ReleaseTemporary(rt);
            Object.DestroyImmediate(tex);Object.DestroyImmediate(sky);
            EditorSceneManager.OpenScene(path);
        }
    }
}
