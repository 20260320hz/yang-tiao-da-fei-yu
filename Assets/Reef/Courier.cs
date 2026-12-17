using UnityEngine;
using static UnityEngine.Mathf;
using V=UnityEngine.Vector3;

namespace Luma {
    public sealed partial class FirstLight {
        // A real, non-interactive visitor. No new gaze target, colliders,
        // tracking data, timers running at Home, or persistent save fields.
        Transform courier,flipperL,flipperR,trainFin,escort;
        bool deliveryQueued;
        float crossing;
        int currentSide,flightBiome;
        void BindCourier(){
            courier=wilds.Find("Courier");
            if(!courier)return;
            flipperL=courier.Find("FinL");flipperR=courier.Find("FinR");
            trainFin=courier.Find("Train");escort=courier.Find("Escort");
            ClearDelivery();
        }
        void ClearDelivery(){
            crossing=0;deliveryQueued=false;
            if(courier)Show(courier,false);
        }
        void VisitHome(float dt){
            if(!courier || Frozen || Step!=Chapter.Hub || dt<=0)return;
            if(crossing>0 && flightBiome!=biome)ClearDelivery();
            if(crossing<=0 && deliveryQueued && !shopping && !showing && !greeting &&
               !tasting && !toolsOpen && !juggling && !roaming && habitat.visitor==0){
                crossing=.001f;
                deliveryQueued=false;
                flightBiome=biome;
                currentSide=questStage==2?-1:1;
                Show(courier,true);
            }
            if(crossing<=0)return;
            crossing+=dt;
            if(crossing>11.8f){
                Show(courier,false);crossing=0;return;
            }
            float u=crossing/11.8f;
            float angle=(u-.41f)*3.61f;
            float scale=E(u,0,.15f)*(1-E(u,.79f,1));
            float height=GroundDrop+1.12f+.12f*Cos(4*PI*u);
            float yaw=(currentSide>0?90:-90)+currentSide*angle*Rad2Deg;
            float beat=crossing*2.26f;
            courier.localPosition=SweepPoint(currentSide*angle,4.69f,height);
            courier.localRotation=Quaternion.Euler(9*Sin(u*PI*4),yaw,-13*currentSide+6*Sin(beat*.5f));
            courier.localScale=V.one*(scale*(flightBiome==1?1.20f:1.07f));
            float flap=26*Sin(beat-.8f);
            flipperL.localRotation=Quaternion.Euler(0,0,-flap);
            flipperR.localRotation=Quaternion.Euler(0,0,flap);
            trainFin.localRotation=Quaternion.Euler(23*Sin(beat-1.3f),11*Sin(beat*.5f),0);
            escort.localPosition=new V(.19f*Sin(beat),.21f*Sin(beat*.73f),.28f*Cos(beat));
            escort.localRotation=Quaternion.Euler(-6*Sin(beat),7*Cos(beat),8*Sin(beat));
        }
    }
}
