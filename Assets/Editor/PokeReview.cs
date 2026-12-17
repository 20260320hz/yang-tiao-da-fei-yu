using System;
using System.IO;
using System.Reflection;
using UnityEditor.SceneManagement;
using UnityEngine;
using Luma;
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
        void Snap(string name,bool visible=true){
            marker.gameObject.SetActive(visible);
            marker.position=stage.TransformPoint(tip);
            camera.Render();RenderTexture.active=rt;
            shot.ReadPixels(new Rect(0,0,W,H),0,0,false);
            File.WriteAllBytes(Folder+name+".jpg",shot.EncodeToJPG(95));
            float Gap(Transform arm,float sign)=>1000*V.Distance(marker.position,
                arm.TransformPoint(new V(sign*.281f,-.256f,-.003f)));
            Debug.Log($"PokeReview {name} frame={frame} phase={Phase()} palm-tip mm L={Gap(armL,-1):F1} R={Gap(armR,1):F1}");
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
        var eyes=new Pose(new V(.125f,1.5f,.22f),Quaternion.Euler(0,18,0));
        Act("PlaceStage",eyes);
        camera.transform.SetPositionAndRotation(eyes.position,eyes.rotation*Quaternion.Euler(9,0,0));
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
        void Sequence(bool capture){
            Visit();
            if(capture){
                Snap("Idle",false);
                if(movie){filming=true;Tick(38);marker.gameObject.SetActive(true);}
            }
            int Poke(int expected){
                V aim=Face()+new V(.03f,-.01f,0);
                V start=aim+V.back*.19f;
                for(int i=0;i<3;i++)Finger(start);
                int trigger=-1;
                for(int i=1;i<=10;i++){
                    Finger(start+V.forward*(.168f*i/10));
                    if(Phase()==expected && trigger<0)trigger=frame;
                }
                Check(trigger>=0,"failed poke "+expected+" actual "+Phase());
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
            if(filming)Until(frame+55);
            Check(Phase()==2,"hug ended while finger held");
            if(capture){
                var held=tip;
                for(int j=1;j<=5;j++)Finger(held-V.forward*(j*.026f));
                Check(Phase()==3,"withdrawal did not release");
                Until(frame+12);Snap("Release");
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
        Sequence(true);Sequence(false);
        Debug.Log("PokeReview PASS hover, horizontal stroke, dropout, jab, hug, withdraw, lost hand, back");
    }
}
