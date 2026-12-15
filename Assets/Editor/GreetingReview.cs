using System;
using System.IO;
using System.Reflection;
using UnityEditor.SceneManagement;
using UnityEngine;
using Luma;
using Object=UnityEngine.Object;

public static class GreetingReview {
    const BindingFlags flags=BindingFlags.Instance|BindingFlags.NonPublic;
    static void Check(bool ok,string error){if(!ok)throw new InvalidOperationException(error);}
    public static void Remake(){ReefMaker.BakeRange();Run();}
    public static void Sweep(){
        Run();RangeReview.Run();VerifyVisitors.Suite();GardenJourneys.Run();
    }
    public static void Run(){
        if(!Application.isBatchMode)throw new Exception("Batch only");
        const string path="Assets/Scenes/FirstLight.unity";
        EditorSceneManager.OpenScene(path);
        var c=Object.FindFirstObjectByType<FirstLight>();c.preview=true;c.Bind();c.SeedPreview(737);
        var type=c.GetType();
        object Read(string key)=>type.GetField(key,flags).GetValue(c);
        object Act(string key,params object[] a)=>type.GetMethod(key,flags).Invoke(c,a);
        var dome=c.transform.Find("Horizon").GetComponent<MeshRenderer>();
        var sky=Object.Instantiate(dome.sharedMaterial);dome.sharedMaterial=sky;type.GetField("sky",flags).SetValue(c,sky);
        var cam=Camera.main;var rot=cam.transform.rotation;
        var rt=RenderTexture.GetTemporary(1280,800,24,RenderTextureFormat.ARGB32,RenderTextureReadWrite.Default,2);
        var old=RenderTexture.active;cam.targetTexture=rt;
        var tex=new Texture2D(1280,800,TextureFormat.RGB24,false);
        float time=15.2f;
        void Step(float dt=1f/24){time+=dt;c.Seek(time);}
        void Click(int n){
            var b=c.transform.Find("TideDesk/Key"+n);
            Check(b.gameObject.activeInHierarchy && (int)Act("Pick",b)==10+n && (int)Act("Contact",b.position,0f)==10+n,"Key "+n);
            Act("Key",n,time);Step();
        }
        const string dest="Logs/OpenHabitat/";
        Directory.CreateDirectory(dest);
        bool movie=Array.IndexOf(Environment.GetCommandLineArgs(),"-bondMovie")>=0;
        int frames=0;
        void Snap(string name){
            cam.Render();RenderTexture.active=rt;
            tex.ReadPixels(new Rect(0,0,1280,800),0,0,false);
            File.WriteAllBytes(dest+name+".jpg",tex.EncodeToJPG(92));
        }
        void Render(){if(movie)Snap($"hello-{frames++:D4}");}
        try{
            c.Seek(time);c.Choose(0,time);Step(2);c.Choose(1,time);Step(.58f);
            var garden=c.transform.Find("Garden");
            var pet=garden.Find("Cub");
            var wilds=c.transform.Find("Wilds");
            bool Active(Transform t)=>t.gameObject.activeInHierarchy;
            var target=wilds.Find("Nuzzle");
            var habitat=Read("habitat");
            float Habitat(string field)=>(float)habitat.GetType().GetField(field).GetValue(habitat);
            string Signature()=>Convert.ToBase64String(((Genome)Read("friend")).Pack());
            var sounds=new System.Collections.Generic.List<string>();
            c.previewSignal=name=>sounds.Add(name);
            Check(Active(target),"No contact");
            Check(!(bool)Act("Greet",garden.Find("Fruit2")),"Wrong target");
            void Touch(){
                Physics.SyncTransforms();
                var ray=new Ray(cam.transform.position,target.position-cam.transform.position);
                Check(Physics.Raycast(ray,out var hit,10) && hit.transform==target,
                    "Pet hidden by "+(hit.transform?hit.transform.name:"empty"));
                Check((bool)Act("Greet",target),"No response");
            }
            void Advance(int n){
                for(int f=0;f<n;f++){Step();Render();}
            }
            for(int biome=0;biome<3;biome++){
                if(biome>0)Click(23+biome);
                Advance(19);
                string genome=Signature();
                float elapsed=Habitat("time"),work=Habitat("work");
                Touch();Advance(32);
                Check((bool)Read("greeting") && !Active(garden.Find("Fruit2")),"No greeting");
                Snap("visit"+biome);
                if(biome==0){
                    var tip=c.transform.InverseTransformPoint(target.position)+new Vector3(.05f,.05f,-.12f);
                    Act("PetByHand",true,tip);
                    Advance(12);Snap("snuggle");
                    Act("PetByHand",true,tip);
                    Check((int)Read("caresses")==1,"Idle hand repeating");
                    Act("PetByHand",false,tip);
                    Advance(7);
                    Act("PetByHand",true,tip);
                    Advance(23);Snap("answer");
                    Check((int)Read("caresses")==2 && Active(wilds.Find("Chirp0")),"No beat");
                    Advance(40);
                    Check(sounds.Contains("Hello") && sounds.Contains("Purr") && sounds.Contains("Trill"),"Missing call");
                    Click(1);
                    var place=pet.position;
                    Check(!(bool)Act("Greet",target) && !Active(pet),"Pet under menu");
                    Step(4);time-=4;
                    Check(pet.position==place,"Drift");
                    Click(3);Advance(7);
                }else{
                    Touch();Advance(8);
                    Check((int)Read("caresses")==1,"Pointing failed");
                    if(biome==1){
                        Touch();Advance(30);
                        Check((int)Read("caresses")==2 && sounds.FindAll(x=>x=="Trill").Count==2,"Fast rhythm lost");
                    }else Advance(10);
                    Snap("purr"+biome);
                }
                Check(elapsed==Habitat("time") && work==Habitat("work") && genome==Signature(),"Unwanted growth");
                if(biome==1)Advance(154);
                else Click(29);
                Advance(31);
                Check(!(bool)Read("greeting") && Active(garden.Find("Beacon")),"Return");
            }
            Click(27);Advance(68);
            Act("Greet",target);Advance(77);
            Check((bool)Read("greeting") && !(bool)Read("roaming"),"Recall");
            Click(0);Advance(34);
            Check(!(bool)Read("greeting") && Active(garden.Find("Fruit4")),"Back");
            Click(10);Check(!Active(target),"Hitbox in fight");
            Debug.Log($"RangeTest greeting PASS biomes=3 nearby+ray+echo+pause+timeout+recall+back frames={frames}");
        }finally{
            cam.transform.rotation=rot;cam.targetTexture=null;RenderTexture.active=old;
            RenderTexture.ReleaseTemporary(rt);Object.DestroyImmediate(tex);Object.DestroyImmediate(sky);
            EditorSceneManager.OpenScene(path);
        }
    }
}
