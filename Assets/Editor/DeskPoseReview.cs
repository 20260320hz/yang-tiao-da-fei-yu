using System;
using System.Reflection;
using UnityEditor.SceneManagement;
using UnityEngine;
using Luma;
using V=UnityEngine.Vector3;

// The player can look away. Controls, colliders and the world stay put until
// deliberate recentering. Only test viewport bounds while facing the desk.
public static class DeskPoseReview {
    const string Scene="Assets/Scenes/FirstLight.unity";
    const BindingFlags Flags=BindingFlags.Instance|BindingFlags.NonPublic;
    static void Need(bool ok,string why){
        if(!ok)throw new InvalidOperationException("DeskPoseReview "+why);
    }
    public static void Hands(){
        SystemHandReview.Run();
        Run();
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
            var seated=new Pose(new V(.12f,1.06f,.23f),Quaternion.Euler(0,24,0));
            var eyes=seated;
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
                var ray=key.position-eyes.position;
                Need(ray.magnitude<=.43f,"beyond reach "+id);
                // A seated player can stop 4 cm in front of the label. The
                // same key must still accept gaze selection without reaching.
                var near=key.position-key.forward*.04f;
                Need(V.Distance(near,eyes.position)<=.37f && (int)Act("Contact",near,0f)==id+10,"short reach "+id);
                var aim=new Pose(eyes.position,Quaternion.LookRotation(ray));
                Need((int)Act("KeyAim",aim)==id+10 && (int)Act("Pick",key)==id+10,"remote "+id);
                var box=key.GetComponent<BoxCollider>();
                Need(box.size.y*key.lossyScale.y>=.026f,"small target "+id);
                for(int i=0;i<8;i++){
                    var corner=new V((i&1)-.5f,((i>>1)&1)-.5f,((i>>2)&1)-.5f);
                    var point=key.TransformPoint(box.center+V.Scale(box.size,corner));
                    var v=Quaternion.Inverse(eyes.rotation)*(point-eyes.position);
                    Need(v.z>.30f && v.magnitude<=.43f && Mathf.Abs(v.x/v.z)<.59f && Mathf.Abs(v.y/v.z)<.405f,
                        "clipped "+id+" "+v.ToString("F3"));
                }
            }
            Action Pin(int id){
                var key=desk.Find("Key"+id);
                var box=key.GetComponent<BoxCollider>();
                var matrix=key.localToWorldMatrix;
                var size=box.size;var centre=box.center;
                var hit=key.TransformPoint(centre);
                return ()=>{
                    Need(key.gameObject.activeInHierarchy && box.enabled,"lost control "+id);
                    var current=key.localToWorldMatrix;
                    for(int n=0;n<16;n++)Need(Mathf.Abs(current[n]-matrix[n])<.0001f,"button moved "+id);
                    Need(box.size==size && box.center==centre && V.Distance(key.TransformPoint(box.center),hit)<.0001f,
                        "collider moved "+id);
                    Need((int)Act("Contact",hit,0f)==id+10,"stationary fingertip lost "+id);
                };
            }
            void Stress(bool frozen,Action check){
                if(Array.IndexOf(Environment.GetCommandLineArgs(),"-stressDesk")<0)return;
                var fixedStage=c.transform.localToWorldMatrix;
                var fixedPanel=desk.localToWorldMatrix;
                // Reproduce chasing a button with the head, including long
                // nods. Test both the live egg and paused controls.
                // Never move the HMD or write a live save.
                int samples=0,overlays=0,aims=0;
                var target=desk.Find(frozen?"Key5":"Key1");
                var stageFrame=(Action<Pose,float,float>)Delegate.CreateDelegate(
                    typeof(Action<Pose,float,float>),c,type.GetMethod("FrameStage",Flags));
                var guide=(Action<float>)Delegate.CreateDelegate(
                    typeof(Action<float>),c,type.GetMethod("GuideFrame",Flags));
                var original=eyes;
                foreach(int rate in new[]{30,60,72,90,120}){
                    float delta=1f/rate;
                    for(int i=0;i<360*rate;i++){
                        float seconds=i*delta;
                        float nod=39f*(1-Mathf.Cos(seconds*1.21f));
                        float turn=153f*Mathf.Sin(seconds*.37f);
                        float up=.65f*Mathf.SmoothStep(0,1,.5f-.5f*Mathf.Cos(seconds*.62f));
                        eyes.position=seated.position+seated.rotation*new V(.06f*Mathf.Sin(seconds),up,.038f*Mathf.Cos(seconds));
                        eyes.rotation=seated.rotation*Quaternion.Euler(nod,turn,7*Mathf.Cos(seconds));
                        if(frozen && i%(rate*12)==0){
                            // Losing and regaining focus while paused can come
                            // in either order. Confirm that the menu survives.
                            bool first=overlays++%2==0;
                            Act(first?"OnApplicationFocus":"OnApplicationPause",!first);
                            Act(first?"OnApplicationPause":"OnApplicationFocus",first);
                            Act(first?"OnApplicationFocus":"OnApplicationPause",first);
                            Need((bool)Act("get_Suspended"),"resumed on one signal");
                            Act(first?"OnApplicationPause":"OnApplicationFocus",!first);
                            Need(!(bool)Act("get_Suspended"),"stuck suspended");
                        }
                        if(i%rate==0){
                            var ray=new Pose(eyes.position,Quaternion.LookRotation(target.position-eyes.position));
                            Need((int)Act("KeyAim",ray)==(frozen?15:11),"cannot aim after standing");
                            aims++;
                        }
                        if(!frozen)time+=delta;
                        stageFrame(i%(rate*7)==1?default:eyes,time,delta);
                        c.Seek(time);guide(time);check();samples++;
                        Need(c.transform.localToWorldMatrix==fixedStage && desk.localToWorldMatrix==fixedPanel,"anchor drift");
                    }
                }
                eyes=original;
                Debug.Log($"DeskStress PASS paused={frozen} seconds=1800 frames={samples} focusCycles={overlays} aimRays={aims}");
            }
            // Suspending the opening must preserve its position even if
            // Unity delivers the focus and background callbacks out of order.
            foreach(bool focusFirst in new[]{true,false}){
                Write("begun",true);Write("start",5f);c.preview=false;
                try{
                    Write(focusFirst?"focusLost":"appPaused",true);Act("SystemTransition",false,7.3f);
                    Write(focusFirst?"appPaused":"focusLost",true);Act("SystemTransition",true,8f);
                    Write(focusFirst?"focusLost":"appPaused",false);Act("SystemTransition",true,13f);
                    Need((bool)type.GetField("systemHold",Flags).GetValue(c),"resumed before both cleared");
                    Write(focusFirst?"appPaused":"focusLost",false);Act("SystemTransition",true,19f);
                    float start=(float)type.GetField("start",Flags).GetValue(c);
                    Need(Mathf.Abs(19f-start-2.3f)<.001f,"opening jumped across system overlay");
                }finally{c.preview=true;Write("begun",false);}
            }
            // Identity tracking may precede the floor. Acquire the real pose
            // in the opening blackout, before any interactive page appears.
            Act("PlaceStage",Pose.identity);Act("BeginArrival");
            foreach(float at in new[]{2f,5f,8f}){
                Act("Layout",at);
                foreach(int key in new[]{1,2}){
                    var button=desk.Find("Key"+key);
                    Need(button.gameObject.activeInHierarchy && (int)Act("Pick",button)==key+10 &&
                        (int)Act("Contact",button.position,0f)==key+10,"film key "+key);
                }
                Need((int)Act("Pick",c.transform.Find("Seed"))==-1,"egg before reveal");
                Act("Key",1,at);Need(desk.Find("Key3").gameObject.activeInHierarchy,"intro pause");
                Act("Key",3,at);
            }
            Act("OnApplicationFocus",false);
            Act("FrameStage",new Pose(V.right*2,Quaternion.identity),7.56f,1f/60);
            Need(Mathf.Abs(c.transform.position.x)<.005f,"anchored to OS overlay");
            Act("OnApplicationFocus",true);
            Act("FrameStage",eyes,7.60f,1f/60);Tick(4);Visible(1);
            Stress(false,Pin(1));
            Write("lastKey",1f);
            Need(!(bool)Act("Debounced",10,true,1.25f) && (bool)Act("Debounced",10,false,1.25f),
                "quick physical Back lost or fallback fired twice");
            Write("lastBack",1.25f);
            Need((bool)Act("Debounced",10,true,1.4f),"physical Back fired twice");
            Write("lastKey",-10f);Write("lastBack",-10f);
            Need(Mathf.Abs(c.transform.position.y)<.005f,"seated floor not acquired during blackout");
            c.Choose(0,time);Tick(156);Act("Key",0,time);Tick(10);
            Need(c.Step==FirstLight.Chapter.Hub,"missing hub");
            Write("teachingMeal",false);
            Act("Key",63,time);Tick(2);
            Visible(63);Visible(11);
            for(int i=0;i<64;i++)if(desk.Find("Key"+i).gameObject.activeInHierarchy)Visible(i);
            Act("Key",63,time);Tick(2);
            Write("challenge",1);Act("Layout",time);
            var portal=c.transform.Find("ReefTrial/Portal");
            Need(portal.gameObject.activeInHierarchy && V.Distance(portal.position,eyes.position)<=.43f,"trial reach");
            Need((int)Act("Contact",portal.position-portal.forward*.04f,0f)==1188,"trial touch");
            Need((int)Act("Contact",portal.position-portal.forward*.065f,0f)!=1188,"trial overshoot");
            Need((int)Act("WorldTarget",portal)==1188,"trial remote");
            Write("challenge",0);Act("Layout",time);
            var world=c.transform.localToWorldMatrix;
            var anchor=desk.localToWorldMatrix;
            void Still(int frames,Action check){
                for(int frame=0;frame<frames;frame++){
                    Tick(1);check();
                    var stage=c.transform.localToWorldMatrix;
                    var panel=desk.localToWorldMatrix;
                    for(int n=0;n<16;n++){
                        Need(Mathf.Abs(stage[n]-world[n])<.0001f,"world followed headset");
                        Need(Mathf.Abs(panel[n]-anchor[n])<.0001f,"desk followed headset");
                    }
                }
            }
            Action hub=Pin(0)+Pin(1)+Pin(63);
            for(int pitch=0;pitch<=50;pitch+=5){
                eyes.rotation=seated.rotation*Quaternion.Euler(pitch,0,0);
                Still(4,hub);
            }
            Still(48,hub);
            eyes.rotation=seated.rotation*Quaternion.Euler(0,150,0);Still(55,hub);
            eyes.position+=seated.rotation*new V(.11f,-.16f,.18f);
            eyes.rotation=seated.rotation*Quaternion.Euler(33,8,0);Still(48,hub);
            Write("pokePhase",1);eyes.position+=V.left*.13f;Still(36,hub);
            Write("pokePhase",0);
            Act("Key",1,time);
            Action paused=Pin(3)+Pin(5)+Pin(6);
            foreach(int pitch in new[]{0,50,0,42,0}){
                eyes.rotation=seated.rotation*Quaternion.Euler(pitch,0,0);
                Still(36,paused);
            }
            // Use the actual suspend/resume callback only while already paused.
            // There is no live gameplay or save operation in this branch.
            Write("begun",true);c.preview=false;
            try{Act("OnApplicationPause",true);Act("OnApplicationPause",false);}
            finally{c.preview=true;Write("begun",false);}
            Stress(true,paused);
            eyes.position.y=1.71f;eyes.rotation=Quaternion.Euler(0,-53,0);
            Still(60,paused);
            Act("Key",3,time);Still(60,hub);
            var camera=Camera.main.transform;
            Act("Key",1,time);Tick(2);
            camera.SetPositionAndRotation(eyes.position,Quaternion.Euler(89,-53,0));
            Act("Key",5,time);Still(5,paused);
            camera.SetPositionAndRotation(eyes.position,eyes.rotation);
            Act("Key",5,time);Tick(3);
            Need(V.Distance(c.transform.position,world.MultiplyPoint3x4(V.zero))>.1f,"manual recenter ignored");
            Visible(0);Visible(1);Visible(63);
            Act("Key",1,time);Tick(2);Visible(3);Visible(5);Visible(6);
            Debug.Log("DeskPoseReview PASS seated short reach, trial, remote, fixed buttons and colliders through nod, turn, lean, pause and resume, explicit recenter");
        }finally{EditorSceneManager.OpenScene(Scene);}
    }
}
