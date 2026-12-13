using UnityEngine;
using UnityEditor.SceneManagement;
using System;
using System.IO;
using System.Reflection;
using Luma;
using Object=UnityEngine.Object;

public static class VerifyVisitors {
    const BindingFlags Flags=BindingFlags.Instance|BindingFlags.NonPublic;
    static void Assert(bool ok,string message){if(!ok)throw new InvalidOperationException(message);}
    public static void Suite(){Run();GardenReview.Run();}
    public static void Bake(){
        ReefMaker.AddOrgans();Run();
    }
    public static void Run(){
        if(!Application.isBatchMode)throw new Exception("Batch only");
        string path="Assets/Scenes/FirstLight.unity";
        EditorSceneManager.OpenScene(path);
        var game=Object.FindFirstObjectByType<FirstLight>();game.preview=true;game.Bind();game.SeedPreview(462);
        var type=game.GetType();
        object Get(string key)=>type.GetField(key,Flags).GetValue(game);
        object Do(string key,params object[] args)=>type.GetMethod(key,Flags).Invoke(game,args);
        var dome=game.transform.Find("Horizon").GetComponent<MeshRenderer>();
        var sky=Object.Instantiate(dome.sharedMaterial);dome.sharedMaterial=sky;type.GetField("sky",Flags).SetValue(game,sky);
        var cam=Camera.main;
        var before=RenderTexture.active;
        var rt=RenderTexture.GetTemporary(1280,800,24,RenderTextureFormat.ARGB32,RenderTextureReadWrite.Default,2);
        cam.targetTexture=rt;
        var tex=new Texture2D(1280,800,TextureFormat.RGB24,false);
        float t=15.1f;
        void Step(float dt=.04f){t+=dt;game.Seek(t);}
        void Shoot(string name){
            cam.Render();RenderTexture.active=rt;tex.ReadPixels(new Rect(0,0,1280,800),0,0,false);
            File.WriteAllBytes("Logs/GuestPlay-"+name+".jpg",tex.EncodeToJPG(93));
        }
        object H(string name){
            var habitat=Get("habitat");
            return habitat.GetType().GetField(name).GetValue(habitat);
        }
        try{
            game.Seek(t);game.Choose(0,t);Step(2);game.Choose(1,t);Step(.7f);
            for(int f=0;f<750 && game.Trial<1;f++){
                Do("GuideLight",.35f*Mathf.Sin(f*.052f),.09f,true);Step();
            }
            Assert(game.Trial==1,"Need lab");
            var snapshot=(string)Do("CheckpointJson",game.Step);
            foreach(bool encore in new[]{false,true})for(int k=1;k<=4;k++){
                string name=(encore?"again":"")+k;
                Do("ResumeCheckpoint",snapshot,t);Step();
                var environment=Get("habitat");
                if(encore)environment.GetType().GetField("arrivals").SetValue(environment,4);
                Do("BeginVisit",k);
                float direction=(int)H("companionSide");
                for(int f=0;f<375 && (int)H("visitor")>0;f++){
                    float s=(float)H("visitClock");
                    if(encore){
                        Transform Star(int j)=>game.transform.Find("Garden/Fruit"+j);
                        if(k==1 && (f==62 || f==220))Do("CallStar",Star(2));
                        if(k==2 && (f==42 || f==160))Do("CallStar",Star((direction>0)==(f==42)?0:4));
                        if(k==3 && (f==57 || f==147 || f==235))Do("CallStar",Star(f==57?0:f==147?4:2));
                        if(k==4 && (f==57 || f==135))Do("CallStar",Star(f==57?0:2));
                    }else{
                    if(k==1)Do("GuideLight",direction*(.34f-.68f*Mathf.Clamp01((s-2)/9)),.123f,true);
                    if(k==2)Do("GuideLight",Mathf.Repeat(s,4.9f)<1.5f?-.33f:.34f,.074f,true);
                    if(k==3)Do("GuideLight",s<2.65f?-.315f:s<4.7f?0f:.324f,.068f,true);
                    if(k==4 && (f==36 || f==118 || f==202)){
                        var item=game.transform.Find("Garden/Fruit"+(f==36?0:f==118?4:2));
                        Do("CallStar",item);
                    }
                    }
                    Step();
                    if(f==18 || f==66)Shoot(name+"-"+f);
                    if(f==45){
                        var old=H("visitClock");Do("Key",1,t);Step(10);
                        Assert(old.Equals(H("visitClock")),"Pause ran event");
                        t-=10;Do("Key",3,t);Step();
                        var mid=(string)Do("CheckpointJson",game.Step);
                        Do("ResumeCheckpoint",mid,t);Step();
                        Assert((int)H("visitor")==k,"Lost visit on restore");
                    }
                }
                Step();Shoot(name+"-end");
                for(int end=0;end<29;end++)Step();
                Shoot(name+"-leave");
                var g=(Genome)Get("friend");
                Debug.Log($"VisitorCheck kind={name} wins={H("rescues")} place={game.Step} gifts={g.gifts} bytes={g.Pack().Length}");
                Assert((int)H("rescues")==1 && (g.gifts & new[]{0,1,2,8,16}[k])!=0,"No reward "+name);
            }
            Do("ResumeCheckpoint",snapshot,t);Step();
            var env=Get("habitat");
            env.GetType().GetField("weather").SetValue(env,3);
            env.GetType().GetField("nextVisit").SetValue(env,45f);
            void Catch(int id){
                var item=game.transform.Find("Garden/Fruit"+id);
                Assert((int)Do("CallStar",item)==id,"No star to call");
                int bites=(int)H("bites");
                for(int f=0;f<87 && (int)H("bites")==bites;f++)Step();
                Assert((int)H("bites")>bites,"Manual chase failed");
            }
            Do("ThreadStar",0,false);
            Assert((int)Get("trail")==-1,"Imitation started shortcut");
            Catch(0);Step();Shoot("trail");
            int second=(int)Get("trail");
            Assert(second>0,"No first link");
            Do("Key",1,t);Step(9);t-=9;Do("Key",3,t);Step();
            Assert((int)Get("trail")==second,"Pause lost trail");
            Catch(second);int third=(int)Get("trail");
            Assert(third>0 && third!=second,"No second link");
            float beforeBurst=(float)H("work");
            Catch(third);
            Assert((bool)H("surge") && (float)H("work")>=beforeBurst+5,"No growth bonus");
            for(int n=0;n<18;n++)Step();
            Shoot("crown");
            Do("ThreadStar",1,true);
            Assert((int)Get("trail")==-1,"Unlimited growth bonus");
            Debug.Log("VisitorCheck star trail PASS");
            Do("ResumeCheckpoint",snapshot,t);Step();Do("BeginVisit",1);
            for(int f=0;f<360;f++)Step();
            Assert((int)H("visitor")==0 && (int)H("rescues")==0,"Idle claimed reward");
            Do("Key",10,t);Step(.5f);
            Assert(!game.transform.Find("Garden/Visitors").gameObject.activeInHierarchy,"Encounter leaked into arena");
            Do("Key",0,t);Do("Key",9,t);Step();
            Debug.Log("VisitorCheck PASS");
        }finally{
            cam.targetTexture=null;RenderTexture.active=before;RenderTexture.ReleaseTemporary(rt);
            Object.DestroyImmediate(tex);Object.DestroyImmediate(sky);EditorSceneManager.OpenScene(path);
        }
    }
}
