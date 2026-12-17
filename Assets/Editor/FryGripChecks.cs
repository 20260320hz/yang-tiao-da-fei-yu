using System;
using System.Reflection;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.InputSystem.EnhancedTouch;
using Luma;
using V=UnityEngine.Vector3;

// Batch entry point. No headset, capture, asset bake or production save.
public static class FryGripChecks {
    const BindingFlags Private=BindingFlags.Instance|BindingFlags.NonPublic;
    static void Need(bool condition,string why){
        if(!condition)throw new InvalidOperationException("FryGrip "+why);
    }
    public static void Run(){
        EditorSceneManager.OpenScene("Assets/Scenes/FirstLight.unity");
        var game=UnityEngine.Object.FindFirstObjectByType<FirstLight>();
        game.preview=true;game.Bind();game.SeedPreview(14476);
        EnhancedTouchSupport.Enable();
        try{Play(game);}
        finally{EnhancedTouchSupport.Disable();}
        Debug.Log("FryGrip PASS idle, hand/thumb loss, reacquire, tease, mouth, rescue priority, wave recall, cancel, refeed");
    }
    static void Play(FirstLight game){
        var type=typeof(FirstLight);
        object Read(string name)=>type.GetField(name,Private).GetValue(game);
        object Act(string name,params object[] args)=>type.GetMethod(name,Private).Invoke(game,args);
        bool On(string key)=>(bool)Read(key);
        int Held()=>(int)Read("gripped");
        int Slot()=>(int)type.GetProperty("OrchardSlot",Private).GetValue(game);
        string DNA()=>Convert.ToBase64String(((Genome)Read("friend")).Pack());
        float t=FirstLight.TutorialAt+.2f;
        void Tick(int steps=1){
            for(int i=0;i<steps;i++){
                t+=1f/30;game.Seek(t);Act("GuideFrame",t);
            }
        }
        var trace=type.GetField("leftOrchard",Private);
        void Finger(V p,float gap,bool tracked=true){
            object[] args={trace.GetValue(game),-10,tracked,p,gap,-1,t};
            Act("OrchardInput",args);trace.SetValue(game,args[0]);Tick();
        }
        Act("PlaceStage",new Pose(new V(.17f,1.4f,.28f),Quaternion.Euler(0,53,0)));
        Act("BeginArrival");
        game.Seek(t);game.Choose(0,t);Tick(84);
        Need(game.Step==FirstLight.Chapter.Hub && On("orchard") && Slot()==2,"no first bite");
        var tray=game.transform.Find("Wilds/Pantry");
        var banana=tray.Find("Snack2");
        string initial=DNA();
        for(int i=0;i<34;i++)Finger(banana.position,.075f);
        Need(Held()<0 && On("shopping") && Slot()==2,"hover grabbed food");
        foreach(bool wholeHand in new[]{true,false}){
            Finger(banana.position,.016f);
            Need(Held()==2,"pinch failed");
            Finger(banana.position,-1,!wholeHand);
            Need(Held()<0 && On("shopping"),"lost tracking threw food");
            Finger(banana.position,.016f);
            Need(Held()<0,"reacquired closed hand grabbed again");
            Finger(banana.position,.07f);
            Need(On("shopping") && DNA()==initial,"release changed genes after tracking loss");
        }
        // A native pointer can be cancelled mid-drag, too.
        Act("Carry",52,1302,banana.position,true,false,false);
        Act("Carry",52,-1,banana.position+tray.right*.1f,false,false,false);
        Act("Carry",52,-1,banana.position,false,true,false);
        Tick(2);Need(Held()<0 && On("shopping") && DNA()==initial,"pointer cancel");
        Finger(banana.position,.075f);Finger(banana.position,.017f);
        V hand=banana.localPosition;
        foreach(float side in new[]{-1f,1f,-1f}){
            for(int i=0;i<16;i++){
                hand.x=Mathf.MoveTowards(hand.x,side*.36f,.075f);
                Finger(tray.TransformPoint(hand),.016f);
            }
            Need(Held()==2 && side*(float)Read("lureSide")>.45f,"lure response");
        }
        Finger(tray.TransformPoint(hand),.071f);
        Need(!On("shopping") && (int)Read("pickedSnack")==2,"release");
        void Catch(Transform food){
            int contacts=0;
            for(int i=0;i<40 && (int)Read("pickedSnack")>=0;i++){
                float age=(float)Read("approaching");
                if(age>.06f){
                    float gap=V.Distance(food.position,(V)Act("DinerMouth"));
                    if(gap>.12f)Need(food.localScale.x>.16f,"vanished before reaching lips");
                    if(age>.91f && age<1.035f){
                        Need(gap<.004f && food.localScale.x>0,"missed moving mouth");
                        contacts++;
                    }
                }
                Tick();
            }
            Need(contacts>=2 && (int)Read("pickedSnack")<0,"no swallow");
        }
        Catch(banana);Need(game.Trial==1 && initial!=DNA(),"first bite not counted");
        Tick(59);
        object prank=Read("prank");
        object Event(string key)=>prank.GetType().GetField(key).GetValue(prank);
        Need((bool)Event("live"),"no rescue");
        Act("WaveFood",1f);
        Need((float)Event("rescue")>=0 && !On("shopping"),"food stole rescue");
        Tick(54);
        string once=DNA();
        void Summon(){
            for(int i=0;i<4;i++)Finger(tray.TransformPoint(new V(-.18f+i*.08f,.79f,.35f)),.076f);
            Need(On("orchard") && On("shopping"),"cannot summon a second meal");
            Act("ReleaseWorld",1302);
            Need(On("shopping") && Held()<0,"wave also fed the fish");
            Tick(12);
        }
        Summon();
        Act("ReleaseWorld",1302);Tick(9);Act("Key",0,t);Tick(21);
        Need(DNA()==once && !On("shopping") && (int)Read("pickedSnack")<0,"cancelled meal counted");
        Summon();
        Tick(16);Act("WaveFood",-1f);Tick(3);
        Need(Slot()==1,"second meal not swappable");
        Act("ReleaseWorld",1301);Tick();
        Catch(tray.Find("Snack1"));
        Need(game.Trial==2 && DNA()!=once,"second bite not counted");
    }
}
