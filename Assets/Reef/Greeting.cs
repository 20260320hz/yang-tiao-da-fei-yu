using UnityEngine;
using static UnityEngine.Mathf;
using V=UnityEngine.Vector3;

namespace Luma {
    public sealed partial class FirstLight {
        Transform nuzzle;
        readonly Transform[] chirps=new Transform[3];
        bool greeting,depart,wantsGreeting;
        float approach,linger,happy,strokeAt,beat,answer,again,lean,oldLean;
        float firstSide,lastSide,strokeOrigin,lastTipX,petEcho;
        bool strokePending,handPaused;
        float handLostAt=NoTouch;
        int visits,caresses;
        const float NoTouch=-20;
        // Stage metres, relative to the same eye height as the tracked index tip.
        V GreetingFace=>new V(0,eyeY-.12f,.42f);
        const float GreetingRatio=.42f/.646f;
        V backTo;
        float oldYaw,oldPace;
        void BindGreeting(){
            nuzzle=wilds.Find("Nuzzle");
            for(int i=0;i<chirps.Length;i++)chirps[i]=wilds.Find("Chirp"+i);
        }
        void ClearGreeting(){
            ResetPoke();
            if(greeting){petPos=backTo;yawPet=oldYaw;runSpeed=oldPace;}
            greeting=depart=wantsGreeting=handIn=strokePending=handPaused=false;
            handLostAt=NoTouch;
            if(nuzzle)Show(nuzzle,false);
            foreach(var heart in chirps)if(heart)Show(heart,false);
        }
        int CloseMessage(){
            if(approach<.93f)return 58;
            if(again>0 || answer>0)return 56;
            if(happy>0)return strokePending?55:59;
            return 54;
        }
        bool Greet(Transform hit){
            if(juggling || !hit || hit!=nuzzle || !hit.gameObject.activeInHierarchy || Frozen || Step!=Chapter.Hub)return false;
            if(showing){Toss();return true;}
            if(roaming){
                if(!calling)ReturnPet();
                wantsGreeting=true;onReturn=-1;return true;
            }
            if(greeting){
                if(depart)return false;
                if(pokePhase!=0)return true;
                Stroke(caresses%2==0?1:-1);return true;
            }
            if(prank.live && prank.rescue<0 && prank.elapsed>=.25f && prank.elapsed<=3.13f){
                RememberToss(3.5f,petPos.x>=0?1:-1);return true;
            }
            BeginGreeting();
            return true;
        }
        void RemoteGreeting(){
            if(Frozen || Step!=Chapter.Hub || depart || !nuzzle || !nuzzle.gameObject.activeInHierarchy)return;
            // Reuse recall, rescue and the normal approach. Only an actual
            // greeting queues a reply. A rescue tap must never also tease.
            if(!greeting || !IsFry(friend)){
                if(!Greet(nuzzle) || !greeting || !IsFry(friend))return;
            }
            if(!PhysicalReply)TeaseFromAfar();
        }
        void BeginGreeting(){
            if(greeting || Frozen || Step!=Chapter.Hub)return;
            RespondDailyLife();
            ResetPoke();
            backTo=petPos;oldYaw=yawPet;oldPace=runSpeed;
            greeting=true;depart=false;visits++;
            PlanSneeze();
            watchYaw=watchPitch=0;
            approach=caresses=0;happy=answer=again=lean=oldLean=petEcho=0;
            strokePending=handIn=handPaused=false;handLostAt=NoTouch;
            linger=6.2f;strokeAt=NoTouch;rest=0;
            Decorate(false);Signal(14,.55f);Voice(FryVoice.Cue.Hello);
        }
        void Stroke(float side){
            if(!greeting || depart || approach<.87f || Frozen)return;
            float gap=wanderTime-strokeAt;
            if(gap<.20f)return;
            teaseAt=NoTouch;
            // Wait for the player's hand to rest. A long stroke sequence teaches
            // the final two beats, instead of ignoring every stroke after two.
            if(answer>0)firstSide=lastSide;
            if(gap<=1.65f && (strokePending || answer>0)){
                beat=gap;answer=.53f;lastSide=side;strokePending=false;
            }else{
                firstSide=side;strokePending=true;again=answer=0;
            }
            friend.life.pats++;caresses++;strokeAt=wanderTime;linger=5.5f;happy=1.48f;
            lean=side;petEcho=0;Signal(15,.71f);
            RememberCare(FryExperience.Pet);Voice(FryVoice.Cue.Happy);
        }
        bool handIn;
        void PetByHand(bool tracked,V tip){
            if(!greeting || approach<.87f || depart){handIn=false;return;}
            // An already-held fingertip belongs to the direct hand stream.
            // A simultaneous native click must neither steal nor release it.
            if(!Frozen && pokePhase==2){ProbeCheek(tracked,tip);return;}
            // One physical tap can reach us from both spatial input and joints.
            // The spatial release owns the tap. Re-arm a still finger silently.
            if(Frozen || tap.active || (!preview && NativeBlocksJoint(tracked?pokeOwner:0))){
                pokeSample=false;handPaused=true;handIn=false;return;
            }
            if(ProbeCheek(tracked,tip))return;
            if(!tracked){
                if(handLostAt==NoTouch)handLostAt=wanderTime;
                if(wanderTime-handLostAt>.17f)handIn=handPaused=false;
                return;
            }
            if(handLostAt!=NoTouch && wanderTime-handLostAt>.17f)handIn=handPaused=false;
            handLostAt=NoTouch;
            var d=tip-transform.InverseTransformPoint(nuzzle.position);
            float margin=handIn?.027f:0;
            float front=cubSockets.display.young?.15f:.275f;
            if(Abs(d.x)>.151f+margin || Abs(d.y-.05f)>.135f+margin ||
               d.z< -front-margin || d.z>.095f+margin){handIn=handPaused=false;return;}
            // Measure the player's travel in stage space, not in the bobbing head's
            // space. A held hand cannot teach the fish its own movement.
            if(!handIn){
                strokeOrigin=tip.x;
                if(!handPaused)Stroke(d.x>=0?1:-1);
                handPaused=false;
            }else if(Abs(tip.x-lastTipX)>.126f){
                strokeOrigin=tip.x; // switched hands or reacquired tracking
            }else if(Abs(tip.x-strokeOrigin)>.079f && wanderTime-strokeAt>=.2f){
                Stroke(Sign(tip.x-strokeOrigin));
                strokeOrigin=tip.x;
            }
            handIn=true;lastTipX=tip.x;
            if(answer<=0 && again<=0 && petEcho<=0)lean=Clamp(d.x*10,-1,1);
        }
        void FollowCub(){
            if(Step!=Chapter.Hub || !nuzzle)return;
            Show(nuzzle,!greeting || !depart);
            // The front third of the face is tappable. Keep nearby fruit in front.
            nuzzle.position=cubSockets.display.young?cubSockets.display.FryFace:
                cub.TransformPoint(new V(0,.49f,.055f));
            nuzzle.rotation=cub.rotation;
            nuzzle.localScale=V.one*cub.lossyScale.x/Max(.01f,wilds.lossyScale.x);
        }
        float watchYaw,watchPitch;
        // Turn toward an actual change of viewpoint, never toward the
        // head ray. Rotation comes before anchoring the cheek for touch.
        void WatchVisitor(float dt,float affection){
            float yaw=0,pitch=0;
            if(approach>.82f && !depart && !handIn && !pokeSample && pokePhase==0 &&
                (sneezeAge<0 || sneezeAge>=SneezeEnd) && GroundPose(lastPose,out _)){
                var toward=transform.InverseTransformPoint(lastPose.position)-GreetingFace;
                if(toward.z<-.12f){
                    float strength=E(approach,.82f,1)*(1-affection);
                    float lean=Sign(toward.x)*Max(0,Abs(toward.x)-.012f);
                    yaw=Clamp(-Atan2(lean,-toward.z)*Rad2Deg,-21,21)*strength;
                    pitch=Clamp(Atan2(toward.y,-toward.z)*Rad2Deg*.60f-4,-9,9)*strength;
                }
            }
            float turn=1-Exp(-dt*8.3f);
            watchYaw=Lerp(watchYaw,yaw,turn);
            watchPitch=Lerp(watchPitch,pitch,turn);
            cubSockets.display.WatchFry(watchYaw,watchPitch);
        }
        void GreetingFrame(float dt){
            if(pupil==null || pupil.gene!=friend)pupil=new TideDuel.Swimmer(friend,0);
            if(depart && approach<=0){ClearGreeting();Layout(lastGarden);return;}
            approach=MoveTowards(approach,depart?0:1,dt*(depart?.95f:1.03f));
            float u=SmoothStep(0,1,approach);
            if(approach>=1)linger-=dt;
            if(linger<=0)depart=true;
            happy-=dt;petEcho-=dt;
            if(depart){answer=again=petEcho=0;}
            if(again>0){
                again-=dt;
                if(again<=0){Signal(16,.49f);happy=1.48f;lean=lastSide;petEcho=.58f;}
            }
            if(answer>0){
                answer-=dt;
                if(answer<=0){Signal(14,.51f);again=beat;happy=1.48f;lean=firstSide;petEcho=.58f;}
            }
            oldLean=Lerp(oldLean,lean,1-Exp(-dt*14));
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
            cub.localScale*=Lerp(1,.43f*(cubSockets.display.young?GreetingRatio:1),u);
            cub.localRotation=Quaternion.Euler((6+8*nod)*u,0,u*(2.6f*Sin(wanderTime*2)+10*oldLean*snuggle));
            for(int j=0;j<pupil.anatomy.heads;j++){
                var look=Quaternion.Euler(-5+5*nod,0,oldLean*snuggle*11);
                cubSockets.faces[j].localRotation*=look;
                var eye=cubSockets.eyes[j];eye.localRotation*=look;
                V size=eye.localScale;size.y*=Lerp(1,.15f,SmoothStep(0,1,2*snuggle));eye.localScale=size;
            }
            cubSockets.display.Face(pupil);
            bool shut=false,grin=false;
            if(cubSockets.display.young){
                // Keep the brows reachable when a new meal changes the body size.
                // Positive screen X means lean right, i.e. negative local roll.
                float reply=Bell(petEcho,0,.58f);
                float affection=Max(snuggle,reply);
                float motion=Max(affection,handIn?.64f:0);
                cub.localRotation=Quaternion.Euler((4+4*nod)*u,0,
                    u*(1.6f*Sin(wanderTime*2)-4*oldLean*motion));
                cubSockets.display.ReactFry(-10*oldLean*motion*u,(6*nod+4*reply)*u,
                    u*Clamp01(.38f*snuggle+.62f*reply));
                Sneeze(dt,out shut,out grin);
                WatchVisitor(dt,affection);
                V face=transform.InverseTransformPoint(cubSockets.display.FryFace);
                var wish=GreetingFace+GreetingRatio*new V(.044f*oldLean*motion,.016f*nod,-.025f*affection);
                cub.position+=transform.TransformVector((wish-face)*E(u,.61f,1));
            }
            PokeFrame(dt);
            if(pokePhase!=0){
                float elapsed=wanderTime-pokeAt;
                bool startle=(pokePhase==1 || pokePhase==AirJab) && elapsed<.12f;
                bool soften=pokePhase==HeartGift && elapsed>.37f && elapsed<1.06f ||
                    pokePhase==2 && elapsed>1.04f && elapsed<1.63f;
                cubSockets.display.Expression(wanderTime,soften,startle,true);
            }else cubSockets.display.Expression(wanderTime,snuggle>.84f || grin,shut);
            FollowCub();
            if(pokePhase==HeartGift)return;
            for(int j=0;j<chirps.Length;j++){
                var heart=chirps[j];
                float life=Clamp01((1-p)*1.32f-j*.16f);
                bool visible=happy>0 && life>0 && life<1 && !depart;
                Show(heart,visible);if(!visible)continue;
                float sign=(j==1?-1:1)*((strokePending || again>0?firstSide:lastSide)<0?-1:1);
                heart.localPosition=new V(sign*(.13f+.09f*life+j*.022f),
                    GroundDrop-.06f+life*.191f-j*.025f,.716f);
                heart.localRotation=Quaternion.Euler(0,-27*sign,sign*(22-36*life));
                heart.localScale=V.one*Sin(PI*life)*(1.14f-.21f*j);
            }
        }
    }
}
