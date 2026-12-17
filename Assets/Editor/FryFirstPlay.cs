using System;
using System.IO;
using System.Reflection;
using ByteDance.PICO.SpatialAdapter;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.InputSystem.EnhancedTouch;
using Luma;
using Object=UnityEngine.Object;
using V=UnityEngine.Vector3;

// Player-eye audit from the current shell tutorial, including the real
// collision layers and the same press/release contract used by Spatial.
// This checks the game side, not headset tracking or the system UI.
public static class FryFirstPlay {
    const BindingFlags F=BindingFlags.Instance|BindingFlags.NonPublic;
    const string Scene="Assets/Scenes/FirstLight.unity";
    static void Require(bool ok,string why){
        if(!ok)throw new InvalidOperationException("FirstPlay "+why);
    }
    public static void Run(){
        Require(Application.isBatchMode,"batch only");
        var args=Environment.GetCommandLineArgs();
        int Param(string key,int fallback){
            int at=Array.IndexOf(args,key);
            return at<0?fallback:int.Parse(args[at+1]);
        }
        int first=Param("-seat",0),count=Param("-players",6);
        bool movie=Array.IndexOf(args,"-showFry")>=0;
        Require(count>=1 && count<=120 && first>=0,"incorrect range");
        EnhancedTouchSupport.Enable();
        try{
            for(int i=first;i<first+count;i++)Play(i,movie && i==first);
        }finally{EnhancedTouchSupport.Disable();EditorSceneManager.OpenScene(Scene);}
        Debug.Log("FirstPlay PASS players="+count);
    }
    static void Play(int i,bool movie){
        int prior=EditorSceneManager.previewSceneCount;
        var path="Logs/FirstPlay/"+i+"/";
        Directory.CreateDirectory(path);
        EditorSceneManager.OpenScene(Scene);
        var player=Object.FindFirstObjectByType<FirstLight>();
        var root=player.transform;
        player.preview=true;player.Bind();player.SeedPreview(8246+319*i);
        var type=player.GetType();
        object Read(string field)=>type.GetField(field,F).GetValue(player);
        object Act(string name,params object[] args)=>type.GetMethod(name,F).Invoke(player,args);
        Transform Find(string name)=>root.Find(name);
        bool On(string name)=>Find(name).gameObject.activeInHierarchy;
        var horizon=Find("Horizon").GetComponent<MeshRenderer>();
        var sky=Object.Instantiate(horizon.sharedMaterial);horizon.sharedMaterial=sky;
        type.GetField("sky",F).SetValue(player,sky);
        var camera=Camera.main;
        var previous=camera.targetTexture;
        var previousActive=RenderTexture.active;
        var rt=RenderTexture.GetTemporary(movie?1440:960,movie?1080:720,24,RenderTextureFormat.ARGB32,RenderTextureReadWrite.Default,2);
        var shot=new Texture2D(rt.width,rt.height,TextureFormat.RGB24,false);
        int frame=0,hits=0;
        const int FPS=30;
        float t=0;
        float eyeHeight=new[]{1.12f,1.76f,0f,1.02f,1.35f,1.63f}[i%6];
        var pose=new Pose(new V(-.62f,eyeHeight,.34f),Quaternion.Euler(7,33+i*79,0));
        var right=pose.rotation*V.right;
        using var audio=new StreamWriter(path+"sound.tsv");
        void Sound(AudioClip clip,float gain,bool track){
            if(clip)audio.WriteLine(FormattableString.Invariant($"{frame}\t{(track?1:0)}\t{gain}\t{AssetDatabase.GetAssetPath(clip)}"));
        }
        player.previewSound=Sound;
        void Snap(string name){
            camera.Render();RenderTexture.active=rt;
            shot.ReadPixels(new Rect(0,0,rt.width,rt.height),0,0,false);
            File.WriteAllBytes(path+name+".jpg",shot.EncodeToJPG(94));
        }
        void Step(){
            t=frame/(float)FPS;
            player.Seek(t);Act("GuideFrame",t);
            if(movie)Snap("img"+frame.ToString("D5"));
            frame++;
        }
        void Watch(float dt){
            int count=Mathf.RoundToInt(dt*FPS);
            while(count-->0)Step();
        }
        void Until(Func<bool> ready,float limit,string what){
            int stop=frame+Mathf.RoundToInt(limit*FPS);
            while(frame<stop && !ready())Step();
            Require(ready(),$"seat {i}: {what} did not appear at {t:F2} in {player.Step}");
        }
        int Resolve(Transform hit){
            int a=(int)Act("Pick",hit);
            return a>=0?a:(int)Act("WorldTarget",hit);
        }
        void Pinch(Transform target,int expected){
            Require(target && target.gameObject.activeInHierarchy,"hidden "+target);
            Physics.SyncTransforms();
            var box=target.GetComponent<Collider>();
            var dest=box?box.bounds.center:target.position;
            for(int eye=-1;eye<=1;eye++){
                var eyeAt=pose.position+right*(eye*.032f);
                bool caught=Physics.Raycast(eyeAt,dest-eyeAt,out var hit,8f,33);
                int found=caught?Resolve(hit.transform):-1;
                Require(caught && found==expected,$"seat {i} eye {eye} time {t:F2} {target.name} expected {expected}, first hit {(caught?hit.transform.name:"nothing")} ({found})");
                hits++;
            }
            int Sample(bool down)=>(int)Act("SpatialTap",41,down,false,!down,down?expected:-1,-1,InteractionType.IndirectPinch,down?0d:.1d,false);
            Require(Sample(true)==-1,"fired on down");
            Watch(.1f);
            int confirmed=Sample(false);
            if(expected>=1024)Require(confirmed==-2,"unhandled prop");
            else{
                Require(confirmed==expected,"changed selection");
                if(expected>=10)Act("Key",expected-10,t);
                else player.Choose(expected,t);
            }
        }
        try{
            camera.targetTexture=rt;camera.fieldOfView=64;camera.nearClipPlane=.035f;
            camera.transform.SetPositionAndRotation(pose.position,pose.rotation);
            Act("PlaceStage",pose);Act("BeginArrival");
            Sound(player.GetComponent<AudioSource>().clip,.8f,true);
            Watch(11.3f);Snap("Egg");
            Pinch(Find("Seed"),0);Sound(player.wake,1,false);
            Until(()=>(bool)Read("orchard"),4,"meal");
            if(i%2==1){
                Watch(.78f);
                var fishBefore=Read("friend");
                Pinch(Find("TideDesk/Key0"),10);
                Watch(.84f);
                Pinch(Find("ReefTrial/Seconds"),1189);
                Require(ReferenceEquals(fishBefore,Read("friend")),"return rerolled the fish");
            }
            Watch(3.2f);Snap("Food");
            var food=Find("Wilds/Pantry/Snack2");
            Pinch(food,1302);
            Until(()=>player.Trial==1,4,"first bite");
            // Half the players call her before the prank. The others
            // wait for the rescue cue, like a player reading the tutorial.
            if(i%2==0)Watch(1.1f);
            else Until(()=>On("FirstSteps/Cue6"),6,"rescue cue");
            Watch(.12f);Snap("Prank");
            var fish=Find("Wilds/Nuzzle");
            Pinch(fish,1024);
            Until(()=>On("ReefTrial/Portal"),19,"invitation");
            Watch(.5f);Snap("Invitation");
            Pinch(fish,1024);
            Watch(1.49f);
            Pinch(fish,1024);
            Until(()=>On("Garden/Cub/Lineage/Fry/Head/SmileLids"),3,"smile");Watch(.18f);Snap("Gift");
            Watch(2.36f);Snap("Visit");
            Pinch(Find("TideDesk/Key0"),10);
            Until(()=>On("ReefTrial/Portal"),8,"second invitation");
            Watch(.71f);
            Pinch(Find("ReefTrial/Portal"),1188);
            Require(player.Step==FirstLight.Chapter.Fight,"fight lost");
            Watch(1.1f);Snap("FaceOff");
            Until(()=>player.Step==FirstLight.Chapter.Result,55,"battle result");
            Watch(2.6f);Snap("Result");
            var pet=(Genome)Read("friend");
            Require(pet.Pack().Length<=2048,"snapshot");
            Require(camera.transform.position==pose.position && camera.transform.rotation==pose.rotation,"moved user");
            Debug.Log($"FirstPlay seat={i} eyes={eyeHeight:F2} checks={hits} frames={frame} seconds={t:F2} savedBytes={pet.Pack().Length}");
            File.WriteAllText(path+"length.txt",frame.ToString());
        }finally{
            ((TideDuel)Read("duel"))?.Dispose();
            camera.targetTexture=previous;RenderTexture.active=previousActive;
            Object.DestroyImmediate(shot);Object.DestroyImmediate(sky);RenderTexture.ReleaseTemporary(rt);
        }
        Require(EditorSceneManager.previewSceneCount==prior,"physics scene leaked");
    }
}