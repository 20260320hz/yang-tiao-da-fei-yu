using System;
using System.Reflection;
using UnityEditor.SceneManagement;
using UnityEngine;
using Luma;
using V=UnityEngine.Vector3;

// Simulate an eye-origin start, a seated floor origin and a posture change
// without an attached headset. Test actual collider corners and input routes.
public static class DeskPoseReview {
    const string Scene="Assets/Scenes/FirstLight.unity";
    const BindingFlags Flags=BindingFlags.Instance|BindingFlags.NonPublic;
    static void Need(bool ok,string why){
        if(!ok)throw new InvalidOperationException("DeskPoseReview "+why);
    }
    public static void Run(){
        if(!Application.isBatchMode)throw new InvalidOperationException("Batch only");
        EditorSceneManager.OpenScene(Scene);
        try{
            var c=UnityEngine.Object.FindFirstObjectByType<FirstLight>();
            c.preview=true;c.Bind();c.SeedPreview(737);
            var type=typeof(FirstLight);
            object Act(string name,params object[] args)=>type.GetMethod(name,Flags).Invoke(c,args);
            void Write(string name,object v)=>type.GetField(name,Flags).SetValue(c,v);
            var desk=c.transform.Find("TideDesk");
            var eyes=new Pose(new V(.12f,0,.23f),Quaternion.Euler(0,24,0));
            float time=FirstLight.TutorialAt+.2f;
            void Tick(int count){
                while(count-->0){
                    time+=1f/60;
                    Act("FrameStage",eyes,time,1f/60);c.Seek(time);Act("GuideFrame",time);
                }
            }
            void Visible(int id){
                var key=desk.Find("Key"+id);
                Need(key.gameObject.activeInHierarchy,"missing "+id);
                Need((int)Act("Contact",key.position,0f)==id+10,"contact "+id);
                var box=key.GetComponent<BoxCollider>();
                for(int i=0;i<8;i++){
                    var corner=new V((i&1)-.5f,((i>>1)&1)-.5f,((i>>2)&1)-.5f);
                    var point=key.TransformPoint(box.center+V.Scale(box.size,corner));
                    var v=Quaternion.Inverse(eyes.rotation)*(point-eyes.position);
                    Need(v.z>0 && Mathf.Abs(v.x/v.z)<.59f && Mathf.Abs(v.y/v.z)<.405f,
                        "clipped "+id+" "+v.ToString("F3"));
                }
            }
            Act("PlaceStage",eyes);Act("BeginArrival");Tick(4);Visible(1);
            eyes.position.y=1.06f;Tick(60);Visible(1);
            Need(Mathf.Abs(c.transform.position.y)<.005f,"late floor origin");
            c.Choose(0,time);Tick(156);Act("Key",0,time);Tick(10);
            Need(c.Step==FirstLight.Chapter.Hub,"missing hub");
            Write("teachingMeal",false);
            var world=c.transform.position;
            eyes.position+=c.transform.rotation*new V(.11f,.02f,.18f);
            eyes.rotation=Quaternion.Euler(-17,35,0);Tick(83);
            Visible(0);Visible(1);Visible(63);
            Need(c.transform.position==world,"habitat moved with lean");
            var pause=desk.Find("Key1");
            var at=pause.position;
            Write("pokePhase",1);
            eyes.position+=V.left*.13f;Tick(36);
            Need(V.Distance(at,pause.position)<.0001f,"moved during poke");
            Write("pokePhase",0);
            Act("Key",1,time);Tick(3);Visible(3);Visible(5);Visible(6);
            eyes.position.y=1.71f;eyes.rotation=Quaternion.Euler(7,-53,0);
            Write("resumeStage",true);Tick(3);Visible(3);Visible(5);Visible(6);
            Act("Key",3,time);Tick(60);Visible(0);Visible(1);Visible(63);
            Debug.Log("DeskPoseReview PASS seated, late floor, lean, poke lock, menu resume and contact");
        }finally{EditorSceneManager.OpenScene(Scene);}
    }
}
