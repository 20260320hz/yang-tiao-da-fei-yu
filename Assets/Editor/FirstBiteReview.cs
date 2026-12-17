using System;
using System.IO;
using System.Reflection;
using Luma;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.InputSystem.EnhancedTouch;
using V=UnityEngine.Vector3;
using Object=UnityEngine.Object;

// Run after the regular fry bake. No live device or production save.
public static class FirstBiteReview {
    const BindingFlags Hidden=BindingFlags.Instance|BindingFlags.NonPublic;
    const string Folder="Logs/FirstBite/";
    static void Need(bool ok,string why){if(!ok)throw new InvalidOperationException("FirstBite "+why);}
    public static void Run(){
        Directory.CreateDirectory(Folder);
        EnhancedTouchSupport.Enable();
        try{
            for(int kind=0;kind<4;kind++)Visit(kind);
        }finally{EnhancedTouchSupport.Disable();}
        Debug.Log("FirstBiteReview PASS 4 personalities, cancel, mouth, pause, gaze and rescue");
    }
    // Find a real preview seed per disposition without editing the live genome.
    static int Pick(int kind){
        for(int n=1;n<1024;n++){
            uint seed=(uint)new System.Random(n).Next();
            var g=new Genome{seed=seed,origin=((ulong)seed<<32)|0x52f711u};
            g.Remember(0,2,2);
            if(FryTemper.Kind(g)==kind)return n;
        }
        throw new InvalidOperationException("No temperament "+kind);
    }
    static void Visit(int kind){
        EditorSceneManager.OpenScene("Assets/Scenes/FirstLight.unity");
        var c=Object.FindFirstObjectByType<FirstLight>();
        c.preview=true;c.Bind();
        object Read(string name)=>typeof(FirstLight).GetField(name,Hidden).GetValue(c);
        object Act(string name,params object[] args)=>typeof(FirstLight).GetMethod(name,Hidden).Invoke(c,args);
        var cam=Camera.main;
        var viewer=new Pose(new V(.21f,kind%2==0?1.12f:1.74f,-.32f),Quaternion.Euler(7,kind*72,0));
        cam.transform.SetPositionAndRotation(viewer.position,viewer.rotation);cam.fieldOfView=64;
        var old=RenderTexture.active;var prior=cam.targetTexture;
        var rt=RenderTexture.GetTemporary(960,720,24,RenderTextureFormat.ARGB32,RenderTextureReadWrite.Default,2);
        var shot=new Texture2D(960,720,TextureFormat.RGB24,false);
        float clock=FirstLight.TutorialAt+.1f;
        void Tick(int frames){
            for(int n=0;n<frames;n++){clock+=1/30f;c.Seek(clock);Act("GuideFrame",clock);}
        }
        void Snap(string name){
            cam.Render();RenderTexture.active=rt;shot.ReadPixels(new Rect(0,0,960,720),0,0,false);
            File.WriteAllBytes(Folder+kind+"-"+name+".jpg",shot.EncodeToJPG(93));
        }
        try{
            cam.targetTexture=rt;Act("PlaceStage",viewer);Act("BeginArrival");
            c.Seek(clock);c.Choose(0,clock);c.SeedPreview(Pick(kind));Tick(96);
            var fry=c.transform.Find("Garden/Cub/Lineage/Fry");
            var food=c.transform.Find("Wilds/Pantry/Snack2");
            var pause=c.transform.Find("TideDesk/Key1");
            float Depth()=>c.transform.InverseTransformPoint(fry.position).z;
            float far=Depth();
            Need((bool)Read("shopping") && far>2.9f && food.gameObject.activeInHierarchy,"tray");
            if(kind==0){
                Act("ThrowSnack",1302);Tick(15);Act("Key",0,clock);Tick(2);
                Need(c.Trial==0 && (int)Read("firstReply")==-1 && Depth()>2.9f,"cancel");
                Act("OfferSeconds");Tick(15);
                Need((bool)Read("shopping") && (bool)Read("teachingMeal"),"retry");
            }
            Act("ThrowSnack",1302);Tick(28);
            Need(Depth()<far-.82f && V.Distance(food.position,(V)Act("DinerMouth"))<.004f,"approach or lip");
            if(kind==0)Snap("Catch");
            Tick(5);
            Need(c.Trial==1 && (int)Read("firstReply")==kind,"first swallow "+kind);
            Tick(8);Snap("Look");
            var pausedAt=pause.position;
            if(kind==0){
                float age=(float)Read("hatchAge");
                Act("Key",1,clock);c.Seek(clock+.8f);
                Need((float)Read("hatchAge")==age,"paused time advanced");
                Act("Key",3,clock);
            }
            Tick(kind==FryTemper.Showoff?4:10);Snap("Thanks");
            Need(fry.Find("Head/SmileLids").gameObject.activeInHierarchy,"no smile "+kind);
            Need(!c.transform.Find("FirstSteps/Cue5").gameObject.activeInHierarchy,"cue in face");
            Need(V.Distance(pausedAt,pause.position)<.001f && V.Distance(viewer.position,cam.transform.position)<.001f,
                "moved desk or eye");
            Tick(42);
            Need(c.transform.Find("FirstSteps/Cue6").gameObject.activeInHierarchy && (int)Read("firstReply")==-1,
                "lost rescue");
        }finally{
            cam.targetTexture=prior;RenderTexture.active=old;RenderTexture.ReleaseTemporary(rt);
            Object.DestroyImmediate(shot);
        }
    }
}
