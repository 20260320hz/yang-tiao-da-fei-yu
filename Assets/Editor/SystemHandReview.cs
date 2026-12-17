using System;
using System.Reflection;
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
        }
        var gate=typeof(FirstLight).GetNestedType("PalmGate",BindingFlags.NonPublic);
        object left=Activator.CreateInstance(gate),rightGate=Activator.CreateInstance(gate);
        bool Read(object g,bool palm,float gap,float now)=>(bool)gate.GetMethod("Read").Invoke(g,new object[]{palm,gap,V.forward,now});
        if(!Read(left,true,.09f,0) || !Read(left,false,.034f,.23f) ||
           !Read(left,false,.011f,.7f) || Read(rightGate,false,.01f,.71f) ||
           Read(left,false,.06f,.8f) || !Read(left,true,.06f,1) || Read(left,false,-1,2))
            throw new Exception("Home pinch escaped or other hand was locked");
        Debug.Log("SystemHandReview PASS poses="+checkedCount+" + missing hand");
    }
}
