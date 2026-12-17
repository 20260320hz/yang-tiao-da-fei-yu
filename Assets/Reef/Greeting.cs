using UnityEngine;
using static UnityEngine.Mathf;
using V=UnityEngine.Vector3;

namespace Luma {
    public sealed partial class FirstLight {
        Transform nuzzle;
        readonly Transform[] chirps=new Transform[3];
        bool greeting,depart,wantsGreeting;
        float approach,linger,happy,strokeAt,beat,answer,again,lean,oldLean;
        int visits,caresses;
        const float NoTouch=-20;
        V backTo;
        float oldYaw,oldPace;
        void BindGreeting(){
            nuzzle=wilds.Find("Nuzzle");
            for(int i=0;i<chirps.Length;i++)chirps[i]=wilds.Find("Chirp"+i);
        }
        void ClearGreeting(){
            if(greeting){petPos=backTo;yawPet=oldYaw;runSpeed=oldPace;}
            greeting=depart=wantsGreeting=handIn=false;
            if(nuzzle)Show(nuzzle,false);
            foreach(var heart in chirps)if(heart)Show(heart,false);
        }
        int CloseMessage(){
            if(approach<.93f)return 58;
            if(again>0 || answer>0)return 56;
            if(happy>0)return caresses%2==1?55:59;
            return 54;
        }
        bool Greet(Transform hit){
            if(juggling || !hit || hit!=nuzzle || !hit.gameObject.activeInHierarchy || Frozen || Step!=Chapter.Hub)return false;
            if(showing){Toss();return true;}
            if(roaming){
                if(!calling)ReturnPet();
                wantsGreeting=true;onReturn=-1;return true;
            }
            if(greeting){Stroke(caresses%2==0?1:-1);return true;}
            if(prank.live && prank.rescue<0 && prank.elapsed>=.25f && prank.elapsed<=3.13f){
                RememberToss(3.5f,petPos.x>=0?1:-1);return true;
            }
            BeginGreeting();
            return true;
        }
        void BeginGreeting(){
            if(greeting || Frozen || Step!=Chapter.Hub)return;
            backTo=petPos;oldYaw=yawPet;oldPace=runSpeed;
            greeting=true;depart=false;visits++;
            approach=caresses=0;happy=answer=again=lean=oldLean=0;
            linger=6.2f;strokeAt=NoTouch;rest=0;
            Decorate(false);Signal(14,.55f);
        }
        void Stroke(float side){
            if(!greeting || depart || approach<.87f || Frozen || again>0)return;
            float gap=wanderTime-strokeAt;
            if(gap<.20f || answer>0)return;
            // A second deliberate touch teaches the interval. The pet answers
            // twice at that same tempo and will not start an infinite loop.
            if(gap<=1.65f && caresses%2==1){beat=gap;answer=.63f;}
            friend.life.pats++;caresses++;strokeAt=wanderTime;linger=5.5f;happy=1.48f;
            lean=side;Signal(15,.71f);
        }
        bool handIn;
        void PetByHand(bool tracked,V tip){
            if(!greeting || !tracked || approach<.87f){handIn=false;return;}
            var d=tip-transform.InverseTransformPoint(nuzzle.position);
            bool close=Abs(d.x)<.175f && Abs(d.y-.043f)<.161f && d.z>-.34f && d.z<.09f;
            if(close && !handIn)Stroke(d.x>=0?1:-1);
            handIn=close;
            if(close)lean=Clamp(d.x*8,-1,1);
        }
        void FollowCub(){
            if(Step!=Chapter.Hub || !nuzzle)return;
            Show(nuzzle,true);
            // The front third of the face is tappable. Keep nearby fruit in front.
            nuzzle.position=cub.TransformPoint(cubSockets.display.young?new V(0,.74f,-.13f):new V(0,.49f,.055f));
            nuzzle.rotation=cub.rotation;
            nuzzle.localScale=V.one*cub.lossyScale.x/Max(.01f,wilds.lossyScale.x);
        }
        void GreetingFrame(float dt){
            if(pupil==null || pupil.gene!=friend)pupil=new TideDuel.Swimmer(friend,0);
            if(depart && approach<=0){ClearGreeting();Layout(lastGarden);return;}
            approach=MoveTowards(approach,depart?0:1,dt*(depart?.95f:1.03f));
            float u=SmoothStep(0,1,approach);
            if(approach>=1)linger-=dt;
            if(linger<=0)depart=true;
            happy-=dt;
            if(depart){answer=again=0;}
            if(again>0){
                again-=dt;
                if(again<=0){Signal(16,.49f);happy=1.48f;lean=-lean;}
            }
            if(answer>0){
                answer-=dt;
                if(answer<=0){Signal(14,.51f);again=beat;happy=1.48f;lean=-lean;}
            }
            oldLean=Lerp(oldLean,lean,1-Exp(-dt*8));
            float p=Clamp01(happy/1.48f),snuggle=Sin(PI*p);
            float nod=Sin(2*PI*p)*snuggle;
            float bound=Sin(PI*u);
            float rise=pupil.plan.frame==FrameKind.Crescent || pupil.plan.frame==FrameKind.Reef?.045f:0;
            var end=new V(.041f*oldLean*snuggle,GroundDrop-.302f-rise+.026f*nod,
                          .791f-.047f*snuggle-FieldDistance)/FieldSize;
            petPos=V.Lerp(backTo,end,u)+V.up*(.127f*bound);
            yawPet=LerpAngle(oldYaw,180-7*oldLean*snuggle,u);
            runSpeed=bound*.38f;
            PoseCub(pupil,wanderTime,dt);
            // Face stays near the player's resting gaze. Don't move the head camera.
            cub.localPosition=petPos;
            cub.localScale*=Lerp(1,.43f,u);
            cub.localRotation=Quaternion.Euler((6+8*nod)*u,0,u*(2.6f*Sin(wanderTime*2)+10*oldLean*snuggle));
            for(int j=0;j<pupil.anatomy.heads;j++){
                var look=Quaternion.Euler(-5+5*nod,0,oldLean*snuggle*11);
                cubSockets.faces[j].localRotation*=look;
                var eye=cubSockets.eyes[j];eye.localRotation*=look;
                V size=eye.localScale;size.y*=Lerp(1,.15f,SmoothStep(0,1,2*snuggle));eye.localScale=size;
            }
            cubSockets.display.Face(pupil);
            FollowCub();
            for(int j=0;j<chirps.Length;j++){
                var heart=chirps[j];
                float life=Clamp01((1-p)*1.32f-j*.16f);
                bool visible=happy>0 && life>0 && life<1 && !depart;
                Show(heart,visible);if(!visible)continue;
                float sign=j==1?-1:1;
                heart.localPosition=new V(sign*(.13f+.09f*life+j*.022f),
                    GroundDrop-.06f+life*.191f-j*.025f,.716f);
                heart.localRotation=Quaternion.Euler(0,-27*sign,sign*(22-36*life));
                heart.localScale=V.one*Sin(PI*life)*(1.14f-.21f*j);
            }
        }
    }
}
