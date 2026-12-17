using System;
using System.IO;
using System.Reflection;
using UnityEditor.SceneManagement;
using UnityEngine;
using Luma;
using Object=UnityEngine.Object;
using V=UnityEngine.Vector3;

public static class ArrivalReview {
    const BindingFlags Flags=BindingFlags.Instance|BindingFlags.NonPublic;
    const string Dir="Logs/Arrival/";
    static void Need(bool ok,string why){if(!ok)throw new InvalidOperationException("ArrivalTest "+why);}
    public static void ReachSuite(){
        ReefMaker.AddFirstSteps();
        SystemHandReview.Run();
        SkyReview.Run();
        Run();
        PokeReview.Run();
        DeskPoseReview.Run();
        FryGripChecks.Run();
        GreetingReview.Run();
        FryQuestReview.Run();
        Debug.Log("ReachSuite PASS");
    }
    public static void TrialSuite(){
        SystemHandReview.Run();
        ReefMaker.AddFirstSteps();
        Run();
        FryGripChecks.Run();
        PokeReview.Run();
        DeskPoseReview.Run();
        GuideSchoolReview.Run();
        FirstBiteReview.Run();
        FrySneezeReview.Run();
        FryFaceReview.Check();
        BattleViewReview.Run();
        CombatPoseReview.Run();
        FryQuestReview.Run();
        ShowcaseTour.Regression();
    }
    public static void FishSuite(){ReefMaker.AddFryStage();Suite();}
    public static void FishAndCheck(){
        ReefMaker.AddFryStage();Run();
    }
    public static void BakeAndCheck(){ReefMaker.AddFirstSteps();Run();}
    public static void Suite(){
        Run();
        ShowcaseTour.Regression();
    }
    public static void Run(){
        Directory.CreateDirectory(Dir);
        UnityEngine.InputSystem.EnhancedTouch.EnhancedTouchSupport.Enable();
        try{for(int i=0;i<6;i++)Play(i);}
        finally{UnityEngine.InputSystem.EnhancedTouch.EnhancedTouchSupport.Disable();}
        Debug.Log("ArrivalTest PASS tracking, hand coaching, cancel, pause, 6 recipes, swipe/push/grip, animal rescue, sparring");
    }
    static void Play(int i){
        EditorSceneManager.OpenScene("Assets/Scenes/FirstLight.unity");
        int previews=EditorSceneManager.previewSceneCount;
        var c=Object.FindFirstObjectByType<FirstLight>();
        c.preview=true;c.Bind();c.SeedPreview(14476+i*31);
        var type=typeof(FirstLight);
        object Get(string field)=>type.GetField(field,Flags).GetValue(c);
        object Act(string name,params object[] args)=>type.GetMethod(name,Flags).Invoke(c,args);
        bool Active(string name)=>c.transform.Find(name).gameObject.activeInHierarchy;
        bool Key(int id)=>Active("TideDesk/Key"+id);
        int Slot()=>(int)type.GetProperty("OrchardSlot",Flags).GetValue(c);
        var cam=Camera.main;
        var rt=RenderTexture.GetTemporary(960,640,24,RenderTextureFormat.ARGB32,RenderTextureReadWrite.Default,2);
        var old=RenderTexture.active;cam.targetTexture=rt;
        var tex=new Texture2D(960,640,TextureFormat.RGB24,false);
        var dome=c.transform.Find("Horizon").GetComponent<MeshRenderer>();
        var mat=Object.Instantiate(dome.sharedMaterial);dome.sharedMaterial=mat;
        type.GetField("sky",Flags).SetValue(c,mat);
        float time=0;
        void Frame(float t){
            time=t;c.Seek(t);Act("GuideFrame",t);
        }
        void Tick(int n){for(int k=0;k<n;k++)Frame(time+1/30f);}
        void Snap(string file){
            if(i!=0)return;
            cam.Render();RenderTexture.active=rt;
            tex.ReadPixels(new Rect(0,0,960,640),0,0,false);
            File.WriteAllBytes(Dir+file+".jpg",tex.EncodeToJPG(94));
        }
        void KeyPress(int key){Need(Key(key),"button "+key);Act("Key",key,time);Tick(2);}
        try{
            if(i==0){
                var relative=new Pose(new V(.12f,0,-.37f),Quaternion.Euler(0,-70,0));
                Act("PlaceStage",relative);
                Need(Mathf.Abs(c.transform.position.y+(float)Get("eyeY"))<.001f,"relative tracking origin");
            }
            var p=new Pose(new V(-.32f,i%2==0?1.12f:1.79f,.54f),Quaternion.Euler(8,59*i+21,0));
            for(int n=0;n<6;n++)Need(!(bool)Act("OpeningReady",Pose.identity,.03f),"identity");
            bool ready=false;
            for(int n=0;n<10;n++)ready|=(bool)Act("OpeningReady",p,.03f);
            Need(ready,"no tracking");Act("BeginArrival");
            cam.transform.SetPositionAndRotation(p.position,p.rotation);
            foreach(float t in new[]{1.63f,3.15f,3.68f,4.08f,4.8f,5.55f,6.28f}){
                Frame(t);
                Need(!Active("Aster") && !Active("Keeper"),"old cinematic actor "+t);
                if(t<3.4f || t>4.7f)Need(Active("Fry/Head"),"no fish "+t);
                if(t==3.68f)Need(Active("FirstSplash/Whack"),"no tail slap");
                Snap("Shot"+Mathf.RoundToInt(100*t));
            }
            var egg=c.transform.Find("Seed");
            var fluke=egg.Find("PeekTail");
            Need(fluke && !fluke.GetComponent<Collider>(),"tail must not intercept touch");
            var shape=fluke.GetComponent<MeshFilter>().sharedMesh;
            Need(shape==c.transform.Find("Fry/Tail").GetComponent<MeshFilter>().sharedMesh,"different tail");
            V TailAt(float t){
                Frame(t);
                Need(fluke.gameObject.activeInHierarchy,"tail hidden "+t);
                float inner=10,outer=0;
                foreach(var v in shape.vertices){
                    float radius=egg.InverseTransformPoint(fluke.TransformPoint(v)).magnitude;
                    inner=Mathf.Min(inner,radius);outer=Mathf.Max(outer,radius);
                }
                // The pearl spans .181 to .202 in egg space. Require real
                // vertices on both sides of the shell, not just a pivot inside.
                Need(inner<.17f && outer>.25f,"floating or buried fluke "+t);
                return egg.localRotation*fluke.localRotation*V.right;
            }
            var flick=TailAt(6.90f);Snap("TailDive");
            Frame(7.55f);Need(!fluke.gameObject.activeInHierarchy,"tail on dark cut");
            p.rotation=Quaternion.Euler(7,59*i+10,0);
            Act("FrameStage",p,7.56f,.016f);
            cam.transform.rotation=p.rotation;
            Frame(8.6f);Need(!Active("FirstSplash") && !Active("Fry"),"intro leaked");
            Snap("Title");Need(Active("Dialogue/Line0"),"logo");
            Need(V.Angle(flick,TailAt(9.70f))<.1f,"tail rhythm changed");Snap("TailReturn");
            if(i==5){
                Act("Key",2,time);
                Need(fluke.gameObject.activeInHierarchy && !Active("FirstSplash"),"skip lost egg");
            }
            var settled=TailAt(10.15f);Snap("Egg");
            if(i==0){
                Act("Key",1,time);Frame(time);
                Need(!fluke.gameObject.activeInHierarchy,"tail leaked into pause");
                Act("Key",3,time);
                Need(V.Angle(settled,TailAt(time))<.1f,"tail drift on resume");
            }
            var view=cam.WorldToViewportPoint(egg.position);
            Need(view.z>0 && Mathf.Abs(view.x-.5f)<.01f && view.y>.25f && view.y<.55f,"egg offset "+view);
            var forward=c.transform.forward;
            var locked=c.transform.Find("TideDesk/Key1").position;
            var away=new Pose(p.position,p.rotation*Quaternion.Euler(0,110,0));
            for(int k=0;k<34;k++)Act("FrameStage",away,11f,.03f);
            Frame(11);
            Need(V.Angle(forward,c.transform.forward)<.1f,"world followed gaze");
            var pause=c.transform.Find("TideDesk/Key1");
            Need(V.Distance(locked,pause.position)<.0001f,"pause chased head");
            Act("FrameStage",p,11.2f,.03f);
            Frame(13.71f);Snap("Teach");
            Need(Active("FirstSteps/Glove") && Active("FirstSteps/Halo"),"missing gesture");
            // The glove pivot is its fingertip. Replay the demonstrated contact
            // in world space, with no extra hand radius or fallback head aim.
            var finger=c.transform.Find("FirstSteps/Glove").position;
            var halo=c.transform.Find("FirstSteps/Halo").position;
            var offset=c.transform.InverseTransformVector(halo-egg.position)/egg.localScale.x;
            Need(V.Distance(finger,halo)<.002f && offset.z<-.18f && offset.magnitude<.25f,"gesture misses visible shell");
            int shown=(int)Act("Contact",finger,0f);
            Need(shown==0 && (int)Act("Contact",halo,0f)==0,"demonstrated tap cannot open egg");
            float press=time;
            c.Choose(shown,press);Frame(press+.09f);
            Need(!fluke.gameObject.activeInHierarchy,"tail did not duck");Snap("TailDuck");
            TailAt(press+.24f);Snap("TailHello");
            Frame(press+.50f);
            Need(!fluke.gameObject.activeInHierarchy,"double tail at hatch");
            Tick(15);
            Need(Active("Fry/Head"),"baby missing");Snap("Baby");
            var baby=c.transform.Find("Fry");
            var sculpt=baby.Find("Head").GetComponent<MeshFilter>().sharedMesh;
            Need(sculpt.name=="MeshyFryHead" && sculpt.vertexCount>2000,"missing imported mesh");
            if(i==0){
                var rotation=baby.localRotation;
                foreach(int angle in new[]{45,90,180}){
                    baby.localRotation=Quaternion.Euler(0,angle,0);Snap("Baby"+angle);
                }
                baby.localRotation=rotation;
            }
            Tick(48);
            Need(Active("Garden/Cub/Lineage/Fry/Head"),"nursery fry");
            Need(c.Step==FirstLight.Chapter.Hub && (bool)Get("orchard") && !Key(61) && Key(1),"starter route");
            Tick(90);Snap("Feed");
            var young=c.transform.Find("Garden/Cub/Lineage/Fry");
            Need(young.Find("Head").GetComponent<MeshFilter>().sharedMesh==sculpt,"different baby");
            Need(V.Dot(young.forward,c.transform.forward)>.8f,"baby facing away");
            Need(Mathf.Abs(young.localScale.x-.7f)<.001f,"birth size");
            if(i==0){
                KeyPress(1);Need(!Active("FirstSteps"),"pause occlusion");KeyPress(3);
                KeyPress(0);Need(!(bool)Get("shopping") && c.Trial==0,"cancel changed egg");
                var original=Get("friend");
                Tick(14);
                var retry=c.transform.Find("ReefTrial/Seconds");
                Need((int)Act("WorldTarget",retry)==1189,"no food after cancelling tutorial");
                Act("ReleaseWorld",1189);Tick(14);
                Need((bool)Get("orchard") && (bool)Get("teachingMeal") && ReferenceEquals(original,Get("friend")),
                    "first meal retry replaced the pet");
            }
            // Feed by real recogniser samples in rotated, translated stage space.
            var trace=type.GetField("leftOrchard",Flags);
            float clock=1;
            void Finger(V pos,float gap=.084f,bool tracked=true){
                object[] a={trace.GetValue(c),-10,tracked,pos,gap,-1,clock};
                Act("OrchardInput",a);trace.SetValue(c,a[0]);clock+=.03f;
            }
            var tray=c.transform.Find("Wilds/Pantry");
            void Swipe(){
                var before=Slot();
                var center=tray.Find("Snack"+before).position;
                for(int j=0;j<5;j++)Finger(center+tray.right*(-.05f+.025f*j)-tray.forward*.052f,.075f);
                Need(Slot()==(before+1)%6,"slide on snack");
                for(int j=0;j<5;j++)Finger(center+tray.right*(.05f-.025f*j)-tray.forward*.052f,.075f);
                Need(Slot()==(before+1)%6,"cooldown");
                Finger(V.zero,.084f,false);Tick(30);
            }
            for(int n=0;n<(i+4)%6;n++)Swipe();
            Need(Slot()==i,"recipe");
            var s=tray.Find("Snack"+i);
            Need(s.gameObject.activeInHierarchy && V.Distance(p.position,s.position)<.39f,"fruit reach");
            if(i%3==0){
                var origin=s.position;
                Finger(origin,.07f);Finger(origin,.014f);
                Need((int)Get("gripped")==i,"grip");
                if(i==0){
                    foreach(int way in new[]{1,-1,1}){
                        for(int sample=0;sample<13;sample++){
                            var at=tray.InverseTransformPoint(origin);
                            at.x=Mathf.MoveTowards(at.x,way*.31f,.07f);
                            origin=tray.TransformPoint(at);
                            Finger(origin,.018f);Tick(1);
                        }
                    }
                    Need((int)Get("baitTurns")>=2,"missed teasing");
                }
                Finger(origin+c.transform.forward*.09f,.018f);Finger(origin+c.transform.forward*.12f,.08f);
            }else if(i%3==1){
                for(int j=0;j<4;j++)Finger(s.position+c.transform.forward*(-.14f+j*.045f));
            }else Act("ReleaseWorld",1300+i);
            Tick(12);
            Need((bool)Get("pirouette")==(i==0),"unexpected spin");
            Snap("Spin");Tick(4);Snap("Throw");
            Tick(12);Snap("Catch");
            Need(s.gameObject.activeInHierarchy && s.localScale.x>.01f,"vanished before bite");
            Need(V.Distance(s.position,(V)Act("DinerMouth"))<.04f,"missed mouth");
            Tick(13);
            Need(c.Trial==1,"meal did not hatch "+i);
            var pet=(Genome)Get("friend");
            Need((pet.seasons[0]&15)==new[]{8,4,3,5,1,7}[i],"wrong genes");
            Tick(50);Snap("Crowd");
            var prank=Get("prank");
            object Event(string field)=>prank.GetType().GetField(field).GetValue(prank);
            Need((bool)Event("live"),"intro prank missing");
            Act("Greet",Get("nuzzle"));
            Tick(10);Need((float)Event("rescue")>=0,"rescue ignored");
            Snap("Rescue");Tick(120);Snap("After");
            Tick(170);
            Need(Key(63) && !Key(11),"toolbar closed");Snap("Compact");
            KeyPress(63);Need(Key(11) && Key(63),"open tool");Snap("Tools");
            KeyPress(63);Need(!Key(11),"collapse");
            var portal=c.transform.Find("ReefTrial/Portal");
            Need(Active("ReefTrial/Portal") && !Key(10) && !Key(41) && !Key(48),"compact trial entry");
            Need((int)Act("Contact",portal.position,0f)==1188 && (int)Act("WorldTarget",portal)==1188,"portal hits");
            var seconds=c.transform.Find("ReefTrial/Seconds");
            Need((int)Act("WorldTarget",seconds)==1189 && (int)Act("Contact",seconds.position,0f)==1189,"seconds hits");
            Act("ReleaseWorld",1189);Tick(2);
            Need((bool)Get("shopping") && (bool)Get("orchard") && !Active("ReefTrial/Seconds"),"repeat feed");
            KeyPress(0);Tick(3);
            Need(c.Trial==1 && Active("ReefTrial/Portal"),"return from repeat feed");
            Act("ReleaseWorld",1188);Tick(2);
            Need(c.Step==FirstLight.Chapter.Fight,"match");Tick(36);
            Need(Active("Voyage/Forum/Runner0/Lineage/Fry/Head"),"battle fry");Snap("Duel");
            Debug.Log("ArrivalTest route="+i+" surprise="+Event("card")+" trial="+c.Trial);
        }finally{
            // The screenshot ends inside the fight, before TideDuel's normal
            // result cleanup. Release this route's PhysX scene and contact handler.
            ((TideDuel)Get("duel"))?.Dispose();
            cam.targetTexture=null;RenderTexture.active=old;RenderTexture.ReleaseTemporary(rt);
            Object.DestroyImmediate(tex);Object.DestroyImmediate(mat);
        }
        Need(EditorSceneManager.previewSceneCount==previews,"preview scene leak in route "+i);
    }
}
