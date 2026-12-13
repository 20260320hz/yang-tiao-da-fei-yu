using System;
using System.IO;
using System.Reflection;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using Luma;
using Object=UnityEngine.Object;
using V=UnityEngine.Vector3;

// Batch entry point for the saved, upgraded opening, independent of a running editor window.
public static class VerifyTouchPaths
{
    static void Require(bool ok,string message){
        if(!ok)throw new InvalidOperationException(message);
    }
    static void Exercise(FirstLight c){
        const BindingFlags flags=BindingFlags.NonPublic|BindingFlags.Instance;
        var type=typeof(FirstLight);
        int Call(string key,params object[] args)=>(int)type.GetMethod(key,flags).Invoke(c,args);
        var seed=c.transform.Find("Seed");
        var tag=c.transform.Find("Dialogue/Line4");
        c.preview=true;c.Bind();c.Seek(13);
        c.Choose(0,13);
        Require(c.Step==FirstLight.Chapter.Shell && !tag.gameObject.activeInHierarchy,"Logo input");
        c.Seek(15.2f);
        var posture=type.GetMethod("CheckPosture",flags);
        void Measure(float height,int ticks){
            for(int j=0;j<ticks;j++)posture.Invoke(c,new object[]{height,.05f});
            c.Seek(15.2f);
        }
        float baseline=seed.position.y;
        Measure(0,12);Measure(1.46f,15);Measure(1.1f,6);
        Require(Mathf.Abs(baseline-seed.position.y)<.001f,"Tracking gap or brief lean moved egg");
        foreach(float height in new[]{1.10f,1.76f,1.52f}){
            Measure(height,12);
            var eyes=new V(0,height,0);
            float down=height-seed.position.y;
            Require(down>=.148f && down<=.164f && V.Distance(eyes,seed.position)<.6f,"Shell height/reach");
            Require(height-tag.position.y>.32f && V.Angle(seed.position-eyes,tag.position-eyes)>11,
                "Hint below egg");
            Require(Call("Contact",seed.position,0f)==0 && Call("Contact",tag.position,0f)==0,"Posture contact");
        }
        var head=new Pose(new V(0,1.52f,0),Quaternion.identity);
        Require(Call("Aim",head,false)==-1,"Passive forward gaze should not hatch");
        Require(Call("Pick",seed.GetChild(0))==0 && Call("Pick",tag)==0,"Target references");
        Require(Call("Contact",seed.position,0f)==0 && Call("Contact",tag.position,0f)==0,"Reachable hit regions");
        Require(Call("Contact",seed.position+V.right*.28f,0f)==-1,"Spurious contact");
        head.rotation=Quaternion.LookRotation(tag.position-head.position);
        Require(Call("Aim",head,false)==0,"Head target");
        Call("Hold",-1,.05f);
        for(int i=0;i<24;i++)Require(Call("Hold",0,.05f)==-1,"Early activation");
        Call("Hold",-1,.05f);
        for(int i=0;i<30;i++)Require(Call("Hold",0,.05f)==-1,"Interrupted hold");
        Require(Call("Hold",0,.06f)==0,"Dwell failed");
        var fingerType=type.GetNestedType("Finger",BindingFlags.NonPublic);
        object finger=Activator.CreateInstance(fingerType);
        int Sample(float gap,int id,bool away)=>(int)fingerType.GetMethod("Sample").Invoke(finger,new object[]{gap,id,0,away});
        Require(Sample(.08f,-1,true)<0 && Sample(.08f,0,false)==0 && Sample(.08f,0,false)<0,"Poke and stay");
        Require(Sample(.08f,-1,false)<0 && Sample(.08f,0,false)<0,"Contact jitter");
        Require(Sample(.08f,-1,true)<0 && Sample(.021f,-1,true)==0 && Sample(.022f,-1,true)<0,"Pinch edge");
        var tapType=type.GetNestedType("PendingTap",BindingFlags.NonPublic);
        object pending=Activator.CreateInstance(tapType);
        int Tap(bool begin,bool cancel,bool end,int hit,int point)=>
            (int)tapType.GetMethod("Sample").Invoke(pending,new object[]{4,begin,cancel,end,hit,point});
        Require(Tap(true,false,false,0,0)<0 && Tap(false,false,false,0,1)<0 &&
            Tap(false,false,true,0,-1)==1 && Tap(false,false,true,0,0)<0,"Stale press hit");
        Require(Tap(true,false,false,1,1)<0 && Tap(false,true,true,1,1)<0,"Canceled press");
        Require(Tap(true,false,true,1,-1)==1,"Short tap");
        c.Choose(0,15.2f);
        Require(c.Step==FirstLight.Chapter.Hatch,"One action must hatch");
        c.Choose(0,15.3f);
        c.Seek(16.91f);
        Require(c.Step==FirstLight.Chapter.Feed,"Expected feed");
        for(int i=0;i<2;i++){
            var pad=c.transform.Find("Voyage/Option"+i);
            Require(Call("Contact",pad.position,0f)==i && Call("Pick",pad)==i,"Choice region");
            head.rotation=Quaternion.LookRotation(pad.position-head.position);
            Require(Call("Aim",head,false)==i,"Choice dwell");
        }
        Require(Call("Contact",new V(0,1.363f,.576f),0f)==-1,"Overlap");
        for(int i=0;i<3;i++){c.Choose(i%2,17+2*i);c.Seek(18.6f+2*i);}
        Require(c.Step==FirstLight.Chapter.Match,"Growth");
        c.Choose(0,23f);c.Seek(23.2f);
        Require(c.Step==FirstLight.Chapter.Fight,"Match");
        c.Seek(24f);
        var ring=c.transform.Find("Voyage");
        Require(c.Step==FirstLight.Chapter.Fight && ring.Find("Health0").localPosition.z<1.2f &&
            ring.Find("Health1").localPosition.z<1.2f && ring.Find("Title").localPosition.z<1.2f,
            "Fight readout needs to stay in front of swimmers");
        c.Seek(60f);Require(c.Step==FirstLight.Chapter.Result,"Battle");
        c.Choose(0,61f);c.Seek(61.1f);
        Require(c.Step==FirstLight.Chapter.Feed,"Return");
        Debug.Log("[TouchCheck] PASS: seated/standing egg height, shell, tap, held contact, edge, dwell, left/right, cycle");
    }
    public static void Check(){
        string path="Assets/Scenes/FirstLight.unity";
        Require(Application.isBatchMode,"Run with -batchmode only");
        var scene=EditorSceneManager.OpenScene(path);
        if(Array.IndexOf(Environment.GetCommandLineArgs(),"-upgradeReef")>=0){
            ReefMaker.RebuildVoyage();
            Require(EditorSceneManager.SaveScene(scene),"Save touch geometry");
        }
        var actor=Object.FindFirstObjectByType<FirstLight>();
        Exercise(actor);
        // Discard the preview before validating or building.
        EditorSceneManager.OpenScene(path);
        if(Array.IndexOf(Environment.GetCommandLineArgs(),"-captureReef")>=0){
            CaptureCycle.Run(Object.FindFirstObjectByType<FirstLight>());
            EditorSceneManager.OpenScene(path);
        }
        FlowerProjectCheck.Run();
        Require(File.ReadAllText("Logs/FlowerCheck.txt").Contains("Android validation errors 0"),"Android validation");
        var ears=Object.FindObjectsByType<AudioListener>(FindObjectsSortMode.None);
        Require(ears.Length==1 && ears[0].enabled,"Audio listener");
        var cam=Object.FindFirstObjectByType<ByteDance.PICO.SpatialAdapter.SpatialCamera>();
        Require(cam && cam.Mode.ToString()=="Unconstrained","Full space");
        var def=new SerializedObject(AssetDatabase.LoadMainAssetAtPath("Assets/Settings/SpatialAdapterRuntimeSettings.asset"))
            .FindProperty("m_defaultSpatialCameraConfiguration").objectReferenceValue;
        Require(def && new SerializedObject(def).FindProperty("mode").enumValueIndex==1,"Default spatial camera");
        if(Array.IndexOf(Environment.GetCommandLineArgs(),"-buildOutput")>=0)PreludeAndroid.Build();
    }
}
