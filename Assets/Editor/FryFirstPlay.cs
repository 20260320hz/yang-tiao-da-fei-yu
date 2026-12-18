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
    public static void CheckHome(){
        SystemHandReview.Run();
        GuideSchoolReview.Run();
        DeskPoseReview.Run();
        Run();
    }
    public static void BakeAndRun(){
        ReefMaker.AddFirstSteps();
        SystemHandReview.Run();
        Run();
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
        int frame=0,hits=0,voiceStarts=0,voiceStops=0;
        const int FPS=30;
        float t=0;
        float eyeHeight=new[]{1.12f,1.76f,0f,1.02f,1.35f,1.63f}[i%6];
        var pose=new Pose(new V(-.62f,eyeHeight,.34f),Quaternion.Euler(7,33+i*79,0));
        var right=pose.rotation*V.right;
        using var audio=new StreamWriter(path+"sound.tsv");
        void Sound(AudioClip clip,float gain,bool track){
            if(clip)audio.WriteLine(FormattableString.Invariant($"{frame}\t{(track?1:0)}\t{gain}\t{AssetDatabase.GetAssetPath(clip)}"));
        }
        void VoiceSound(AudioClip clip,float gain,bool track){
            if(!clip)return;
            voiceStarts++;
            audio.WriteLine(FormattableString.Invariant($"{frame}\t2\t{gain}\t{AssetDatabase.GetAssetPath(clip)}"));
        }
        player.previewSound=Sound;
        player.previewVoice=VoiceSound;
        player.previewVoiceStopped=()=>{
            voiceStops++;
            audio.WriteLine(FormattableString.Invariant($"{frame}\t3\t0\t"));
        };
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
            Watch(9.8f);
            int Cross(bool down)=>(int)Act("SpatialTap",79,down,false,!down,down?-1:0,down?-1:0,
                InteractionType.IndirectPinch,down?0d:.3d,false);
            Require(Cross(true)==-1,"film press");
            Watch(1.5f);Require(Cross(false)==-1,"held intro pinch opened egg");
            Snap("Egg");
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
            var pin=Find("Garden/Cub/Lineage/Fry/Head/ShellPin");
            Require(pin && !pin.gameObject.activeInHierarchy,"newborn had a pin");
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
            int Motif(Transform holder){
                int id=-1;
                foreach(Transform child in holder)if(child.gameObject.activeInHierarchy){
                    Require(id<0,"two pin designs");id=child.GetSiblingIndex();
                }
                return id;
            }
            int pinId=Motif(pin);
            Require(pinId>=0 && pin.localScale.x>.8f,"missing pin");
            Pinch(fish,1024);
            Watch(1.49f);
            Pinch(fish,1024);
            Until(()=>On("Garden/Cub/Lineage/Fry/Head/SmileLids"),3,"smile");Watch(.18f);Snap("Gift");
            Watch(2.78f);Snap("Sneeze");Watch(.85f);Snap("Visit");
            Pinch(Find("TideDesk/Key0"),10);
            Until(()=>On("ReefTrial/Portal"),8,"second invitation");
            Watch(.71f);
            Pinch(Find("ReefTrial/Portal"),1188);
            Require(player.Step==FirstLight.Chapter.Fight,"fight lost");
            Watch(1.1f);Snap("FaceOff");
            Require(Motif(Find("Voyage/Forum/Runner0/Lineage/Fry/Head/ShellPin"))==pinId,"pin changed in battle");
            Until(()=>player.Step==FirstLight.Chapter.Result,55,"battle result");
            Watch(2.6f);Snap("Result");
            var pet=(Genome)Read("friend");
            Require(pet.Pack().Length<=2048,"snapshot");
            Require(!On("TideDesk/Key55") && !On("TideDesk/Key42") && !On("TideDesk/Key39") && !On("TideDesk/Key40"),"old result keys");
            var target=Find("QuestGifts/Pet");
            var before=Convert.ToBase64String(pet.Pack());
            bool won=(bool)type.GetProperty("Toast",F).GetValue(player);
            Require(On("QuestGifts/Prize")==won,"winner and prize disagree");
            Require((int)Act("Contact",target.position,0f)==1190,"greeting unreachable");
            Pinch(target,1190);Watch(.98f);Snap("Answer");
            var reply=Find("TideDesk/Notes").GetComponentInChildren<MeshRenderer>();
            Require(reply && (int)Read("note")>=0 && (int)Read("trialLine")<0,"lost or double reply");
            // Check every corner of the actual rendered card, not only its pivot.
            foreach(var vertex in reply.GetComponent<MeshFilter>().sharedMesh.vertices){
                var screen=camera.WorldToViewportPoint(reply.transform.TransformPoint(vertex));
                Require(screen.z>0 && screen.x>.03f && screen.x<.97f && screen.y>.58f && screen.y<.86f,
                    $"reply cropped or covers face at seat {i}: {screen}");
            }
            Require(!On("QuestGifts") && Convert.ToBase64String(pet.Pack())==before,"reaction leaked or mutated genes");
            Watch(2.25f);
            if(won){
                var prize=Find("QuestGifts/Prize");
                Require((int)Act("Contact",prize.position,0f)==1191 && On("QuestGifts/Prize/Graft8L"),"wrong prize");
                Pinch(prize,1191);Watch(1.6f);Snap("Book");
                Require(!On("QuestGifts") && Convert.ToBase64String(pet.Pack())==before,"preview consumed reward");
                bool visit=Array.IndexOf(Environment.GetCommandLineArgs(),"-visitHome")>=0;
                if(visit)Act("SetBiome",i%3);
                Pinch(Find("TideDesk/Key46"),56);Watch(1.3f);Snap("Home");
                Require(player.Step==FirstLight.Chapter.Hub && pet.primary==8 && Motif(pin)==pinId,"fusion or pin lost");
                if(visit){
                    var whale=Find("Wilds/Courier");
                    Require(whale && whale.GetComponentsInChildren<Collider>(true).Length==0,"visitor intercepted a touch");
                    Until(()=>On("Wilds/Courier"),8,"visitor arrival");
                    Watch(2.25f);Snap("Arrival");
                    var where=whale.localToWorldMatrix;
                    Act("Key",1,t);Watch(.48f);
                    Require(whale.localToWorldMatrix==where,"visitor moved during pause");
                    Act("Key",3,t);Watch(1.67f);Snap("Cross");
                    Require(whale.localToWorldMatrix!=where,"frozen visitor");
                    Watch(1.89f);Snap("Train");
                    Until(()=>!On("Wilds/Courier"),10,"exit");
                }
            }else{
                Pinch(Find("TideDesk/Key0"),10);Watch(.83f);
                Require(player.Step==FirstLight.Chapter.Hub && !On("QuestGifts") && !On("Wilds/Courier"),"did not return home");
            }
            Require(camera.transform.position==pose.position && camera.transform.rotation==pose.rotation,"moved user");
            Debug.Log($"FirstPlay seat={i} eyes={eyeHeight:F2} checks={hits} frames={frame} seconds={t:F2} savedBytes={pet.Pack().Length} voices={voiceStarts} voiceStops={voiceStops}");
            File.WriteAllText(path+"length.txt",frame.ToString());
        }finally{
            // Scene teardown may stop FryVoice after this writer is disposed.
            player.previewSound=null;player.previewVoice=null;player.previewVoiceStopped=null;
            ((TideDuel)Read("duel"))?.Dispose();
            camera.targetTexture=previous;RenderTexture.active=previousActive;
            Object.DestroyImmediate(shot);Object.DestroyImmediate(sky);RenderTexture.ReleaseTemporary(rt);
        }
        Require(EditorSceneManager.previewSceneCount==prior,"physics scene leaked");
    }
}
