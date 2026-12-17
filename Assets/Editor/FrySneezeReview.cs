using System;
using System.IO;
using System.Reflection;
using UnityEditor.SceneManagement;
using UnityEngine;
using Luma;
using Object=UnityEngine.Object;
using V=UnityEngine.Vector3;

public static class FrySneezeReview {
    const BindingFlags Hidden=BindingFlags.Instance|BindingFlags.NonPublic;
    const string Folder="Logs/FrySneeze/",Scene="Assets/Scenes/FirstLight.unity";
    static void Need(bool ok,string why){if(!ok)throw new InvalidOperationException("Sneeze "+why);}
    public static void Run(){
        Need(Application.isBatchMode,"batch only");
        Directory.CreateDirectory(Folder);
        int seen=0;
        for(int n=1;seen!=15 && n<512;n++){
            uint seed=(uint)new System.Random(n).Next();
            int kind=FryTemper.Kind(new Genome{seed=seed,origin=((ulong)seed<<32)|0x52f711u});
            if((seen&(1<<kind))!=0)continue;
            Visit(n,kind);seen|=1<<kind;
        }
        Need(seen==15,"missing temperament");
        EditorSceneManager.OpenScene(Scene);
        Debug.Log("FrySneezeReview PASS 4 temperaments, visitor gaze, face anchor, pause, poke, stroke, heart, cooldown and departure");
    }
    static void Visit(int seed,int kind){
        EditorSceneManager.OpenScene(Scene);
        var c=Object.FindFirstObjectByType<FirstLight>();c.preview=true;c.Bind();c.SeedPreview(seed);
        object Read(string key)=>typeof(FirstLight).GetField(key,Hidden).GetValue(c);
        object Act(string key,params object[] a)=>typeof(FirstLight).GetMethod(key,Hidden).Invoke(c,a);
        var target=c.transform.Find("Wilds/Nuzzle");
        var head=c.transform.Find("Garden/Cub/Lineage/Fry/Head");
        var camera=Camera.main;
        var eye=new Pose(new V(.12f,1.52f,.22f),Quaternion.Euler(0,18,0));
        Act("PlaceStage",eye);
        camera.transform.SetPositionAndRotation(eye.position,eye.rotation*Quaternion.Euler(16,0,0));
        var old=RenderTexture.active;var prior=camera.targetTexture;
        var rt=RenderTexture.GetTemporary(960,720,24,RenderTextureFormat.ARGB32,RenderTextureReadWrite.Default,2);
        var shot=new Texture2D(960,720,TextureFormat.RGB24,false);
        float time=FirstLight.TutorialAt+.2f;
        void Tick(int n){while(n-->0){time+=1/30f;c.Seek(time);Act("GuideFrame",time);}}
        float Age()=>(float)Read("sneezeAge");
        void At(float mark){
            for(int i=0;i<189 && Age()<mark;i++)Tick(1);
            Need(Mathf.Abs(Age()-mark)<.036f,"missed beat "+mark+" age="+Age());
            var face=c.transform.InverseTransformPoint(target.position);
            Need(V.Distance(face,new V(0,(float)Read("eyeY")-.12f,.42f))<.002f &&
                 V.Distance(head.TransformPoint(new V(0,.239f,-.317f)),target.position)<.002f,"contact moved");
        }
        void Snap(string name){
            camera.Render();RenderTexture.active=rt;shot.ReadPixels(new Rect(0,0,960,720),0,0,false);
            File.WriteAllBytes(Folder+kind+"-"+name+".jpg",shot.EncodeToJPG(92));
        }
        try{
            camera.targetTexture=rt;camera.fieldOfView=58;
            Act("BeginArrival");c.Seek(time);c.Choose(0,time);c.SeedPreview(seed);Tick(96);
            Act("Key",0,time);Tick(8);
            var fish=(Genome)Read("friend");
            string before=Convert.ToBase64String(fish.Pack());
            if(kind==FryTemper.Showoff){
                Act("RemoteGreeting");Tick(39);Act("RemoteGreeting");Tick(41);
                Need((int)Read("pokePhase")==5 && Age()<0,"interrupted heart");
            }else Need((bool)Act("Greet",target),"cannot visit");
            At(.55f);
            Need((int)Read("sneezeMood")==kind,"wrong temperament");
            if(kind==FryTemper.Hungry){
                Snap("Inhale");float age=Age();
                Act("Key",1,time);c.Seek(time+.5f);Need(Age()==age,"advanced in pause");
                Act("Key",3,time);
            }
            At(.77f);
            Need(head.Find("BlinkLids").gameObject.activeInHierarchy,"eyes open");
            if(kind==FryTemper.Hungry)Snap("Sneeze");
            At(1.39f);Snap("Recover");
            Need(head.Find("SmileLids").gameObject.activeInHierarchy && before==Convert.ToBase64String(fish.Pack()) &&
                 (int)Read("caresses")==0,"lost smile or changed pet");
            if(kind==FryTemper.Shy){
                Act("RemoteGreeting");Tick(3);
                Need((int)Read("pokePhase")==4 && Age()>=1.84f,"blocked tease");
            }else if(kind==FryTemper.Cuddly){
                Act("Greet",target);Tick(3);
                Need((int)Read("caresses")==1 && Age()>=1.84f,"blocked stroke");
            }else{
                Tick(169);Need(!(bool)Read("greeting"),"extended visit");
                Need((bool)Act("Greet",target) && Age()>=1.84f,"repeated surprise");
                Tick(35);
                var anchor=target.position;
                var desk=c.transform.Find("TideDesk/Key0").localToWorldMatrix;
                foreach(int side in new[]{-1,1}){
                    var offset=new Pose(eye.position+eye.rotation*V.right*(side*.144f),eye.rotation);
                    typeof(FirstLight).GetField("lastPose",Hidden).SetValue(c,offset);
                    Tick(18);
                    Need(side*(float)Read("watchYaw")< -11,"looked away from visitor");
                    Need(V.Distance(anchor,target.position)<.002f && desk==c.transform.Find("TideDesk/Key0").localToWorldMatrix,
                        "moved contact while looking");
                    if(kind==FryTemper.Hungry)Snap(side<0?"LookLeft":"LookRight");
                }
            }
        }finally{
            camera.targetTexture=prior;RenderTexture.active=old;
            RenderTexture.ReleaseTemporary(rt);Object.DestroyImmediate(shot);
        }
    }
}
