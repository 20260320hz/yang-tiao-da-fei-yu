using System;
using System.IO;
using System.Reflection;
using UnityEditor.SceneManagement;
using UnityEngine;
using Luma;
using Object=UnityEngine.Object;
using V=UnityEngine.Vector3;

// Batch only. The screenshots come from live physics events, never staged poses.
public static class BattleViewReview {
    const BindingFlags Flags=BindingFlags.Instance|BindingFlags.NonPublic;
    const string Scene="Assets/Scenes/FirstLight.unity",Folder="Logs/BattleView/";
    static void Need(bool condition,string why){
        if(!condition)throw new InvalidOperationException("BattleViewReview "+why);
    }
    public static void Run(){
        Need(Application.isBatchMode,"use batch mode");
        Directory.CreateDirectory(Folder);
        EditorSceneManager.OpenScene(Scene);
        int previews=EditorSceneManager.previewSceneCount;
        var game=Object.FindFirstObjectByType<FirstLight>();
        game.preview=true;game.Bind();game.SeedPreview(8246);
        var type=game.GetType();
        object Act(string name,params object[] args)=>type.GetMethod(name,Flags).Invoke(game,args);
        object Read(string name)=>type.GetField(name,Flags).GetValue(game);
        Transform Find(string path)=>game.transform.Find(path);
        bool On(string path)=>Find(path).gameObject.activeInHierarchy;
        var camera=Camera.main;
        var previous=camera.targetTexture;var active=RenderTexture.active;
        var rt=RenderTexture.GetTemporary(960,640,24,RenderTextureFormat.ARGB32,RenderTextureReadWrite.Default,2);
        var image=new Texture2D(rt.width,rt.height,TextureFormat.RGB24,false);
        var eyes=new Pose(new V(.12f,1.06f,-.08f),Quaternion.Euler(7,24,0));
        var horizon=Find("Horizon").GetComponent<MeshRenderer>();
        var sky=Object.Instantiate(horizon.sharedMaterial);horizon.sharedMaterial=sky;
        type.GetField("sky",Flags).SetValue(game,sky);
        TideDuel duel=null;
        float time=FirstLight.TutorialAt+.3f;
        void Tick(int frames,float delta=.05f){
            while(frames-->0){time+=delta;game.Seek(time);Act("GuideFrame",time);}
        }
        void Snapshot(string name){
            camera.Render();RenderTexture.active=rt;
            image.ReadPixels(new Rect(0,0,rt.width,rt.height),0,0,false);
            File.WriteAllBytes(Folder+name+".jpg",image.EncodeToJPG(94));
            Debug.Log($"BattleViewReview {name} at {duel.Time:F3}s");
        }
        bool block=false,impact=false,opening=false,close=false;
        const string Face="Voyage/Forum/Runner0/Lineage/Fry/Head/";
        const string Inset="Voyage/Closeup0/Bust/Fry/Head/";
        string[] parts={"BrowL","BrowR","BlinkLids","SmileLids"};
        int expressions=0;
        void CheckFace(){
            if(!Find(Face+"BlinkLids").parent.gameObject.activeInHierarchy)return;
            bool visible=Find(Inset+"BlinkLids").parent.gameObject.activeInHierarchy;
            for(int n=0;n<parts.Length;n++){
                bool active=On(Face+parts[n]);
                if(visible)Need(active==On(Inset+parts[n]),"portrait out of sync "+parts[n]);
                if(!active)continue;
                if(!close && visible){Snapshot("Close");close=true;}
                if((expressions&(1<<n))==0 && n!=1)Snapshot(parts[n]);
                expressions|=1<<n;
            }
            Need(On(Face+"BrowL")==On(Face+"BrowR") &&
                 !(On(Face+"BlinkLids") && On(Face+"SmileLids")),"layer conflict");
        }
        try{
            camera.targetTexture=rt;
            camera.transform.SetPositionAndRotation(eyes.position,eyes.rotation);
            Act("PlaceStage",eyes);Act("BeginArrival");game.Seek(time);game.Choose(0,time);Tick(50);
            var slot=(int)type.GetProperty("OrchardSlot",Flags).GetValue(game);
            Act("ThrowSnack",1300+slot);Tick(270);
            for(int pass=0;pass<8 && (!block || !impact || expressions!=15 || !close);pass++){
                Need((bool)Act("StartQuest",time),"trial unavailable");
                duel=(TideDuel)Read("duel");
                int seen=0;
                var last=new TideDuel.Blow[2];
                last[0].when=last[1].when=-1;
                for(int frame=0;frame<1000 && !duel.Finished;frame++){
                    Tick(1,1f/30);
                    Need(camera.transform.position==eyes.position && camera.transform.rotation==eyes.rotation,"camera moved");
                    Need(!On("Voyage/Title") && !On("Nova") && !On("Front"),"legacy layer");
                    int banners=(On("ReefTrial")?1:0)+(On("Voyage/Dispatch")?1:0)+(On("TideDesk/Booth")?1:0);
                    Need(banners<=1,"overlapping headlines");
                    if(!opening && frame==11){
                        Need(On("ReefTrial/Line0") && banners==1,"missing opponent");
                        Snapshot("Opening");opening=true;
                    }
                    while(seen<duel.events.Count){
                        var e=duel.events[seen++];last[e.side]=e;
                    }
                    for(int i=0;i<2;i++){
                        Need(!On("Voyage/Action"+i) || !On("Voyage/Answer"+i),"duplicate fighter text");
                        Need(!On("Voyage/Flow"+i+"/Splinters"),"radial flash");
                        var hit=last[i];
                        float age=duel.Time-hit.when;
                        if(age<.065f || age>.114f)continue;
                        string root="Voyage/Forum/Runner"+i+"/Signs/";
                        bool shell=On("Voyage/Flow"+i+"/Break");
                        bool shards=On(root+"Splinters"),floor=On(root+"Rill");
                        if(hit.blocked){
                            Need(shell && !shards && !floor,"blocked attack exploded");
                            if(!block)Snapshot("Block");
                            block=true;
                        }else if(hit.ram || hit.charged){
                            Need(!shell && shards && floor,"heavy strike lost its directional cue");
                            if(!impact)Snapshot("Impact");
                            impact=true;
                        }
                    }
                    if(!duel.Finished)CheckFace();
                    if(opening && block && impact && expressions==15 && close && duel.Time>3.5f)break;
                }
                Act("GoHome",time);Tick(2);
            }
            Need(opening && block && impact,"missing event capture");
            Need(expressions==15 && close,"expressions "+expressions+" inset "+close);
        }finally{
            duel?.Dispose();
            camera.targetTexture=previous;RenderTexture.active=active;RenderTexture.ReleaseTemporary(rt);
            Object.DestroyImmediate(image);Object.DestroyImmediate(sky);
            EditorSceneManager.OpenScene(Scene);
        }
        Need(EditorSceneManager.previewSceneCount==previews,"physics scene leaked");
        Debug.Log("BattleViewReview PASS fixed view, no stacked headings, shield ripple, reactions and synchronised inset");
    }
}
