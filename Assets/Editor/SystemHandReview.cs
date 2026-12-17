using System;
using System.Reflection;
using ByteDance.PICO.SpatialAdapter;
using Luma;
using UnityEngine;
using UnityEngine.XR.Hands;
using V=UnityEngine.Vector3;

public static class SystemHandReview {
    public static void Run(){
        const BindingFlags flags=BindingFlags.Static|BindingFlags.NonPublic;
        var reserve=typeof(FirstLight).GetMethod("ReserveForSystem",flags,null,new[]{typeof(XRHand)},null);
        var shape=typeof(FirstLight).GetMethod("SystemHandShape",flags);
        if((bool)reserve.Invoke(null,new object[]{default(XRHand)}))throw new Exception("Missing hand blocked input");
        int checkedCount=0;
        foreach(bool right in new[]{true,false})
        foreach(float size in new[]{.8f,1f,1.19f})
        foreach(float tilt in new[]{0f,56f,-97f}){
            var rot=Quaternion.Euler(14,36,tilt);
            V origin=new V(.12f,1.31f,.22f);
            V P(float x,float y,float z=0)=>origin+rot*new V(right?x:-x,y,z)*size;
            V index=P(.031f,.155f),thumb=P(.09f,.102f);
            void Check(string label,bool expected,V first,V tip,float m,float r,float l,bool back=false){
                var eye=new Pose(P(0,.08f,back?.4f:-.4f),rot);
                var args=new object[]{right,eye,origin,P(.031f,.08f),P(-.031f,.08f),tip,first,
                    P(.01f,m),P(-.01f,r),P(-.031f,l)};
                if((bool)shape.Invoke(null,args)!=expected)throw new Exception("SystemHandReview "+label);
                checkedCount++;
            }
            Check("wave",true,index,thumb,.17f,.16f,.138f,true);
            Check("palm",true,P(.03f,.121f),thumb,.124f,.117f,.106f);
            Check("back",false,P(.03f,.121f),thumb,.124f,.117f,.106f,true);
            Check("point",false,index,thumb,.074f,.075f,.055f);
            Check("poke",false,P(.03f,.157f,-.046f),thumb,.093f,.09f,.076f);
            Check("pinch",false,index,P(.04f,.141f),.17f,.16f,.138f);
            Check("grip",false,P(.03f,.09f),thumb,.097f,.093f,.073f);
            Check("wave little hidden",true,index,thumb,.17f,.16f,float.NaN,true);
            Check("wave middle hidden",true,index,thumb,float.NaN,.16f,.138f,true);
            Check("relaxed ring hidden",true,P(.03f,.121f),thumb,.124f,float.NaN,.106f);
            Check("thumb hidden",true,index,P(float.NaN,0),.17f,.16f,.138f);
            Check("insufficient joints",false,index,thumb,float.NaN,float.NaN,.138f);
            Check("point little hidden",false,index,thumb,.074f,.075f,float.NaN);
            Check("pinch ring hidden",false,index,P(.04f,.141f),.17f,float.NaN,.138f);
            bool Stroke(V m,V thumbTip)=>(bool)typeof(FirstLight).GetMethod("PointingForBrow",flags)
                .Invoke(null,new object[]{origin,index,m,thumbTip});
            if(Stroke(P(.01f,.165f),thumb) || Stroke(P(.01f,.07f),index) ||
               !Stroke(P(.01f,.084f),thumb))throw new Exception("A wave must not stroke the brow");
        }
        var gate=typeof(FirstLight).GetNestedType("PalmGate",BindingFlags.NonPublic);
        object left=Activator.CreateInstance(gate),rightGate=Activator.CreateInstance(gate);
        bool Read(object g,bool palm,float gap,float now)=>(bool)gate.GetMethod("Read").Invoke(g,new object[]{palm,gap,V.forward,now});
        if(!Read(left,true,.09f,0) || !Read(left,false,.034f,.23f) ||
           !Read(left,false,.011f,.7f) || Read(rightGate,false,.01f,.71f) ||
           Read(left,false,.06f,.8f) || !Read(left,true,.06f,1) || Read(left,false,-1,2))
            throw new Exception("Home pinch escaped or other hand was locked");
        CheckInputEdges();
        CheckRouting();
        Debug.Log("SystemHandReview PASS poses="+checkedCount+" + thumb dropout, spatial IDs, native pinch, stale gaze, two hands, opposite-palm isolation, Home, cancel, resume, physical Back");
    }
    static void CheckInputEdges(){
        const BindingFlags flags=BindingFlags.Static|BindingFlags.NonPublic;
        var t=typeof(FirstLight);
        bool Id(int id)=>(bool)t.GetMethod("SpatialId",flags).Invoke(null,new object[]{id});
        if(!Id(1) || !Id(2) || Id(0) || Id(-1) || Id(3) || Id(int.MaxValue) || Id(int.MinValue))
            throw new Exception("SpatialAdapter contact outside the two SDK slots");
        bool Pinch(InteractionType kind)=>(bool)t.GetMethod("NativePinch",flags).Invoke(null,new object[]{kind});
        if(!Pinch(InteractionType.Pinch) || !Pinch(InteractionType.IndirectPinch) || Pinch(InteractionType.Touch))
            throw new Exception("Ray-only egg fallback admitted a plain touch or dropped a pinch");
        var finger=t.GetNestedType("Finger",BindingFlags.NonPublic);
        var state=Activator.CreateInstance(finger);
        int Sample(float gap,int near=-1){
            if(!(bool)finger.GetMethod("CanSample").Invoke(state,new object[]{gap}))return -1;
            return (int)finger.GetMethod("Sample").Invoke(state,new object[]{gap,near,16,near<0});
        }
        foreach(float gap in new[]{-1f,float.NaN,float.PositiveInfinity}){
            if(Sample(.07f)!=-1 || Sample(.015f)!=16 || Sample(gap,10)!=-1 ||
               Sample(.015f)!=-1 || Sample(.018f)!=-1 || Sample(.07f)!=-1 ||
               Sample(gap,10)!=-1 || Sample(.07f,10)!=-1 || Sample(.07f)!=-1 || Sample(.07f,10)!=10)
                throw new Exception("Thumb loss repeated a pinch, pressed Back, or blocked a new contact");
        }
    }
    static void CheckRouting(){
        // Exercise the production capture and release methods without booting
        // a habitat or depending on the editor's live hand-tracking devices.
        const BindingFlags f=BindingFlags.Instance|BindingFlags.NonPublic;
        var type=typeof(FirstLight);
        var empty=new GameObject("Review system pointer"){hideFlags=HideFlags.HideAndDontSave};
        empty.SetActive(false);
        try{
            var game=empty.AddComponent<FirstLight>();game.preview=true;
            object Act(string name,params object[] args)=>type.GetMethod(name,f).Invoke(game,args);
            void Check(bool ok,string what){if(!ok)throw new Exception("SystemHandReview "+what);}
            type.GetField("held",f).SetValue(game,1.5f);
            type.GetField("aimArmed",f).SetValue(game,true);
            Check((bool)Act("BlockGaze",false) && (float)type.GetField("held",f).GetValue(game)==0 &&
                  !(bool)Act("BlockGaze",true) && (int)Act("Hold",0,.08f)==-1 &&
                  !(bool)type.GetField("aimArmed",f).GetValue(game),"stale pose committed or rearmed dwell");
            var a=new V(-.19f,1.21f,.32f);var b=new V(.19f,1.21f,.32f);
            void PoseHand(bool right,bool palm,float gap,V tip,float time,bool pressing=false){
                var field=type.GetField(right?"rightPalm":"leftPalm",f);
                object hand=field.GetValue(game);
                hand.GetType().GetMethod("Read").Invoke(hand,new object[]{palm,gap,tip,time});
                if(pressing)hand.GetType().GetField("pressing").SetValue(hand,true);
                field.SetValue(game,hand);
            }
            bool Allow(int id,bool down,V device=default)=>(bool)Act("AcceptPointer",id,down,device);
            bool Exempt(int hand,V device,bool down=false)=>(bool)Act("OtherSystemPointer",hand,device,down);
            int Sample(int id,bool down,int target,bool cancel=false)=>
                (int)Act("SpatialTap",id,down,cancel,!down,target,-1,InteractionType.IndirectPinch,down?0d:.1d,false);
            Check(!Allow(9,false),"orphan release");
            Check(Allow(9,true) && Sample(9,true,0)==-1 && Allow(9,false) && Sample(9,false,-1)==0,
                "native egg pinch requires joints or fired before release");
            Check(Allow(10,true) && Sample(10,true,0)==-1 && Sample(10,false,0,true)==-1 && !Allow(10,false),
                "cancelled egg click leaked");
            Check(Allow(11,true) && Sample(11,true,0)==-1,"lost initial press");
            Act("OnApplicationPause",true);Act("OnApplicationPause",false);
            Check(!Allow(11,false) && Sample(11,false,0)==-1 && Allow(12,true),"stale egg release after focus");
            foreach(bool mirror in new[]{false,true}){
                PoseHand(mirror,true,.08f,a,1);
                PoseHand(!mirror,false,.08f,b,1);
                int home=mirror?2:1,free=mirror?1:2;
                Check(Exempt(free,a,true) && Exempt(free,a) && !Exempt(home,a) && !Exempt(0,a),
                    "Home blocked the opposite index or freed its own fingers");
                Check(!Exempt(free,b) && !Exempt(free,V.zero) && !Exempt(free,V.up*1.22f),
                    "native game, missing or distant sample duplicated joint input");
                PoseHand(!mirror,false,.07f,a+V.right*.012f,1);
                Check(!Exempt(free,a),"crossed hands incorrectly separated");
                PoseHand(!mirror,false,.08f,b,1);
                var staleField=type.GetField(mirror?"rightPalm":"leftPalm",f);
                var stale=staleField.GetValue(game);
                stale.GetType().GetField("sampleFrame").SetValue(stale,Time.frameCount-1);
                staleField.SetValue(game,stale);
                Check(!Exempt(free,a,true) && Exempt(free,a),"stale begin or established Home stream");
                PoseHand(mirror,true,.08f,a,1);
                Check(!Allow(13,true,a) && !Allow(13,true) && !Allow(13,true,V.up*1.22f),
                    "unknown or system pointer reached a game target");
                Check(Allow(14,true,b) && Sample(14,true,10)==-1 && !Allow(13,true,a),
                    "second hand stole the active contact");
                Check(!Exempt(free,a),"ongoing game press was counted twice");
                Check(Allow(14,false) && Sample(14,false,-1)==10,"free hand release lost position");
                PoseHand(!mirror,false,.018f,b,1.1f);
                Check(!Exempt(free,V.zero),"positionless press allowed both input paths");
                Check(!Allow(15,true,a) && Allow(16,true) && Sample(16,true,11)==-1,
                    "free hand pinch rejected or Home took priority over the wrong hand");
                PoseHand(!mirror,false,.07f,b,1.2f);
                Check(Allow(16,false) && Sample(16,false,-1)==11,"no-position release changed hands");
                PoseHand(!mirror,false,.07f,b,1.21f,true);
                Check(Allow(17,true),"explicit direct press lost");
                PoseHand(!mirror,false,-1,default,1.22f);
                Check(!Allow(17,true,b) && !Exempt(free,a),"lost joint remained eligible");
                PoseHand(mirror,false,.08f,a,2);
                Check(!Allow(13,false) && Allow(18,true) && Sample(18,true,1024)==-1,
                    "rejected Home up revived after palm cleared");
                // A physical Back edge must win even when a stale Nuzzle
                // selection has already been captured by the native stream.
                type.GetField("touchBack",f).SetValue(game,true);
                Check((int)Act("Spatial",-1)==10 && !Allow(18,false) && Sample(18,false,1024)==-1,
                    "physical Back swallowed or doubled by stale fish click");
            }
        }finally{UnityEngine.Object.DestroyImmediate(empty);}
    }
}
