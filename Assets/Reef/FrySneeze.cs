using UnityEngine;
using static UnityEngine.Mathf;
using V=UnityEngine.Vector3;

namespace Luma {
    public sealed partial class FirstLight {
        // A quiet close-up, never a new request for input. Leave enough room
        // for a late second jab, a stroking echo and the normal goodbye.
        const float SneezeEnd=1.84f;
        float sneezeAge,sneezeDelay,sneezeSide;
        int sneezeMood,nextSneezeVisit;
        void PlanSneeze(){
            if(!IsFry(friend)){sneezeAge=SneezeEnd;return;}
            if(visits==1)nextSneezeVisit=1;
            uint pick=LifePlan.Fold(friend.seed^(uint)visits);
            sneezeDelay=.57f+.011f*(pick&15);
            sneezeSide=(pick&16)==0?-1:1;
            sneezeAge=visits>=nextSneezeVisit?-sneezeDelay:SneezeEnd;
        }
        void Sneeze(float dt,out bool shut,out bool grin){
            shut=grin=false;
            if(sneezeAge>=SneezeEnd || Frozen)return;
            if(depart || approach<1 || handIn || pokeSample || tap.active || pokePhase!=0 ||
               happy>0 || answer>0 || again>0 || petEcho>0 || giftQueued ||
               wanderTime-Max(lastJab,teaseAt)<=3.6f || prank.live || toolsOpen){
                // Interrupted performances never replay halfway through a visit.
                sneezeAge=sneezeAge<0?-sneezeDelay:SneezeEnd;
                return;
            }
            float before=sneezeAge;
            sneezeAge+=dt;
            if(sneezeAge<0 || sneezeAge>=SneezeEnd)return;
            if(before<0){
                if(linger<SneezeEnd+.18f){sneezeAge=SneezeEnd;return;}
                sneezeMood=FryTemper.Kind(friend);
                nextSneezeVisit=visits+3+(int)(friend.seed&1);
            }
            float t=sneezeAge;
            shut=t>=.65f && t<.94f || sneezeMood==FryTemper.Hungry && t>=1.12f && t<1.26f;
            grin=t>=1.37f && t<1.67f;
            cubSockets.display.SneezePose(t,sneezeMood,sneezeSide);
        }
        sealed partial class LifeRig {
            public void SneezePose(float t,int mood,float side)=>fry.SneezePose(t,mood,side);
        }
        sealed partial class FryView {
            public void SneezePose(float t,int mood,float side){
                float twitch=Bell(t,0,.19f)-.64f*Bell(t,.19f,.32f);
                float inhale=E(t,.18f,.61f)*(1-E(t,.63f,.78f));
                float achoo=E(t,.63f,.78f)*(1-E(t,.79f,1.04f));
                float catchUp=Bell(t,.83f,1.16f);
                float recover=E(t,1.02f,1.28f)*(1-E(t,1.54f,SneezeEnd));
                bool shy=mood==FryTemper.Shy,proud=mood==FryTemper.Showoff;
                float hiccup=mood==FryTemper.Hungry?Bell(t,1.06f,1.33f):0;
                float nod=13*inhale-21*achoo+6*catchUp-12*hiccup;
                float roll=side*(7*twitch-4*inhale+5*achoo);
                float yaw=0;
                if(shy){yaw=side*(19*recover-24*Bell(t,1.29f,1.8f));nod-=7*recover;}
                else if(proud){nod-=13*Bell(t,1.03f,1.49f);roll+=side*8*recover;}
                else roll+=side*(mood==FryTemper.Cuddly?14:6)*recover;
                head.localRotation*=Quaternion.Euler(nod,yaw,roll);
                float flap=16*achoo-8*inhale-9*catchUp+10*hiccup;
                finL.localRotation*=Quaternion.Euler(0,0,-flap-(side<0?24*twitch:0));
                finR.localRotation*=Quaternion.Euler(0,0,flap+(side>0?24*twitch:0));
                tail.localRotation*=Quaternion.Euler(0,side*(26*achoo-18*catchUp),0);
                // Cup her own mouth using the existing palm solver. The shy
                // fish hides for an extra beat. The show-off turns it into a bow.
                float cover=E(t,.36f,.74f)*(1-(shy?E(t,1.27f,1.75f):E(t,.86f,1.17f)));
                var target=rig.InverseTransformPoint(LipPoint)+V.back*.054f;
                float open=(mood==FryTemper.Cuddly?39:6)*recover;
                float flourish=proud?63*recover:0;
                float reach=(mood==FryTemper.Cuddly?25:8)*recover+24*hiccup;
                armL.localRotation*=Quaternion.Euler(reach,0,-open-(side<0?flourish:0));
                armR.localRotation*=Quaternion.Euler(reach,0, open+(side>0?flourish:0));
                MeetFinger(armL,-1,target,0,cover);
                MeetFinger(armR, 1,target,0,cover);
            }
        }
    }
}
