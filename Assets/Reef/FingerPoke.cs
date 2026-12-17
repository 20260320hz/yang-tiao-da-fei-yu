using UnityEngine;
using static UnityEngine.Mathf;
using V=UnityEngine.Vector3;

namespace Luma {
    public sealed partial class FirstLight {
        // Only deliberate forward travel counts. The fish can bob or turn while
        // a finger rests on its face without triggering another poke.
        int pokePhase,pokeOwner;
        bool pokeSample,pokeArmed,pokeSound;
        float deepestTip,pokeAt,lastJab,tipAt,pokeSide,releaseGrip;
        V lastProbe,pokeHit,pokeTarget,pokeFollow;
        // Rolling 260 ms of one index tip. A fixed timeout can restart halfway
        // through a second jab after the hand rests, discarding the approach.
        readonly Vector4[] pokeTrail=new Vector4[48];
        int trailNext,trailCount;
        bool ForwardJab(V tip,float now,bool fresh){
            if(fresh)trailCount=0;
            pokeTrail[trailNext]=new Vector4(tip.x,tip.y,tip.z,now);
            trailNext=(trailNext+1)%pokeTrail.Length;
            trailCount=Min(trailCount+1,pokeTrail.Length);
            if(!pokeArmed || now-lastJab<.36f)return false;
            for(int i=2;i<=trailCount;i++){
                var sample=pokeTrail[(trailNext+pokeTrail.Length-i)%pokeTrail.Length];
                if(now-sample.w>.26f || Abs(tip.x-sample.x)>.045f || Abs(tip.y-sample.y)>.055f)break;
                if(tip.z-sample.z>=.048f)return true;
            }
            return false;
        }
        void ResetPoke(){
            pokePhase=pokeOwner=0;
            lastJab=tipAt=NoTouch;
            pokeSample=pokeArmed=false;
        }
        void ReleaseFinger(){
            if(pokePhase!=2)return;
            releaseGrip=E(wanderTime-pokeAt,.16f,.49f);
            pokePhase=3;pokeAt=wanderTime;lastJab=NoTouch;
            Signal(16,.38f);
        }
        void ChangePokeOwner(int id){
            if(id==0 || id==pokeOwner)return;
            if(pokeOwner!=0){ReleaseFinger();lastJab=NoTouch;}
            pokeOwner=id;pokeSample=false;
        }
        bool ProbeCheek(bool tracked,V tip){
            if(!cubSockets.display.young)return false;
            float now=wanderTime;
            if(!tracked){pokeSample=false;return pokePhase!=0;}
            // Use the resting face as the reference, not the moving brow.
            V offset=tip-GreetingFace;
            bool jump=pokeSample && (tip-lastProbe).sqrMagnitude>.125f*.125f;
            bool fresh=!pokeSample || now-tipAt>.14f || jump;
            tipAt=now;lastProbe=tip;
            if(pokePhase==2){
                deepestTip=Max(deepestTip,tip.z);
                if(jump || tip.z<deepestTip-.076f || (tip-pokeHit).sqrMagnitude>.123f*.123f)
                    ReleaseFinger();
                else pokeTarget=tip;
                return true;
            }
            if(pokePhase==3)return true;
            if(pokePhase==1 && !jump)pokeTarget=pokeHit+V.ClampMagnitude(tip-pokeHit,.092f);
            if(Abs(offset.x)>.119f || Abs(offset.y)>.104f || offset.z<-.32f || offset.z>.13f){
                pokeSample=false;return pokePhase!=0;
            }
            pokeSample=true;
            pokeArmed=offset.z<-.145f || (!fresh && pokeArmed);
            if(!ForwardJab(tip,now,fresh) || offset.z<-.108f ||
                Abs(offset.x)>.097f || Abs(offset.y)>.085f)return pokePhase!=0;
            pokePhase=now-lastJab<=3.6f?2:1;
            pokeSide=offset.x<0?-1:1;
            deepestTip=tip.z;pokeAt=lastJab=now;pokeHit=pokeFollow=pokeTarget=tip;
            pokeSound=pokeArmed=false;
            // Leave the player's existing affection count intact.
            happy=answer=again=petEcho=lean=oldLean=0;
            strokePending=false;handIn=true;strokeOrigin=lastTipX=tip.x;
            linger=6.2f;Signal(pokePhase==1?14:15,.51f);
            return true;
        }
        void PokeFrame(float dt){
            if(depart || !cubSockets.display.young){ResetPoke();return;}
            if(pokePhase==0)return;
            if(pokePhase==2 && (wanderTime-tipAt>.14f || wanderTime-pokeAt>2.25f))ReleaseFinger();
            float t=wanderTime-pokeAt;
            bool first=pokePhase==1,closing=pokePhase==2;
            if(first && t>=1.72f || pokePhase==3 && t>=.56f){
                // Finishing the reply doesn't interrupt a second index stroke.
                if(!first)pokeSample=false;
                pokePhase=0;return;
            }
            float gain=1-Exp(-dt*24);
            pokeFollow=V.Lerp(pokeFollow,pokeTarget,gain);
            float fall=1-E(t,.03f,.38f);
            float grip=first?0:closing?E(t,.16f,.49f):releaseGrip*fall;
            float jab=first?E(t,.78f,1f)*(1-E(t,1.1f,1.43f)):0;
            float look=first?E(t,.15f,.51f)*(1-E(t,1.18f,1.72f)):closing?E(t,0,.22f):1-E(t,.08f,.55f);
            float frown=first?E(t,.37f,.61f)*(1-E(t,1.08f,1.5f)):closing?E(t,0,.14f)*(1-.81f*E(t,.68f,1.44f)):.18f*fall;
            float recoil=pokePhase==3?0:Bell(t,0,first?.38f:.23f);
            float shake=pokePhase==3?0:pokeSide*Sin(t*21)*Exp(-t*4.2f);
            if(!pokeSound && (first && t>.96f || closing && t>.42f)){
                Signal(first?16:14,.52f);pokeSound=true;
            }
            var at=transform.InverseTransformPoint(cubSockets.display.FryFace);
            float weight=Max(jab,grip);
            var rest=GreetingFace;
            // Keep the hand-to-face offset proportional to the smaller fish.
            // The reach itself stays in real metres. Do not chase a withdrawing hand into the visor.
            var aim=pokeFollow+GreetingRatio*new V(0,.066f,.026f);
            aim.z=Max(.30f,aim.z);
            var delta=V.ClampMagnitude(aim-rest,.148f)*weight;
            delta+=GreetingRatio*new V(-.025f*shake,.009f*look+.004f*Sin(8*t)*grip,.057f*recoil);
            cub.position+=transform.TransformVector(delta+(rest-at)*weight);
            cubSockets.display.AnswerPoke(shake,look,frown,jab,grip,transform.TransformPoint(pokeFollow),pokeSide);
        }

        sealed partial class LifeRig {
            public void AnswerPoke(float shake,float look,float frown,float jab,float grip,V goal,float side){
                fry.PokePose(shake,look,frown,jab,grip,goal,side);
                fry.PokeBrow(frown);
            }
        }
    }
}
