using System;
using System.IO;
using System.Reflection;
using UnityEditor.SceneManagement;
using UnityEngine;
using Luma;
using ByteDance.PICO.SpatialAdapter;
using Object=UnityEngine.Object;
using V=UnityEngine.Vector3;

// Offline, 60 Hz virtual fingertip. No scene assets or game saves are written.
public static class PokeReview {
    const BindingFlags Flags=BindingFlags.Instance|BindingFlags.NonPublic;
    const string Scene="Assets/Scenes/FirstLight.unity",Folder="Logs/Poke/";
    const int W=1440,H=1080;
    static void Check(bool yes,string why){
        if(!yes)throw new InvalidOperationException("PokeReview "+why);
    }
    public static void BakeAndRun(){ReefMaker.AddFirstSteps();Run();}
    public static void Run(){
        if(!Application.isBatchMode)throw new InvalidOperationException("Batch only");
        Directory.CreateDirectory(Folder);
        EditorSceneManager.OpenScene(Scene);
        var game=Object.FindFirstObjectByType<FirstLight>();
        game.preview=true;game.Bind();game.SeedPreview(737);
        var camera=Camera.main;
        var previous=camera.targetTexture;
        var active=RenderTexture.active;
        var rt=RenderTexture.GetTemporary(W,H,24,RenderTextureFormat.ARGB32,RenderTextureReadWrite.Default,2);
        var shot=new Texture2D(W,H,TextureFormat.RGB24,false);
        var marker=GameObject.CreatePrimitive(PrimitiveType.Sphere);
        Object.DestroyImmediate(marker.GetComponent<Collider>());
        marker.transform.localScale=V.one*.017f;
        var paint=new Material(Shader.Find("Universal Render Pipeline/Unlit"));
        paint.SetColor("_BaseColor",new Color(1,.55f,.24f));
        marker.GetComponent<MeshRenderer>().sharedMaterial=paint;
        try{
            camera.targetTexture=rt;camera.fieldOfView=46;camera.nearClipPlane=.04f;
            Exercise(game,camera,marker.transform,rt,shot);
        }finally{
            camera.targetTexture=previous;RenderTexture.active=active;
            RenderTexture.ReleaseTemporary(rt);Object.DestroyImmediate(shot);
            Object.DestroyImmediate(marker);Object.DestroyImmediate(paint);
            EditorSceneManager.OpenScene(Scene);
        }
    }
    static void Exercise(FirstLight game,Camera camera,Transform marker,RenderTexture rt,Texture2D shot){
        var type=game.GetType();
        object Read(string name)=>type.GetField(name,Flags).GetValue(game);
        object Act(string name,params object[] args)=>type.GetMethod(name,Flags).Invoke(game,args);
        int Phase()=>(int)Read("pokePhase");
        var stage=game.transform;
        var target=stage.Find("Wilds/Nuzzle");
        var fry=stage.Find("Garden/Cub/Lineage/Fry");
        var armL=fry.Find("ArmL");var armR=fry.Find("ArmR");
        float clock=FirstLight.TutorialAt+.2f;
        int frame=0;
        V tip=default;
        bool filming=false;
        int number=0;
        bool movie=Array.IndexOf(Environment.GetCommandLineArgs(),"-pokeMovie")>=0;
        void Film(){
            marker.position=stage.TransformPoint(tip);
            camera.Render();RenderTexture.active=rt;
            shot.ReadPixels(new Rect(0,0,W,H),0,0,false);
            File.WriteAllBytes(Folder+"pose"+(number++).ToString("D4")+".jpg",shot.EncodeToJPG(92));
        }
        void Tick(int n=1){
            for(int i=0;i<n;i++){
                clock+=1/60f;frame++;game.Seek(clock);Act("GuideFrame",clock);
                if(filming && (frame&1)==0)Film();
            }
        }
        V Face()=>stage.InverseTransformPoint(target.position);
        void Finger(V sample,bool tracked=true){
            tip=sample;Act("PetByHand",tracked,tip);Tick();
        }
        float Gap(Transform arm,float sign)=>1000*V.Distance(stage.TransformPoint(tip),
            arm.TransformPoint(new V(sign*.281f,-.256f,-.003f)));
        void Snap(string name,bool visible=true){
            marker.gameObject.SetActive(visible);
            marker.position=stage.TransformPoint(tip);
            camera.Render();RenderTexture.active=rt;
            shot.ReadPixels(new Rect(0,0,W,H),0,0,false);
            File.WriteAllBytes(Folder+name+".jpg",shot.EncodeToJPG(95));
            if(visible)Debug.Log($"PokeReview {name} frame={frame} phase={Phase()} palm-tip mm L={Gap(armL,-1):F1} R={Gap(armR,1):F1}");
            else Debug.Log($"PokeReview {name} frame={frame} phase={Phase()}");
        }
        void Visit(){
            Check((bool)Act("Greet",target),"cannot greet");
            Tick(79);
            Check((bool)Read("greeting") && fry.gameObject.activeInHierarchy && Phase()==0,"visit");
        }
        void Back(){
            Act("Key",0,clock);Tick(74);
            Check(!(bool)Read("greeting") && Phase()==0,"back did not end greeting");
        }
        // Same target resolution and capture used by Spatial(). The SDK may
        // drop the hit and the pinch kind on release. No synthetic fingertip.
        int Native(InteractionType kind=InteractionType.IndirectPinch,double duration=.12,
                   bool cancel=false,int correction=-1,bool reserved=false){
            int hit=(int)Act("WorldTarget",target);
            Check(hit==1024,"missing native face target");
            Check((int)Act("SpatialTap",91,true,false,false,hit,-1,kind,0d,reserved)==-1,"early press");
            return (int)Act("SpatialTap",91,false,cancel,true,-1,correction,InteractionType.Touch,duration,false);
        }
        var eyes=new Pose(new V(.125f,1.5f,.22f),Quaternion.Euler(0,18,0));
        Act("PlaceStage",eyes);
        camera.transform.SetPositionAndRotation(eyes.position,eyes.rotation*Quaternion.Euler(16,0,0));
        Act("BeginArrival");game.Seek(clock);game.Choose(0,clock);Tick(156);
        Check((bool)Read("orchard"),"starter missing");
        Act("Key",0,clock);Tick(12);
        Visit();
        var still=Face()+new V(.03f,-.01f,-.12f);
        for(int i=0;i<30;i++){Finger(still);Check(Phase()==0,"still hand poked");}
        for(int i=0;i<24;i++){
            Finger(still+V.right*(.087f*Mathf.Sin(i*.25f)));Check(Phase()==0,"stroke poked");
        }
        for(int i=0;i<14;i++)Finger(still,false);
        Finger(Face()+new V(.03f,-.01f,-.022f));
        Check(Phase()==0,"reacquired finger poked");
        Back();
        // Use one fixed stage-space point between samples. Following the
        // bobbing face while holding would fake extra movement of the hand.
        void Sequence(float depth,float side,bool capture,bool loseTracking=false){
            Visit();
            var atRest=Quaternion.Inverse(eyes.rotation)*(target.position-eyes.position);
            Check(V.Distance(atRest,new V(0,-.12f,.42f))<.015f,"unexpected face position "+atRest);
            if(capture){
                Snap("Idle",false);
                if(movie){filming=true;Tick(38);marker.gameObject.SetActive(true);}
            }
            int Poke(int expected){
                var aim=stage.InverseTransformPoint(eyes.position+eyes.rotation*new V(side*.03f,-.13f,depth));
                var start=aim;start.z=.22f;
                for(int i=0;i<3;i++)Finger(start);
                int trigger=-1;
                for(int i=1;i<=10;i++){
                    Finger(V.Lerp(start,aim,i/10f));
                    if(Phase()==expected && trigger<0)trigger=frame;
                }
                Check(trigger>=0,$"failed poke {expected} actual {Phase()} depth={depth:F2} side={side} frame={frame}");
                return trigger;
            }
            void Until(int at){while(frame<at)Finger(tip);}
            int first=Poke(1);
            V outTip=tip-V.forward*.103f;
            for(int i=4;i>=1;i--)Finger(V.Lerp(tip,outTip,1f/i));
            Until(first+9);if(capture)Snap("Flinch");
            Until(first+36);if(capture)Snap("Glare");
            Until(first+61);if(capture)Snap("Poke");
            Check(Phase()==1,"first reaction ended early");
            Until(first+87);
            int second=Poke(2);
            Until(second+19);if(capture)Snap("Grab");
            Until(second+47);if(capture)Snap("Hug");
            float left=Gap(armL,-1),right=Gap(armR,1);
            Debug.Log($"PokeReview reach={depth*100:F0}cm palm-tip mm L={left:F1} R={right:F1}");
            Check(left<20 && right<20,"palms missed at "+depth+"m");
            Native();Finger(tip);
            Check(Phase()==2 && !(bool)Read("giftQueued"),"pinch stole the held finger");
            if(filming)Until(frame+55);
            Check(Phase()==2,"hug ended while finger held");
            if(!loseTracking){
                var held=tip;
                for(int j=1;j<=5;j++)Finger(held-V.forward*(j*.018f));
                Check(Phase()==3,"withdrawal did not release");
                Until(frame+12);if(capture)Snap("Release");
                if(filming){
                    marker.gameObject.SetActive(false);Tick(46);filming=false;
                    Debug.Log("Poke movie frames="+number);
                }
            }else{
                for(int i=0;i<12;i++)Finger(tip,false);
                Check(Phase()==3,"tracking loss left grip active");
            }
            Back();
        }
        Sequence(.34f,1,true);Sequence(.32f,-1,false);Sequence(.36f,1,false);Sequence(.32f,1,false,true);
        var heart=stage.Find("Wilds/Chirp0");
        Check(Native(cancel:true)==-1 && Native(correction:20)==20 && Native(reserved:true)==-2 &&
            !(bool)Read("greeting"),"cancel, UI correction or system palm summoned the fry");
        Check(Native()==-2 && Phase()==4,"first pinch did not summon and tease");
        Tick(4);Native();
        Check(!(bool)Read("giftQueued"),"duplicate pulse queued a gift");
        Tick(18);Native(InteractionType.Pinch);
        Check((bool)Read("giftQueued"),"second pinch lost during approach");
        Tick(53);Snap("AirFlinch",false);
        Tick(24);Snap("AirJab",false);
        Check(Phase()==4 && !heart.gameObject.activeInHierarchy,"gift interrupted jab");
        Tick(65);Snap("HeartHug",false);
        var smile=fry.Find("Head/SmileLids");
        Check(smile && smile.gameObject.activeInHierarchy && !fry.Find("Head/BlinkLids").gameObject.activeSelf,"no smile");
        Check(Phase()==5 && heart.gameObject.activeInHierarchy,"missing heart");
        var heldHeart=heart.position;
        float PalmGap(Transform arm,int sign)=>V.Distance(heldHeart,arm.TransformPoint(new V(sign*.281f,-.256f,-.003f)));
        Debug.Log($"PokeReview palm-heart mm L={PalmGap(armL,-1)*1000:F1} R={PalmGap(armR,1)*1000:F1}");
        Check(PalmGap(armL,-1)<.021f && PalmGap(armR,1)<.021f,"heart missed palms");
        Tick(42);Snap("HeartSend",false);
        Check(!smile.gameObject.activeSelf,"smile stuck after heart");
        Check(Phase()==5 && V.Dot(heart.position-heldHeart,stage.forward)<-.045f &&
            V.Dot(heart.position-heldHeart,stage.up)>.05f,"gift did not travel out of the paws");
        Tick(40);
        Check(Phase()==0 && !heart.gameObject.activeInHierarchy && (int)Read("caresses")==0,"gift leaked or counted as a pat");
        Native(duration:.68);Tick(16);
        Native(InteractionType.Touch);
        Check(Phase()==0 && (int)Read("caresses")==2,"long pinch or direct stroke lost");
        Back();
        Visit();Native();Tick(98);
        Check(Phase()==0,"air jab never rested");
        Native();Tick(43);
        Check(Phase()==5 && heart.gameObject.activeInHierarchy,"late second pinch missed");
        Back();
        Check(!heart.gameObject.activeInHierarchy,"heart leaked into habitat");
        Debug.Log("PokeReview remote PASS air jab, double pinch, gift, long stroke, UI correction, cancellation, physical ownership");
        Debug.Log("PokeReview PASS reach 32/34/36cm, hover, horizontal stroke, dropout, jab, hug, withdraw, lost hand, back");
    }
}
